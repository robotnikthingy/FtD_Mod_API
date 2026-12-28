using System;
using System.IO;
using System.Linq;
using BrilliantSkies.Ftd.AdvancedCannons;
using FtdModApi;

namespace FtdModApiTests
{
    /// <summary>Tunables: mods changing the game's balance constants and each other's values, from code and JSON.</summary>
    [TestGroup(3, "Tunables")]
    internal static class TunableTests
    {
        private static TunableSystem _system;

        private static TunableSystem System => _system ??= Tunables.RegisterSystem("OfflineTests", "OfflineTunables", "Values for the offline tests.");

        [Test("Add, Multiply and Set combine in a fixed order and undo cleanly")]
        private static string Combine()
        {
            var value = System.Float("Combine", 10f, description: "test");
            int changed = 0;
            value.Changed += v => changed++;
            void Expect(double expected, string step)
            {
                Check.Near(expected, Tunables.Get(value.Key), 1e-6, step + " (Tunables.Get)");
                Check.Near(expected, value.Value, 1e-6, step + " (the mod's value)");
            }

            Expect(10, "default");
            var mul = Tunables.Multiply("ModB", value.Key, 2);
            Expect(20, "x2");
            var add = Tunables.Add("ModA", value.Key, 5);
            Expect(30, "+5 then x2 (adds run before multiplies)");
            var set = Tunables.Set("ModC", value.Key, 7.0);
            Expect(7, "set 7 (overrides run last)");
            set.Dispose();
            Expect(30, "set removed");
            add.Dispose();
            mul.Dispose();
            Expect(10, "all removed");
            Check.That(changed >= 6, $"Changed fired {changed} times for 6 changes");
            Check.That(!Tunables.Add("ModA", value.Key, double.NaN).IsActive, "a NaN change was accepted");
            Check.That(!Tunables.Add("ModA", "NoDot", 1).IsActive, "a key without a group was accepted");
            return $"10 > 20 > 30 > 7 > 30 > 10; Changed fired {changed} times";
        }

        [Test("Limits hold; whole numbers round; true/false values only take Set")]
        private static string Kinds()
        {
            var limited = System.Float("Limited", 5f, min: 0f, max: 10f);
            using (Tunables.Multiply("ModA", limited.Key, 100)) Check.Near(10, limited.Value, 1e-6, "x100 with a maximum of 10");
            using (Tunables.Add("ModA", limited.Key, -100)) Check.Near(0, limited.Value, 1e-6, "-100 with a minimum of 0");
            Check.Near(5, limited.Value, 1e-6, "after undoing both");

            var count = System.Int("Count", 3);
            using (Tunables.Multiply("ModA", count.Key, 1.6)) Check.Equal(5, count.Value, "3 x 1.6, rounded");

            var flag = System.Bool("Flag", false);
            Check.That(!Tunables.Add("ModA", flag.Key, 1).IsActive, "Add on a true/false value was accepted");
            using (Tunables.Set("ModA", flag.Key, true)) Check.That(flag.Value, "Set true");
            Check.That(!flag.Value, "after undoing Set");

            int since = TestRunner.LogCount;
            var twice = System.Float("Limited", 1f);
            Check.That(Check.Logged(since, "declared twice"), "declaring a value twice was not reported");
            Check.Near(1, twice.Value, 1e-6, "the second declaration keeps its default");
            return "0..10 held, 4.8 became 5, Add on a bool refused";
        }

        [Test("A change made before its mod's system registers waits and then applies")]
        private static string LoadOrder()
        {
            var change = Tunables.Multiply("EarlyMod", "OfflineLate.Speed", 2);
            Check.That(change.IsActive, "the waiting change was refused");
            var late = Tunables.RegisterSystem("LateMod", "OfflineLate");
            var speed = late.Float("Speed", 4f);
            Check.Near(8, speed.Value, 1e-6, "the waiting x2 after the system registered");
            change.Dispose();
            Check.Near(4, speed.Value, 1e-6, "after undoing it");
            Check.That(Tunables.RegisterSystem("ThirdMod", "OfflineLate") == null, "another mod took over the system's name");
            Check.That(Tunables.RegisterSystem("ThirdMod", "AdvCannon") == null, "a mod used a game group's name");
            Check.That(ReferenceEquals(late, Tunables.RegisterSystem("LateMod", "OfflineLate")), "registering again gave another system");
            return "mod load order does not matter";
        }

