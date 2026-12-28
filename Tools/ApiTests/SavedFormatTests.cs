using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using FtdModApi;
using Newtonsoft.Json.Linq;

namespace FtdModApiTests
{
    /// <summary>
    /// What the API writes into blueprints and saves. Every number, key and format here is already in players' files, so it
    /// must never change: a changed content id turns a modded part into a placeholder block.
    /// </summary>
    [TestGroup(1, "Blueprint safety: saved ids and formats")]
    internal static class SavedFormatTests
    {
        // Numbers the game logged when these parts were registered (game 4.4.4, FtdModApi 0.30.0). Blueprints hold them.
        private static readonly (string Category, string Id, int Number)[] KnownContentIds =
        {
            ("ApsShellPart", "ExampleBalanceMod.DenseSolidBody", 342145250),
            ("ApsShellPart", "ExampleBalanceMod.ClusterCharge", 607376146),
            ("ApsShellPart", "FtdModApiTest.CountingHeBody", 1067533515),
            ("MissilePart", "ExampleBalanceMod.HeavyHeWarhead", 1994390550),
            ("MissilePart", "ExampleBalanceMod.LightBody", 1580959230),
            ("FtdModApiTest", "FtdModApiTest.Sample", 362127961)
        };

        [Test("Content ids are the numbers already saved in blueprints")]
        private static string ContentIdsKnown()
        {
            foreach (var (category, id, number) in KnownContentIds)
                Check.Equal(number, ContentIds.Compute(category, id), $"{category}/{id}");
            Check.Equal("ApsShellPart", ShellParts.IdCategory, "the shell part category");
            Check.Equal("MissilePart", MissileParts.IdCategory, "the missile part category");
            Check.Equal(1_000_000, ContentIds.FirstModdedId, "the first modded id");
            return $"{KnownContentIds.Length} ids match the numbers the game logged";
        }


        [Test("Content ids match an independent FNV-1a hash for 5000 ids (unicode too)")]
        private static string ContentIdsIndependent()
        {
            var random = new Random(4404);
            const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-/ äöüßé✓漢字";
            for (int n = 0; n < 5000; n++)
            {
                string category = Word(random, alphabet, 1 + random.Next(12));
                string id = Word(random, alphabet, 1 + random.Next(40));
                int expected = Fnv(category, id);
                int actual = ContentIds.Compute(category, id);
                Check.Equal(expected, actual, $"'{category}'/'{id}'");
                Check.That(actual >= ContentIds.FirstModdedId && ContentIds.IsModded(actual), $"'{category}'/'{id}' gave {actual}, below the modded range");
            }
            return "5000 random ids, all in the modded range";
        }

        private static string Word(Random random, string alphabet, int length)
        {
            var sb = new StringBuilder(length);
            for (int i = 0; i < length; i++) sb.Append(alphabet[random.Next(alphabet.Length)]);
            return sb.ToString();
        }

        // Written from the description in ContentIds, not copied from it.
        private static int Fnv(string category, string id)
        {
            uint hash = 0x811C9DC5;
            foreach (byte b in Encoding.UTF8.GetBytes(category + "\0" + id))
                hash = unchecked((hash ^ b) * 0x01000193);
            return 1_000_000 + (int)(hash % (uint)(int.MaxValue - 1_000_000));
        }

        [Test("Registering a content id twice gives one number; a real collision is refused")]
        private static string ContentIdCollision()
        {
            const string category = "OfflineTests.Collisions";
            int a = ContentIds.Register(category, "first");
            Check.Equal(a, ContentIds.Register(category, "first"), "registering the same id again");
            Check.Equal("first", ContentIds.Lookup(category, a), "Lookup");
            Check.Equal(null, ContentIds.Lookup("OfflineTests.Other", a), "Lookup in another category");
            Check.That(!ContentIds.IsModded(35), "35 (a game shell part) counts as modded");

            // Find two ids with the same number (about 1 in 2 billion per pair, so a few tens of thousands of tries).
            var seen = new Dictionary<int, string>();
            string x = null, y = null;
            for (int i = 0; i < 2_000_000 && x == null; i++)
            {
                var id = "Collide." + i;
                int number = ContentIds.Compute(category, id);
                if (seen.TryGetValue(number, out var other))
                {
                    x = other;
                    y = id;
                }
                else seen.Add(number, id);
            }
            Check.That(x != null, "no collision found in 2 million ids");
            int first = ContentIds.Register(category, x);
            var e = Check.Throws<InvalidOperationException>(() => ContentIds.Register(category, y), $"registering '{y}' after '{x}' (both {first})");
            Check.That(e.Message.Contains(x) && e.Message.Contains(y), "the error does not name both ids: " + e.Message);
            Check.Equal(x, ContentIds.Lookup(category, first), "the first id keeps its number");
            Check.Throws<ArgumentException>(() => ContentIds.Register("", "x"), "an empty category");
            Check.Throws<ArgumentException>(() => ContentIds.Register(category, null), "a missing id");
            return $"'{x}' and '{y}' both give {first}: the second is refused with a clear error";
        }

