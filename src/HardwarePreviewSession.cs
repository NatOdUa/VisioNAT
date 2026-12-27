using System;
using System.Diagnostics;
using System.Threading;

namespace VisioNAT
{
    internal enum HardwarePreviewState { Restoring, Ready, Applying, Active, Failed, Closed }

    // A dialog-scoped, non-renewing lease. All GDI writes use the existing single lane.
    // The watchdog NEVER waits on the UI or calls GDI. A native write in flight cannot
    // be interrupted; expiry invalidates it and puts restoration ahead of future apply.
    internal sealed class HardwarePreviewSession : IDisposable
    {
        private readonly object gate = new object();
        private readonly HardwareWorkQueue<ApplyResult> lane;
        private readonly int durationMs;
        private HardwarePreviewState state = HardwarePreviewState.Failed;
        private string detail = "";
        private long epoch;
        private Stopwatch clock;
        private Timer watchdog;
        private Func<bool> foregroundAllowed;
        private bool closed;

        internal HardwarePreviewSession(HardwareWorkQueue<ApplyResult> lane, int durationMs = 8000)
        {
            if (lane == null) throw new ArgumentNullException("lane");
            this.lane = lane;
            this.durationMs = Math.Max(100, Math.Min(8000, durationMs));
        }
        internal HardwarePreviewState State { get { lock (gate) return state; } }
        internal string Detail { get { lock (gate) return detail; } }
        internal int RemainingMilliseconds
        {
            get { lock (gate) return clock == null ? 0 : Math.Max(0, durationMs - (int)Math.Min(durationMs, clock.ElapsedMilliseconds)); }
        }

        // A is the system baseline, not a linear ramp or the previous game's preset.
        // A clean unsupported display elsewhere is not a pending restore.
        internal static ApplyResult RestoreBaseline(Func<bool> ignored)
        {
            bool ok = GammaEngine.RestoreAllDisplays();
            bool dirty = GammaEngine.IsAnyDisplayModified();
            return new HardwareRestoreResult(ok && !dirty, dirty,
                ok && !dirty ? "System baseline restored" : "Restoration pending or unverified");
        }

        internal void PrepareOrRetry()
        {
            lock (gate)
            {
                if (closed || state == HardwarePreviewState.Restoring) return;
                BeginRestoreLocked("");
            }
        }

        internal bool Start(string target, double gamma, double brightness, double contrast, int mode,
            AdvancedPresetOptions options, Func<bool> allowed)
        {
            lock (gate)
            {
                if (closed || state != HardwarePreviewState.Ready || lane.IsSealed) return false;
                if (string.IsNullOrWhiteSpace(target) || allowed == null || !SafeAllowed(allowed))
                { detail = "Preview target or foreground not confirmed"; return false; }
                long token = ++epoch;
                state = HardwarePreviewState.Applying;
                detail = "";
                foregroundAllowed = allowed;
                clock = Stopwatch.StartNew(); // includes queue wait and driver latency; never renewable
                options = options ?? AdvancedPresetOptions.Default;
                var immediate = new AdvancedPresetOptions(options.ShadowStrength, options.ShadowCutoff,
                    options.Kelvin, 0, options.PreserveCalibration);
                watchdog = new Timer(delegate { Watch(token); }, null, 25, 25);
                long queued = lane.Submit(false, delegate(Func<bool> current)
                {
                    Func<bool> valid = delegate { return current() && LeaseCurrent(token); };
                    if (!valid()) return new ApplyResult(false, "Preview cancelled");
                    // Require restoration before *any* B write, including when a previous
                    // command was in flight. Pin the uniquely identified SDR panel on this lane.
                    var restored = RestoreBaseline(current);
                    if (!restored.Success || !valid()) return new ApplyResult(false, restored.Success ? "Preview cancelled" : restored.SummaryMessage);
                    string owner = GammaEngine.GetPreviewOwner(target);
                    if (string.IsNullOrEmpty(owner) || !valid()) return new ApplyResult(false, "Preview target is not confirmed SDR with a unique owner and baseline");
                    return HardwareRuntime.Apply(gamma, brightness, contrast, mode, target, valid, immediate, owner);
                }, delegate(HardwareWorkQueue<ApplyResult>.Completion done)
                {
                    lock (gate)
                    {
                        if (closed || token != epoch) return;
                        if (done.Error != null || done.Result == null || !done.Result.Success || !LeaseCurrentLocked(token) || !lane.IsCurrent(done.Generation))
                        {
                            BeginRestoreLocked(done.Error != null ? done.Error.Message : done.Result == null ? "Preview cancelled" : done.Result.SummaryMessage);
                            return;
                        }
                        state = HardwarePreviewState.Active;
                    }
                });
                if (queued < 0) { StopClockLocked(); state = HardwarePreviewState.Failed; detail = "Hardware lane stopped"; return false; }
                return true;
            }
        }

        private static bool SafeAllowed(Func<bool> allowed)
        { try { return allowed != null && allowed(); } catch { return false; } }
        private bool LeaseCurrent(long token) { lock (gate) return LeaseCurrentLocked(token); }
        private bool LeaseCurrentLocked(long token)
        {
            return !closed && token == epoch && (state == HardwarePreviewState.Applying || state == HardwarePreviewState.Active) &&
                clock != null && clock.ElapsedMilliseconds < durationMs && SafeAllowed(foregroundAllowed);
        }
        private void Watch(long token)
        {
            lock (gate)
            {
                if (closed || token != epoch) return;
                if (!LeaseCurrentLocked(token)) BeginRestoreLocked("");
            }
        }
        internal void Cancel()
        {
            lock (gate)
            {
                if (!closed && (state == HardwarePreviewState.Applying || state == HardwarePreviewState.Active))
                    BeginRestoreLocked("");
            }
        }
        private void StopClockLocked()
        {
            if (watchdog != null) { watchdog.Dispose(); watchdog = null; }
            clock = null; foregroundAllowed = null;
        }
        private void BeginRestoreLocked(string why)
        {
            long token = ++epoch; // invalidate pending timer callbacks and stale apply completion
            StopClockLocked();
            state = HardwarePreviewState.Restoring; detail = why ?? "";
            long queued = lane.Submit(true, RestoreBaseline, delegate(HardwareWorkQueue<ApplyResult>.Completion done)
            {
                lock (gate)
                {
                    if (closed || token != epoch) return;
                    bool ok = done.Error == null && done.Result != null && done.Result.Success;
                    state = ok ? HardwarePreviewState.Ready : HardwarePreviewState.Failed;
                    if (!ok) detail = done.Error != null ? done.Error.Message : done.Result == null ? "Restoration not verified" : done.Result.SummaryMessage;
                    if (!string.IsNullOrEmpty(detail)) Program.Log("Hardware preview: " + detail);
                }
            });
            if (queued < 0) { state = HardwarePreviewState.Failed; detail = "Hardware lane stopped; restoration not verified"; }
        }
        internal void DetachForOwnerRestore()
        {
            // Owner must enqueue its own restore or have sealed the lane. This makes
            // late watchdog/completion callbacks harmless before that barrier is submitted.
            lock (gate)
            {
                if (closed) return;
                closed = true; ++epoch; state = HardwarePreviewState.Closed; StopClockLocked();
            }
        }
        public void Dispose()
        {
            lock (gate)
            {
                if (closed) return;
                if (state == HardwarePreviewState.Active || state == HardwarePreviewState.Applying || state == HardwarePreviewState.Failed)
                    BeginRestoreLocked("");
                closed = true; ++epoch; state = HardwarePreviewState.Closed; StopClockLocked();
            }
        }
    }
}
