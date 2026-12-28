using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using FtdModApi;

namespace FtdModApiTests
{
    /// <summary>A class of tests; groups run in <see cref="Order"/>, their tests in the order they are written.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class TestGroupAttribute : Attribute
    {
        public TestGroupAttribute(int order, string name)
        {
            Order = order;
            Name = name;
        }

        public int Order { get; }
        public string Name { get; }
    }

    /// <summary>A test: a static method that returns a short note on what it saw, or throws <see cref="TestFailed"/>.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class TestAttribute : Attribute
    {
        public TestAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    internal sealed class TestFailed : Exception
    {
        public TestFailed(string message) : base(message)
        {
        }
    }

    /// <summary>What a test can use: the repository folder and the game's DLL folder.</summary>
    internal static class TestEnv
    {
        public static string SourceRoot;
        public static string Managed;

        /// <summary>A file in the repository; a test that needs it fails clearly when the folder is unknown.</summary>
        public static string Repo(params string[] parts)
        {
            if (string.IsNullOrEmpty(SourceRoot) || !Directory.Exists(SourceRoot))
                throw new TestFailed("the repository's src folder is unknown; pass it with --src");
            var path = Path.Combine(new[] { SourceRoot }.Concat(parts).ToArray());
            if (!File.Exists(path)) throw new TestFailed(path + " is missing");
            return path;
        }

        /// <summary>A fresh, empty folder for one test, removed when the run ends.</summary>
        public static string TempFolder(string name)
        {
            var path = Path.Combine(Path.GetTempPath(), "FtdModApiTests", Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture), name);
            if (Directory.Exists(path)) Directory.Delete(path, true);
            Directory.CreateDirectory(path);
            return path;
        }

        internal static void CleanUp()
        {
            try
            {
                var path = Path.Combine(Path.GetTempPath(), "FtdModApiTests", Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture));
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch
            {
                // a leftover temp folder is harmless
            }
        }
    }

    internal static class Check
    {
        public static void That(bool ok, string message)
        {
            if (!ok) throw new TestFailed(message);
        }

        public static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new TestFailed($"{what}: expected {Show(expected)}, got {Show(actual)}");
        }

        public static void Near(double expected, double actual, double tolerance, string what)
        {
            if (double.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
                throw new TestFailed($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)}, got {actual.ToString(CultureInfo.InvariantCulture)}");
        }