        // Guids the API saves for these components (SHA-1 of the name, first four bytes "FtdM").
        private static readonly (string Mod, string Id, string Guid)[] KnownComponents =
        {
            ("FtdModApiTest", "echo", "4d647446-da0e-4e89-f9e8-9a137d960d45"),
            ("ExampleBalanceMod", "scale-and-limit", "4d647446-f727-ef05-e303-88cde6c5fbef"),
            ("ExampleBalanceMod", "craft-status", "4d647446-59d3-6d0e-4ed1-876b6a56e019")
        };

        [Test("Breadboard component ids are the guids already saved in blueprints")]
        private static string BreadboardIds()
        {
            foreach (var (mod, id, guid) in KnownComponents)
            {
                var actual = BreadboardComponents.IdFor(mod, id);
                Check.Equal(new Guid(guid), actual, $"{mod}/{id}");
                Check.That(BreadboardComponents.IsModComponentId(actual), $"{mod}/{id} is not recognised as a mod component");
            }
            Check.That(!BreadboardComponents.IsModComponentId(new Guid("ab699540-efc8-4592-bc97-204f6a874b3a")), "the game's Metal Block guid counts as a mod component");
            Check.That(!BreadboardComponents.IsModComponentId(Guid.Empty), "an empty guid counts as a mod component");
            Check.That(BreadboardComponents.IdFor("A", "b") != BreadboardComponents.IdFor("a", "b"), "ids are not case-sensitive");
            return $"{KnownComponents.Length} guids match";
        }

        [Test("Breadboard component settings keep their saved text format")]
        private static string BreadboardText()
        {
            var identity = new Dictionary<string, string>
            {
                [ModBreadboardComponent.KeyGuid] = "4d647446-da0e-4e89-f9e8-9a137d960d45",
                [ModBreadboardComponent.KeyMod] = "FtdModApiTest",
                [ModBreadboardComponent.KeyId] = "echo",
                [ModBreadboardComponent.KeyName] = "[API test] Echo"
            };
            var values = new Dictionary<string, string>
            {
                ["factor"] = "2.5",
                ["text"] = "line one\nline two \\ back=slash ✓",
                ["empty"] = ""
            };
            string text = ModBreadboardComponent.Serialise(identity, values);
            const string expected = "@guid=4d647446-da0e-4e89-f9e8-9a137d960d45\n@mod=FtdModApiTest\n@id=echo\n@name=[API test] Echo\n"
                                    + "factor=2.5\ntext=line one\\nline two \\\\ back=slash ✓\nempty=";
            Check.Equal(expected, text, "the saved text");
            var back = ModBreadboardComponent.Parse(text);
            Check.Equal(7, back.Count, "entries read back");
            foreach (var kv in identity.Concat(values)) Check.Equal(kv.Value, back[kv.Key], "read back " + kv.Key);

            // A component whose mod is missing keeps what it loaded: identity first, in the fixed order, then the settings.
            var loaded = ModBreadboardComponent.Parse("factor=3\n@name=Old name\n@id=scale\n@mod=GoneMod\n@guid=4d647446-0000-0000-0000-000000000001\nother=x");
            string kept = ModBreadboardComponent.Serialise(null, loaded);
            Check.Equal("@guid=4d647446-0000-0000-0000-000000000001\n@mod=GoneMod\n@id=scale\n@name=Old name\nfactor=3\nother=x", kept, "a missing mod's component, saved again");

            Check.Equal("@mod", ModBreadboardComponent.KeyMod, "the mod key");
            Check.Equal(7777u, ModBreadboardComponent.ModDataIndex, "the save index of the mod data");
            Check.Equal(0, ModBreadboardComponent.Parse(null).Count, "reading nothing");
            Check.Equal(1, ModBreadboardComponent.Parse("=bad\nno equals sign\nok=1").Count, "reading damaged lines");
            return "written, read back, and kept for a missing mod";
        }

