using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace VisioNAT.Tests
{
    internal static class Stage3LifecycleTests
    {
        static int pass,fail;
        static void Check(bool ok,string label)
        {
            if(ok) { pass++; Console.WriteLine("[PASS] "+label); }
            else { fail++; Console.WriteLine("[FAIL] "+label); }
        }

        private static void Executables()
        {
            var a = new GameProfile("A",@"C:\Games\Alpha\game.exe");
            var b = new GameProfile("B",@"D:\Games\Beta\game.exe");
            var legacy = new GameProfile("Legacy","other.exe;game.exe, third.exe");
            var games = new List<GameProfile> { legacy,a,b };
            Check(ExecutableMatcher.Match(games,@"c:\games\ALPHA\GAME.EXE",null,false)==a,"Exact path beats earlier legacy filename");
            Check(ExecutableMatcher.Match(games,@"D:\Games\Beta\game.exe",null,false)==b,"Same basename other path selects its own profile");
            Check(ExecutableMatcher.Match(new[]{a},@"D:\Games\Beta\game.exe","game.exe",false)==null,"Explicit path is not a basename rule");
            Check(ExecutableMatcher.Match(games,null,"game.exe",false)==null,"Unreadable path cannot bypass explicit same-name profile");
            Check(ExecutableMatcher.Match(games,@"E:\Game\other.exe",null,false)==legacy,"Legacy semicolon/comma filename list retained");
            Check(ExecutableMatcher.Match(games,@"E:\Game\game.exe",null,true)==null,"Manual picker does not reuse legacy rule");
            a.AutoApply=false;
            Check(ExecutableMatcher.Match(games,@"C:\Games\Alpha\game.exe",null,false)==a,"Disabled exact profile remains authoritative over legacy");
            bool ambiguous;
            Check(ExecutableMatcher.Match(new[]{a,new GameProfile("dup",a.ExePath)},a.ExePath,null,false,out ambiguous)==null && ambiguous,"Duplicate exact path fails closed");
            Check(ExecutableMatcher.Match(new[]{legacy,new GameProfile("dup","game.exe")},null,"game.exe",false,out ambiguous)==null && ambiguous,"Duplicate legacy basename fails closed");
            Check(ExecutableMatcher.Match(new[]{new GameProfile("bad",@"relative\game.exe")},null,"game.exe",false)==null,"Relative path never becomes basename");
            Check(ExecutableMatcher.Match(new[]{new GameProfile("bad",@"C:\bad?\game.exe;other.exe")},null,"other.exe",false)==null,"Malformed path list cannot broaden to basename");
            Check(ExecutableMatcher.Match(new[]{a},@"\\?\C:\Games\Alpha\game.exe",null,false)==a,"Extended-length drive prefix normalized");
            var comma = new GameProfile("comma",@"C:\Games\Foo, Bar; Baz\game.exe");
            Check(ExecutableMatcher.Match(new[]{comma},comma.ExePath,null,false)==comma,"Literal comma and semicolon in path");
            var unc = new GameProfile("unc",@"\\server\share\game.exe");
            Check(ExecutableMatcher.Match(new[]{unc},@"\\?\UNC\server\share\game.exe",null,false)==unc,"Extended UNC path normalized");
            Check(ExecutableMatcher.Match(new[]{new GameProfile("Desk","game.exe",true)},null,"game.exe",false)==null,"Desktop rule excluded");
            Check(ExecutableMatcher.AbsoluteExe(@"C:game.exe")==null && ExecutableMatcher.AbsoluteExe(@"\game.exe")==null,"Drive-relative and root-relative paths rejected");
        }

        private static void Hotkeys()
        {
            uint mod,key;
            Check(HotkeyManager.ParseHotkey("Ctrl+1",out mod,out key) && mod==2 && key==(uint)Keys.D1,"Recorder digit maps to VK_D1");
            Check(HotkeyManager.ParseHotkey("Ctrl+Shift+Plus",out mod,out key) && mod==6 && key==(uint)Keys.Oemplus,"OEM alias");
            Check(HotkeyManager.ParseHotkey("F8",out mod,out key) && mod==0 && key==(uint)Keys.F8,"Explicit bare function key");
            foreach(string invalid in new[]{"","Ctrl+","Ctrl++F10","Ctrl+F10+F11","Ctrl+Control+F10","F10+Ctrl","Ctrl+999","Ctrl+ControlKey","Ctrl+F10,F11","A","Shift+A","Ctrl+NoSuchKey","Ctrl+LWin","Ctrl+KeyCode"})
                Check(!HotkeyManager.ParseHotkey(invalid,out mod,out key) && mod==0 && key==0,"Reject '"+invalid+"'");
            var calls=new List<int>();
            var removed=new List<int>();
            bool conflict=true;
            var hk=new HotkeyManager((IntPtr)123,delegate(IntPtr h,int id,uint m,uint k)
            {
                calls.Add(id);
                return conflict && id==5 ? 1409 : 0;
            },delegate(IntPtr h,int id){removed.Add(id);});
            var cfg=new ProfileManager.HotkeyConfig {Toggle="broken",NextPreset="Ctrl+A",GammaDec="Control+A"};
            hk.RegisterAll(cfg);
            Check(!calls.Contains(1) && !hk.Results[1].Success && hk.Results[1].Failure=="HotkeyInvalid","No default registered for an invalid value");
            Check(!calls.Contains(2) && !calls.Contains(3) && hk.Results[2].Failure=="HotkeyDuplicate" && hk.Results[3].Failure=="HotkeyDuplicate","Both duplicate chords rejected");
            Check(hk.Results[5].Win32ErrorCode==1409 && !hk.Results[5].Success && hk.RegisteredCount==4,"Native conflict reported; unaffected shortcuts active");
            Check(!hk.AcceptMessage(1,(IntPtr)(((int)Keys.F10<<16)|2)),"No dispatch for an inactive action");
            Check(hk.AcceptMessage(4,(IntPtr)(((int)Keys.F12<<16)|2)) && !hk.AcceptMessage(4,(IntPtr)(((int)Keys.F11<<16)|2)),"Only registered chord dispatched");
            conflict=false;
            hk.RegisterAll(new ProfileManager.HotkeyConfig());
            Check(removed.Count==4 && hk.RegisteredCount==8,"Reregister cleans only previously active IDs");
            var next=HotkeyManager.WithText(cfg,0,"Ctrl+K");
            Check(cfg.Toggle=="broken" && next.Toggle=="Ctrl+K" && next.NextPreset==cfg.NextPreset,"Hotkey edit is detached for failed-save rollback");
            hk.UnregisterAll();
            Check(!hk.IsRegistered && !hk.AcceptMessage(4,(IntPtr)(((int)Keys.F12<<16)|2)),"Unregister clears dispatch state");
        }

        private static void Startup()
        {
            string path=@"C:\Users\Test\App Data\VisioNAT.exe";
            Check(StartupCommand.IsOwned(StartupCommand.ForExecutable(path),path),"Owned quoted launch command");
            Check(StartupCommand.IsOwned(StartupCommand.ForExecutable(path.ToUpperInvariant()),path),"Ownership is case-insensitive");
            Check(!StartupCommand.IsOwned(StartupCommand.ForExecutable(@"D:\Portable\VisioNAT.exe"),path),"Other installation protected");
            Check(!StartupCommand.IsOwned(StartupCommand.ForExecutable(path)+" --extra",path),"Nonmatching command preserved");
            Check(!StartupCommand.IsOwned(null,path),"Missing command not claimed");
        }

        [STAThread]
        private static int Main()
        {
            try { Executables(); Hotkeys(); Startup(); }
            catch(Exception e) { fail++; Console.WriteLine("[FAIL] "+e); }
            Console.WriteLine("Stage3 lifecycle: Passed="+pass+", Failed="+fail);
            return fail==0?0:1;
        }
    }
}
