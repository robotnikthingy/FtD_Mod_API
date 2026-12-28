using System;
using System.Collections.Generic;
using FtdModApi;
using UnityEngine;

namespace FtdModApiTest
{
    /// <summary>What a scenario waits for before its next step. Times are game seconds (they stop while the game is paused).</summary>
    internal sealed class Wait
    {
        internal Func<bool> Done;
        internal float Seconds;
        internal string What;
        internal bool FailOnTimeout;

        /// <summary>The next frame.</summary>
        internal static Wait Frame => new Wait();

        /// <summary>A fixed time.</summary>
        internal static Wait For(float seconds) => new Wait { Seconds = seconds };

        /// <summary>Until the condition holds; the scenario fails if it doesn't within the time.</summary>
        internal static Wait Until(Func<bool> done, float timeout, string what) => new Wait { Done = done, Seconds = timeout, What = what, FailOnTimeout = true };

        /// <summary>Until the condition holds or the time is up, whichever is first (no failure).</summary>
        internal static Wait UpTo(Func<bool> done, float seconds) => new Wait { Done = done, Seconds = seconds };
    }

    /// <summary>One automated check in game: a name, what it shows, and its steps.</summary>
    internal sealed class Scenario
    {
        internal string Name;
        internal string Covers;
        internal Func<ScenarioRun, IEnumerable<Wait>> Steps;
    }

    /// <summary>What a running scenario can use, and what it leaves behind for clean-up.</summary>
    internal sealed class ScenarioRun
    {
        internal readonly List<MainConstruct> Spawned = new List<MainConstruct>();

        /// <summary>The forces of the craft it spawned: a piece that splits off one of them stays in its force.</summary>
        internal readonly HashSet<object> Forces = new HashSet<object>();

        /// <summary>The report group for the scenario's parts, and the parts that failed.</summary>
        internal string SubGroup = ScenarioRunner.Group;
        internal readonly List<string> Failures = new List<string>();

        /// <summary>The PASS line's detail.</summary>
        internal string Detail;

        /// <summary>Extra lines for the report and the log (what was seen on the way).</summary>
        internal readonly List<string> Notes = new List<string>();

        internal void Note(string text)
        {
            Notes.Add(text);
            Plugin.Log.Info("Scenario: " + text);
        }
    }

