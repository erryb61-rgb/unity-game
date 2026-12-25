using System;
using System.Collections.Generic;

namespace FujiBoxing
{
    /// <summary>Deterministic rule checks; no headset or engine-frame assumptions.</summary>
    public static class LakeRulesVerification
    {
        public static int AssertionCount { get; private set; }
        public static string[] CaseNames { get; private set; }
        private static readonly List<string> cases = new List<string>();

        public static string Run()
        {
            AssertionCount = 0;
            cases.Clear();
            ScheduleAndWindows();
            CountdownPauseAndRetry();
            ContactsAndDeduplication();
            GreenLifetimeAndFloor();
            PerfectRound();
            StarsAndFailure();
            LargeDeltaPreservesEvents();
            CaseNames = cases.ToArray();
            return "Lake rules: " + cases.Count + " cases, " + AssertionCount + " assertions passed.";
        }

        private static void Check(bool condition, string message)
        {
            AssertionCount++;
            if (!condition) throw new InvalidOperationException("Lake rule verification: " + message);
        }

        private static bool Near(float a, float b) { return Math.Abs(a - b) < .0001f; }
        private static LakeSession Playing()
        {
            var s = new LakeSession();
            s.Start();
            s.Tick(3f);
            return s;
        }

        private static void ScheduleAndWindows()
        {
            var s = new LakeSession();
            var ids = new HashSet<int>();
            int singles = 0, green = 0;
            foreach (LakeBall b in s.Balls)
            {
                Check(ids.Add(b.Id), "duplicate target ID");
                Check(Near(b.SpawnTime, b.Slot * 3f), "slot time");
                Check(Near(b.ActiveAt - b.SpawnTime, .35f), "preview duration");
                Check(Near(b.ExpiresAt - b.ActiveAt, 2.4f), "active duration");
                Check(b.ExpiresAt <= 60f, "target overruns level");
                Check(!b.Spawned && !b.Active && !b.Resolved, "reset target flags");
                if (b.Kind == BallKind.Green) green++; else singles++;
            }
            Check(s.Balls.Count == 28 && singles == 20 && green == 8, "planned target counts");
            Check(Near(s.Balls.Find(b => b.Id == 19).ExpiresAt, 59.75f), "last full target window");
            cases.Add("28 unique targets and complete windows");
        }

        private static void CountdownPauseAndRetry()
        {
            var s = new LakeSession();
            int spawns = 0, phaseChanges = 0;
            s.Spawned += b => spawns++;
            s.PhaseChanged += () => phaseChanges++;
            s.Start();
            s.Tick(1f);
            s.Pause();
            s.Tick(100f);
            Check(s.Phase == LakePhase.Paused && Near(s.CountdownRemaining, 2f), "paused countdown advances");
            Check(Near(s.Time, 0) && spawns == 0, "countdown spawned a target");
            s.Resume();
            s.Tick(2f);
            Check(s.Phase == LakePhase.Playing && spawns == 1, "countdown transition/spawn");
            s.Tick(.5f);
            s.Pause();
            Check(!s.Hit(0, 1f), "paused input accepted");
            s.Tick(100f);
            Check(Near(s.Time, .5f) && s.Misses == 0, "paused game advances");
            s.Resume();
            Check(s.Hit(0, 1f), "resume lost active target");
            s.Start();
            Check(s.Score == 0 && s.Hits == 0 && s.Combo == 0 && s.Stars == 0, "retry did not clear statistics");
            Check(s.Phase == LakePhase.Countdown && Near(s.Time, 0f), "retry phase/time");
            Check(phaseChanges >= 7, "phase events missing");
            cases.Add("countdown, pause, resume and clean retry");
        }

        private static void ContactsAndDeduplication()
        {
            var s = Playing();
            int hits = 0;
            s.Resolved += (b, reason) => { if (reason == "hit") hits++; };
            Check(!s.Hit(0, 5f), "preview was hittable");
            s.Tick(.35f);
            Check(s.Balls[0].Active, "target not active at boundary");
            Check(!s.Hit(0, .59f), "slow touch eliminated single");
            Check(!s.Hit(0, float.NaN), "invalid speed accepted");
            Check(s.Hit(0, .6f), "threshold speed rejected");
            Check(!s.Hit(0, 2f) && !s.Hit(0, 0f), "duplicate single counted");
            Check(s.Hits == 1 && s.Score == 100 && hits == 1, "single event/score mismatch");
            Check(!s.Hit(999, 1f), "unknown ID accepted");
            s.Tick(2.65f);
            Check(s.Misses == 0, "hit counted as later miss");
            s.Tick(2.75f);
            Check(!s.Hit(1, 1f) && s.Misses == 1, "expiry boundary accepted input");
            cases.Add("preview, threshold, expiry and duplicate protection");
        }

