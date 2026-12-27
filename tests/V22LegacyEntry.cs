using System;
using System.Threading;

namespace VisioNAT.Tests
{
    internal static class V22LegacyEntry
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool owned;
            using (var mutex = new Mutex(true, "GameColorControl_Universal_Mutex_2026", out owned))
            {
                if (!owned) { Console.WriteLine("[FAIL] Close stable/DEV NatVision before testing."); return 2; }
                try { return TestRunner.Main(args); }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
