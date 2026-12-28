using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace FtdModApiTests
{
    /// <summary>
    /// Offline tests for FtdModApi. Usage: FtdModApi.Tests [--managed "path\to\From_The_Depths_Data\Managed"] [--src folder]
    /// [--out report.txt] [--filter text] [--verbose]
    /// Exit code: 0 = every test passed, 1 = some failed, 2 = the tests couldn't run.
    /// </summary>
    internal static class Program
    {
        private const string DefaultManaged = @"C:\Program Files (x86)\Steam\steamapps\common\From The Depths\From_The_Depths_Data\Managed";

        private static string _managed;

        private static int Main(string[] args)
        {
            string managed = null, src = null, filter = null;
            string outFile = "FtdModApi_tests.txt";
            bool verbose = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--managed" when i + 1 < args.Length: managed = args[++i]; break;
                    case "--src" when i + 1 < args.Length: src = args[++i]; break;
                    case "--out" when i + 1 < args.Length: outFile = args[++i]; break;
                    case "--filter" when i + 1 < args.Length: filter = args[++i]; break;
                    case "--verbose": verbose = true; break;
                    case "--help":
                    case "-h":
                    case "/?":
                        Console.WriteLine("FtdModApi offline tests: checks the API's rules without running the game.");
                        Console.WriteLine("  --managed <folder>  the game's From_The_Depths_Data\\Managed folder (default: the Steam install, or FTD_MANAGED)");
                        Console.WriteLine("  --src <folder>      the repository's src folder, for the consistency tests (default: where it was built from)");
                        Console.WriteLine("  --out <file>        where to write the report (default: FtdModApi_tests.txt)");
                        Console.WriteLine("  --filter <text>     run only tests whose group or name contains the text");
                        Console.WriteLine("  --verbose           also show what the API logged during each test");
                        return 0;
                    default:
                        Console.Error.WriteLine("Unknown option: " + args[i] + " (try --help)");
                        return 2;
                }
            }

            managed ??= Environment.GetEnvironmentVariable("FTD_MANAGED") ?? DefaultManaged;
            if (!File.Exists(Path.Combine(managed, "Ftd.dll")))
            {
                Console.Error.WriteLine($"Ftd.dll was not found in \"{managed}\". Pass the game's Managed folder with --managed.");
                return 2;
            }
            _managed = managed;
            src ??= typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "SourceRoot")?.Value;
            AssemblyLoadContext.Default.Resolving += Resolve;

            try
            {
                return Run(new RunOptions { Managed = managed, SourceRoot = src, OutFile = outFile, Filter = filter, Verbose = verbose });
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("The tests could not run: " + e);
                return 2;
            }
        }

        // Kept separate so FtdModApi (and through it the game's assemblies) only load after the resolver is in place.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(RunOptions options) => TestRunner.Run(options);

        // Game assemblies come from the game's folder; the runtime's own (mscorlib, System...) are never replaced.
        private static Assembly Resolve(AssemblyLoadContext context, AssemblyName name)
        {
            if (name.Name == "mscorlib" || name.Name == "netstandard") return null;
            var path = Path.Combine(_managed, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        }
    }

    internal sealed class RunOptions
    {
        public string Managed;
        public string SourceRoot;
        public string OutFile;
        public string Filter;
        public bool Verbose;
    }
}
