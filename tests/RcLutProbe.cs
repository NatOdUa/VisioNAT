using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VisioNAT.Tests
{
    internal static class RcLutProbe
    {
        // Standalone read-only tool. Never initialize/restore/modify the gamma engine.
        // The hashed owner stays local; compare refuses different physical owners.
        private static string OwnerHash(string owner)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(owner.ToUpperInvariant()))).Replace("-", "").ToLowerInvariant();
        }
        static int Main(string[] args)
        {
            try
            {
                if (args.Length == 2 && args[0] == "--snapshot")
                {
                    var result = GammaEngine.ReadDiagnostics(delegate { return true; });
                    var primaries = result.Displays.FindAll(s => s.IsPrimary);
                    if (result.Partial || primaries.Count != 1) throw new InvalidOperationException("Primary identity ambiguous");
                    var s0 = primaries[0];
                    if (s0.ReadStatus != DiagnosticReadStatus.Read || s0.HdrStatus != DisplayHdrStatus.Sdr || !s0.Observed.HasValue)
                        throw new InvalidOperationException("Confirmed SDR primary is required");
                    var r = s0.Observed.Value;
                    using (var f = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    using (var w = new StreamWriter(f, new UTF8Encoding(false)))
                    {
                        w.WriteLine(OwnerHash(s0.HardwareId));
                        foreach (var channel in new ushort[][] { r.Red, r.Green, r.Blue })
                            foreach (ushort value in channel) w.WriteLine(value.ToString(CultureInfo.InvariantCulture));
                    }
                    Console.WriteLine("[PASS] Read-only physical SDR snapshot, no writes"); return 0;
                }
                if (args.Length == 3 && args[0] == "--compare")
                {
                    string[] a = File.ReadAllLines(args[1]), b = File.ReadAllLines(args[2]);
                    if (a.Length != 769 || b.Length != 769 || a[0].Length != 64 || a[0] != b[0])
                        throw new InvalidDataException("Snapshot owners or formats differ");
                    int delta = 0;
                    for (int i = 1; i < a.Length; i++)
                        delta = Math.Max(delta, Math.Abs((int)ushort.Parse(a[i], CultureInfo.InvariantCulture) - ushort.Parse(b[i], CultureInfo.InvariantCulture)));
                    Console.WriteLine("Delta=" + delta); return delta == 0 ? 0 : 3;
                }
                Console.WriteLine("Usage: RcLutProbe --snapshot <new-file> | --compare <snapshot-A> <snapshot-B>"); return 2;
            }
            catch (Exception ex) { Console.WriteLine("[FAIL] " + ex.Message); return 1; }
        }
    }
}
