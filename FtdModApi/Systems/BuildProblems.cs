using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BrilliantSkies.Common.StatusChecking;

namespace FtdModApi
{
    /// <summary>
    /// Adds a mod's own warnings and errors to the game's Problems tab (vehicle info screen, V). Picking one takes the player to the
    /// block, like the game's own. Nothing is saved with the craft. Feature id: <see cref="Features.BuildProblems"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// BuildProblems.AddCheck("MyMod", p =>
    /// {
    ///     foreach (var drive in MyDrivesOn(p.Craft))
    ///         if (!drive.HasFuel) p.Warning(drive, "This drive has no fuel tank connected.");
    /// });
    /// </code>
    /// </example>
    public static class BuildProblems
    {
        private sealed class CheckList : CallbackList<BuildProblemReport>
        {
            public CheckList() : base(Features.BuildProblems)
            {
            }

            public Registration Add(string modId, Action<BuildProblemReport> check, string name) => AddEntry(modId, check, 0, name);

            public void Run(BuildProblemReport report) => Invoke(report);
        }

        private static readonly CheckList _checks = new CheckList();
        private static readonly object _gate = new object();
        private static readonly ConditionalWeakTable<MainConstruct, CraftChecker> _checkers = new ConditionalWeakTable<MainConstruct, CraftChecker>();
        private static bool _started;

        /// <summary>
        /// Adds a check. It runs about once a second for a craft a player is building on (or whose Problems tab is open), on a worker
        /// thread: read the craft, don't change it, and don't touch Unity objects. A check that throws 5 times is switched off.
        /// </summary>
        public static Registration AddCheck(string modId, Action<BuildProblemReport> check, string name = null)
        {
            var registration = _checks.Add(modId, check, name);
            Start();
            return registration;
        }

        // The game takes any ICheckState, so this needs no patch of its own: one checker per craft, added when it spawns.
        private static void Start()
        {
            lock (_gate)
            {
                if (_started) return;
                _started = true;
            }
            Events.Constructs.Spawned.Subscribe(FtdApi.ModId, e => Attach(e.Construct), EventPriority.Lowest, name: "problem checks");
            try
            {
                lock (StaticConstructablesManager.LOCK)
                    foreach (var c in StaticConstructablesManager.Constructables) Attach(c);
            }
            catch (Exception e)
            {
                FtdApi.Log.Verbose(() => "No craft to add problem checks to yet: " + e.Message);
            }
        }

        private static void Attach(MainConstruct craft)
        {
            if (craft is null || craft.Destroyed) return;
            lock (_gate)
            {
                if (_checkers.TryGetValue(craft, out _)) return;
                var checker = new CraftChecker(craft);
                _checkers.Add(craft, checker);
                craft.PartStatusRestricted.RegisterCheckableBlock(checker);
            }
            FtdApi.Log.VerboseOnce("build-problems", () => "Problem checks added to a craft for the first time.");
        }

        private sealed class CraftChecker : ICheckState
        {
            private readonly MainConstruct _craft;
            private HashSet<Block> _flagged = new HashSet<Block>();

            public CraftChecker(MainConstruct craft)
            {
                _craft = craft;
            }

            // Worker thread. The game has no try/catch here: an exception would stop every check on the craft.
            public void CheckStatus(IStatusUpdate updater)
            {
                try
                {
                    var now = new HashSet<Block>();
                    if (updater.IsBuildMode && !_checks.IsEmpty && !_craft.Destroyed) _checks.Run(new BuildProblemReport(_craft, updater, now));
                    // Blocks the game never checks itself (armour, ...) keep their mark until someone clears it.
                    foreach (var b in _flagged)
                        if (b != null && !now.Contains(b)) updater.FlagOkay(b);
                    _flagged = now;
                }
                catch (Exception e)
                {
                    FtdApi.Log.ErrorOnce("build-problems-failed", "Running the mod problem checks failed.", e);
                }
            }
        }
    }

    /// <summary>One run of the problem checks on a craft. Valid only while the check runs.</summary>
    public sealed class BuildProblemReport
    {
        private readonly IStatusUpdate _updater;
        private readonly HashSet<Block> _flagged;

        internal BuildProblemReport(MainConstruct craft, IStatusUpdate updater, HashSet<Block> flagged)
        {
            Craft = craft;
            _updater = updater;
            _flagged = flagged;
        }

        /// <summary>The craft being checked, with everything on it. Game object: read only.</summary>
        public MainConstruct Craft { get; }

        /// <summary>Lists a warning for a block ("works, but ...").</summary>
        public void Warning(Block block, string text)
        {
            if (block == null || string.IsNullOrEmpty(text)) return;
            _flagged.Add(block);
            _updater.FlagWarning(block, text);
        }

        /// <summary>Lists an error for a block ("doesn't work because ...").</summary>
        public void Error(Block block, string text)
        {
            if (block == null || string.IsNullOrEmpty(text)) return;
            _flagged.Add(block);
            _updater.FlagError(block, text);
        }
    }
}
