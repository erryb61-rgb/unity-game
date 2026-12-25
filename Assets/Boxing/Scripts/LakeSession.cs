using System;
using System.Collections.Generic;

namespace FujiBoxing
{
    public enum LakePhase { Ready, Countdown, Playing, Paused, Results }
    public enum BallKind { Red, Blue, Green }

    /// <summary>A logical target. Spawned includes its non-interactive preview.</summary>
    public sealed class LakeBall
    {
        public int Id;
        public int Slot;
        public BallKind Kind;
        public float SpawnTime;
        public float ActiveAt;
        public float ExpiresAt;
        public bool Spawned;
        public bool Active;
        public bool Resolved;
        public bool Touched;
    }

    /// <summary>
    /// Deterministic first-level rules. All timers use the frozen session clock.
    /// The presentation/input layer supplies swept outside-to-inside contacts;
    /// this class owns eligibility, deduplication, scoring and target lifetime.
    /// </summary>
    public sealed class LakeSession
    {
        public const float Duration = 60f;
        public const float CountdownDuration = 3f;
        public const float PreviewDuration = .35f;
        public const float TargetDuration = 2.4f;
        public const int SingleCount = 20;
        public const int GreenCount = 8;

        public LakePhase Phase { get; private set; }
        public float Time { get; private set; }
        public float CountdownRemaining { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public int GreenErrors { get; private set; }
        public int GreenAvoided { get; private set; }
        public int Stars { get; private set; }
        public float PunchThreshold = .6f;

        public readonly List<LakeBall> Balls = new List<LakeBall>();
        public event Action<LakeBall> Spawned;
        // Reasons: hit, miss, green-error, avoided. A green error is a contact
        // event, not a lifetime end: its Resolved flag remains false until expiry.
        public event Action<LakeBall, string> Resolved;
        public event Action PhaseChanged;

        private enum BoundaryKind { Spawn, Activate, Expire }
        private struct Boundary
        {
            public float Time;
            public LakeBall Ball;
            public BoundaryKind Kind;
        }
        private readonly List<Boundary> timeline = new List<Boundary>();
        private int nextBoundary;
        private LakePhase resumePhase;

        public LakeSession() { Reset(); }

        public void Reset()
        {
            Time = 0f;
            CountdownRemaining = CountdownDuration;
            Score = Combo = Hits = Misses = GreenErrors = GreenAvoided = Stars = 0;
            nextBoundary = 0;
            Balls.Clear();
            timeline.Clear();
            for (int slot = 0; slot < SingleCount; slot++)
                AddBall(slot, slot, slot % 2 == 0 ? BallKind.Red : BallKind.Blue);
            int[] greenSlots = { 2, 4, 6, 8, 11, 13, 16, 18 };
            for (int i = 0; i < greenSlots.Length; i++)
                AddBall(SingleCount + i, greenSlots[i], BallKind.Green);
            timeline.Sort((a, b) =>
            {
                int c = a.Time.CompareTo(b.Time);
                if (c != 0) return c;
                c = a.Kind.CompareTo(b.Kind);
                return c != 0 ? c : a.Ball.Id.CompareTo(b.Ball.Id);
            });
            Phase = LakePhase.Ready;
            resumePhase = LakePhase.Ready;
            PhaseChanged?.Invoke();
        }

        private void AddBall(int id, int slot, BallKind kind)
        {
            float at = slot * 3f;
            var ball = new LakeBall
            {
                Id = id, Slot = slot, Kind = kind, SpawnTime = at,
                ActiveAt = at + PreviewDuration,
                ExpiresAt = at + PreviewDuration + TargetDuration
            };
            Balls.Add(ball);
            timeline.Add(new Boundary { Time = ball.SpawnTime, Ball = ball, Kind = BoundaryKind.Spawn });
            timeline.Add(new Boundary { Time = ball.ActiveAt, Ball = ball, Kind = BoundaryKind.Activate });
            timeline.Add(new Boundary { Time = ball.ExpiresAt, Ball = ball, Kind = BoundaryKind.Expire });
        }

        public void Start()
        {
            Reset();
            SetPhase(LakePhase.Countdown);
        }

        public void Pause()
        {
            if (Phase != LakePhase.Playing && Phase != LakePhase.Countdown) return;
            resumePhase = Phase;
            SetPhase(LakePhase.Paused);
        }

        public void Resume()
        {
            if (Phase == LakePhase.Paused) SetPhase(resumePhase);
        }

        public void Tick(float dt)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
                throw new ArgumentOutOfRangeException(nameof(dt), "Use a finite non-negative delta.");
            if (Phase == LakePhase.Countdown)
            {
                if (dt < CountdownRemaining)
                {
                    CountdownRemaining -= dt;
                    return;
                }
                dt -= CountdownRemaining;
                CountdownRemaining = 0f;
                SetPhase(LakePhase.Playing);
            }
            if (Phase != LakePhase.Playing) return;

            float until = Math.Min(Duration, Time + dt);
            // Processing chronological boundaries preserves every spawn and end
            // even when a frame spans an entire target window.
            while (nextBoundary < timeline.Count && timeline[nextBoundary].Time <= until)
            {
                Boundary boundary = timeline[nextBoundary++];
                Time = boundary.Time;
                LakeBall ball = boundary.Ball;
                if (boundary.Kind == BoundaryKind.Spawn)
                {
                    ball.Spawned = true;
                    Spawned?.Invoke(ball);
                    if (Phase != LakePhase.Playing) return;
                }
                else if (boundary.Kind == BoundaryKind.Activate)
                {
                    if (!ball.Resolved) ball.Active = true;
                }
                else if (!ball.Resolved)
                {
                    ball.Active = false;
                    ball.Resolved = true;
                    if (ball.Kind == BallKind.Green)
                    {
                        if (!ball.Touched)
                        {
                            GreenAvoided++;
                            Score += 10;
                            Resolved?.Invoke(ball, "avoided");
                        }
                    }
                    else
                    {
                        Misses++;
                        Combo = 0;
                        Resolved?.Invoke(ball, "miss");
                    }
                }
            }
            Time = until;
            if (Time >= Duration)
            {
                Stars = EvaluateStars(Hits, GreenErrors);
                SetPhase(LakePhase.Results);
            }
        }

