using System;
using System.Collections.Generic;
using System.Linq;
using FtdModApi;

namespace FtdModApiTests
{
    /// <summary>
    /// The rules behind Events.Walkers: when a foot counts as planted or lifted, and when a walker counts as falling. The game
    /// calls these from its physics; here they are driven step by step.
    /// </summary>
    [TestGroup(5, "Walker tracking")]
    internal static class WalkerTests
    {
        [Test("A step: planted, then lifted once the game's step is over")]
        private static string Step()
        {
            var foot = new FootTracker();
            Check.That(foot.Clamped(1.0), "the first clamp was not reported as planted");
            Check.Equal(FootTracker.Report.Down, foot.Reported, "after planting");
            Check.That(foot.Unclamping(), "letting go did not ask for a decision");
            Check.Equal(FootTracker.Report.Down, foot.Reported, "while the lift is undecided");
            Check.That(foot.DecideLift(), "the lift was not reported");
            Check.Equal(FootTracker.Report.Up, foot.Reported, "after lifting");
            Check.That(!foot.DecideLift(), "a second decision reported a second lift");
            Check.That(foot.Clamped(2.0), "the next step was not reported");
            return "planted, lifted, planted";
        }

        [Test("Letting go and taking hold again before the lift is decided counts as staying down")]
        private static string Flicker()
        {
            var foot = new FootTracker();
            foot.Clamped(1.0);
            Check.That(foot.Unclamping(), "letting go");
            Check.That(!foot.Clamped(1.01), "taking hold again was reported as a new step");
            Check.That(!foot.DecideLift(), "a lift was reported for a foot that took hold again");
            Check.Equal(FootTracker.Report.Down, foot.Reported, "the foot");
            Check.That(!foot.Clamped(1.5), "clamping again while down (an ACB does that) was reported");
            return "no events for a foot that never really left the ground";
        }

        [Test("A new step within 0.2 s of the last is left out, and so is its lift")]
        private static string TooSoon()
        {
            var foot = new FootTracker();
            foot.Clamped(1.0);
            foot.Unclamping();
            foot.DecideLift();
            Check.That(!foot.Clamped(1.0 + FootTracker.MinStepInterval * 0.5), "a step 0.1 s after the last was reported");
            Check.Equal(FootTracker.Report.Up, foot.Reported, "the foot after the left-out step");
            Check.That(!foot.Unclamping(), "the left-out step's lift asked for a decision");
            Check.That(foot.Clamped(1.0 + FootTracker.MinStepInterval * 2), "a step 0.4 s after the last was not reported");
            Check.Equal(0.2, FootTracker.MinStepInterval, "the interval");
            return "the left-out step and its lift are both quiet";
        }

        [Test("A foot that was already down when watching began reports its lift")]
        private static string StartedDown()
        {
            var foot = new FootTracker();
            Check.Equal(FootTracker.Report.Unknown, foot.Reported, "a new foot");
            Check.That(foot.Unclamping() && foot.DecideLift(), "the lift of a foot that was down before was not reported");
            Check.That(foot.Clamped(5.0), "its next step was not reported");

            // Already down, lets go and takes hold again at once: it never left the ground, so nothing at all is reported.
            var steady = new FootTracker();
            Check.That(steady.Unclamping(), "letting go");
            Check.That(!steady.Clamped(1.0), "taking hold again was reported as a step");
            Check.That(!steady.DecideLift(), "a lift was reported for a foot that took hold again");
            return "lifted, then planted; a flicker reports nothing";
        }

        [Test("Planted and lifted always take turns (20,000 random game steps)")]
        private static string Alternate()
        {
            var random = new Random(444);
            int planted = 0, lifted = 0;
            for (int foot = 0; foot < 20; foot++)
            {
                var tracker = new FootTracker();
                bool clamped = random.Next(2) == 0; // the foot may already be down when the hook goes in
                var pending = new Queue<int>();       // lift decisions waiting for the main thread
                var events = new List<char>();
                double now = random.NextDouble() * 10;
                for (int step = 0; step < 1000; step++)
                {
                    now += random.NextDouble() * 0.15;
                    switch (random.Next(4))
                    {
                        case 0:
                        case 1:
                            // the game clamps when the foot touches; Clamp_Postfix only runs when the clamp took hold
                            if (!clamped)
                            {
                                clamped = true;
                                if (tracker.Clamped(now)) events.Add('P');
                            }
                            else if (tracker.Clamped(now)) events.Add('P'); // clamping while down: must stay quiet
                            break;
                        case 2:
                            if (clamped)
                            {
                                if (tracker.Unclamping()) pending.Enqueue(step);
                                clamped = false;
                            }
                            break;
                        default:
                            while (pending.Count > 0 && random.Next(3) > 0)
                            {
                                pending.Dequeue();
                                if (tracker.DecideLift()) events.Add('L');
                            }
                            break;
                    }
                }
                for (int i = 1; i < events.Count; i++)
                    Check.That(events[i] != events[i - 1], $"foot {foot}: two {(events[i] == 'P' ? "plants" : "lifts")} in a row at event {i}: {new string(events.Skip(Math.Max(0, i - 6)).Take(8).ToArray())}");
                planted += events.Count(e => e == 'P');
                lifted += events.Count(e => e == 'L');
            }
            Check.That(planted > 500 && lifted > 500, $"too few events to mean anything ({planted} plants, {lifted} lifts)");
            return $"{planted} plants and {lifted} lifts, never two of a kind in a row";
        }

        [Test("Balance: a fall counts after 0.3 s, a wobble does not, and a pause changes nothing")]
        private static string Balance()
        {
            var b = new BalanceTracker();
            const float dt = 0.02f; // the game's physics step at 50 Hz
            int steps = 0;
            while (steps < 100 && b.Step(true, dt) == BalanceTracker.Change.None) steps++;
            float fellAfter = (steps + 1) * dt;
            Check.That(fellAfter >= 0.299f && fellAfter <= 0.321f, $"the fall counted after {fellAfter:0.00} s");
            Check.That(b.ReportedLost, "the walker is not reported as fallen");

            for (int i = 0; i < 10; i++) Check.Equal(BalanceTracker.Change.None, b.Step(false, dt), "standing for 0.2 s");
            Check.Equal(BalanceTracker.Change.None, b.Step(true, dt), "falling again resets the wait");
            for (int i = 0; i < 12; i++) Check.Equal(BalanceTracker.Change.None, b.Step(false, dt), "standing for 0.24 s after a reset");
            Check.Equal(BalanceTracker.Change.None, b.Step(false, 0f), "a paused step");
            Check.Equal(BalanceTracker.Change.None, b.Step(false, float.NaN), "a step without time");
            var change = BalanceTracker.Change.None;
            for (int i = 0; i < 10 && change == BalanceTracker.Change.None; i++) change = b.Step(false, dt);
            Check.Equal(BalanceTracker.Change.Regained, change, "standing again for 0.3 s");
            Check.That(!b.ReportedLost, "the walker is still reported as fallen");
            Check.Equal(BalanceTracker.Change.None, b.Step(false, 10f), "standing, long step");
            Check.Equal(BalanceTracker.Change.Lost, b.Step(true, 0.5f), "one step longer than 0.3 s");
            return $"a fall counted after {fellAfter:0.00} s of falling";
        }
    }
}
