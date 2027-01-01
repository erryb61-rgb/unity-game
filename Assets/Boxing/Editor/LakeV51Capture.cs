using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    /// <summary>
    /// Records the saved V4 scene with V5.1 contact art. Fixed simulation time is
    /// solely for reproducible images; these captures are not an FPS benchmark.
    /// </summary>
    [InitializeOnLoad]
    public static class LakeV51Capture
    {
        const string Key = "Lake.ReworkV51Capture";
        const int SimulationHz = 100;
        const int MotionHz = 50;
        static int RedTargetIndex=-1,BlueTargetIndex=-1;
        static readonly float[] SequenceTimes = { 0f, .06f, .15f, .30f, .60f };
        static readonly int[] SequenceMilliseconds = { 0, 60, 150, 300, 600 };
        static readonly List<string> errors = new List<string>();
        static readonly List<string> evidence = new List<string>();
        static readonly List<GameObject> preview = new List<GameObject>();
        static readonly CaptureManifest manifest = new CaptureManifest();
        static LakesideGame game;
        static LakeContactArt art;
        static int stage, startFrame, nextTarget, hitFrame, lastSampleFrame = -1;
        static int blueSequenceIndex, redSequenceIndex, blueMotionIndex, redMotionIndex, comboMotionIndex;
        static bool hitStillTaken, greenStillTaken, greenFallTaken, failed;
        static readonly HashSet<string> visibilityMeasured = new HashSet<string>();
        static readonly VisibilityReport visibility = new VisibilityReport();
        static string Folder { get { return SessionState.GetString(Key + "Folder", "Previews/LakesideReworkV51"); } }
        static string MotionFolder { get { return Path.GetFullPath("Logs/V51MotionFrames"); } }

        [Serializable]
        sealed class CaptureManifest
        {
            public string description = "Unretouched Unity camera output. Fixed 100 Hz simulation; motion frames sampled at 50 Hz. Not a performance measurement.";
            public int width = 1920, height = 1080, simulationHz = SimulationHz, motionHz = MotionHz;
            public bool headsetActive;
            public List<FrameRecord> frames = new List<FrameRecord>();
        }

        [Serializable]
        sealed class FrameRecord
        {
            public string path, scope, element;
            public int unityFrame, combo, hits, greenErrors, tier;
            public float requestedAge, actualEffectAge, sessionTime;
            public int shards, microShards, elementalPoints, goldPoints, holyElements, lightPoints, trails, arcs, cores, halos, rings, totalElements;
        }

        [Serializable] sealed class VisibilityReport
        {
            public string scope = "Each sample compares production layers within the same simulation frame and unchanged camera. A layer is temporarily hidden for one diagnostic render and then restored. Counts are absolute RGB channel differences >= 2, not added graphics. Required PNGs and motion frames retain all production layers. V5's 106-pixel value describes its combined mixed-colour light-point layer at 60 ms, whereas V5.1 measures gold and elemental points separately; it is context, not an identical layer population.";
            public string v5ComparisonSource = "Previews/LakesideReworkV5/layer-visibility.json";
            public bool v5ComparisonAvailable;
            public int v5Ordinary60msMixedLightChangedPixels;
            public List<VisibilitySample> samples = new List<VisibilitySample>();
        }
        [Serializable] sealed class VisibilitySample { public string element; public int hitIndex, tier; public float actualEffectAge; public List<LayerVisibility> layers = new List<LayerVisibility>(); }
        [Serializable] sealed class LegacyVisibility { public List<LayerVisibility> layers; }
        [Serializable] sealed class LayerVisibility { public string layer; public int enabledRenderers, changedPixels, maximumChannelDifference;public Vector3 firstRendererWorld,firstRendererViewport; }

        static LakeV51Capture()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += Log;
        }

        public static void Begin()
        {
            errors.Clear(); evidence.Clear(); preview.Clear(); manifest.frames.Clear();
            game = null; art = null; stage = nextTarget = blueSequenceIndex = redSequenceIndex = blueMotionIndex = redMotionIndex = comboMotionIndex = 0;
            RedTargetIndex=BlueTargetIndex=-1;
            failed = false; lastSampleFrame = -1;
            visibilityMeasured.Clear();visibility.samples.Clear();
            LoadV5VisibilityContext();
            SessionState.SetString(Key + "Folder", "Previews/LakesideReworkV51");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(Path.Combine(Folder, "Sequence"));
            Directory.CreateDirectory(Path.Combine(MotionFolder, "Blue"));
            Directory.CreateDirectory(Path.Combine(MotionFolder, "Red"));
            Directory.CreateDirectory(Path.Combine(MotionFolder, "Combo10"));
            // Deliberately do not apply an environment builder or save the scene.
            EditorSceneManager.OpenScene("Assets/Scenes/LakesideInitial.unity");
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + "Start", DateTime.UtcNow.ToString("O"));
            EditorApplication.EnterPlaymode();
        }

        static void Log(string message, string trace, LogType type)
        {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception)) errors.Add(message);
        }

        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            try
            {
                if ((DateTime.UtcNow - DateTime.Parse(SessionState.GetString(Key + "Start", DateTime.UtcNow.ToString("O")))).TotalSeconds > 600)
                    throw new TimeoutException("V5.1 capture timed out at stage " + stage);
                if (!Application.isPlaying) return;
                if (failed) { Finish(false); return; }
                if (!game)
                {
                    game = Object.FindObjectOfType<LakesideGame>();
                    if (!game || game.Session == null || !game.View) return;
                    art = game.View.GetComponent<LakeContactArt>();
                    if (!art) throw new InvalidOperationException("V5.1 contact component is absent.");
                    LoadV5VisibilityContext();
                    game.VerificationMode = true; game.CaptureClock = true;
                    Time.captureFramerate = SimulationHz;
                    // Game's own event subscription was installed in Awake first.
                    game.Session.Resolved += OnResolved;
                    manifest.headsetActive = game.VRMode;
                    startFrame = Time.frameCount; stage = 0; return;
                }
                if (stage == 0 && Time.frameCount - startFrame > 20)
                {
                    game.enabled = false;
                    var positions = new[] { new Vector3(-.67f, .12f, 0), new Vector3(-.34f, -.10f, 0), new Vector3(-.02f, .13f, 0), new Vector3(.31f, -.15f, 0), new Vector3(.66f, .04f, 0) };
                    var kinds = new[] { BallKind.Blue, BallKind.Red, BallKind.Blue, BallKind.Red, BallKind.Green };
                    for (int i = 0; i < kinds.Length; i++)
                    {
                        var target = game.View.CreateTarget(kinds[i], 1000 + i);
                        target.transform.localPosition = positions[i]; preview.Add(target);
                    }
                    startFrame = Time.frameCount; stage = 1; return;
                }
                if (stage == 1)
                {
                    game.View.Display("湖畔初练", "", "得分 0 连击 0", "剩余 60秒", "A · 独立视觉验收预览（非正式关卡出球）", "", "", "");
                    game.View.SetCenterText(""); game.View.ShowButtons(false, false, false);
                    foreach (var target in preview) game.View.TargetProgress(target, .85f, false, false);
                    if (Time.frameCount - startFrame < 30) return;
                    CaptureSingle("A-VisualPreview-5Balls.png", "Labelled independent five-ball visual preview; not the formal spawn schedule.", -1);
                    game.View.ClearTargets(); preview.Clear(); game.enabled = true;
                    game.BeginRound(); game.Session.Tick(3); stage = 2; return;
                }
                if (stage == 2 && game.Session.Time > .65f)
                {
                    CaptureSingle("B-Formal-Playing.png", "Formal session with original spawn schedule.", -1);
                    stage = 3;
                    if (!game.VerificationPunch(0, true)) throw new InvalidOperationException("First formal punch failed to launch.");
                    return;
                }
                if (stage == 4)
                {
                    SampleHit();
                    float hold = nextTarget == RedTargetIndex || nextTarget == BlueTargetIndex || nextTarget == 9 ? .82f : .17f;
                    if ((Time.frameCount - hitFrame) / (float)SimulationHz >= hold)
                    { nextTarget++; stage = 5; }
                    return;
                }
                if (stage == 5 && nextTarget < 11 && game.Session.Time > nextTarget * 3f + .65f)
                {
                    stage = 3;
                    if (!game.VerificationPunch(nextTarget, nextTarget % 2 == 0)) throw new InvalidOperationException("Formal punch failed: " + nextTarget);
                    return;
                }
                if (stage == 5 && nextTarget >= 11 && game.Session.Time > 33.85f)
                {
                    stage = 7;
                    if (!game.VerificationPunch(24, true)) throw new InvalidOperationException("Green formal contact failed to launch.");
                    return;
                }
                if (stage == 8)
                {
                    if (!greenStillTaken && art.LastPlayedAge >= .15f - .0005f)
                    {
                        if (game.Session.Combo != 0 || game.Session.GreenErrors != 1) throw new InvalidOperationException("Original green-error reset was not observed.");
                        var edge = game.viewCamera.GetComponent<LakeEdgeFeedback>();
                        if (!edge || !edge.ErrorFlashActive) throw new InvalidOperationException("Preserved red edge warning was absent at 150 ms.");
                        if (art.LiveLightCount != 0 || art.LiveTrailCount != 0 || art.LiveArcCount!=0 || art.LiveHolyCount!=0 || art.LiveHaloCount!=0) throw new InvalidOperationException("Green error incorrectly created celebratory light points, arcs, trails or holy layers.");
                        CaptureSingle("D-GreenWarning-150ms.png", "Original formal green contact, combo reset, red peripheral warning and non-celebratory fragments.", .15f);
                        greenStillTaken = true;
                    }
                    if ((Time.frameCount - hitFrame) / (float)SimulationHz >= .23f && game.viewCamera.GetComponent<LakeEdgeFeedback>().ErrorFlashActive)
                        throw new InvalidOperationException("Green edge flash outlasted the preserved 0.16-second duration.");
                    if(!greenFallTaken&&art.LastPlayedAge>=.40f-.0005f)
                    {
                        CaptureSingle("D2-GreenFall-400ms.png","Same original green contact at 400 ms; dark falling fragments after the 160 ms red warning has ended.",.40f);
                        greenFallTaken=true;
                    }
                    if ((Time.frameCount - hitFrame) / (float)SimulationHz >= .43f)
                    {
                        if (blueSequenceIndex != SequenceTimes.Length || redSequenceIndex != SequenceTimes.Length || blueMotionIndex != 41 || redMotionIndex != 41 || comboMotionIndex != 41 || !greenStillTaken||!greenFallTaken)
                            throw new InvalidOperationException("Required sequence or motion evidence is incomplete.");
                        evidence.Add("Formal inputs: 11 consecutive original swept hits, then original green contact; no score, combo, hit eligibility or target timeline was assigned by the capture tool.");
                        Finish(errors.Count == 0); return;
                    }
                }
            }
            catch (Exception exception)
            {
                errors.Add(exception.ToString()); Finish(false);
            }
        }

        static void OnResolved(LakeBall ball, string reason)
        {
            try
            {
                if (reason == "hit" && stage == 3 && ball.Id == nextTarget)
                {
                    if (game.Session.Hits != nextTarget + 1) throw new InvalidOperationException("Unexpected formal hit count.");
                    if(art.LastElement!=ball.Kind.ToString())throw new InvalidOperationException("Visual element does not match original ball kind: "+ball.Kind+" -> "+art.LastElement);
                    hitFrame = Time.frameCount; hitStillTaken = false; lastSampleFrame = -1; stage = 4;
                    // Synchronous event capture sees age zero before the first FX Update.
                    // Game.Spawn applies the existing random colour choice after Session creates its schedule.
                    // Select actual ordinary contacts without assigning a colour or modifying its RNG.
                    if(game.Session.Combo<5)
                    {
                        if(ball.Kind==BallKind.Red&&RedTargetIndex<0)RedTargetIndex=nextTarget;
                        if(ball.Kind==BallKind.Blue&&BlueTargetIndex<0)BlueTargetIndex=nextTarget;
                    }
                    if (nextTarget == RedTargetIndex || nextTarget == BlueTargetIndex || nextTarget == 9) SampleHit();
                }
                else if (reason == "green-error" && stage == 7 && ball.Id == 24)
                { hitFrame = Time.frameCount; greenStillTaken = false;greenFallTaken=false;stage = 8; }
            }
            catch (Exception exception) { errors.Add(exception.ToString()); failed = true; }
        }

        static void SampleHit()
        {
            if (lastSampleFrame == Time.frameCount) return;
            lastSampleFrame = Time.frameCount;
            float age = art.LastPlayedAge;
            float frameAge = (Time.frameCount - hitFrame) / (float)SimulationHz;
            var outputs = new List<KeyValuePair<string, FrameRecord>>();
            bool blue=nextTarget==BlueTargetIndex,red=nextTarget==RedTargetIndex;
            int sequenceIndex=blue?blueSequenceIndex:redSequenceIndex;
            if ((blue||red) && sequenceIndex < SequenceTimes.Length && age >= SequenceTimes[sequenceIndex] - .0005f)
            {
                float requested = SequenceTimes[sequenceIndex];
                if (Mathf.Abs(age - requested) > .0005f) throw new InvalidOperationException("Element sequence missed requested effect age " + requested + "; actual=" + age);
                string path = Path.Combine(Folder, "Sequence/"+(blue?"Blue":"Red")+"-" + SequenceMilliseconds[sequenceIndex].ToString("000") + "ms.png");
                outputs.Add(Output(path, "Same first formal "+(blue?"blue":"red")+" ordinary hit, requested sequence instant.", requested));
                if(blue)blueSequenceIndex++;else redSequenceIndex++;
            }
            if (!hitStillTaken && age >= .15f - .0005f)
            {
                string name = blue ? "C-Blue-Hit-150ms.png" : red ? "R-Red-Hit-150ms.png" : nextTarget == 4 ? "E-Combo5-Hit-150ms.png" : nextTarget == 9 ? "F-Combo10-Holy-150ms.png" : null;
                if (name != null)
                {
                    if (art.LiveElementCount == 0) throw new InvalidOperationException("Required contact still contains no live elements.");
                    if (nextTarget == 4 && game.Session.Combo != 5 || nextTarget == 9 && game.Session.Combo != 10) throw new InvalidOperationException("Consecutive formal combo tier was not earned.");
                    outputs.Add(Output(Path.Combine(Folder, name), "Formal swept contact at 150 ms; earned combo=" + game.Session.Combo + ".", .15f));
                }
                hitStillTaken = true;
            }
            int motionIndex=blue?blueMotionIndex:redMotionIndex;
            if ((blue||red) && motionIndex <= 40 && frameAge >= motionIndex / (float)MotionHz - .0005f)
            {
                outputs.Add(Output(Path.Combine(MotionFolder, (blue?"Blue":"Red")+"/frame" + motionIndex.ToString("0000") + ".png"), "First formal "+(blue?"blue":"red")+" ordinary hit; raw motion source.", motionIndex / (float)MotionHz));
                if(blue)blueMotionIndex++;else redMotionIndex++;
            }
            if (nextTarget == 9 && comboMotionIndex <= 40 && frameAge >= comboMotionIndex / (float)MotionHz - .0005f)
            {
                outputs.Add(Output(Path.Combine(MotionFolder, "Combo10/frame" + comboMotionIndex.ToString("0000") + ".png"), "Tenth consecutive formal hit; raw motion source.", comboMotionIndex / (float)MotionHz));
                comboMotionIndex++;
            }
            if (outputs.Count == 0) return;
            byte[] bytes = RenderPng();
            foreach (var output in outputs) { File.WriteAllBytes(output.Key, bytes); manifest.frames.Add(output.Value); }
            bool diagnostic=(blue||red)&&(Mathf.Abs(age-.06f)<.0005f||Mathf.Abs(age-.15f)<.0005f)||nextTarget==9&&Mathf.Abs(age-.15f)<.0005f;
            string diagnosticKey=nextTarget+":"+Mathf.RoundToInt(age*1000);
            if(diagnostic&&visibilityMeasured.Add(diagnosticKey))MeasureLayerVisibility();
        }

        static Color32[] DiagnosticPixels()
        {
            var camera=game.viewCamera;var previous=camera.targetTexture;var active=RenderTexture.active;
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.Render();camera.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();return image.GetPixels32();
            }
            finally {camera.targetTexture=previous;RenderTexture.active=active;Object.DestroyImmediate(image);Object.DestroyImmediate(target);}
        }

        static void MeasureLayerVisibility()
        {
            var sample=new VisibilitySample{element=art.LastElement,hitIndex=nextTarget,tier=art.LastTier,actualEffectAge=art.LastPlayedAge};
            var reference=DiagnosticPixels();
            string[] labels={"micro","elemental-points","gold-points","electric","gold-traces","core-flash","gold-halo","weak-ring","holy","holy-column","holy-feathers","holy-ground-rings"};
            string[] names={"V51 micro ","V51 elemental points","V51 gold points","V51 electric ","V51 golden trace ","V51 core ","V51 gold halo ","V5 subordinate expanding shockwave","V51 holy ","V51 holy descending gold column ","V51 holy drifting feather ","V51 holy world ground ring "};
            int goldPixels=0,elementPixels=0,holyPixels=0,visibleHolyParts=0;
            for(int group=0;group<names.Length;group++)
            {
                string name=names[group];
                var renderers=new List<Renderer>();
                foreach(var renderer in art.GetComponentsInChildren<Renderer>())if(renderer.enabled&&renderer.name.StartsWith(name,StringComparison.Ordinal))renderers.Add(renderer);
                if(renderers.Count==0)continue;
                Color32[] hidden;
                try {foreach(var renderer in renderers)renderer.enabled=false;hidden=DiagnosticPixels();}
                finally {foreach(var renderer in renderers)renderer.enabled=true;}
                var metric=new LayerVisibility{layer=labels[group],enabledRenderers=renderers.Count};
                metric.firstRendererWorld=renderers[0].transform.position;metric.firstRendererViewport=game.viewCamera.WorldToViewportPoint(metric.firstRendererWorld);
                for(int i=0;i<reference.Length;i++)
                {
                    int difference=Math.Max(Math.Abs(reference[i].r-hidden[i].r),Math.Max(Math.Abs(reference[i].g-hidden[i].g),Math.Abs(reference[i].b-hidden[i].b)));
                    metric.maximumChannelDifference=Math.Max(metric.maximumChannelDifference,difference);if(difference>=2)metric.changedPixels++;
                }
                sample.layers.Add(metric);
                if(metric.layer=="gold-points")goldPixels=metric.changedPixels;
                if(metric.layer=="elemental-points"||metric.layer=="electric")elementPixels+=metric.changedPixels;
                if(metric.layer=="holy")holyPixels=metric.changedPixels;
                if(metric.layer.StartsWith("holy-",StringComparison.Ordinal)&&metric.changedPixels>0)visibleHolyParts++;
            }
            visibility.samples.Add(sample);
            if(Mathf.Abs(art.LastPlayedAge-.15f)<.0005f&&(goldPixels==0||elementPixels==0))throw new InvalidOperationException("Gold or elemental production layer produced no visible pixels at 150ms: "+art.LastElement);
            if(art.LastTier>=10&&holyPixels==0)throw new InvalidOperationException("Holy reward produced no visible pixels at 150ms.");
            if(art.LastTier>=10&&visibleHolyParts!=3)throw new InvalidOperationException("Every holy sublayer must be visible at 150ms: column, feathers and ground rings.");
        }

        static void LoadV5VisibilityContext()
        {
            visibility.v5ComparisonAvailable=false;visibility.v5Ordinary60msMixedLightChangedPixels=0;
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",visibility.v5ComparisonSource));
            if(!File.Exists(path))return;
            var legacy=JsonUtility.FromJson<LegacyVisibility>(File.ReadAllText(path));
            if(legacy==null||legacy.layers==null)return;
            foreach(var layer in legacy.layers)if(layer.layer=="V5 spherical additive light particles")
            {visibility.v5ComparisonAvailable=true;visibility.v5Ordinary60msMixedLightChangedPixels=layer.changedPixels;break;}
        }

        static KeyValuePair<string, FrameRecord> Output(string path, string scope, float requestedAge)
        {
            return new KeyValuePair<string, FrameRecord>(path, new FrameRecord
            {
                path = Path.GetFullPath(path), scope = scope, unityFrame = Time.frameCount,
                requestedAge = requestedAge, actualEffectAge = art.LastPlayedAge,
                sessionTime = game.Session.Time, combo = game.Session.Combo, hits = game.Session.Hits,
                greenErrors = game.Session.GreenErrors, tier = art.LastTier,
                element=art.LastElement,microShards=art.LiveMicroCount,elementalPoints=art.LiveElementalCount,goldPoints=art.LiveGoldCount,holyElements=art.LiveHolyCount,
                shards = art.LiveShardCount, lightPoints = art.LiveLightCount, trails = art.LiveTrailCount,
                arcs=art.LiveArcCount,cores = art.LiveCoreCount,halos=art.LiveHaloCount,rings = art.LiveRingCount, totalElements = art.LiveElementCount
            });
        }

        static void CaptureSingle(string name, string scope, float requestedAge)
        {
            var output = Output(Path.Combine(Folder, name), scope, requestedAge);
            File.WriteAllBytes(output.Key, RenderPng()); manifest.frames.Add(output.Value);
            evidence.Add(name + " | " + scope + " | actualEffectAge=" + art.LastPlayedAge.ToString("F4") + ", time=" + game.Session.Time.ToString("F3") + ", combo=" + game.Session.Combo + ", elements=" + art.LiveElementCount);
        }

        static byte[] RenderPng()
        {
            var camera = game.viewCamera; var previous = camera.targetTexture; var active = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                ShaderUtil.allowAsyncCompilation = false; camera.targetTexture = target;
                camera.Render(); camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply(); return image.EncodeToPNG();
            }
            finally
            {
                camera.targetTexture = previous; RenderTexture.active = active;
                Object.DestroyImmediate(image); Object.DestroyImmediate(target);
            }
        }

        static void Finish(bool ok)
        {
            SessionState.SetBool(Key, false); Time.captureFramerate = 0;
            if (game && game.Session != null) game.Session.Resolved -= OnResolved;
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "capture-manifest.json"), JsonUtility.ToJson(manifest, true));
            File.WriteAllText(Path.Combine(Folder,"layer-visibility.json"),JsonUtility.ToJson(visibility,true));
            string state = game ? "\nCamera position: " + game.viewCamera.transform.position + "\nCamera rotation: " + game.viewCamera.transform.eulerAngles + "\nCamera FOV: " + game.viewCamera.fieldOfView + "\nHeadset active: " + game.VRMode : "";
            if (art) state += "\nObserved conservative peak single elements: " + art.PeakSingleElements + "\nObserved conservative peak concurrent elements: " + art.PeakConcurrentElements + "\nPooled FX slots: " + art.PooledCount + "\nPooled FX renderers: " + art.PooledRendererCount;
            File.WriteAllText(Path.Combine(Folder, "capture-evidence.txt"), string.Join("\n", evidence) + state + "\nResolution: 1920x1080\nClock: fixed 100 simulation frames/s, raw motion sampled at 50 fps. This is not a real-time performance test.\nThe saved scene was opened without an environment Apply or save. No compositing, retouching or concept background.\nErrors: " + (errors.Count==0?"None":string.Join("\n", errors)) + "\nSuccess: " + ok);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
