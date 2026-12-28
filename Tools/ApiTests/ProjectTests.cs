using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using FtdModApi;
using FtdModApi.Patching;
using Newtonsoft.Json.Linq;

namespace FtdModApiTests
{
    /// <summary>The repository's own rules: versions in step, docs that match the code, every patch well formed, nothing that must not be committed.</summary>
    [TestGroup(6, "Project consistency")]
    internal static class ProjectTests
    {
        private static Version CsprojVersion(params string[] path)
        {
            var m = Regex.Match(File.ReadAllText(TestEnv.Repo(path)), @"<Version>([^<]+)</Version>");
            Check.That(m.Success, string.Join("/", path) + " has no <Version>");
            return new Version(m.Groups[1].Value.Trim());
        }

        private static JObject PluginJson(params string[] path) => JObject.Parse(File.ReadAllText(TestEnv.Repo(path)));

        private static Version CodeVersion(string text, string pattern, string what)
        {
            var m = Regex.Match(text, pattern + @"\s*new Version\((\d+),\s*(\d+),\s*(\d+)\)");
            Check.That(m.Success, what + " was not found");
            return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
        }

        [Test("The API version is the same in FtdApi.cs, FtdModApi.csproj, plugin.json and CLAUDE.md")]
        private static string ApiVersion()
        {
            var api = FtdApi.Version;
            Check.Equal(api, CodeVersion(File.ReadAllText(TestEnv.Repo("FtdModApi", "FtdApi.cs")), @"Version \{ get; \} =", "FtdApi.Version in FtdApi.cs"), "FtdApi.cs");
            Check.Equal(api, CsprojVersion("FtdModApi", "FtdModApi.csproj"), "FtdModApi.csproj");
            Check.Equal(api.ToString(), (string)PluginJson("FtdModApi", "ModFiles", "plugin.json")["version"], "FtdModApi/ModFiles/plugin.json");
            var claude = Regex.Match(File.ReadAllText(TestEnv.Repo("CLAUDE.md")), @"current API version is \*\*([0-9.]+)\*\*");
            Check.That(claude.Success, "CLAUDE.md does not say the current API version");
            Check.Equal(api.ToString(), claude.Groups[1].Value, "CLAUDE.md");
            return api.ToString();
        }

        [Test("The test mod's versions agree, and it needs this API version or an older one")]
        private static string TestModVersions()
        {
            var code = File.ReadAllText(TestEnv.Repo("TestMod", "FtdModApiTest", "Plugin.cs"));
            var version = CodeVersion(code, @"TestModVersion =", "TestModVersion in Plugin.cs");
            var required = CodeVersion(code, @"RequiredApi =", "RequiredApi in Plugin.cs");
            Check.Equal(version, CsprojVersion("TestMod", "FtdModApiTest", "FtdModApiTest.csproj"), "FtdModApiTest.csproj");
            Check.Equal(version.ToString(), (string)PluginJson("TestMod", "FtdModApiTest", "ModFiles", "plugin.json")["version"], "the test mod's plugin.json");
            Check.That(required <= FtdApi.Version && required.Major == FtdApi.Version.Major, $"the test mod needs FtdModApi {required}, this is {FtdApi.Version}");
            return $"test mod {version}, needs FtdModApi {required}";
        }

        [Test("The example mod's versions agree, and it needs this API version or an older one")]
        private static string ExampleVersions()
        {
            var code = File.ReadAllText(TestEnv.Repo("Examples", "ExampleBalanceMod", "ExampleBalancePlugin.cs"));
            var required = CodeVersion(code, @"FtdApi\.Require\(", "FtdApi.Require in ExampleBalancePlugin.cs");
            var version = CsprojVersion("Examples", "ExampleBalanceMod", "ExampleBalanceMod.csproj");
            Check.Equal(version.ToString(), (string)PluginJson("Examples", "ExampleBalanceMod", "ModFiles", "plugin.json")["version"], "the example's plugin.json");
            Check.That(required <= FtdApi.Version && required.Major == FtdApi.Version.Major, $"the example needs FtdModApi {required}, this is {FtdApi.Version}");
            return $"example {version}, needs FtdModApi {required}";
        }

