using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;

namespace VantaGlass
{
    // A user-exported standalone copy can run as an ordinary Windows screen saver.
    // It has no installer or startup task. Windows owns the idle timer and sign-in.
    internal static class WindowsScreenSaver
    {
        internal const string FileName = "VantaGlass.scr";
        internal enum Mode { Ignore, Configure, FullScreen }

        static string Binary { get { return typeof(WindowsScreenSaver).Assembly.Location; } }
        internal static bool IsSaver { get { return String.Equals(Path.GetExtension(Binary), ".scr", StringComparison.OrdinalIgnoreCase); } }

        internal static Mode Parse(string[] args)
        {
            if (args == null || args.Length == 0) return Mode.Configure;
            string first = (args[0] ?? "").Trim().ToLowerInvariant();
            if (args.Length == 1 && (first == "/s" || first == "-s")) return Mode.FullScreen;
            if (first == "/c" || first == "-c" || first.StartsWith("/c:", StringComparison.Ordinal) ||
                first.StartsWith("-c:", StringComparison.Ordinal)) return Mode.Configure;
            // /p is a request for a thumbnail inside another process. Do not open
            // a full-screen window, attach to a supplied HWND, or launch the editor.
            return Mode.Ignore;
        }

        static bool LocalFile(string path)
        {
            try {
                return Store.ValidLocal(path) && !WebScene.IsWeb(path) && path.IndexOf(':', 2) < 0 &&
                    new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Fixed &&
                    File.Exists(path) && (File.GetAttributes(path) & (FileAttributes.Offline | FileAttributes.ReparsePoint)) == 0;
            } catch (Exception) { return false; }
        }

        internal static Scene Select(Options settings, DateTime now)
        {
            // A separate process has no running playlist or folder cursor. Follow
            // the saved clock schedule (including weekends and manual overrides).
            var library = Store.Library(settings);
            string wanted = settings.LockId(now, settings.At(now), null);
            var scene = library.FirstOrDefault(x => x.Id == wanted);
            if (scene != null && scene.BuiltIn) return scene;
            if (scene != null && LocalFile(scene.Media) && LocalFile(scene.Poster)) return scene;
            return library.First(x => x.Id == "crossing");
        }

        static Options ReadSettings()
        {
            // Never save, migrate or create backup preferences in a saver session.
            try {
                var info = new FileInfo(Store.PathName);
                if (info.Exists && info.Length <= 2097152 && (info.Attributes & FileAttributes.ReparsePoint) == 0) {
                    var options = new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(info.FullName));
                    options.Validate();
                    return options;
                }
            } catch (Exception) { /* Defaults keep startup independent of the studio. */ }
            return new Options();
        }

        internal static int Run(Application app, string[] args)
        {
            try {
                if (!IsSaver || !BundledScenes.Embedded) return 1;
                switch (Parse(args)) {
                    case Mode.Configure:
                        MessageBox.Show("Choose the scene, clock and motion in VantaGlass under Lock & standby. " +
                            "Follow uses your saved day and night schedule at launch.\n\n" +
                            "Use Preview for a full-screen test. The small Windows thumbnail stays blank. " +
                            "Windows controls the wait time and sign-in. This saver runs before lock.",
                            "VantaGlass screen saver", MessageBoxButton.OK, MessageBoxImage.Information);
                        return 0;
                    case Mode.FullScreen:
                        BundledScenes.Prepare(Store.Root);
                        Options settings = ReadSettings();
                        var scene = Select(settings, DateTime.Now);
                        app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                        return app.Run(new LiveStandby(scene, settings));
                    default: return 0;
                }
            } catch (Exception) {
                // An unattended saver must never leave a blocking error dialog.
                return 1;
            }
        }

        internal static bool CanExport(string path)
        {
            try {
                if (String.IsNullOrEmpty(path) || path.Length <= 3 || path[1] != ':' || path[2] != '\\' ||
                    !Char.IsLetter(path[0]) || path.IndexOf(':', 2) >= 0 ||
                    !String.Equals(Path.GetFileName(path), FileName, StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase) ||
                    new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Fixed ||
                    File.Exists(path) || Directory.Exists(path)) return false;
                for (var dir = new DirectoryInfo(Path.GetDirectoryName(path)); dir != null; dir = dir.Parent)
                    if (!dir.Exists || (dir.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                return true;
            } catch (Exception) { return false; }
        }

        internal static void Export(string path)
        {
            if (!BundledScenes.Embedded || IsSaver || !CanExport(path))
                throw new IOException("Choose a local folder without an existing VantaGlass.scr and keep the suggested name.");
            File.Copy(Binary, path, false);
        }
    }

    internal sealed partial class Studio
    {
        void ScreenSaverPanel()
        {
            var button = Btn("Save VantaGlass.scr", delegate {
                if (test) return;
                if (MessageBox.Show(win, "Save a new executable Windows screen saver named VantaGlass.scr? " +
                    "It contains a copy of this standalone app and the bundled artwork. It reads this account’s saved settings at launch.\n\n" +
                    "Export leaves your Windows settings unchanged. The saver runs before lock on the primary display. " +
                    "Windows controls sign-in and sleep. Use Win + L to secure the computer.",
                    "Export Windows screen saver", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                var picker = new SaveFileDialog {
                    Title = "Save the VantaGlass Windows screen saver", Filter = "Windows screen saver (*.scr)|*.scr",
                    AddExtension = true, DefaultExt = ".scr", FileName = WindowsScreenSaver.FileName,
                    OverwritePrompt = false, CheckPathExists = true, RestoreDirectory = true
                };
                if (picker.ShowDialog(win) != true) return;
                WindowsScreenSaver.Export(picker.FileName);
                Say("Saved VantaGlass.scr. Windows settings are unchanged.");
                MessageBox.Show(win, "To select the saver in Windows, right-click the saved VantaGlass.scr, choose Install and review Screen Saver Settings. " +
                    "You may need Show more options. Use Preview for a full-screen test.\n\n" +
                    "Keep the file in place. Set Open after inactivity in VantaGlass to Off if Windows handles your idle timer. " +
                    "Windows manages sign-in. Changes to your saved scene and clock take effect the next time the saver opens.",
                    "Screen saver saved", MessageBoxButton.OK, MessageBoxImage.Information);
            });
            button.IsEnabled = BundledScenes.Embedded;
            Setting("Windows screen saver", BundledScenes.Embedded ?
                "Export a separate copy for Windows to run on the primary display before lock. It uses the fixed scene or saved schedule. Setup is optional." :
                "Open the standalone EXE to export a Windows screen saver with its media included.", button);
        }
    }
}
