using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace FujiBoxing
{
    /// <summary>
    /// Opt-in standalone benchmark. It never runs in ordinary play or in the
    /// Editor image capture. Frames are drawn by the normal Player camera.
    /// </summary>
    public sealed class LakeV51PerformanceProbe : MonoBehaviour
    {
        const double WarmupSeconds = 2, BaselineSeconds = 2, EffectsSeconds = 3;
        readonly List<double> baselineFrames = new List<double>();
        readonly List<double> effectFrames = new List<double>();
        readonly List<string> errors = new List<string>();
        LakesideGame game;
        LakeContactArt art;
        LakeV51RenderCounter renderCounter;
        int baselineRenderStart, effectRenderStart, baselineRenderedFrames, effectRenderedFrames;
        string reportPath;
        string elementCase="Mixed";
        const double ReferenceV5Fps=201.78882127224476;
        int stage, burstGroups, initialRenderers, initialTransforms, initialLights, initialPoolRenderers;
        int observedMaxShards, observedMaxLightPoints, observedMaxTrails, observedMaxCores, observedMaxRings, observedMaxElements, observedMaxActiveSlots;
        int observedGold,observedElemental,observedHoly;
        double startedAt, phaseStartedAt, previousFrameAt, nextBurstAt, baselineElapsed, effectsElapsed;
        bool registered, finished;

        [Serializable]
        sealed class FrameStatistics
        {
            public int sampledFrames, renderedCameraFrames;
            public double measuredSeconds, meanFps, medianFrameMs, p95FrameMs, p99FrameMs, worstFrameMs;
        }

        [Serializable]
        sealed class ProbeReport
        {
            public string measurement = "Wall-clock spacing between normal standalone Player Update frames. No fixed capture clock, offscreen manual rendering, GPU timestamps or headset latency measurement.";
            public string scope = "Saved scene and resting gloves remain visible. The Ready session is held identical in both phases; the second phase repeatedly presents three simultaneous combo-10 particle bursts using the same production Play path. No formal score, combo, spawn timeline or judgment is assigned. This isolates the contact-particle cost; it is not a gameplay or VIVE acceptance test.";
            public string utc, unityVersion, graphicsDevice, graphicsApi, reportPath, elementCase;
            public double referenceV5Fps, ratioToV5;
            public bool v5NinetyPercentPassed;
            public int width, height, msaa, vSyncCount, targetFrameRate, captureFramerate;
            public bool editor, batchMode, builtInPipeline, cameraEnabled, headsetActive, functionalChecksPassed, renderedCadenceVerified;
            public FrameStatistics baseline, threeConcurrentCombo10;
            public double fpsRetention;
            public int burstGroups, burstsPerGroup = 3;
            public float secondsBetweenGroups = .85f;
            public int pooledSlots, pooledRenderersBefore, pooledRenderersAfter;
            public int scenePresentationRenderersBefore, scenePresentationRenderersAfter, presentationTransformsBefore, presentationTransformsAfter;
            public int sceneLightsBefore, sceneLightsAfter;
            public int peakSingleElements, peakConcurrentElements, observedActiveSlots;
            public int observedGoldPoints,observedElementalPoints,observedHolyElements;
            public int observedShards, observedLightPoints, observedTrails, observedCores, observedRings, observedElements;
            public bool effectRenderersCastNoShadows;
            public string[] errors;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateIfRequested()
        {
            var arguments = Environment.GetCommandLineArgs();
            if (Array.IndexOf(arguments, "-v51PerfProbe") < 0) return;
            var root = new GameObject("V5.1 opt-in standalone performance probe");
            DontDestroyOnLoad(root);
            var probe = root.AddComponent<LakeV51PerformanceProbe>();
            int caseIndex=Array.IndexOf(arguments,"-v51PerfElement");
            if(caseIndex>=0&&caseIndex+1<arguments.Length)probe.elementCase=arguments[caseIndex+1];
            int pathIndex = Array.IndexOf(arguments, "-v51PerfReport");
            probe.reportPath = pathIndex >= 0 && pathIndex + 1 < arguments.Length
                ? Path.GetFullPath(arguments[pathIndex + 1])
                : Path.Combine(Application.persistentDataPath, "v51-performance.json");
        }

        void Awake()
        {
            startedAt = Clock();
            Application.logMessageReceived += Log; registered = true;
            Application.runInBackground = true;
            // These are identical for the baseline and effects phase. The ordinary
            // game is unaffected because this component only exists with the flag.
            Time.captureFramerate = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        }

        static double Clock() { return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }

        void Log(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) errors.Add(message);
        }

        void Update()
        {
            if (finished) return;
            double now = Clock();
            try
            {
                if (now - startedAt > 90) throw new TimeoutException("V5.1 standalone probe did not complete within 90 seconds.");
                if (stage == 0)
                {
                    game = FindObjectOfType<LakesideGame>();
                    if (!game || game.Session == null || !game.View) return;
                    art = game.View.GetComponent<LakeContactArt>();
                    if (!art) throw new InvalidOperationException("Production V5 contact component was not found.");
                    if (!game.viewCamera || !game.viewCamera.enabled) throw new InvalidOperationException("The normal Player camera is not enabled.");
                    renderCounter=game.viewCamera.gameObject.AddComponent<LakeV51RenderCounter>();
                    game.CaptureClock = false;
                    art.Build(); phaseStartedAt = now; stage = 1; return;
                }
                if (stage == 1 && now - phaseStartedAt >= WarmupSeconds)
                {
                    if (game.Session.Phase != LakePhase.Ready) throw new InvalidOperationException("Benchmark must start from the unmodified Ready session.");
                    // Hold ordinary input/session activity for both measurements;
                    // the world, camera, glove renderers and effect Updates continue.
                    game.enabled = false;
                    game.View.ClearEffects();
                    initialRenderers = game.View.GetComponentsInChildren<Renderer>(true).Length;
                    initialTransforms = game.View.GetComponentsInChildren<Transform>(true).Length;
                    initialLights = FindObjectsOfType<Light>(true).Length;
                    initialPoolRenderers = art.PooledRendererCount;
                    if(renderCounter.renderedFrames<10)throw new InvalidOperationException("The Player camera is not rendering normal frames. Use the ordinary visible Windows Player without -batchmode or -nographics.");
                    baselineRenderStart=renderCounter.renderedFrames;
                    phaseStartedAt = previousFrameAt = now; stage = 2; return;
                }
                if (stage == 2)
                {
                    AddInterval(baselineFrames, now);
                    if (now - phaseStartedAt < BaselineSeconds) return;
                    baselineElapsed = now - phaseStartedAt;
                    baselineRenderedFrames=renderCounter.renderedFrames-baselineRenderStart;
                    effectRenderStart=renderCounter.renderedFrames;
                    phaseStartedAt = previousFrameAt = now; nextBurstAt = now;
                    stage = 3; FireThreeBursts(); nextBurstAt += .85; return;
                }
                if (stage == 3)
                {
                    AddInterval(effectFrames, now); ObserveCounts();
                    if (now - phaseStartedAt >= EffectsSeconds)
                    { effectsElapsed = now - phaseStartedAt; effectRenderedFrames=renderCounter.renderedFrames-effectRenderStart;phaseStartedAt = now; stage = 4; return; }
                    if (now >= nextBurstAt) { FireThreeBursts(); nextBurstAt = now + .85; }
                    return;
                }
                if (stage == 4 && now - phaseStartedAt >= .8)
                { bool passed = WriteReport(); finished = true; Application.Quit(passed ? 0 : 1); }
            }
            catch (Exception exception)
            {
                errors.Add(exception.ToString());
                try { WriteReport(); } catch (Exception writeError) { Debug.LogException(writeError); }
                finished = true; Application.Quit(1);
            }
        }

        void AddInterval(List<double> samples, double now)
        {
            double interval = now - previousFrameAt; previousFrameAt = now;
            if (interval > 0) samples.Add(interval);
        }

        void FireThreeBursts()
        {
            // Deliberately use the production presentation entry point and exact
            // production tier-10 parameter set, without mutating LakeSession.
            for (int i = 0; i < 3; i++)
            {
                var position = game.View.transform.TransformPoint(new Vector3((i - 1) * .36f, i == 1 ? .10f : -.05f, 0));
                Color color=elementCase=="Blue"?LakePresentation.Blue:elementCase=="Red"?LakePresentation.Red:i==1?LakePresentation.Blue:LakePresentation.Red;
                game.View.Burst(position,color,false,10,i!=2);
            }
            burstGroups++; ObserveCounts();
        }

        void ObserveCounts()
        {
            observedGold=Mathf.Max(observedGold,art.LiveGoldCount);observedElemental=Mathf.Max(observedElemental,art.LiveElementalCount);observedHoly=Mathf.Max(observedHoly,art.LiveHolyCount);
            observedMaxShards = Mathf.Max(observedMaxShards, art.LiveShardCount);
            observedMaxLightPoints = Mathf.Max(observedMaxLightPoints, art.LiveLightCount);
            observedMaxTrails = Mathf.Max(observedMaxTrails, art.LiveTrailCount);
            observedMaxCores = Mathf.Max(observedMaxCores, art.LiveCoreCount);
            observedMaxRings = Mathf.Max(observedMaxRings, art.LiveRingCount);
            observedMaxElements = Mathf.Max(observedMaxElements, art.LiveElementCount);
            observedMaxActiveSlots = Mathf.Max(observedMaxActiveSlots, art.ActiveCount);
        }

        static FrameStatistics Statistics(List<double> frames, double duration)
        {
            var sorted = frames.ToArray(); Array.Sort(sorted);
            return new FrameStatistics
            {
                sampledFrames = sorted.Length, measuredSeconds = duration,
                meanFps = duration > 0 ? sorted.Length / duration : 0,
                medianFrameMs = Percentile(sorted, .50) * 1000,
                p95FrameMs = Percentile(sorted, .95) * 1000,
                p99FrameMs = Percentile(sorted, .99) * 1000,
                worstFrameMs = sorted.Length > 0 ? sorted[sorted.Length - 1] * 1000 : 0
            };
        }

        static double Percentile(double[] sorted, double quantile)
        {
            if (sorted.Length == 0) return 0;
            double location = (sorted.Length - 1) * quantile;
            int lower = (int)Math.Floor(location), upper = (int)Math.Ceiling(location);
            return sorted[lower] + (sorted[upper] - sorted[lower]) * (location - lower);
        }

        bool WriteReport()
        {
            if (string.IsNullOrEmpty(reportPath)) reportPath = Path.Combine(Application.persistentDataPath, "v51-performance.json");
            var baseline = Statistics(baselineFrames, baselineElapsed);
            var effects = Statistics(effectFrames, effectsElapsed);
            baseline.renderedCameraFrames=baselineRenderedFrames;effects.renderedCameraFrames=effectRenderedFrames;
            bool rendered=baselineRenderedFrames>=Math.Max(10,baselineFrames.Count-3)&&effectRenderedFrames>=Math.Max(10,effectFrames.Count-3)&&!Application.isBatchMode;
            int finalRenderers = game && game.View ? game.View.GetComponentsInChildren<Renderer>(true).Length : -1;
            int finalTransforms = game && game.View ? game.View.GetComponentsInChildren<Transform>(true).Length : -1;
            int finalLights = FindObjectsOfType<Light>(true).Length;
            bool noEffectShadows = art;
            if (art) foreach (var renderer in art.GetComponentsInChildren<Renderer>(true))
                if (renderer.shadowCastingMode != ShadowCastingMode.Off || renderer.receiveShadows) noEffectShadows = false;
            bool functional = errors.Count == 0 && art && observedMaxActiveSlots == 3 && observedMaxElements > 0
                && art.PeakSingleElements <= 1200 && art.PeakConcurrentElements <= 3600
                && initialPoolRenderers == art.PooledRendererCount && initialRenderers == finalRenderers
                && initialTransforms == finalTransforms && initialLights == finalLights && noEffectShadows
                && Screen.width == 1920 && Screen.height == 1080 && Time.captureFramerate == 0 && rendered;
            var report = new ProbeReport
            {
                utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                graphicsDevice = SystemInfo.graphicsDeviceName, graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                reportPath = reportPath, width = Screen.width, height = Screen.height,
                msaa = QualitySettings.antiAliasing, vSyncCount = QualitySettings.vSyncCount,
                targetFrameRate = Application.targetFrameRate, captureFramerate = Time.captureFramerate,
                editor = Application.isEditor, batchMode = Application.isBatchMode,
                builtInPipeline = GraphicsSettings.currentRenderPipeline == null,
                cameraEnabled = game && game.viewCamera && game.viewCamera.enabled,
                headsetActive = game && game.VRMode, functionalChecksPassed = functional,
                elementCase=elementCase,referenceV5Fps=ReferenceV5Fps,ratioToV5=effects.meanFps/ReferenceV5Fps,v5NinetyPercentPassed=effects.meanFps>=ReferenceV5Fps*.90,
                observedGoldPoints=observedGold,observedElementalPoints=observedElemental,observedHolyElements=observedHoly,
                renderedCadenceVerified=rendered,
                baseline = baseline, threeConcurrentCombo10 = effects,
                fpsRetention = baseline.meanFps > 0 ? effects.meanFps / baseline.meanFps : 0,
                burstGroups = burstGroups, pooledSlots = art ? art.PooledCount : 0,
                pooledRenderersBefore = initialPoolRenderers, pooledRenderersAfter = art ? art.PooledRendererCount : 0,
                scenePresentationRenderersBefore = initialRenderers, scenePresentationRenderersAfter = finalRenderers,
                presentationTransformsBefore = initialTransforms, presentationTransformsAfter = finalTransforms,
                sceneLightsBefore = initialLights, sceneLightsAfter = finalLights,
                peakSingleElements = art ? art.PeakSingleElements : 0,
                peakConcurrentElements = art ? art.PeakConcurrentElements : 0,
                observedActiveSlots = observedMaxActiveSlots,
                observedShards = observedMaxShards, observedLightPoints = observedMaxLightPoints,
                observedTrails = observedMaxTrails, observedCores = observedMaxCores,
                observedRings = observedMaxRings, observedElements = observedMaxElements,
                effectRenderersCastNoShadows = noEffectShadows, errors = errors.ToArray()
            };
            string directory = Path.GetDirectoryName(reportPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            Debug.Log("V5.1 performance probe report: " + reportPath + "; functional checks=" + functional + "; baseline FPS=" + baseline.meanFps.ToString("F2") + "; three-burst FPS=" + effects.meanFps.ToString("F2"));
            return functional&&effects.meanFps>=ReferenceV5Fps*.90;
        }

        void OnDestroy() { if (registered) Application.logMessageReceived -= Log; }
    }

    /// <summary>Confirms that benchmark Update intervals correspond to real normal camera renders.</summary>
    public sealed class LakeV51RenderCounter : MonoBehaviour
    {
        public int renderedFrames;
        void OnPostRender(){renderedFrames++;}
    }
}