        [Test("Every plugin.json names the same game version, and the mods load after the API")]
        private static string PluginFiles()
        {
            var api = PluginJson("FtdModApi", "ModFiles", "plugin.json");
            var test = PluginJson("TestMod", "FtdModApiTest", "ModFiles", "plugin.json");
            var example = PluginJson("Examples", "ExampleBalanceMod", "ModFiles", "plugin.json");
            var game = (string)api["gameversion"];
            Check.That(!string.IsNullOrEmpty(game), "the API's plugin.json has no gameversion");
            Check.Equal(game, (string)test["gameversion"], "the test mod's gameversion");
            Check.Equal(game, (string)example["gameversion"], "the example's gameversion");
            Check.Equal("FtdModApi", (string)api["name"], "the API's name");
            var files = ((string)api["filename"] ?? "").Split(',').Select(f => f.Trim()).ToList();
            Check.That(files.Contains("FtdModApi.dll") && files.Contains("0Harmony.dll"), "the API's plugin.json does not load FtdModApi.dll and 0Harmony.dll: " + api["filename"]);
            foreach (var (name, json) in new[] { ("test mod", test), ("example", example) })
                Check.That((json["depends"] as JArray)?.Any(d => (string)d == "FtdModApi") == true, $"the {name} does not depend on FtdModApi");
            return "game " + game;
        }

        [Test("The feature list in docs lists every feature id, and the catalog has an entry for this version")]
        private static string Docs()
        {
            var list = File.ReadAllText(TestEnv.Repo("docs", "features", "feature-list.md"));
            var ids = FeatureIds();
            var missing = ids.Where(id => list.IndexOf("`" + id + "`", StringComparison.Ordinal) < 0).ToList();
            Check.That(missing.Count == 0, "missing from docs/features/feature-list.md: " + string.Join(", ", missing));
            var catalog = File.ReadAllText(TestEnv.Repo("docs", "catalog.md"));
            Check.That(catalog.Contains("### v" + FtdApi.Version), $"docs/catalog.md has no '### v{FtdApi.Version}' entry");
            return $"{ids.Count} feature ids; catalog entry v{FtdApi.Version}";
        }

        internal static List<string> FeatureIds() => typeof(Features).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue())
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToList();

        [Test("Every patch has a unique id, a known feature, a target and a hook")]
        private static string Patches()
        {
            var report = new PatchCheckReport("offline", FtdApi.Version.ToString(), true);
            var groups = PatchChecker.Gather(report).ToList();
            Check.That(report.GatherErrors.Count == 0, "patch lists could not be built: " + string.Join("; ", report.GatherErrors));
            var specs = groups.SelectMany(g => g.Item2).ToList();
            var features = new HashSet<string>(FeatureIds(), StringComparer.Ordinal);
            var duplicates = specs.GroupBy(s => s.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Check.That(duplicates.Count == 0, "patch ids used twice: " + string.Join(", ", duplicates));
            foreach (var s in specs)
            {
                Check.That(!string.IsNullOrWhiteSpace(s.Id), "a patch has no id");
                Check.That(features.Contains(s.FeatureId), $"'{s.Id}' belongs to an unknown feature '{s.FeatureId}'");
                Check.That(s.Target != null || s.Targets != null, $"'{s.Id}' has no target");
                Check.That(s.Prefix != null || s.Postfix != null || s.Transpiler != null || s.Finalizer != null, $"'{s.Id}' has no hook (a renamed hook method?)");
            }
            var unused = features.Where(f => specs.All(s => s.FeatureId != f)).ToList();
            return $"{specs.Count} patches in {features.Count - unused.Count} features ({unused.Count} features need no patch: {string.Join(", ", unused)})";
        }

        [Test("No game DLL or decompiled game source is tracked by git")]
        private static string NothingForbidden()
        {
            List<string> files;
            try
            {
                var git = new ProcessStartInfo("git", "ls-files")
                {
                    WorkingDirectory = TestEnv.SourceRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(git))
                {
                    var output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(30000);
                    if (p.ExitCode != 0) return "skipped: git ls-files failed (not a git checkout?)";
                    files = output.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                }
            }
            catch (Exception e)
            {
                return "skipped: git could not be run (" + e.Message + ")";
            }
            var managed = new HashSet<string>(Directory.GetFiles(TestEnv.Managed, "*.dll").Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
            var bad = files.Where(f =>
                    f != "FtdModApi/lib/0Harmony.dll" && (f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || managed.Contains(Path.GetFileName(f)))
                    || f.IndexOf("Decompiled", StringComparison.OrdinalIgnoreCase) >= 0
                    || f.EndsWith("CLAUDE.local.md", StringComparison.OrdinalIgnoreCase))
                .ToList();
            Check.That(bad.Count == 0, "tracked files that must not be committed: " + string.Join(", ", bad.Take(10)));
            return $"{files.Count} tracked files checked; the only DLL is the shipped Harmony";
        }
    }
}
