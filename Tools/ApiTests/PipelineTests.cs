using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FtdModApi;

namespace FtdModApiTests
{
    /// <summary>How mods' modifiers and event handlers run: order, fault isolation, cancelling, threads.</summary>
    [TestGroup(2, "Modifier pipelines and events")]
    internal static class PipelineTests
    {
        private sealed class Ctx
        {
            public readonly List<string> Ran = new List<string>();
            public float Value;
        }

        private sealed class Ping : GameEvent
        {
            public readonly List<string> Seen = new List<string>();
        }

        private sealed class Stoppable : CancellableEvent
        {
            public readonly List<string> Seen = new List<string>();
        }

        [Test("Modifiers run by priority, then mod id, then the order they were added")]
        private static string Order()
        {
            var p = new ModifierPipeline<Ctx>("OfflineTests.Order");
            var regs = new List<Registration>
            {
                p.Add("ModB", c => c.Ran.Add("clamp"), Priority.Clamp, "clamp"),
                p.Add("ModB", c => c.Ran.Add("B-add-1"), Priority.Add),
                p.Add("ModA", c => c.Ran.Add("A-add"), Priority.Add),
                p.Add("ModB", c => c.Ran.Add("B-add-2"), Priority.Add),
                p.Add("ModB", c => c.Ran.Add("observe"), Priority.Observe),
                p.Add("ModB", c => c.Ran.Add("multiply"), Priority.Multiply),
                p.Add("ModB", c => c.Ran.Add("override"), Priority.Override)
            };
            var ctx = new Ctx();
            p.Run(ctx);
            Check.Equal("A-add > B-add-1 > B-add-2 > multiply > override > clamp > observe", string.Join(" > ", ctx.Ran), "the order");
            Check.Equal(7, p.Count, "Count");
            foreach (var r in regs) r.Dispose();
            regs[0].Dispose(); // twice is harmless
            Check.That(p.IsEmpty && !regs[0].IsActive, "modifiers are left after removing them all");
            var after = new Ctx();
            p.Run(after);
            Check.Equal(0, after.Ran.Count, "modifiers that ran after being removed");
            Check.Throws<ArgumentException>(() => p.Add("", c => { }), "a modifier without a mod id");
            Check.Throws<ArgumentNullException>(() => p.Add("ModA", null), "a missing modifier");
            return "the order does not depend on which mod loaded first";
        }

        [Test("A modifier that keeps failing is switched off; the others keep running")]
        private static string Failure()
        {
            var p = new ModifierPipeline<Ctx>("OfflineTests.Failure");
            int thrown = 0, ran = 0;
            p.Add("BadMod", c => { thrown++; throw new InvalidOperationException("expected test failure"); }, Priority.Add, "breaks");
            p.Add("GoodMod", c => ran++, Priority.Multiply, "works");
            int since = TestRunner.LogCount;
            int runs = ModifierPipeline<Ctx>.MaxFailures + 4;
            for (int i = 0; i < runs; i++) p.Run(new Ctx());
            Check.Equal(ModifierPipeline<Ctx>.MaxFailures, thrown, "times the failing modifier ran");
            Check.Equal(runs, ran, "times the healthy modifier ran");
            var log = TestRunner.LogSince(since);
            Check.Equal(1, log.Count(l => l.Contains("'breaks'") && l.Contains("will be switched off")), "first-failure log lines");
            Check.Equal(1, log.Count(l => l.Contains("'breaks'") && l.Contains("has been switched off")), "switched-off log lines");
            Check.That(log.All(l => l.StartsWith("Error: [BadMod]", StringComparison.Ordinal)), "a log line does not name the failing mod: " + string.Join(" | ", log));
            return $"switched off after {thrown} failures, with 2 log lines; the other ran {ran} times";
        }