        public static TException Throws<TException>(Action action, string what) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException e)
            {
                return e;
            }
            catch (Exception e)
            {
                throw new TestFailed($"{what}: threw {e.GetType().Name} ({e.Message}) instead of {typeof(TException).Name}");
            }
            throw new TestFailed($"{what}: no {typeof(TException).Name} was thrown");
        }

        /// <summary>True when the API logged a line containing the text since <paramref name="since"/> (a count from <see cref="TestRunner.LogCount"/>).</summary>
        public static bool Logged(int since, string text) => TestRunner.LogSince(since).Any(l => l.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);

        private static string Show<T>(T value)
        {
            if (value == null) return "null";
            if (value is string s) return "\"" + s.Replace("\n", "\\n") + "\"";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }

    internal static class TestRunner
    {
        private sealed class Result
        {
            public string Group;
            public string Name;
            public bool Passed;
            public string Detail;
            public double Milliseconds;
            public List<string> Log;
        }

        internal static int LogCount
        {
            get { lock (ModLog.OfflineLines) return ModLog.OfflineLines.Count; }
        }

        internal static List<string> LogSince(int since)
        {
            lock (ModLog.OfflineLines) return ModLog.OfflineLines.Skip(since).ToList();
        }

        internal static int Run(RunOptions options)
        {
            // Outside the game: the API's log lines are kept in memory instead of going to the game's logger.
            ModLog.Offline = true;
            TestEnv.SourceRoot = options.SourceRoot;
            TestEnv.Managed = options.Managed;

            // The game's own assemblies, loaded before anything asks for them: tunable discovery scans loaded assemblies only.
            foreach (var name in new[] { "Core", "Common", "Ftd" })
                Assembly.Load(new AssemblyName(name));

            var groups = typeof(TestRunner).Assembly.GetTypes()
                .Select(t => (Type: t, Group: t.GetCustomAttribute<TestGroupAttribute>()))
                .Where(g => g.Group != null)
                .OrderBy(g => g.Group.Order)
                .ToList();

            var results = new List<Result>();
            var total = Stopwatch.StartNew();
            foreach (var (type, group) in groups)
            {
                var tests = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .Select(m => (Method: m, Test: m.GetCustomAttribute<TestAttribute>()))
                    .Where(m => m.Test != null)
                    .OrderBy(m => m.Method.MetadataToken)
                    .ToList();
                foreach (var (method, test) in tests)
                {
                    if (options.Filter != null
                        && group.Name.IndexOf(options.Filter, StringComparison.OrdinalIgnoreCase) < 0
                        && test.Name.IndexOf(options.Filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    results.Add(RunOne(group.Name, test.Name, method));
                }
            }
            total.Stop();
            TestEnv.CleanUp();

            int failed = results.Count(r => !r.Passed);
            var report = Format(results, options, total.Elapsed.TotalSeconds, includeLog: false);
            try
            {
                File.WriteAllText(options.OutFile, Format(results, options, total.Elapsed.TotalSeconds, includeLog: true));
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Could not write {options.OutFile}: {e.Message}");
            }
            Console.WriteLine(report);
            if (options.Verbose)
            {
                foreach (var r in results.Where(r => r.Log.Count > 0))
                {
                    Console.WriteLine($"What the API logged during '{r.Name}':");
                    foreach (var line in r.Log) Console.WriteLine("  " + line);
                }
            }
            Console.WriteLine($"Full report: {Path.GetFullPath(options.OutFile)}");
            return results.Count == 0 ? 2 : failed == 0 ? 0 : 1;
        }

        private static Result RunOne(string group, string name, MethodInfo method)
        {
            int since = LogCount;
            var clock = Stopwatch.StartNew();
            var result = new Result { Group = group, Name = name };
            try
            {
                result.Detail = method.Invoke(null, null) as string ?? string.Empty;
                result.Passed = true;
            }
            catch (TargetInvocationException e) when (e.InnerException is TestFailed f)
            {
                result.Detail = f.Message;
            }
            catch (TargetInvocationException e)
            {
                var inner = e.InnerException ?? e;
                result.Detail = $"threw {inner.GetType().Name}: {inner.Message}\n{inner.StackTrace}";
            }
            clock.Stop();
            result.Milliseconds = clock.Elapsed.TotalMilliseconds;
            result.Log = LogSince(since);
            return result;
        }

        private static string Format(List<Result> results, RunOptions options, double seconds, bool includeLog)
        {
            var sb = new StringBuilder();
            int passed = results.Count(r => r.Passed), failed = results.Count - passed;
            string game;
            try
            {
                game = FileVersionInfo.GetVersionInfo(Path.Combine(options.Managed, "Ftd.dll")).FileVersion ?? "?";
            }
            catch
            {
                game = "?";
            }
            sb.AppendLine($"FtdModApi {FtdApi.Version} offline tests (no game running), against the game DLLs in {options.Managed}");
            sb.AppendLine($"Written {DateTime.Now:yyyy-MM-dd HH:mm:ss} in {seconds:0.0} s. Run them with RunTests.ps1 or RunTests.cmd in the src folder.");
            sb.AppendLine();
            sb.AppendLine($"SUMMARY: {passed} passed, {failed} failed.");
            sb.AppendLine(failed == 0 ? "Nothing has failed." : "Something failed: see the FAIL lines below.");
            if (options.Filter != null) sb.AppendLine($"Only tests matching '{options.Filter}' ran.");
            foreach (var group in results.GroupBy(r => r.Group))
            {
                sb.AppendLine();
                sb.AppendLine($"[{group.Key}]  {group.Count(r => r.Passed)}/{group.Count()} passed");
                foreach (var r in group)
                {
                    var lines = (r.Detail ?? string.Empty).Replace("\r", "").Split('\n');
                    sb.AppendLine($"  {(r.Passed ? "PASS" : "FAIL")}  {r.Name}  - {lines[0]}");
                    if (!r.Passed)
                    {
                        foreach (var extra in lines.Skip(1).Where(l => l.Trim().Length > 0)) sb.AppendLine("          " + extra.Trim());
                        if (includeLog)
                            foreach (var line in r.Log) sb.AppendLine("        log: " + line);
                    }
                }
            }
            return sb.ToString();
        }
    }
}
