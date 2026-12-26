using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    public class HotkeyRegistrationResult
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string RequestedText { get; set; }
        public bool Success { get; set; }
        public int Win32ErrorCode { get; set; }
        public string Failure { get; internal set; }

        public HotkeyRegistrationResult(int id, string name, string text, bool success, int err)
        {
            this.Id = id;
            this.Name = name;
            this.RequestedText = text;
            this.Success = success;
            this.Win32ErrorCode = err;
        }
    }

    public class HotkeyManager
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public const int WM_HOTKEY = 0x0312;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int HK_TOGGLE = 1;
        public const int HK_NEXT_PRESET = 2;
        public const int HK_GAMMA_DEC = 3;
        public const int HK_GAMMA_INC = 4;
        public const int HK_CONTRAST_DEC = 5;
        public const int HK_CONTRAST_INC = 6;
        public const int HK_BRIGHT_DEC = 7;
        public const int HK_BRIGHT_INC = 8;

        private IntPtr windowHandle;
        private readonly Dictionary<int, uint> active = new Dictionary<int, uint>();
        private readonly Func<IntPtr,int,uint,uint,int> register;
        private readonly Action<IntPtr,int> unregister;
        public int RegisteredCount { get { return active.Count; } }
        public bool IsRegistered { get { return active.Count > 0; } }
        public Dictionary<int, HotkeyRegistrationResult> Results { get; private set; }

        public HotkeyManager(IntPtr hWnd) : this(hWnd, NativeRegister, delegate(IntPtr h, int id) { UnregisterHotKey(h,id); })
        { }

        internal HotkeyManager(IntPtr hWnd, Func<IntPtr,int,uint,uint,int> register, Action<IntPtr,int> unregister)
        {
            windowHandle = hWnd;
            this.register = register;
            this.unregister = unregister;
            Results = new Dictionary<int, HotkeyRegistrationResult>();
        }

        private static int NativeRegister(IntPtr h, int id, uint mod, uint key)
        {
            if (RegisterHotKey(h,id,mod,key)) return 0;
            int error = Marshal.GetLastWin32Error();
            return error == 0 ? 1 : error;
        }

        internal static string[] Texts(ProfileManager.HotkeyConfig c)
        { return new[] {c.Toggle,c.NextPreset,c.GammaDec,c.GammaInc,c.ContrastDec,c.ContrastInc,c.BrightDec,c.BrightInc}; }

        internal static ProfileManager.HotkeyConfig WithText(ProfileManager.HotkeyConfig c, int index, string value)
        {
            var t = Texts(c);
            if (index >= 0 && index < t.Length) t[index] = value;
            return new ProfileManager.HotkeyConfig { Toggle=t[0], NextPreset=t[1], GammaDec=t[2], GammaInc=t[3],
                ContrastDec=t[4], ContrastInc=t[5], BrightDec=t[6], BrightInc=t[7] };
        }

        internal bool AcceptMessage(int id, IntPtr data)
        {
            uint expected;
            return active.TryGetValue(id,out expected) && expected == (unchecked((uint)data.ToInt64()) & ~MOD_NOREPEAT);
        }

        public void UpdateHandle(IntPtr newHandle)
        {
            if (this.windowHandle != newHandle)
            {
                UnregisterAll();
                this.windowHandle = newHandle;
            }
        }

        public void RegisterAll(ProfileManager.HotkeyConfig cfg)
        {
            UnregisterAll();
            if (cfg == null) cfg = new ProfileManager.HotkeyConfig();
            var names = new[] {"Toggle","NextPreset","GammaDec","GammaInc","ContrastDec","ContrastInc","BrightDec","BrightInc"};
            var values = Texts(cfg);
            uint[] mods = new uint[8], keys = new uint[8];
            bool[] valid = new bool[8];
            var counts = new Dictionary<uint,int>();
            for (int i=0;i<8;i++)
            {
                valid[i] = ParseHotkey(values[i],out mods[i],out keys[i]);
                if (!valid[i]) continue;
                uint chord = (keys[i] << 16) | mods[i];
                int n;
                counts.TryGetValue(chord,out n); counts[chord] = n+1;
            }
            for (int i=0;i<8;i++)
            {
                int id = i+1, error = 0;
                uint chord = (keys[i] << 16) | mods[i];
                string failure = null;
                if (!valid[i]) failure = "HotkeyInvalid";
                else if (counts[chord] > 1) failure = "HotkeyDuplicate";
                else
                {
                    try { error = register(windowHandle,id,mods[i] | MOD_NOREPEAT, keys[i]); }
                    catch { error = 1; }
                    if (error == 0) active[id] = chord;
                    else failure = "HotkeyUnavailable";
                }
                Results[id] = new HotkeyRegistrationResult(id,names[i],values[i],failure == null,error) { Failure = failure };
                if (failure != null) Program.Log("Hotkey " + names[i] + ": " + failure + " (" + error + ")");
            }
        }

        public static bool ParseHotkey(string text, out uint modifiers, out uint vk)
        {
            modifiers = 0; vk = 0;
            if (String.IsNullOrWhiteSpace(text)) return false;
            string keyPart = null;
            uint mods = 0;
            foreach (string raw in text.Split('+'))
            {
                string p = raw.Trim();
                if (p.Length == 0) return false;
                uint bit = 0;
                if (String.Equals(p,"Ctrl",StringComparison.OrdinalIgnoreCase) || String.Equals(p,"Control",StringComparison.OrdinalIgnoreCase)) bit = MOD_CONTROL;
                else if (String.Equals(p,"Alt",StringComparison.OrdinalIgnoreCase)) bit = MOD_ALT;
                else if (String.Equals(p,"Shift",StringComparison.OrdinalIgnoreCase)) bit = MOD_SHIFT;
                else if (String.Equals(p,"Win",StringComparison.OrdinalIgnoreCase) || String.Equals(p,"Windows",StringComparison.OrdinalIgnoreCase)) bit = MOD_WIN;
                if (bit != 0)
                {
                    if (keyPart != null || (mods & bit) != 0) return false;
                    mods |= bit;
                }
                else
                {
                    if (keyPart != null) return false;
                    keyPart = p;
                }
            }
            if (keyPart == null) return false;
            uint key;
            if (keyPart.Length == 1 && keyPart[0] >= '0' && keyPart[0] <= '9') key = (uint)Keys.D0 + (uint)(keyPart[0]-'0');
            else if (String.Equals(keyPart,"Plus",StringComparison.OrdinalIgnoreCase) || keyPart == "=") key = (uint)Keys.Oemplus;
            else if (String.Equals(keyPart,"Minus",StringComparison.OrdinalIgnoreCase) || keyPart == "-") key = (uint)Keys.OemMinus;
            else if (String.Equals(keyPart,"Tilde",StringComparison.OrdinalIgnoreCase) || keyPart == "~" || keyPart == "`") key = (uint)Keys.Oemtilde;
            else if (keyPart == "[") key = (uint)Keys.OemOpenBrackets;
            else if (keyPart == "]") key = (uint)Keys.OemCloseBrackets;
            else
            {
                Keys parsed;
                if (!Char.IsLetter(keyPart[0]) || keyPart.IndexOf(',') >= 0 ||
                    !Enum.TryParse<Keys>(keyPart,true,out parsed) || !Enum.IsDefined(typeof(Keys),parsed)) return false;
                key = (uint)parsed;
            }
            if (key < 8 || key > 254 || key == 0x10 || key == 0x11 || key == 0x12 ||
                key == 0x5B || key == 0x5C || (key >= 0xA0 && key <= 0xA5) || key == 0xE7) return false;
            // No global interception of ordinary typing. Bare function keys may be requested explicitly.
            if ((mods & (MOD_CONTROL | MOD_ALT | MOD_WIN)) == 0 && !(key >= (uint)Keys.F1 && key <= (uint)Keys.F24)) return false;
            modifiers = mods; vk = key; return true;
        }

        public void UnregisterAll()
        {
            foreach (int id in new List<int>(active.Keys))
                try { unregister(windowHandle,id); } catch { }
            active.Clear();
            Results.Clear();
        }
    }
}