    /// <summary>Ends a scenario that can't run here (no open sea, no land): reported as skipped, not failed.</summary>
    internal sealed class ScenarioSkipped : Exception
    {
        public ScenarioSkipped(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Runs the scenarios one after another, a step per frame, on the main thread. Each scenario's craft are removed when it
    /// ends, also when it fails or the player stops the run. Nothing is saved.
    /// </summary>
    internal static class ScenarioRunner
    {
        internal const string Group = "Scenarios (Ctrl+Shift+R in the designer)";

        private static List<Scenario> _queue;
        private static int _index;
        private static ScenarioRun _run;
        private static IEnumerator<Wait> _steps;
        private static Wait _wait;
        private static float _waitStarted;
        private static int _passed, _failed;
        private static object _designer;
        private static float _lastAdopt;

        // The test craft, readable from any thread (the AI's target choice runs on the detection thread). Copy on write.
        private static volatile HashSet<MainConstruct> _testCraft = new HashSet<MainConstruct>();

        internal static bool IsRunning => _queue != null;

        /// <summary>True for a craft the running scenario spawned (or a piece of one). Any thread.</summary>
        internal static bool IsTestCraft(object craft) => craft is MainConstruct mc && _testCraft.Contains(mc);

        /// <summary>Main thread: the running scenario's craft changed.</summary>
        internal static void TestCraftChanged(IEnumerable<MainConstruct> craft) => _testCraft = new HashSet<MainConstruct>(craft);

        /// <summary>Starts the scenarios, or stops them if they are running.</summary>
        internal static void Toggle(List<Scenario> scenarios)
        {
            if (IsRunning)
            {
                Finish("stopped by the player");
                return;
            }
            _queue = scenarios;
            _designer = BrilliantSkies.Ftd.Planets.Instances.InstanceSpecification.i;
            _index = -1;
            _passed = _failed = 0;
            Plugin.Log.Hud($"FtdModApi test: running {scenarios.Count} scenario(s). Press the key again to stop. Don't build meanwhile.");
            NextScenario();
        }

        private static float Now => BrilliantSkies.Core.Timing.GameTimer.Instance.TimeCache;

        /// <summary>Called every frame (main thread).</summary>
        internal static void Tick()
        {
            if (!IsRunning) return;
            if (!ScenarioGame.StillInDesigner() || !ReferenceEquals(_designer, BrilliantSkies.Ftd.Planets.Instances.InstanceSpecification.i))
            {
                Finish("stopped: the game left the single-player designer, or loaded it again", removeCraft: false);
                return;
            }
            if (GameSpeedManager.Instance.IsPaused) return;
            if (_run != null && Now - _lastAdopt > 1f)
            {
                _lastAdopt = Now;
                ScenarioGame.AdoptPieces(_run); // pieces that split off a test craft: no autosave, removed with it
            }
            try
            {
                if (_wait != null)
                {
                    float waited = Now - _waitStarted;
                    bool done = _wait.Done != null && SafeDone(_wait.Done);
                    if (!done && waited < _wait.Seconds) return;
                    if (!done && _wait.FailOnTimeout)
                    {
                        EndScenario(false, $"waited {_wait.Seconds:0} s for {_wait.What}");
                        return;
                    }
                    _wait = null;
                }
                if (!_steps.MoveNext())
                {
                    EndScenario(true, _run.Detail ?? "done");
                    return;
                }
                _wait = _steps.Current ?? Wait.Frame;
                _waitStarted = Now;
            }
            catch (ScenarioSkipped e)
            {
                EndScenario(null, e.Message);
            }
            catch (CheckFailed e)
            {
                EndScenario(false, e.Message);
            }
            catch (Exception e)
            {
                EndScenario(false, e.GetType().Name + ": " + e.Message);
                Plugin.Log.Error("Scenario '" + Current?.Name + "' threw.", e);
            }
        }

        private static Scenario Current => _queue != null && _index >= 0 && _index < _queue.Count ? _queue[_index] : null;

        private static bool SafeDone(Func<bool> done)
        {
            try
            {
                return done();
            }
            catch
            {
                return false;
            }
        }

        private static void NextScenario()
        {
            _index++;
            if (_index >= _queue.Count)
            {
                Finish(null);
                return;
            }
            var s = _queue[_index];
            _run = new ScenarioRun();
            _wait = null;
            Plugin.Log.Info($"Scenario {_index + 1}/{_queue.Count}: {s.Name}");
            try
            {
                _steps = s.Steps(_run).GetEnumerator();
            }
            catch (Exception e)
            {
                _steps = null;
                EndScenario(false, e.GetType().Name + ": " + e.Message);
            }
        }

        // ok: true passed, false failed, null skipped.
        private static void EndScenario(bool? ok, string detail)
        {
            var s = Current;
            try
            {
                _steps?.Dispose(); // runs the scenario's finally blocks
            }
            catch (Exception e)
            {
                Plugin.Log.Warning("Scenario clean-up threw: " + e.Message);
            }
            _steps = null;
            _wait = null;
            ScenarioGame.RemoveAll(_run);
            if (s != null)
            {
                var notes = _run != null && _run.Notes.Count > 0 ? " (" + string.Join("; ", _run.Notes) + ")" : string.Empty;
                if (ok == null)
                {
                    Report.Info(Group, s.Name, "skipped: " + detail + notes);
                }
                else if (ok.Value)
                {
                    _passed++;
                    Report.Pass(Group, s.Name, detail + notes);
                }
                else
                {
                    _failed++;
                    Report.Fail(Group, s.Name, detail + notes);
                }
            }
            NextScenario();
        }

        // removeCraft false: the game has left the designer and cleared its craft itself. Then nothing is removed, because
        // what is in the world now (a campaign, say) is not the scenario's.
        private static void Finish(string why, bool removeCraft = true)
        {
            var s = Current;
            if (why != null && s != null && _steps != null)
            {
                try
                {
                    _steps.Dispose();
                }
                catch
                {
                    // the craft are removed below either way
                }
                Report.Info(Group, s.Name, "not finished: " + why);
            }
            if (removeCraft) ScenarioGame.RemoveAll(_run);
            _queue = null;
            _steps = null;
            _wait = null;
            _run = null;
            Report.Write(true);
            Plugin.Log.Hud($"FtdModApi test scenarios {(why ?? "finished")}: {_passed} passed, {_failed} failed. Report: Mods/FtdModApiTest/{Report.FileName}");
        }
    }
}