        public bool Hit(int id, float speed)
        {
            if (Phase != LakePhase.Playing || float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0f)
                return false;
            LakeBall ball = Balls.Find(b => b.Id == id);
            if (ball == null || !ball.Active || ball.Resolved || Time < ball.ActiveAt || Time >= ball.ExpiresAt)
                return false;
            if (ball.Kind == BallKind.Green)
            {
                if (ball.Touched) return false;
                ball.Touched = true;
                GreenErrors++;
                Combo = 0;
                Score = Math.Max(0, Score - 50);
                Resolved?.Invoke(ball, "green-error");
                return true;
            }
            if (speed < Math.Max(0f, PunchThreshold)) return false;
            ball.Touched = true;
            ball.Active = false;
            ball.Resolved = true;
            Hits++;
            Combo++;
            float multiplier = 1f + Math.Min(.5f, (Combo / 10) * .1f);
            Score += (int)Math.Round(100f * multiplier, MidpointRounding.AwayFromZero);
            Resolved?.Invoke(ball, "hit");
            return true;
        }

        public static int EvaluateStars(int hits, int greenErrors)
        {
            if (hits >= 20 && greenErrors == 0) return 3;
            if (hits >= 18 && greenErrors <= 1) return 2;
            if (hits >= 16 && greenErrors <= 2) return 1;
            return 0;
        }

        private void SetPhase(LakePhase value)
        {
            if (Phase == value) return;
            Phase = value;
            PhaseChanged?.Invoke();
        }
    }
}
