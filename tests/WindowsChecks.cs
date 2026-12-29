using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VantaGlass
{
    // The journal is real. All reads, writes and change notifications go to a
    // fresh in-memory profile, including failed writes and concurrent edits.
    internal sealed class WindowsChecks
    {
        sealed class MemoryProfile : IShellProfile
        {
            internal readonly Dictionary<string, int?> Values = new Dictionary<string, int?>();
            internal readonly List<string> Writes = new List<string>();
            internal int Notifications;
            internal Func<string, int?, bool> Accept;
            internal string Unreadable;

            public int? Read(ShellOption option)
            {
                if (Unreadable == option.Key) throw new IOException("Simulated read failure");
                int? value;
                return Values.TryGetValue(option.Key, out value) ? value : null;
            }

            public void Write(ShellOption option, int? value)
            {
                Writes.Add(option.Key);
                if (Accept != null && !Accept(option.Key, value)) return;
                if (value.HasValue) Values[option.Key] = value.Value;
                else Values.Remove(option.Key);
            }

            public void Notify() { Notifications++; }
        }

        readonly string root = Path.Combine(Path.GetTempPath(), "VantaGlass-shell-" + Guid.NewGuid().ToString("N"));
        string JournalPath { get { return Path.Combine(root, "windows-undo.json"); } }
        int count;
        const string Size = "StartMenuSize", Align = "TaskbarAl", Pinned = "ShowPinnedSection", AllApps = "ShowAllAppsSection";

        internal static int Run()
        {
            var tests = new WindowsChecks();
            Directory.CreateDirectory(tests.root);
            try
            {
                tests.Options();
                tests.PreviewAndUndo();
                tests.SectionOrder();
                tests.Conflicts();
                tests.Failures();
                tests.InvalidJournal();
                return tests.count;
            }
            finally
            {
                File.Delete(tests.JournalPath);
                Directory.Delete(tests.root);
            }
        }

        void Check(bool result, string scenario)
        {
            if (!result) throw new InvalidOperationException("Windows preferences failed " + scenario);
            count++;
        }

        void Reject<T>(Action attempt, string scenario) where T : Exception
        {
            try { attempt(); }
            catch (T) { count++; return; }
            throw new InvalidOperationException("Expected rejection of " + scenario);
        }

        static ShellEdit Edit(string id, int? before, int after)
        {
            return new ShellEdit { Id = id, Before = before, After = after };
        }

        static List<ShellEdit> Plan(params ShellEdit[] edits) { return edits.ToList(); }

        void Options()
        {
            var p = new MemoryProfile();
            var changes = new ShellChanges(p, root);
            Check(!changes.Exists && changes.Load().Pending.Count == 0 && changes.Load().Saved.Count == 0, "clean profile");
            Check(ShellOption.All.Select(x => x.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() == ShellOption.All.Length,
                "unique Windows option keys");
            foreach (var x in ShellOption.All)
            {
                Check(ShellOption.For(x.Key) == x && x.Valid(x.Default) && !x.Valid(-1) && !x.Valid(x.Labels.Length) &&
                    x.Labels.Length >= 2 && !x.Labels.Any(String.IsNullOrWhiteSpace), x.Key + " descriptor");
                for (int i = 0; i < x.Labels.Length; i++)
                {
                    // An absent DWORD must become absent again. The AppBar API
                    // always supplies a concrete value, never an absent key.
                    int? before = null;
                    if (x.Key == "AutoHide") p.Values[x.Key] = before = 1 - i;
                    int notifications = p.Notifications;
                    changes.Begin(Plan(Edit(x.Key, before, i)));
                    var pending = new ShellChanges(p, root).Load().Pending.Single();
                    Check(pending.Option == x && pending.Before == before && pending.After == i && p.Read(x) == i &&
                        x.Label(i) == x.Labels[i] && p.Notifications == notifications + 1, x.Key + " preview " + i);
                    changes.Commit();
                    var saved = changes.Load();
                    Check(saved.Pending.Count == 0 && saved.Saved.Single().Before == before && saved.Saved[0].After == i,
                        x.Key + " keep " + i);
                    new ShellChanges(p, root).Restore(false);
                    Check(p.Read(x) == before && p.Values.ContainsKey(x.Key) == before.HasValue && !changes.Exists &&
                        p.Notifications == notifications + 2, x.Key + " undo " + i);
                }
            }
        }

        void PreviewAndUndo()
        {
            var p = new MemoryProfile();
            var changes = new ShellChanges(p, root);
            p.Values[Size] = 0;
            changes.Begin(Plan(Edit(Size, 0, 1), Edit(Align, null, 0)));
            changes.Commit();
            changes.Begin(Plan(Edit(Size, 1, 2)));
            Reject<IOException>(() => changes.Begin(Plan(Edit(Align, 0, 1))), "overlapping previews");
            Reject<IOException>(() => changes.Restore(false), "undo before cancelling the preview");
            var reopened = new ShellChanges(p, root);
            reopened.Restore(true);
            Check(p.Values[Size] == 1 && p.Values[Align] == 0 && reopened.Load().Saved.Count == 2 &&
                reopened.Load().Pending.Count == 0, "recovery after an interrupted preview keeps older undo");
            reopened.Begin(Plan(Edit(Size, 1, 2)));
            reopened.Commit();
            var baseline = reopened.Load().Saved.Single(x => x.Id == Size);
            Check(baseline.Before == 0 && baseline.After == 2, "repeated keep retains the earliest original");
            reopened.Begin(Plan(Edit(Size, 2, 0)));
            reopened.Commit();
            Check(reopened.Load().Saved.Single().Id == Align, "return to baseline removes only that undo record");
            reopened.Restore(false);
            Check(p.Values[Size] == 0 && !p.Values.ContainsKey(Align) && !reopened.Exists, "restore remaining field");
            int writes = p.Writes.Count;
            reopened.Restore(true);
            reopened.Restore(false);
            Check(p.Writes.Count == writes && !reopened.Exists, "repeated restore is harmless");
        }

        void SectionOrder()
        {
            var p = new MemoryProfile();
            p.Values[Pinned] = 1;
            p.Values[AllApps] = 0;
            var changes = new ShellChanges(p, root);
            changes.Begin(Plan(Edit(Pinned, 1, 0), Edit(AllApps, 0, 1)));
            Check(p.Writes.SequenceEqual(new[] { AllApps, Pinned }), "show replacement Start section before hiding the old one");
            changes.Restore(true);
            Check(p.Writes.Skip(2).SequenceEqual(new[] { Pinned, AllApps }), "restore original Start section before hiding replacement");
        }

        void Conflicts()
        {
            var p = new MemoryProfile();
            var changes = new ShellChanges(p, root);
            p.Values[Size] = 0;
            Reject<InvalidOperationException>(() => changes.Begin(Plan()), "empty preview");
            Reject<IOException>(() => changes.Commit(), "keep without preview");
            Reject<InvalidDataException>(() => changes.Begin(Plan(Edit("Unknown", null, 1))), "unknown key");
            Reject<InvalidDataException>(() => changes.Begin(Plan(Edit(Size, 0, -1))), "out-of-range value");
            Reject<InvalidDataException>(() => changes.Begin(Plan(Edit(Size, 0, 1), Edit(Size, 0, 2))), "duplicate key");
            Reject<IOException>(() => changes.Begin(Plan(Edit(Align, null, 1), Edit(Size, 1, 2))), "stale initial value");
            Check(p.Writes.Count == 0 && !changes.Exists && p.Notifications == 0, "validation precedes every write");

            changes.Begin(Plan(Edit(Size, 0, 1), Edit(Align, null, 0)));
            p.Values[Size] = 2;
            Reject<IOException>(() => changes.Commit(), "external change during preview");
            Check(changes.Load().Saved.Count == 0 && changes.Load().Pending.Count == 2, "failed commit leaves a recoverable preview");
            changes.Restore(true);
            Check(p.Values[Size] == 2 && !p.Values.ContainsKey(Align) && !changes.Exists, "preview rollback preserves external changes");
            changes.Begin(Plan(Edit(Size, 2, 0)));
            changes.Commit();
            p.Values[Size] = 1;
            changes.Restore(false);
            Check(p.Values[Size] == 1 && !changes.Exists, "saved undo preserves external changes");
            changes.Begin(Plan(Edit(Size, 1, 0)));
            changes.Commit();
            p.Values[Size] = 2;
            changes.Begin(Plan(Edit(Size, 2, 1)));
            changes.Commit();
            changes.Restore(false);
            Check(p.Values[Size] == 2, "new keep after an external change uses that change as baseline");

            // A second writer chooses exactly our planned value for a field
            // that we have not touched yet. Recovery must leave that field alone.
            p.Writes.Clear();
            bool journaled = false;
            p.Accept = (id, value) => {
                if (id == Align && value == 1)
                {
                    var pending = changes.Load().Pending;
                    journaled = pending.Count == 1 && pending[0].Id == Align;
                    p.Values[Size] = 1;
                }
                return true;
            };
            Reject<IOException>(() => changes.Begin(Plan(Edit(Align, null, 1), Edit(Size, 2, 1))), "concurrent update to a later field");
            Check(journaled && !changes.Exists && !p.Values.ContainsKey(Align) && p.Values[Size] == 1 &&
                p.Writes.SequenceEqual(new[] { Align, Align }), "journal and reverse only attempted writes");
        }

        void Failures()
        {
            var p = new MemoryProfile();
            var changes = new ShellChanges(p, root);
            var plan = Plan(Edit(Align, null, 1), Edit(Size, null, 2));
            // A regular file where the journal directory should be forces a
            // deterministic storage error even on an administrator account.
            File.WriteAllText(JournalPath, "occupied");
            Reject<IOException>(() => new ShellChanges(p, JournalPath).Begin(plan), "unavailable undo storage");
            Check(p.Writes.Count == 0, "no shell writes without recovery data");
            File.Delete(JournalPath);
            p.Accept = (id, value) => id != Size;
            Reject<IOException>(() => changes.Begin(plan), "ignored second write");
            Check(!changes.Exists && p.Values.Count == 0 && p.Notifications == 1, "rollback after failed readback");

            p.Accept = (id, value) => {
                if (id == Size || !value.HasValue) throw new IOException("Simulated failure");
                return true;
            };
            Reject<IOException>(() => changes.Begin(plan), "second write and first rollback both fail");
            Check(changes.Load().Pending.Single().Id == Align && p.Values[Align] == 1, "only failed recovery work remains");
            p.Accept = null;
            new ShellChanges(p, root).Restore(true);
            Check(!changes.Exists && p.Values.Count == 0, "retry preview recovery after restart");

            changes.Begin(plan);
            changes.Commit();
            p.Unreadable = Size;
            Reject<IOException>(() => changes.Restore(false), "unreadable setting during saved undo");
            Check(!p.Values.ContainsKey(Align) && p.Values[Size] == 2 && changes.Load().Saved.Single().Id == Size,
                "partial undo keeps inaccessible setting for retry");
            p.Unreadable = null;
            p.Accept = (id, value) => false;
            Reject<IOException>(() => changes.Restore(false), "silently ignored undo");
            Check(changes.Load().Saved.Single().Id == Size && p.Values[Size] == 2, "undo verifies the result of its write");
            p.Accept = null;
            changes.Restore(false);
            Check(!changes.Exists && p.Values.Count == 0, "saved undo succeeds on retry");
        }

        void InvalidJournal()
        {
            var p = new MemoryProfile();
            p.Values[Align] = 0;
            var changes = new ShellChanges(p, root);
            const string edit = "{\"Id\":\"TaskbarAl\",\"Before\":1,\"After\":0}";
            foreach (string json in new[] {
                "{\"Saved\":[", "{}", "{\"Pending\":[" + edit + "]}", "{\"Saved\":[]}",
                "{\"Saved\":[],\"Pending\":[{\"Id\":\"TaskbarAl\"}]}",
                "{\"Saved\":[],\"Pending\":[{\"Before\":1,\"After\":0}]}",
                "{\"Saved\":[],\"Pending\":[{\"Id\":\"TaskbarAl\",\"Before\":1}]}",
                "{\"Saved\":[],\"Pending\":[{\"Id\":\"TaskbarAl\",\"After\":0}]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace(":0",":\"0\"") + "]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace(":1",":true") + "]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace(":0",":null") + "]}",
                "null", new string(' ', 16385), "{\"Pending\":null,\"Saved\":[]}", "{\"Pending\":[],\"Saved\":null}",
                "{\"Saved\":[],\"Pending\":[null]}",
                "{\"Saved\":[],\"Pending\":[" + edit + "," + edit + "]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace("TaskbarAl","Unknown") + "]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace(":1",":-1") + "]}",
                "{\"Saved\":[],\"Pending\":[" + edit.Replace(":0",":2") + "]}",
                "{\"Saved\":[],\"Pending\":[{\"Id\":\"AutoHide\",\"Before\":null,\"After\":1}]}",
                "{\"Saved\":[null],\"Pending\":[" + edit + "]}"
            })
            {
                File.WriteAllText(JournalPath, json);
                Reject<InvalidDataException>(() => changes.Restore(true), "invalid journal data");
                Check(File.ReadAllText(JournalPath) == json && p.Writes.Count == 0 && p.Notifications == 0,
                    "invalid journal stays intact and cannot change the shell");
            }
        }
    }
}
