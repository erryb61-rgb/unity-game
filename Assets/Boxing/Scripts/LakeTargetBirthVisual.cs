using UnityEngine;

namespace FujiBoxing
{
    /// <summary>
    /// A presentation-only envelope. The caller applies it to the visible shell,
    /// never the target anchor, and advances it using the frozen session delta.
    /// It owns no target eligibility, collision, timing window or score state.
    /// </summary>
    public sealed class LakeTargetBirthVisual : MonoBehaviour
    {
        public const float DurationSeconds = .15f;
        public const float StartScale = .60f;
        float elapsed;

        public float ElapsedSeconds { get { return elapsed; } }
        public bool IsAnimating { get { return elapsed < DurationSeconds; } }
        public float Progress { get { return Mathf.Clamp01(elapsed / DurationSeconds); } }

        /// <summary>Multiplier of the unchanged full-size target shell.</summary>
        public float ScaleFactor
        {
            get { return Mathf.Lerp(StartScale, 1f, Mathf.SmoothStep(0f, 1f, Progress)); }
        }

        /// <summary>Extra faint halo opacity: fades in, then leaves no residual glow.</summary>
        public float HaloAlpha
        {
            get { return IsAnimating ? .16f * Mathf.Sin(Progress * Mathf.PI) : 0f; }
        }

        public float HaloScaleFactor
        {
            get { return IsAnimating ? 1f + .18f * Mathf.Sin(Progress * Mathf.PI) : 1f; }
        }

        void OnEnable() { Begin(); }

        /// <summary>Call for both a newly created target and a pooled recolor/reuse.</summary>
        public void Begin() { elapsed = 0f; }

        /// <summary>
        /// Zero delta freezes the envelope during pause. No Update is used, so
        /// wall-clock time cannot finish the birth animation while the session is frozen.
        /// </summary>
        public void Advance(float simulationDelta)
        {
            if (float.IsNaN(simulationDelta) || simulationDelta <= 0f || !IsAnimating) return;
            elapsed = Mathf.Min(DurationSeconds, elapsed + simulationDelta);
        }
    }
}
