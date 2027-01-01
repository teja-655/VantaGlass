using System;
using System.IO;

namespace VantaGlass
{
    internal static class WindowsScreenSaverTests
    {
        // No saver is exported, registered or run. Tests cover mode selection,
        // folder restrictions and scene choice independently of the Windows UI.
        internal static int Run()
        {
            int passed = 0;
            Action<bool,string> check = delegate(bool result, string name) {
                if (!result) throw new InvalidOperationException("Screen saver check failed for " + name);
                passed++;
            };
            foreach (var flag in new[]{"/s","/S","-s","-S"})
                check(WindowsScreenSaver.Parse(new[]{flag}) == WindowsScreenSaver.Mode.FullScreen, flag);
            foreach (var args in new[]{new string[0],new[]{"/c"},new[]{"-C"},new[]{"/C:1234"},new[]{"/c","1234"}})
                check(WindowsScreenSaver.Parse(args) == WindowsScreenSaver.Mode.Configure, "configuration");
            foreach (var args in new[]{new[]{"/p","1234"},new[]{"/P:1234"},new[]{"/a"},new[]{"/s","extra"},
                                        new[]{"--tray"},new[]{"--windows"},new[]{"--self-test"},new[]{""}})
                check(WindowsScreenSaver.Parse(args) == WindowsScreenSaver.Mode.Ignore, "ignore " + args[0]);
            foreach (string path in new[]{"VantaGlass.scr", @"\\server\share\VantaGlass.scr", @"C:\..\VantaGlass.scr",
                                          @"C:\other.scr", @"C:\VantaGlass.scr.exe", @"C:\VantaGlass.scr:stream"})
                check(!WindowsScreenSaver.CanExport(path), "reject " + path);
            string root = Path.Combine(Path.GetTempPath(), "vg-saver-test-" + Guid.NewGuid().ToString("N"));
            string target = Path.Combine(root, WindowsScreenSaver.FileName);
            Directory.CreateDirectory(root);
            try {
                // A folder with this exact name must also block creation.
                Directory.CreateDirectory(target);
                check(!WindowsScreenSaver.CanExport(target), "existing entry");
            } finally {
                if (Directory.Exists(target)) Directory.Delete(target);
                Directory.Delete(root);
            }
            var options = new Options { Weekends = true };
            var monday = new DateTime(2025, 1, 6, 7, 0, 0);
            var sunday = monday.AddDays(-1);
            Func<DateTime,string> id = t => WindowsScreenSaver.Select(options, t).Id;
            check(id(monday) == "sakura" && id(monday.AddHours(13)) == "eclipse", "weekday boundaries");
            check(id(sunday) == "eclipse" && id(sunday.AddHours(2)) == "sakura", "weekend boundaries");
            options.Choose("crossing", monday);
            check(id(monday) == "crossing" && id(monday.AddHours(13)) == "eclipse", "temporary override");
            options.LockSource = "Fixed";
            options.LockChoice = "eclipse";
            check(id(monday) == "eclipse", "fixed scene wins");
            options.LockChoice = "removed";
            check(id(monday) == "crossing", "removed media fallback");
            options.LockChoice = "missing";
            options.Imports.Add(new Scene { Id = "missing", FileName = Path.Combine(root, "not-here.mp4") });
            check(id(monday) == "crossing", "missing file fallback");
            check(!options.Enabled && !options.SyncLock && options.Override == "crossing", "preferences preserved");
            return passed;
        }
    }
}