        [Test("Pipelines can be run on 4 threads while mods add and remove modifiers")]
        private static string Threads()
        {
            var p = new ModifierPipeline<Ctx>("OfflineTests.Threads");
            p.Add("Steady", c => c.Value += 1f, Priority.Add);
            var stop = 0;
            Exception problem = null;
            var workers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                try
                {
                    while (Volatile.Read(ref stop) == 0)
                    {
                        var c = new Ctx();
                        p.Run(c);
                        if (c.Value < 1f) throw new InvalidOperationException("the steady modifier did not run");
                    }
                }
                catch (Exception e)
                {
                    problem = e;
                }
            })).ToArray();
            for (int i = 0; i < 3000; i++)
                using (p.Add("Churn" + (i % 7), c => c.Value *= 1f, Priority.Multiply)) { }
            Volatile.Write(ref stop, 1);
            Task.WaitAll(workers);
            Check.That(problem == null, "a worker failed: " + problem);
            Check.Equal(1, p.Count, "modifiers left");
            return "3000 adds and removes while 4 threads ran it";
        }

        [Test("Events reach handlers in priority order; one mod's handlers can be removed at once")]
        private static string EventOrder()
        {
            var channel = new EventChannel<Ping>("OfflineTests.Ping", EventSide.All, "test");
            channel.Subscribe("ModB", e => e.Seen.Add("B-high"), EventPriority.High);
            channel.Subscribe("ModB", e => e.Seen.Add("B-normal"));
            channel.Subscribe("ModA", e => e.Seen.Add("A-normal"));
            channel.Subscribe("ModA", e => e.Seen.Add("A-lowest"), EventPriority.Lowest);
            channel.Subscribe("ModA", e => e.Seen.Add("A-monitor"), EventPriority.Monitor);
            channel.Subscribe("ModC", e => throw new InvalidOperationException("expected test failure"), EventPriority.Normal, name: "throws");
            var ping = new Ping();
            channel.Raise(ping);
            Check.Equal("A-lowest > A-normal > B-normal > B-high > A-monitor", string.Join(" > ", ping.Seen), "the order (a throwing handler in between)");
            Check.That(!channel.IsCancellable && channel.HasSubscribers && channel.SubscriberCount == 6, "the channel's info");
            channel.UnsubscribeAll("ModA");
            var again = new Ping();
            channel.Raise(again);
            Check.Equal("B-normal > B-high", string.Join(" > ", again.Seen), "after removing ModA's handlers");
            return "lowest > normal (mod id order) > high > monitor";
        }

        [Test("Cancelling: later handlers skip a cancelled event unless they ask; Monitor handlers can't change it")]
        private static string Cancel()
        {
            var channel = new EventChannel<Stoppable>("OfflineTests.Stoppable", EventSide.Host, "test");
            channel.Subscribe("ModA", e => { e.Seen.Add("cancel"); e.Cancel(); }, EventPriority.Low);
            channel.Subscribe("ModA", e => e.Seen.Add("skipped"));
            channel.Subscribe("ModA", e => e.Seen.Add("sees it: " + e.IsCancelled), EventPriority.High, ignoreCancelled: false);
            channel.Subscribe("ModA", e => { e.Seen.Add("monitor"); e.IsCancelled = false; }, EventPriority.Monitor, ignoreCancelled: false);
            int since = TestRunner.LogCount;
            var evt = new Stoppable();
            channel.Raise(evt);
            Check.Equal("cancel > sees it: True > monitor", string.Join(" > ", evt.Seen), "who saw it");
            Check.That(evt.IsCancelled, "a Monitor handler un-cancelled the event");
            Check.That(Check.Logged(since, "Monitor-priority handler"), "the Monitor handler's attempt was not logged");
            Check.That(channel.IsCancellable, "IsCancellable");

            var plain = new Stoppable();
            new EventChannel<Stoppable>("OfflineTests.Stoppable2", EventSide.Host, "test").Raise(plain);
            Check.That(!plain.IsCancelled, "an event nobody cancelled is cancelled");
            return "the cancel stands; the skipped handler did not run";
        }

        [Test("Events raised on a worker thread wait for the main thread")]
        private static string MainThreadQueue()
        {
            var channel = new EventChannel<Ping>("OfflineTests.Queued", EventSide.All, "test");
            int mainId = Thread.CurrentThread.ManagedThreadId;
            var threads = new List<int>();
            channel.Subscribe("ModA", e => { lock (threads) threads.Add(Thread.CurrentThread.ManagedThreadId); });
            DrainMainThread(); // makes this thread the "main thread", like the game's first frame does
            Task.Run(() => { for (int i = 0; i < 50; i++) channel.RaiseOnMainThread(new Ping()); }).Wait();
            Check.Equal(0, threads.Count, "handlers that ran before the main thread's update");
            DrainMainThread();
            Check.Equal(50, threads.Count, "handlers run in the update");
            Check.That(threads.All(t => t == mainId), "a handler ran off the main thread");
            channel.RaiseOnMainThread(new Ping());
            Check.Equal(51, threads.Count, "raised on the main thread itself: run at once");
            return "50 events from a worker, all handled on the main thread";
        }

        // The API's per-frame update, which the game calls on its main thread.
        internal static void DrainMainThread()
        {
            var update = typeof(MainThread).GetMethod("OnUpdate", BindingFlags.Static | BindingFlags.NonPublic)
                         ?? throw new TestFailed("MainThread.OnUpdate was not found (renamed?)");
            update.Invoke(null, new object[] { null });
        }

        [Test("Mod-published pipelines and events (TunableSystem.CreatePipeline/CreateEvent) work")]
        private static string Published()
        {
            var system = Tunables.RegisterSystem("OfflineTests", "OfflinePublished", "Offline test system.");
            var hit = system.CreatePipeline<Ctx>("Hit");
            var said = system.CreateEvent<string>("Said");
            Check.Equal("OfflinePublished.Hit", hit.Id, "the pipeline's id");
            hit.Add("OtherMod", c => c.Value *= 3f);
            hit.Add("OtherMod", c => c.Value += 1f, Priority.Add);
            var c1 = new Ctx { Value = 2f };
            hit.Run(c1);
            Check.Near(9, c1.Value, 1e-6, "(2 + 1) x 3");
            string heard = null;
            said.Subscribe("OtherMod", s => heard = s);
            said.Raise("hello");
            Check.Equal("hello", heard, "the event's argument");
            Check.Throws<ArgumentException>(() => system.CreatePipeline<Ctx>("bad name"), "a pipeline name with a space");
            Check.That(system.Pipelines.Contains("OfflinePublished.Said (event)"), "the event is not listed with the system");
            return "adds run before multiplies; names are checked";
        }
    }
}
