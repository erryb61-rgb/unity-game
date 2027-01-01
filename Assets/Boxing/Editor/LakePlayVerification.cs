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
    /// Batch integration checks. Captures are driven by the test, not human play;
    /// captureFramerate demonstrates advancing simulation, never realtime VR FPS.
    /// Invoke BatchBegin without -quit; the checker exits after writing its report.
    /// </summary>
    [InitializeOnLoad]
    public static class LakePlayVerification
    {
        private const string Key = "FujiBoxing.LakePlayVerification.";
        private static readonly List<string> errors = new List<string>();
        private static readonly List<string> checks = new List<string>();
        private static readonly List<string> unavailableXR = new List<string>();
        private static LakesideGame game;
        private static Report report;
        private static int stage, firstFrame, waitFrame;
        private static float firstSimulation, pausedAt;
        private static double punchAt;
        private static bool finishing;

        [Serializable]
        private sealed class Report
        {
            public string scene = "Assets/Scenes/LakesideInitial.unity";
            public string rules;
            public int ruleAssertions, sweepAssertions, advancingFrames;
            public float simulationSeconds, realtimeSeconds;
            public bool ready, countdown, desktopAnimationHit, pauseFrozen, resumed;
            public bool threeStarRound, retryClean, failureRound, boundedTargetReuse;
            public int hits, greenAvoided, greenErrors, score, stars, presentedTargets;
            public int feedbackEvents, firstTargetPool, repeatedTargetPool;
            public bool headsetActive;
            public string deviceScope;
            public string simulationScope = "Editor Play Mode, captureFramerate=60; frame advancement and deterministic rules only. Not realtime performance, VIVE binocular, tracking or physical haptic verification.";
            public string screenshotScope = "Unity camera renders of automated test states, not screenshots of a human playing. Ready/Playing/Paused/Results are captured at 1600x900.";
            public string contactScope = "First single uses the actual desktop glove animation and swept-sphere contact path. Remaining full-round score checks invoke deterministic session contacts/time directly.";
            public string[] checks, errors, screenshots, unavailableXR;
        }

        static LakePlayVerification()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += Logged;
        }

        public static void BatchBegin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Start verification outside Play Mode.");
            stage = 0; finishing = false; report = null;
            errors.Clear(); checks.Clear(); unavailableXR.Clear();
            SessionState.SetBool(Key + "Active", false);
            try
            {
                string rules = LakeRulesVerification.Run();
                int geometry = CheckSweepGeometry();
                EditorSceneManager.OpenScene("Assets/Scenes/LakesideInitial.unity");
                SessionState.SetString(Key + "Rules", rules);
                SessionState.SetInt(Key + "RuleAssertions", LakeRulesVerification.AssertionCount);
                SessionState.SetInt(Key + "SweepAssertions", geometry);
                SessionState.SetString(Key + "StartedUtc", DateTime.UtcNow.ToString("O"));
                SessionState.SetInt(Key + "OldCaptureRate", Time.captureFramerate);
                SessionState.SetBool(Key + "Active", true);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e)
            {
                report = new Report { rules = "Verification did not reach Play Mode." };
                errors.Clear(); errors.Add(e.ToString());
                Finish(false);
            }
        }

        private static int CheckSweepGeometry()
        {
            int count = 0;
            float t;
            RequireGeometry(LakesideGame.SweepSphere(new Vector3(-1, 0, 0), new Vector3(1, 0, 0), Vector3.zero, .15f, out t)
                && Mathf.Abs(t - .425f) < .0001f, "sweep crosses target and returns entry fraction", ref count);
            RequireGeometry(!LakesideGame.SweepSphere(new Vector3(-1, .3f, 0), new Vector3(1, .3f, 0), Vector3.zero, .15f, out t),
                "off-axis sweep misses", ref count);
            RequireGeometry(LakesideGame.SweepSphere(Vector3.zero, Vector3.right, Vector3.zero, .15f, out t) && t == 0,
                "inside start is detected for occupancy protection", ref count);
            RequireGeometry(!LakesideGame.SweepSphere(Vector3.one, Vector3.one, Vector3.zero, .15f, out t),
                "stationary outside sample misses", ref count);
            RequireGeometry(!LakesideGame.SweepSphere(Vector3.right, Vector3.right * 2, Vector3.zero, .15f, out t),
                "sphere behind the segment misses", ref count);
            var interrupted = new LakeSession();interrupted.Spawned += b => interrupted.Pause();
            interrupted.Start();interrupted.Tick(4f);
            RequireGeometry(interrupted.Phase==LakePhase.Paused && interrupted.Time==0f,
                "a blocked spawn freezes its boundary without advancing to activation", ref count);
            interrupted.Resume();interrupted.Tick(.4f);
            RequireGeometry(interrupted.Phase==LakePhase.Playing && interrupted.Balls[0].Active,
                "resuming a blocked spawn preserves its full target window", ref count);
            for(int p=0;p<9;p++)if(p!=4)
            {
                var a=new Vector2((p%3-1)*.4f*.46f,(p/3-1)*.19f);bool legal=false;
                for(int q=0;q<9;q++){var b=new Vector2((q%3-1)*.4f*.46f,(q/3-1)*.19f);if(Vector2.Distance(a,b)>=.30f)legal=true;}
                RequireGeometry(legal,"smallest calibrated layout leaves a separated green location",ref count);
            }
            return count;
        }

        private static void RequireGeometry(bool condition, string message, ref int count)
        {
            count++;
            if (!condition) throw new InvalidOperationException("Sweep geometry: " + message);
        }

        private static void Logged(string message, string trace, LogType type)
        {
            if (!SessionState.GetBool(Key + "Active", false) || finishing) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                // These exact availability diagnostics describe the absent local
                // runtime, not a successful VR check. Other XR/game errors fail.
                string lower = message.ToLowerInvariant();
                if (lower.Contains("xr_error_runtime_unavailable")
                    || lower.Contains("failed to load openxr runtime")
                    || lower.Contains("no active openxr runtime"))
                {
                    unavailableXR.Add(message);
                    return;
                }
                errors.Add(message + (string.IsNullOrEmpty(trace) ? "" : "\n" + trace));
            }
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false) || finishing) return;
            try
            {
                DateTime started;
                if (DateTime.TryParse(SessionState.GetString(Key + "StartedUtc", ""), null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out started)
                    && (DateTime.UtcNow - started.ToUniversalTime()).TotalSeconds > 150)
                    throw new TimeoutException("Play verification timed out at stage " + stage + ".");
                if (EditorApplication.isCompiling) return;
                if (!EditorApplication.isPlaying || !Application.isPlaying)
                {
                    if (stage > 0) throw new InvalidOperationException("Play Mode ended before verification completed.");
                    return;
                }

                if (stage == 0)
                {
                    game = Object.FindObjectOfType<LakesideGame>();
                    if (!game || game.Session == null || !game.View || !game.viewCamera) return;
                    game.VerificationMode = true;
                    report = new Report
                    {
                        rules = SessionState.GetString(Key + "Rules", ""),
                        ruleAssertions = SessionState.GetInt(Key + "RuleAssertions", 0),
                        sweepAssertions = SessionState.GetInt(Key + "SweepAssertions", 0),
                        headsetActive = game.VRMode,
                        deviceScope = game.VRMode
                            ? "An XR headset is active. Automated desktop punch cannot validate tracked controllers."
                            : "No active XR headset. Desktop simulation checked; VIVE device tracking, binocular comfort and physical haptics remain untested."
                    };
                    Require(game.Session.Phase == LakePhase.Ready, "scene boots into Ready");
                    CheckMenuInteractions();
                    var energyShader=Shader.Find("FujiBoxing/EnergySphere");
                    Require(energyShader && energyShader.isSupported && !ShaderUtil.ShaderHasError(energyShader),"volumetric energy shader compiles");
                    Require(Object.FindObjectsOfType<LakeGloveResources>().Length==2,"both detailed gloves have resource owners");
                    bool normalsValid=true;
                    foreach(var owner in Object.FindObjectsOfType<LakeGloveResources>())foreach(var filter in owner.GetComponentsInChildren<MeshFilter>())
                    {
                        foreach(var normal in filter.sharedMesh.normals)if(float.IsNaN(normal.x)||float.IsNaN(normal.y)||float.IsNaN(normal.z)||float.IsInfinity(normal.x)||normal.sqrMagnitude<.1f)normalsValid=false;
                        foreach(var tangent in filter.sharedMesh.tangents)if(float.IsNaN(tangent.x)||float.IsNaN(tangent.y)||float.IsNaN(tangent.z))normalsValid=false;
                    }
                    Require(normalsValid,"leather and stitch mesh normals and tangents stay finite");
                    int pool=game.View.PooledEffectCount;
                    for(int i=0;i<12;i++)game.View.Burst(game.View.transform.position,Color.cyan,i%2==0);
                    Require(game.View.PooledEffectCount==pool && pool==12 && game.View.ActiveEffectCount<=6,"impact uses six contact slots plus six score slots");
                    CheckV51ContactArt();
                    game.View.ClearEffects();Require(game.View.ActiveEffectCount==0,"clear hides all pooled impact effects");
                    for(int i=0;i<12;i++)game.View.ImpactNumber(game.View.transform.position,"+100",Color.white);
                    Require(game.View.PooledEffectCount==pool && game.View.ActiveEffectCount<=6,"floating score uses the same bounded pool");
                    int outlinedScores=0,outlineStrokes=0;
                    foreach(var text in game.View.GetComponentsInChildren<TextMesh>())
                    {
                        if(text.name=="Floating score"&&text.fontStyle==FontStyle.Bold&&text.text=="+100")outlinedScores++;
                        if(text.name=="Floating score outline"&&text.text=="+100")outlineStrokes++;
                    }
                    Require(outlinedScores==6&&outlineStrokes==48,"every active score is bold with an eight-direction outline");
                    game.View.ClearEffects();
                    var birthTarget=game.View.CreateTarget(BallKind.Blue,10001);var anchor=birthTarget.transform.localPosition;
                    var shell=birthTarget.transform.Find("Animated energy shell");
                    game.View.TargetProgress(birthTarget,1,true,false,0);
                    Require(Mathf.Abs(shell.localScale.x-.60f)<.001f,"new target shell starts at sixty percent without moving its anchor");
                    game.View.TargetProgress(birthTarget,1,true,false,.075f);float halfBirth=shell.localScale.x;
                    Require(halfBirth>.70f&&halfBirth<.90f,"birth shell and halo advance visibly halfway through 150ms");
                    game.View.TargetProgress(birthTarget,1,true,false,0);
                    Require(Mathf.Abs(shell.localScale.x-halfBirth)<.001f,"paused visual delta freezes birth animation");
                    game.View.TargetProgress(birthTarget,1,true,false,.075f);
                    Require(Mathf.Abs(shell.localScale.x-1)<.001f&&birthTarget.transform.localPosition==anchor&&game.Session.Time==0&&game.Session.Phase==LakePhase.Ready,"150ms visual birth reaches full scale while session clock and target anchor stay unchanged");
                    game.View.ClearTargets();game.View.ClearEffects();
                    game.View.Burst(game.View.transform.position,Color.blue,false,5);
                    var tierArt=game.View.GetComponent<LakeContactArt>();
                    Require(tierArt.LastTier==5&&tierArt.LiveMicroCount>=200&&tierArt.LiveGoldCount>=110&&tierArt.LiveElementCount<=1200,"five-combo increases micro-shard and gold density while preserving the budget");
                    game.View.ClearEffects();
                    report.ready = true;
                    Require(!game.VRMode, "automated glove test requires desktop fallback; do not masquerade as a hardware test");
                    var invisiblePane=game.View.transform.Find("Glass panel");
                    Require(invisiblePane&&!invisiblePane.GetComponent<Renderer>().enabled,"interaction plane remains available without a visible glass screen");
                    bool noContinuousFrame=true;
                    foreach(var line in game.View.GetComponentsInChildren<LineRenderer>(true))if(line.name=="Continuous glass edge")noContinuousFrame=false;
                    Require(noContinuousFrame,"only faint corner ticks remain around the gameplay area");
                    firstFrame = Time.frameCount;
                    firstSimulation = Time.time;
                    Time.captureFramerate = 60;
                    stage = 1;
                    return;
                }

                if (!game) throw new InvalidOperationException("The runtime game disappeared.");
                if (stage == 1)
                {
                    if (Time.frameCount - firstFrame < 40 || Time.time - firstSimulation < .5f) return;
                    report.advancingFrames = Time.frameCount - firstFrame;
                    report.simulationSeconds = Time.time - firstSimulation;
                    Require(report.advancingFrames >= 30 && report.simulationSeconds > .5f, "runtime frames and simulation time advance");
                    Capture("Ready");
                    game.BeginRound();
                    Require(game.Session.Phase == LakePhase.Countdown && game.Session.CountdownRemaining > 2.9f, "normal three-second countdown begins");
                    report.countdown = true;
                    game.Session.Tick(3.01f);
                    Require(game.Session.Phase == LakePhase.Playing, "countdown enters Playing");
                    stage = 2;
                    return;
                }

                if (stage == 2)
                {
                    LakeBall first = game.Session.Balls.Find(b => b.Id == 0);
                    if (!first.Active) return;
                    Capture("Playing");
                    waitFrame = Time.frameCount;
                    stage = 21;
                    return;
                }

                if (stage == 21)
                {
                    // Start from a newly advanced frame after the blocking
                    // screenshot, so its render time cannot consume the punch.
                    if (Time.frameCount <= waitFrame) return;
                    LakeBall first = game.Session.Balls.Find(b => b.Id == 0);
                    Require(game.VerificationPunch(first.Id, true), "desktop glove animation launched toward first target");
                    punchAt = EditorApplication.timeSinceStartup;
                    stage = 3;
                    return;
                }

                if (stage == 3)
                {
                    if (game.Session.Hits == 0)
                    {
                        if (EditorApplication.timeSinceStartup - punchAt > 4)
                            throw new InvalidOperationException("The animated desktop glove did not hit via SweepSphere.");
                        return;
                    }
                    Require(game.Session.Hits == 1 && game.FeedbackEvents > 0, "animated sweep produces one hit and feedback");
                    report.desktopAnimationHit = true;
                    report.feedbackEvents = game.FeedbackEvents;
                    game.Session.Pause();
                    pausedAt = game.Session.Time;
                    game.Session.Tick(2f);
                    Require(game.Session.Phase == LakePhase.Paused && Mathf.Abs(game.Session.Time - pausedAt) < .0001f, "explicit paused Tick freezes clock");
                    Capture("Paused");
                    waitFrame = Time.frameCount;
                    stage = 4;
                    return;
                }

                if (stage == 4)
                {
                    if (Time.frameCount - waitFrame < 5) return;
                    Require(Mathf.Abs(game.Session.Time - pausedAt) < .0001f, "runtime Updates also preserve paused clock");
                    report.pauseFrozen = true;
                    game.Session.Resume();
                    Require(game.Session.Phase == LakePhase.Playing, "session resumes without losing targets");
                    report.resumed = true;
                    CompletePerfectRound();
                    waitFrame = Time.frameCount;
                    stage = 5;
                    return;
                }

                if (stage == 5)
                {
                    if (Time.frameCount - waitFrame < 2) return;
                    Capture("Results");
                    report.firstTargetPool = CountTargetVisuals();
                    Require(report.firstTargetPool == 28, "first complete round creates exactly 28 reusable target visuals");
                    game.BeginRound();
                    Require(game.Session.Score == 0 && game.Session.Hits == 0 && game.Session.GreenErrors == 0
                        && game.Session.Combo == 0 && game.Session.Time == 0 && game.Session.Phase == LakePhase.Countdown,
                        "retry clears transient score, clock and errors");
                    report.retryClean = true;
                    game.Session.Tick(63f);
                    Require(game.Session.Phase == LakePhase.Results && game.Session.Stars == 0
                        && game.Session.Hits == 0 && game.Session.Misses == 20 && game.Session.GreenAvoided == 8,
                        "no-input round fails with all 20 singles missed");
                    report.failureRound = true;
                    report.repeatedTargetPool = CountTargetVisuals();
                    Require(report.repeatedTargetPool == report.firstTargetPool && game.PresentedTargets == 28,
                        "repeat round reuses bounded target pool instead of growing it");
                    report.boundedTargetReuse = true;
                    game.ReturnToReady();
                    waitFrame = Time.frameCount;
                    stage = 6;
                    return;
                }

                if (stage == 6)
                {
                    if (Time.frameCount - waitFrame < 2) return;
                    Require(game.Session.Phase == LakePhase.Ready && game.Session.Score == 0, "return-to-ready remains playable after tests");
                    Require(errors.Count == 0, "no runtime Error, Exception or Assert logged");
                    Finish(true);
                }
            }
            catch (Exception e)
            {
                errors.Add(e.ToString());
                Finish(false);
            }
        }

        private static void CompletePerfectRound()
        {
            for (int slot = 0; slot < LakeSession.SingleCount; slot++)
            {
                float contactTime = slot * 3f + .5f;
                if (game.Session.Time < contactTime) game.Session.Tick(contactTime - game.Session.Time);
                LakeBall ball = game.Session.Balls.Find(b => b.Id == slot);
                if (!ball.Resolved) Require(game.Session.Hit(ball.Id, 1f), "scheduled valid contact " + slot);
            }
            game.Session.Tick(60f - game.Session.Time);
            Require(game.Session.Phase == LakePhase.Results && game.Session.Stars == 3
                && game.Session.Hits == 20 && game.Session.Misses == 0 && game.Session.GreenErrors == 0
                && game.Session.GreenAvoided == 8 && game.Session.Score == 2200,
                "deterministic full round reaches 2200 points and three stars");
            Require(game.PresentedTargets == 28, "all scheduled targets reached scene presentation");
            report.threeStarRound = true;
            report.hits = game.Session.Hits;
            report.greenAvoided = game.Session.GreenAvoided;
            report.greenErrors = game.Session.GreenErrors;
            report.score = game.Session.Score;
            report.stars = game.Session.Stars;
            report.presentedTargets = game.PresentedTargets;
            report.feedbackEvents = game.FeedbackEvents;
        }

        private static int CountTargetVisuals()
        {
            int count = 0;
            foreach (Transform t in game.View.transform.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Target ", StringComparison.Ordinal)) count++;
            return count;
        }

        private static string Folder
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Previews")); }
        }

        private static void Capture(string name)
        {
            Directory.CreateDirectory(Folder);
            Camera camera = game.viewCamera;
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture oldActive = RenderTexture.active;
            bool oldAsync = ShaderUtil.allowAsyncCompilation;
            var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                camera.targetTexture = target;
                camera.Render(); camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(Folder, "Lakeside-" + name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                ShaderUtil.allowAsyncCompilation = oldAsync;
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(target);
            }
        }

        private static void CheckV51ContactArt()
        {
            var art=game.View.GetComponent<LakeContactArt>();
            Require(art&&art.PooledCount==6,"V5.1 owns six reusable elemental contact slots");
            int rendererCount=art.GetComponentsInChildren<Renderer>(true).Length;
            int transformCount=art.GetComponentsInChildren<Transform>(true).Length;
            int systemCount=art.GetComponentsInChildren<ParticleSystem>(true).Length;
            var effectRenderers=new List<Renderer>();
            foreach(Transform child in art.transform)if(child.name.StartsWith("V51 contact pool "))effectRenderers.AddRange(child.GetComponentsInChildren<Renderer>(true));
            Require(effectRenderers.Count==art.PooledRendererCount&&effectRenderers.Count<=500&&systemCount==18,"micro, elemental and gold systems are batched into a fixed six-slot pool");
            var shaders=new HashSet<Shader>();bool unshadowed=true;int microSystems=0,holyRenderers=0;
            foreach(var renderer in effectRenderers)
            {
                if(renderer.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off||renderer.receiveShadows)unshadowed=false;
                if(renderer.sharedMaterial&&renderer.sharedMaterial.shader)shaders.Add(renderer.sharedMaterial.shader);
                if(renderer.name.StartsWith("V51 holy "))holyRenderers++;
                var particleRenderer=renderer as ParticleSystemRenderer;
                if(particleRenderer&&renderer.name.StartsWith("V51 micro "))
                {
                    microSystems++;var mesh=particleRenderer.mesh;
                    Require(mesh&&particleRenderer.renderMode==ParticleSystemRenderMode.Mesh&&Mathf.Abs(mesh.bounds.size.x-1)<.001f&&mesh.bounds.size.z>.03f,"micro chip is a normalized thick curved 3D mesh, not a flat card");
                    bool finite=true;foreach(var normal in mesh.normals)finite&=!float.IsNaN(normal.sqrMagnitude)&&!float.IsInfinity(normal.sqrMagnitude)&&normal.sqrMagnitude>.1f;
                    Require(finite,"micro normals are finite");
                }
            }
            foreach(var shader in shaders)Require(shader.isSupported&&!ShaderUtil.ShaderHasError(shader),"effect shader compiles: "+shader.name);
            Require(microSystems==6&&holyRenderers==102,"six batched micro systems and six seventeen-element holy pools are preallocated");
            Require(unshadowed&&art.GetComponentsInChildren<Light>(true).Length==0,"V5.1 creates no real lights or realtime effect shadows");
            game.View.ClearEffects();game.View.Burst(game.View.transform.position,LakePresentation.Blue,false,0);
            Require(art.LastElement=="Blue"&&art.LiveMicroCount>=200&&art.LiveMicroCount<=260&&art.LiveElementalCount>=180&&art.LiveGoldCount>=80&&art.LiveArcCount>=72&&art.LiveElementCount<=1200,"ordinary blue hit combines tiny shards, blue-white dust, branched arcs and readable gold within budget");
            game.View.ClearEffects();game.View.Burst(game.View.transform.position,LakePresentation.Red,false,0);
            int ordinaryGold=art.LiveGoldCount;
            Require(art.LastElement=="Red"&&art.LiveMicroCount>=200&&art.LiveMicroCount<=260&&art.LiveElementalCount>=600&&art.LiveArcCount==0&&art.LiveElementCount<=1200,"ordinary red hit uses at least six hundred discrete fire sparks without electrical arcs");
            game.View.ClearEffects();game.View.Burst(game.View.transform.position,LakePresentation.Red,false,5);
            Require(art.LastTier==5&&art.LiveGoldCount>ordinaryGold&&art.LiveMicroCount<=260&&art.LiveElementCount<=1200,"five-combo increases elemental and gold density within the same pool");
            game.View.ClearEffects();
            for(int i=0;i<3;i++)game.View.Burst(game.View.transform.TransformPoint(new Vector3((i-1)*.22f,0,0)),LakePresentation.Red,false,10);
            Require(art.LastTier==10&&art.ActiveCount==3&&art.LiveMicroCount<=780&&art.LiveElementalCount>=1800&&art.LiveElementCount<=3600&&art.PeakSingleElements<=1200,"three simultaneous highest-tier red hits stay inside the conservative 3600-element bound");
            game.View.ClearEffects();game.View.Burst(game.View.transform.position,LakePresentation.Green,true,0);
            Require(art.LastElement=="Error"&&art.LiveShardCount==24&&art.LiveMicroCount==0&&art.LiveElementalCount==0&&art.LiveGoldCount==0&&art.LiveArcCount==0&&art.LiveHolyCount==0&&art.LiveCoreCount==0&&art.LiveHaloCount==0&&art.LiveRingCount==0,"green error preserves twenty-four dark falling shells with no elemental or holy celebration");
            Require(art.GetComponentsInChildren<Renderer>(true).Length==rendererCount&&art.GetComponentsInChildren<Transform>(true).Length==transformCount&&art.GetComponentsInChildren<ParticleSystem>(true).Length==systemCount,"repeated element and tier switches reuse every particle system and renderer");
            Require(LakeContactArt.MaxTowardCameraSpeed<=.35f&&LakeContactArt.CameraClearance>=.5f&&LakeContactArt.CameraFadeDistance>LakeContactArt.CameraClearance,"shared desktop and XR effects retain camera speed and fade-clearance limits");
        }

        private static void CheckMenuInteractions()
        {
            var view=game.View;var center=view.ButtonCenterWorld(1);
            var ray=new Ray(center-view.transform.forward*.4f,view.transform.forward);
            int index;Vector3 point;
            Require(view.RaycastButton(ray,out index,out point)&&index==1,"world-space ray finds calibration button at actual scene pose");
            view.FocusButton(index);
            view.RaycastButton(new Ray(center,view.transform.up),out index,out point);
            Require(view.HoveredButton==1,"querying a second non-hitting hand does not clear focus");
            Require(LakesideGame.SelectMenuHand(0,1,-1,false,false)==0,"left menu focus survives an off-target right hand");
            Require(LakesideGame.SelectMenuHand(0,1,2,false,true)==1,"a new right trigger press takes menu ownership");
            Require(LakesideGame.SelectMenuHand(1,-1,-1,false,false)==-1,"no menu target clears selection");
            int activations=0;Action<int> counted=n=>activations++;view.ButtonPressed+=counted;
            try{view.TryRay(ray,true);view.TouchButton(center,true,Time.unscaledTime);view.TouchButton(center,false,Time.unscaledTime);}
            finally{view.ButtonPressed-=counted;}
            Require(activations==1,"trigger plus near-touch and both hands dispatch only one menu action per frame");
            view.ShowButtons(false,false,false);
            Require(!view.RaycastButton(ray,out index,out point),"hidden gameplay buttons cannot be selected");
            view.ShowButtons(true,true,true);view.FocusButton(-1);
            Require(!view.RaycastButton(new Ray(center+view.transform.forward,view.transform.forward),out index,out point),"menu ray pointing away from panel is rejected");
            var overlay=Shader.Find("FujiBoxing/PanelOverlay");
            Require(overlay&&overlay.isSupported&&!ShaderUtil.ShaderHasError(overlay),"HUD overlay shader compiles");
            foreach(var owner in Object.FindObjectsOfType<LakeGloveResources>())
            {
                Require(!owner.transform.Find(LakeGloveArt.ArmPlaceholderName),"long cylindrical arm has been removed");
                var cuff=owner.transform.Find(LakeGloveArt.ShortCuffName);
                Require(cuff&&cuff.GetComponent<MeshFilter>().sharedMesh.bounds.size.z<.05f,"glove retains only a short sleeve cuff");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks.Add(message);
        }

        private static void Finish(bool success)
        {
            if (finishing) return;
            finishing = true;
            SessionState.SetBool(Key + "Active", false);
            try
            {
                if (report == null) report = new Report { rules = SessionState.GetString(Key + "Rules", "") };
                DateTime started;
                if (DateTime.TryParse(SessionState.GetString(Key + "StartedUtc", ""), null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out started))
                    report.realtimeSeconds = (float)(DateTime.UtcNow - started.ToUniversalTime()).TotalSeconds;
                report.checks = checks.ToArray();
                report.errors = errors.ToArray();
                report.unavailableXR = unavailableXR.ToArray();
                report.screenshots = new[] { "Lakeside-Ready.png", "Lakeside-Playing.png", "Lakeside-Paused.png", "Lakeside-Results.png" };
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Path.Combine(Folder, "Lakeside-play-verification.json"), JsonUtility.ToJson(report, true));
                Time.captureFramerate = SessionState.GetInt(Key + "OldCaptureRate", 0);
                if (Application.isBatchMode) EditorApplication.Exit(success && errors.Count == 0 ? 0 : 1);
                else
                {
                    EditorApplication.isPlaying = false;
                    Debug.Log("Lake verification " + (success ? "passed" : "failed") + "; report saved to Previews.");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