        private static void GreenLifetimeAndFloor()
        {
            var s = Playing();
            s.Tick(6.35f);
            LakeBall green = s.Balls.Find(b => b.Kind == BallKind.Green && b.Slot == 2);
            int errors = 0, avoided = 0;
            s.Resolved += (b, reason) =>
            {
                if (b.Id != green.Id) return;
                if (reason == "green-error") errors++;
                if (reason == "avoided") avoided++;
            };
            Check(s.Hit(green.Id, 0f), "slow green touch not counted");
            Check(!s.Hit(green.Id, 2f) && !s.Hit(green.Id, 0f), "double-hand green duplicated");
            Check(s.Score == 0 && s.Combo == 0 && s.GreenErrors == 1 && errors == 1, "green penalty floor/event");
            Check(green.Touched && green.Active && !green.Resolved, "green error ended lifetime");
            s.Tick(2.4f);
            Check(green.Resolved && !green.Active, "touched green did not expire");
            Check(avoided == 0 && s.GreenAvoided == 0, "touched green rewarded");
            s.Tick(6f);
            Check(s.GreenAvoided == 1, "clean next green not rewarded");
            cases.Add("green any-speed contact, one error, lifetime and avoidance");
        }

        private static LakeSession PlayRound(int hitCount, int greenErrorCount)
        {
            var s = Playing();
            int greensTouched = 0;
            for (int slot = 0; slot < 20; slot++)
            {
                s.Tick(slot * 3f + .5f - s.Time);
                LakeBall green = s.Balls.Find(b => b.Kind == BallKind.Green && b.Slot == slot);
                if (green != null && greensTouched < greenErrorCount)
                {
                    Check(s.Hit(green.Id, 0f), "planned green error rejected");
                    greensTouched++;
                }
                if (slot < hitCount) Check(s.Hit(slot, 1f), "planned single rejected");
            }
            s.Tick(60f - s.Time);
            return s;
        }

        private static void PerfectRound()
        {
            LakeSession s = PlayRound(20, 0);
            Check(s.Phase == LakePhase.Results && Near(s.Time, 60f), "round did not finish at 60");
            Check(s.Hits == 20 && s.Misses == 0 && s.GreenAvoided == 8 && s.GreenErrors == 0, "perfect counts");
            Check(s.Combo == 20 && s.Score == 2200 && s.Stars == 3, "combo thresholds/perfect score/stars");
            foreach (LakeBall b in s.Balls) Check(b.Spawned && b.Resolved && !b.Active, "unfinished target at results");
            Check(!s.Hit(19, 1f), "result screen accepted input");
            s.Tick(10f);
            Check(s.Score == 2200 && Near(s.Time, 60), "results timer or score advanced");
            cases.Add("full 60-second perfect round and multiplier boundaries");
        }

        private static void StarsAndFailure()
        {
            LakeSession one = PlayRound(16, 2);
            LakeSession two = PlayRound(18, 1);
            LakeSession failedHits = PlayRound(15, 0);
            LakeSession failedGreen = PlayRound(20, 3);
            Check(one.Stars == 1 && one.Misses == 4 && one.GreenErrors == 2, "one-star condition");
            Check(two.Stars == 2 && two.Misses == 2 && two.GreenErrors == 1, "two-star condition");
            Check(failedHits.Stars == 0, "insufficient hits passed");
            Check(failedGreen.Stars == 0, "score bypassed green limit");
            Check(LakeSession.EvaluateStars(18, 2) == 1, "higher-star containment");
            one.Reset();
            Check(one.Phase == LakePhase.Ready && one.Score == 0 && one.GreenErrors == 0, "Reset did not restore Ready");
            cases.Add("one/two/three-star containment, failures and reset");
        }

        private static void LargeDeltaPreservesEvents()
        {
            var s = new LakeSession();
            int spawns = 0, misses = 0, avoided = 0;
            s.Spawned += b => spawns++;
            s.Resolved += (b, reason) => { if (reason == "miss") misses++; if (reason == "avoided") avoided++; };
            s.Start();
            s.Tick(100f);
            Check(spawns == 28 && misses == 20 && avoided == 8, "large frame lost schedule events");
            Check(s.Phase == LakePhase.Results && s.Stars == 0 && s.Score == 80, "large-frame final state");
            s.Reset();
            s.Start();
            s.Tick(3.5f);
            Check(Near(s.Time, .5f) && s.Hit(0, 1f), "countdown overflow delta lost");
            cases.Add("large-frame event ordering and countdown carry-over");
        }
    }
}
