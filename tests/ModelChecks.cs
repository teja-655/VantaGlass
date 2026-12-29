using System;
using System.IO;

namespace VantaGlass
{
    // Run synchronously in --self-test before starting the desktop host.
    internal static class ModelChecks
    {
        internal static int Run()
        {
            int count = 0;
            Action<bool, string> check = (passed, name) =>
            {
                if (!passed) throw new InvalidOperationException("Model check failed: " + name);
                count++;
            };

            string oldRoot = Store.Root, oldWarning = Store.Warning;
            string scratch = Path.Combine(Path.GetTempPath(), "VantaGlass-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            try
            {
                Store.Root = scratch;
                Store.Warning = "";
                Schedule(check);
                Persistence(check);
                Pointers(scratch, check);
            }
            finally
            {
                Store.Root = oldRoot;
                Store.Warning = oldWarning;
                Directory.Delete(scratch, true);
            }
            return count;
        }

        static void Schedule(Action<bool, string> check)
        {
            var o = new Options();
            var bad = new Options { Day="moved", Night=null, Selected="gone", Override="unknown", Until=100, Taskbar="other" };
            bad.Validate();
            check(bad.Day=="sakura" && bad.Night=="eclipse" && bad.Selected=="eclipse" && bad.Override=="" && bad.Until==0 && bad.Taskbar=="Windows", "repair stale file links and theme options");
            var friday = new DateTime(2024, 3, 1);
            var saturday = friday.AddDays(1);
            var sunday = friday.AddDays(2);
            var morning = friday.AddHours(7);
            var evening = friday.AddHours(20);
            check(o.At(morning.AddTicks(-1)) == o.Night && o.Next(friday) == morning, "before morning");
            check(o.At(morning) == o.Day && o.Next(morning) == evening, "07:00 day boundary");
            check(o.At(evening.AddTicks(-1)) == o.Day && o.At(evening) == o.Night, "20:00 night boundary");
            check(o.Next(evening) == saturday.AddHours(7), "regular Saturday");
            o.Weekends = true;
            check(o.Next(evening) == saturday.AddHours(9), "Friday to weekend");
            check(o.At(saturday.AddHours(8)) == o.Night && o.At(saturday.AddHours(9)) == o.Day, "Saturday morning");
            check(o.Next(sunday.AddHours(20)) == sunday.AddHours(21), "Sunday evening");
            check(o.Next(sunday.AddHours(21)) == sunday.AddDays(1).AddHours(7), "Sunday to weekday");
            o.Choose("crossing", evening);
            check(o.At(saturday.AddHours(8)) == "crossing" && o.Until == saturday.AddHours(9).Ticks, "temporary scene");
            check(o.At(saturday.AddHours(9)) == o.Day, "override expires on boundary");
            o.Choose("crossing", morning);
            o.Resume();
            check(o.At(morning) == o.Day && o.Until == 0 && o.Override == "", "resume schedule");
            o.UpdateDate(friday);
            o.Completed = 2;
            o.UpdateDate(evening);
            check(o.Completed == 2, "focus count persists through the day");
            o.UpdateDate(saturday);
            check(o.Completed == 0 && o.Today == "2024-03-02", "reset daily focus count");

            foreach (var invalid in new[] { new Options { StartDay = -1 }, new Options { StartNight = 1440 },
                new Options { StartNight = 420 }, new Options { WeekendDay = 1300 } })
            {
                bool rejected = false;
                try { invalid.Validate(); }
                catch (InvalidDataException) { rejected = true; }
                check(rejected, "reject out-of-range or overlapping schedule");
            }
        }

        static void Persistence(Action<bool, string> check)
        {
            var o = Store.Load();
            check(!File.Exists(Store.PathName) && !o.Enabled, "defaults do not write or activate the desktop");
            o.StartDay = 375;
            o.WeekendNight = 1330;
            o.Weekends = true;
            o.FocusMinutes = 45;
            o.IdleMinutes = 15;
            o.Scale = 1.25;
            o.Battery = "Pause";
            o.Color = "Rose";
            o.ShowIsland = false;
            o.Tasks.Add(new WorkItem { Title = "Plan \u685c", Done = true });
            o.Pins.Add("Demo");
            string id = Guid.NewGuid().ToString("N");
            string local = Path.Combine(Store.Root, "demo.png");
            o.Imports.Add(new Scene { Id = id, Name = "Demo", FileName = local, Accent = "#1234AB" });
            var now = new DateTime(2024, 3, 1, 15, 0, 0);
            o.Choose(id, now);
            Store.Save(o);
            var copy = Store.Load();
            check(copy.StartDay == 375 && copy.Weekends && copy.WeekendNight == 1330, "saved hours");
            check(copy.FocusMinutes == 45 && copy.IdleMinutes == 15 && copy.Battery == "Pause", "saved power and focus settings");
            check(copy.Scale == 1.25 && !copy.ShowIsland && copy.Color == "Rose", "saved appearance");
            check(copy.Tasks.Count == 1 && copy.Tasks[0].Done && copy.Tasks[0].Title == "Plan \u685c", "Unicode tasks");
            check(copy.Pins.Count == 1 && copy.Pins[0] == "Demo", "saved pins");
            check(copy.Imports.Count == 1 && copy.Imports[0].FileName == local &&
                copy.Imports[0].Accent == "#1234AB" && copy.At(now) == id, "saved local scene and override");

            string first = File.ReadAllText(Store.PathName);
            copy.Resume();
            Store.Save(copy);
            check(Store.Load().At(now) == copy.Day && File.ReadAllText(Store.PathName + ".bak") == first, "backup and replace");
            check(Directory.GetFiles(Store.Root, "*.tmp").Length == 0, "no stray settings files");

            copy.Scale = Double.NaN;
            copy.Color = copy.Battery = "?";
            copy.FocusMinutes = copy.IdleMinutes = -1;
            copy.Tasks.Add(null);
            copy.Pins.Add(" ");
            copy.Imports.Add(new Scene { Id = id, FileName = "relative.mp4", Name = "Invalid" });
            copy.Imports[0].BuiltIn = true;
            copy.Imports[0].Cover = "relative.png";
            copy.Imports[0].Accent = "red";
            copy.Validate();
            check(copy.Scale == 1 && copy.Color == "Auto" && copy.Battery == "Half" &&
                copy.FocusMinutes == 25 && copy.IdleMinutes == 0, "recover invalid preferences");
            check(copy.Tasks.Count == 1 && copy.Pins.Count == 1 && copy.Imports.Count == 1, "filter broken list entries");
            var scene = copy.Imports[0];
            check(!scene.BuiltIn && scene.Cover == local && scene.Accent == "#FF4665" && copy.Tint(scene) == scene.Accent,
                "sanitize imported scene");

            const string damaged = "{";
            File.WriteAllText(Store.PathName, damaged);
            var defaults = Store.Load();
            string[] backups = Directory.GetFiles(Store.Root, "unreadable-*.json");
            check(!defaults.Enabled && Store.Warning.Length > 0 && backups.Length == 1 &&
                File.ReadAllText(backups[0]) == damaged, "retain unreadable settings and fall back safely");
        }

        static void Pointers(string folder, Action<bool, string> check)
        {
            const string accent = "#FF435D";
            string path = PointerKit.Export(folder, accent);
            check(Directory.GetFiles(path, "*.cur").Length == 7 && File.Exists(Path.Combine(path, "How to use.txt")),
                "pointer pack and instructions");
            CheckCursor(path, "Normal Select", 3, 2, check);
            CheckCursor(path, "Link Select", 12, 2, check);
            CheckCursor(path, "Text Select", 16, 16, check);
            CheckCursor(path, "Precision Select", 16, 16, check);
            CheckCursor(path, "Busy", 16, 16, check);
            CheckCursor(path, "Working in Background", 3, 2, check);
            CheckCursor(path, "Unavailable", 16, 16, check);
            string second = PointerKit.Export(folder, accent);
            check(second != path && Directory.GetFiles(path, "*.cur").Length == 7, "export leaves previous pack intact");
            bool rejected = false;
            try { PointerKit.Export(folder, "#ZZZZZZ"); }
            catch (ArgumentException) { rejected = true; }
            check(rejected, "reject invalid pointer color");
        }

        static void CheckCursor(string path, string role, int hotX, int hotY, Action<bool, string> check)
        {
            byte[] file = File.ReadAllBytes(Path.Combine(path, role + ".cur"));
            Func<int, ushort> word = i => BitConverter.ToUInt16(file, i);
            Func<int, int> dword = i => BitConverter.ToInt32(file, i);
            check(word(0) == 0 && word(2) == 2 && word(4) == 3, role + " CUR header");
            int entry = 6, offset = 6 + 3 * 16;
            foreach (int side in new[] { 32, 48, 64 })
            {
                string label = role + " " + side;
                int stride = (side + 31) / 32 * 4;
                int imageBytes = side * side * 4;
                int bytes = 40 + imageBytes + stride * side;
                check(file[entry] == side && file[entry + 1] == side && word(entry + 2) == 0 &&
                    word(entry + 4) == Math.Round(hotX * side / 32.0) && word(entry + 6) == Math.Round(hotY * side / 32.0),
                    label + " dimensions and hotspot");
                check(dword(entry + 8) == bytes && dword(entry + 12) == offset && offset + bytes <= file.Length,
                    label + " payload bounds");
                check(dword(offset) == 40 && dword(offset + 4) == side && dword(offset + 8) == side * 2 &&
                    word(offset + 12) == 1 && word(offset + 14) == 32 && dword(offset + 16) == 0,
                    label + " uncompressed BGRA header");

                int alpha = offset + 40 + 3, mask = offset + 40 + imageBytes, visible = 0;
                bool validMask = true;
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++, alpha += 4)
                {
                    bool transparent = file[alpha] == 0;
                    bool bit = (file[mask + y * stride + x / 8] & (0x80 >> (x % 8))) != 0;
                    if (!transparent) visible++;
                    if (bit != transparent) validMask = false;
                }
                check(validMask && visible > 0 && visible < side * side, label + " artwork and alpha mask");
                offset += bytes;
                entry += 16;
            }
            check(offset == file.Length, role + " complete file");
        }
    }
}