        [Test("Craft data keys keep their saved names")]
        private static string CraftDataKeys()
        {
            Check.Equal("FtdModApi.", CraftData.Prefix, "the prefix of every key");
            Check.Equal("FtdModApi.data/", CraftData.DataPrefix, "the data prefix");
            Check.Equal("FtdModApi.module/", CraftData.ModulePrefix, "the module prefix");
            return "FtdModApi.data/<mod>/<key> and FtdModApi.module/<mod>/<module>";
        }

        [Test("Craft data: values of missing mods survive loading and saving again")]
        private static string CraftDataMissingMods()
        {
            // What a blueprint carried: the game's own entries, values of a mod that is not installed, and a module's save.
            var blueprint = new Dictionary<string, string>
            {
                ["GameSetting"] = "game value",
                ["FtdModApi.data/GoneMod/kills"] = "12",
                ["FtdModApi.data/GoneMod/notes"] = "{\"text\":\"Grüße ✓\"}",
                ["FtdModApi.module/GoneMod/Tracker"] = "{\"saved\":1}",
                ["FtdModApi.data/Broken"] = null
            };
            var state = new CraftState(null);
            state.LoadFrom(blueprint);
            Check.Equal(3, state.Snapshot().Count, "API values loaded (game entries and empty values left out)");
            state.Set("FtdModApi.data/MyMod/added", "new");

            // The game's next save of the craft: its own entries, plus a stale API entry the craft no longer has.
            var save = new Dictionary<string, string>
            {
                ["GameSetting"] = "game value",
                ["OtherGameSetting"] = "2",
                ["FtdModApi.data/Removed/old"] = "stale"
            };
            CraftData.WriteInto(save, state);
            var expected = new Dictionary<string, string>
            {
                ["GameSetting"] = "game value",
                ["OtherGameSetting"] = "2",
                ["FtdModApi.data/GoneMod/kills"] = "12",
                ["FtdModApi.data/GoneMod/notes"] = "{\"text\":\"Grüße ✓\"}",
                ["FtdModApi.module/GoneMod/Tracker"] = "{\"saved\":1}",
                ["FtdModApi.data/MyMod/added"] = "new"
            };
            Check.Equal(string.Join("; ", expected.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)),
                string.Join("; ", save.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)), "the saved entries");
            return "a mod that is not installed keeps its 3 entries; the game's entries are untouched";
        }

        [Test("Craft data: set, read, list, clear and JSON on a craft")]
        private static string CraftDataApi()
        {
            var craft = (MainConstruct)RuntimeHelpers.GetUninitializedObject(typeof(Vehicle));
            CraftData.Set(craft, "OfflineTests", "a", "1");
            CraftData.Set(craft, "OfflineTests", "b", "two");
            CraftData.Set(craft, "OtherMod", "a", "other");
            Check.Equal("1", CraftData.Get(craft, "OfflineTests", "a"), "Get");
            Check.That(CraftData.Has(craft, "OfflineTests", "b"), "Has");
            Check.Equal("a,b", string.Join(",", CraftData.Keys(craft, "OfflineTests").OrderBy(k => k)), "Keys");
            CraftData.Set(craft, "OfflineTests", "a", null);
            Check.Equal(null, CraftData.Get(craft, "OfflineTests", "a"), "a value set to null");

            var value = new JsonSample { Count = 3, Names = new List<string> { "Grüße", "✓ 漢字" } };
            CraftData.SetJson(craft, "OfflineTests", "json", value);
            var back = CraftData.GetJson<JsonSample>(craft, "OfflineTests", "json");
            Check.That(back != null && back.Count == 3 && back.Names.SequenceEqual(value.Names), "the JSON value did not round-trip");
            CraftData.Set(craft, "OfflineTests", "notjson", "{ broken");
            int since = TestRunner.LogCount;
            Check.Equal(-1, CraftData.GetJson(craft, "OfflineTests", "notjson", new JsonSample { Count = -1 }).Count, "the fallback for bad JSON");
            Check.That(Check.Logged(since, "could not be read"), "bad JSON was not reported in the log");

            CraftData.Clear(craft, "OfflineTests");
            Check.Equal(0, CraftData.Keys(craft, "OfflineTests").Count, "keys left after Clear");
            Check.Equal("other", CraftData.Get(craft, "OtherMod", "a"), "another mod's value after Clear");
            Check.Equal(null, CraftData.Get(null, "OfflineTests", "a"), "Get on no craft");
            Check.Throws<ArgumentException>(() => CraftData.Set(craft, "Bad/Mod", "a", "1"), "a mod id with '/'");
            Check.Throws<ArgumentException>(() => CraftData.Set(craft, "OfflineTests", " ", "1"), "an empty key");
            Check.Throws<ArgumentNullException>(() => CraftData.Set(null, "OfflineTests", "a", "1"), "Set on no craft");
            return "every call works; other mods' values are left alone";
        }

        private sealed class JsonSample
        {
            public int Count { get; set; }
            public List<string> Names { get; set; }
        }

        [Test("Mod save data: written beside the save, read back, and backed up")]
        private static string ModSaveDataRoundTrip()
        {
            var folder = TestEnv.TempFolder("moddata");
            var path = Path.Combine(folder, ModSaveData.FileName);
            Check.Equal("FtdModApi.moddata.json", ModSaveData.FileName, "the file name");
            Check.Equal("FtdModApi.moddata.json_backup", ModSaveData.BackupFileName, "the backup file name");
            ModSaveData.Clear();
            try
            {
                const string text = "{\"state\":[1,2,3],\"note\":\"Grüße\\n✓\"}\nsecond line";
                ModSaveData.Set("OfflineTests", text);
                ModSaveData.Set("OtherMod", "plain");
                Check.That(ModSaveData.WriteTo(folder), "WriteTo said nothing was written");
                var root = JObject.Parse(File.ReadAllText(path));
                Check.Equal(FtdApi.Version.ToString(), (string)root["apiVersion"], "apiVersion in the file");
                Check.Equal(text, (string)root["mods"]?["OfflineTests"], "the mod's entry in the file");

                ModSaveData.Clear();
                Check.Equal(0, ModSaveData.Mods.Count, "mods after Clear");
                ModSaveData.ReadFrom(folder);
                Check.Equal(text, ModSaveData.Get("OfflineTests"), "read back");
                Check.Equal("OfflineTests,OtherMod", string.Join(",", ModSaveData.Mods), "mods read back");

                // A save made without OtherMod installed: its data is read with the rest and written again.
                ModSaveData.Set("OfflineTests", "changed");
                var first = File.ReadAllText(path);
                Check.That(ModSaveData.WriteTo(folder), "the second WriteTo");
                Check.Equal(first, File.ReadAllText(Path.Combine(folder, ModSaveData.BackupFileName)), "the backup is the previous file");
                ModSaveData.Clear();
                ModSaveData.ReadFrom(folder);
                Check.Equal("plain", ModSaveData.Get("OtherMod"), "another mod's data after saving again");

                // Nothing to save: the old file goes (so a new game in this slot doesn't inherit it), the backup stays.
                ModSaveData.Clear();
                Check.That(!ModSaveData.WriteTo(folder), "WriteTo with nothing stored said it wrote");
                Check.That(!File.Exists(path), "an empty save left the old file");
                Check.That(File.Exists(Path.Combine(folder, ModSaveData.BackupFileName)), "the backup was removed");

                // A damaged file is reported and changes nothing.
                File.WriteAllText(path, "{ not json");
                ModSaveData.Set("Kept", "yes");
                int since = TestRunner.LogCount;
                ModSaveData.ReadFrom(folder);
                Check.Equal("yes", ModSaveData.Get("Kept"), "data after reading a damaged file");
                Check.That(Check.Logged(since, "Could not read mod save data"), "the damaged file was not reported");
                Check.Throws<ArgumentException>(() => ModSaveData.Set("", "x"), "an empty mod id");
                return "round trip, backup, empty save and damaged file all behave";
            }
            finally
            {
                ModSaveData.Clear();
            }
        }
    }
}