        [Test("FtdModApi.tunables.json: numbers, set/add/multiply, and mistakes reported")]
        private static string Json()
        {
            var json = Tunables.RegisterSystem("OfflineTests", "OfflineJson");
            var a = json.Float("A", 10f);
            var b = json.Float("B", 10f);
            var c = json.Float("C", 10f);
            var d = json.Bool("D", false);
            var folder = TestEnv.TempFolder("tunablesjson");
            var path = Path.Combine(folder, Tunables.JsonFileName);
            File.WriteAllText(path, @"{
  ""OfflineJson.A"": 3,
  ""OfflineJson.B"": { ""multiply"": 1.5 },
  ""OfflineJson.C"": { ""add"": -4, ""priority"": 50 },
  ""OfflineJson.D"": true,
  ""AdvCannon.NoSuchValue"": 1,
  ""blockHealth"": { ""Metal Block"": 2 },
  ""OfflineJson.A2"": ""not a number""
}");
            int since = TestRunner.LogCount;
            int applied = Tunables.LoadJson("JsonMod", path);
            Check.Equal(4, applied, "entries applied");
            Check.Near(3, a.Value, 1e-6, "A set to 3");
            Check.Near(15, b.Value, 1e-6, "B x1.5");
            Check.Near(6, c.Value, 1e-6, "C -4");
            Check.That(d.Value, "D set to true");
            Check.That(Check.Logged(since, "'AdvCannon.NoSuchValue' does not exist"), "the unknown game value was not reported");
            Check.That(Check.Logged(since, "'blockHealth' belongs in FtdModApi.content.json"), "the content key in the wrong file was not reported");
            Check.That(Check.Logged(since, "'OfflineJson.A2': expected a number"), "the bad value was not reported");

            File.WriteAllText(path, "{ broken");
            since = TestRunner.LogCount;
            Check.Equal(0, Tunables.LoadJson("JsonMod", path), "entries applied from a damaged file");
            Check.That(Check.Logged(since, "Could not read"), "the damaged file was not reported");
            return "4 applied; 3 mistakes and a damaged file reported";
        }

        [Test("The game's balance values are found and readable without the game running")]
        private static string GameValues()
        {
            TunableDescriptions.Load(null); // the built-in descriptions, as the API's start-up loads them (no mod folders here)
            var game = Tunables.All.Where(t => t.Owner == Tunables.GameOwner).ToList();
            Check.That(game.Count > 400, $"only {game.Count} game values found (the game logged 456 on 4.4.4)");
            const string key = "AdvCannon.BaseExplosiveDamage";
            Check.Near(AdvCannonConstants.BaseExplosiveDamage, Tunables.Get(key), 1e-3, key);
            using (Tunables.Multiply("OfflineTests", key, 2))
                Check.Near(Tunables.Find(key).DefaultValue * 2, AdvCannonConstants.BaseExplosiveDamage, 1e-2, "the game's own field after x2");
            Check.Near(Tunables.Find(key).DefaultValue, AdvCannonConstants.BaseExplosiveDamage, 1e-3, "the game's field after undoing x2");
            var undescribed = game.Where(t => string.IsNullOrEmpty(t.Description)).Select(t => t.Key).ToList();
            Check.That(undescribed.Count == 0, $"{undescribed.Count} game value(s) have no description: {string.Join(", ", undescribed.Take(10))}");
            return $"{game.Count} game values, all described; {key} = {Tunables.Get(key)}";
        }

        [Test("Game values renamed in 4.4.4 still work under their old names")]
        private static string Renamed()
        {
            const string oldKey = "Laser.APSSmokeAmount", newKey = "Laser.ApsSmokePerStandardModule";
            Check.That(Tunables.Exists(newKey) && !Tunables.Exists(oldKey), $"{newKey} should exist and {oldKey} should not");
            double before = Tunables.Get(newKey);
            using (Tunables.Add("OfflineTests", oldKey, 7)) Check.Near(before + 7, Tunables.Get(newKey), 1e-3, $"{newKey} after +7 on {oldKey}");
            Check.Near(before, Tunables.Get(newKey), 1e-6, "after undoing it");

            const string pumpOld = "Laser.PowerPerCavityEnergy", pumpNew = "Laser.PumpPowerPerCubicMetre";
            double pump = Tunables.Get(pumpNew);
            using (Tunables.Set("OfflineTests", pumpOld, 10)) Check.Near(120, Tunables.Get(pumpNew), 1e-3, $"Set 10 on {pumpOld} (scaled x12)");
            using (Tunables.Multiply("OfflineTests", pumpOld, 2)) Check.Near(pump * 2, Tunables.Get(pumpNew), 1e-3, $"x2 on {pumpOld} (not scaled)");
            return $"{oldKey} -> {newKey}; {pumpOld} -> {pumpNew} (x12)";
        }
    }
}
