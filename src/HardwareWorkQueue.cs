using System;
using System.Threading;
using System.Diagnostics;

namespace VisioNAT
{
    // One execution lane. Pending work is bounded (one restore barrier and one apply).
    // An active native call cannot be cancelled; cooperative cancellation is checked
    // before each subsequent write. Callbacks run on the worker, never under the lock.
    internal sealed class HardwareWorkQueue<T>
    {
        internal sealed class Completion
        {
            public readonly long Generation;
            public readonly T Result;
            public readonly Exception Error;
            public readonly long ExecutionMilliseconds;
            internal Completion(long generation, T result, Exception error, long executionMs)
            { Generation = generation; Result = result; Error = error; ExecutionMilliseconds = executionMs; }
        }

        private sealed class Item
        {
            internal long Generation;
            internal bool Barrier;
            internal bool Terminal;
            internal bool Observation;
            internal Func<Func<bool>, T> Work;
            internal Action<Completion> Done;
        }

        private readonly object gate = new object();
        private readonly Thread worker;
        private readonly Action<Exception> report;
        private Item restore, latest, observation;
        private long generation;
        private bool sealedQueue;
        private Completion terminalResult;
        private Stopwatch shutdownClock;
        internal const int ShutdownWaitMilliseconds = 3000;

        public HardwareWorkQueue(Action<Exception> reportError)
        {
            report = reportError;
            worker = new Thread(Run);
            worker.IsBackground = true;
            worker.Name = "VisioNAT hardware lane";
            worker.Start();
        }

        public bool IsSealed { get { lock (gate) return sealedQueue; } }

        public bool IsCurrent(long value)
        { lock (gate) return !sealedQueue && generation == value; }

        // Restore barriers supersede previous apply commands and are retained ahead
        // of a later apply. A newer restore may replace an unstarted restore.
        public long Submit(bool barrier, Func<Func<bool>, T> work, Action<Completion> done)
        {
            if (work == null) throw new ArgumentNullException("work");
            lock (gate)
            {
                if (sealedQueue) return -1;
                var item = new Item { Generation = ++generation, Barrier = barrier, Work = work, Done = done };
                if (barrier) { restore = item; latest = null; }
                else latest = item;
                Monitor.Pulse(gate);
                return item.Generation;
            }
        }

        // Read-only work shares the hardware lane but never changes the apply generation.
        // At most one pending observation. Restore/apply already queued take precedence.
        // Callers MUST NOT use this API for hardware writes or profile changes.
        public bool TryObserve(Func<Func<bool>, T> work, Action<Completion> done)
        {
            if (work == null) throw new ArgumentNullException("work");
            lock (gate)
            {
                if (sealedQueue || observation != null) return false;
                observation = new Item { Generation = generation, Observation = true, Work = work, Done = done };
                Monitor.Pulse(gate);
                return true;
            }
        }

        // Fatal error/final shutdown: reject future custom writes and finish one restore.
        // Do not call Join from a UI callback; shutdown happens after the message loop.
        public void SealAndRestore(Func<Func<bool>, T> restoreWork)
        {
            if (restoreWork == null) throw new ArgumentNullException("restoreWork");
            lock (gate)
            {
                if (sealedQueue) return;
                sealedQueue = true;
                latest = null;
                observation = null;
                restore = new Item { Generation = ++generation, Barrier = true, Terminal = true, Work = restoreWork };
                Monitor.Pulse(gate);
            }
        }

        public Completion Join()
        {
            if (Thread.CurrentThread == worker) throw new InvalidOperationException("Cannot join hardware worker from itself.");
            lock (gate) if (!sealedQueue) throw new InvalidOperationException("Seal queue first.");
            worker.Join();
            lock (gate) return terminalResult;
        }

        // Native driver calls are not cancellable. Bound only the waiting time
        // across shutdown callers; no parallel restore, no Thread.Abort, no
        // deletion of WAL. The app may exit with restoration unverified.
        internal Completion JoinForShutdown()
        {
            if (Thread.CurrentThread == worker) throw new InvalidOperationException("Cannot join hardware worker from itself.");
            int remaining;
            lock (gate)
            {
                if (!sealedQueue) throw new InvalidOperationException("Seal queue first.");
                if (shutdownClock == null) shutdownClock = Stopwatch.StartNew();
                remaining = (int)Math.Max(0, ShutdownWaitMilliseconds - shutdownClock.ElapsedMilliseconds);
            }
            if (!worker.Join(remaining)) return null;
            lock (gate) return terminalResult;
        }

        private bool ObservationCanContinue()
        { lock (gate) return !sealedQueue && restore == null && latest == null; }

        private void Report(Exception ex)
        {
            if (report == null) return;
            try { report(ex); } catch { /* Error reporting must not kill the worker. */ }
        }

        private void Run()
        {
            while (true)
            {
                Item item;
                lock (gate)
                {
                    while (restore == null && latest == null && observation == null) Monitor.Wait(gate);
                    if (restore != null) { item = restore; restore = null; }
                    else if (latest != null) { item = latest; latest = null; }
                    else { item = observation; observation = null; }
                }
                T result = default(T);
                Exception error = null;
                Func<bool> canContinue = delegate { return item.Barrier || (item.Observation ? ObservationCanContinue() : IsCurrent(item.Generation)); };
                var timer = Stopwatch.StartNew();
                try { if (canContinue()) result = item.Work(canContinue); }
                catch (Exception ex) { error = ex; Report(ex); }
                var completion = new Completion(item.Generation, result, error, timer.ElapsedMilliseconds);
                if (item.Terminal)
                {
                    lock (gate) terminalResult = completion;
                    return;
                }
                if (item.Done != null)
                {
                    try { item.Done(completion); } catch (Exception ex) { Report(ex); }
                }
            }
        }
    }
}
