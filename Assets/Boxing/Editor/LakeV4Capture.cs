using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FujiBoxing.EditorTools
{
    // A is an explicitly labelled visual-only preview. B/C/D use unchanged formal rules.
    [InitializeOnLoad]
    public static class LakeV4Capture
    {
        const string Key="Lake.ReworkV4Capture";
        static string Folder { get { return SessionState.GetString(Key+"Folder","Previews/LakesideReworkV4"); } }
        static LakesideGame game;static int stage,frame,hitFrame;
        static readonly List<string> errors=new List<string>(),evidence=new List<string>();
        static readonly List<GameObject> preview=new List<GameObject>();
        static LakeV4Capture(){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        static int nextTarget;static float largestPop;static int lastPopFrame;
        public static void Begin()
        {
            errors.Clear();evidence.Clear();preview.Clear();game=null;stage=0;nextTarget=0;largestPop=1;lastPopFrame=-1;
            SessionState.SetString(Key+"Folder","Previews/LakesideReworkV4");
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/LakesideInitial.unity");
            LakeV4Environment.Apply();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Directory.CreateDirectory(Folder);
            SessionState.SetBool(Key,true);SessionState.SetString(Key+"Start",DateTime.UtcNow.ToString("O"));EditorApplication.EnterPlaymode();
        }
        static void Log(string text,string trace,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception))errors.Add(text);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false))return;
            try
            {
                if((DateTime.UtcNow-DateTime.Parse(SessionState.GetString(Key+"Start",DateTime.UtcNow.ToString("O")))).TotalSeconds>300)throw new TimeoutException("Capture timed out at stage "+stage);
                if(!Application.isPlaying)return;
                if(!game){game=Object.FindObjectOfType<LakesideGame>();if(!game||game.Session==null)return;game.VerificationMode=true;game.CaptureClock=true;Time.captureFramerate=60;frame=Time.frameCount;stage=0;return;}
                if(stage==0&&Time.frameCount-frame>18)
                {
                    game.enabled=false;
                    var positions=new[]{new Vector3(-.67f,.12f,0),new Vector3(-.34f,-.10f,0),new Vector3(-.02f,.13f,0),new Vector3(.31f,-.15f,0),new Vector3(.66f,.04f,0)};
                    var kinds=new[]{BallKind.Blue,BallKind.Red,BallKind.Blue,BallKind.Red,BallKind.Green};
                    for(int i=0;i<5;i++){var target=game.View.CreateTarget(kinds[i],1000+i);target.transform.localPosition=positions[i];preview.Add(target);}
                    frame=Time.frameCount;stage=1;return;
                }
                if(stage==1)
                {
                    game.View.Display("湖畔初练","","得分 0 连击 0","剩余 60秒","A · 独立视觉验收预览（非正式关卡出球）","","","");game.View.SetCenterText("");game.View.ShowButtons(false,false,false);
                    foreach(var target in preview)game.View.TargetProgress(target,.85f,false,false);
                    if(Time.frameCount-frame<30)return;
                    Capture("A-VisualPreview-5Balls.png","Visual-only five-target preview; not the formal spawn schedule.");
                    game.View.ClearTargets();preview.Clear();game.enabled=true;game.BeginRound();game.Session.Tick(3);frame=Time.frameCount;stage=2;return;
                }
                if(stage==2&&game.Session.Time>.65f)
                {Capture("B-Formal-Playing.png","Formal session, original spawn schedule.");if(!game.VerificationPunch(0,true))throw new Exception("First formal punch failed to launch");stage=3;return;}
                if(stage==3&&game.Session.Hits==nextTarget+1){hitFrame=Time.frameCount;stage=4;}
                if(stage==4&&nextTarget==0&&lastPopFrame!=Time.frameCount)
                {
                    lastPopFrame=Time.frameCount;
                    foreach(var text in game.View.GetComponentsInChildren<TextMesh>())if(text.name=="Floating score")largestPop=Mathf.Max(largestPop,text.transform.parent.localScale.x);
                }
                if(stage==4&&Time.frameCount-hitFrame>=8)
                {
                    if(nextTarget==0)
                    {
                        if(largestPop<1.10f)throw new Exception("Score pop never became visibly larger");
                        foreach(var text in game.View.GetComponentsInChildren<TextMesh>())if(text.name=="Floating score"&&Mathf.Abs(text.transform.parent.localScale.x-1)>.01f)throw new Exception("Score pop did not return to original scale after 0.1 seconds");
                        evidence.Add("First actual hit score pop sampled peak="+largestPop+"; expected 0.1-second pop then original scale.");
                        Capture("C-Formal-Hit.png","Formal normal hit, original swept contact, eight frames after resolution.");
                    }
                    if(nextTarget==4){if(game.Session.Combo!=5)throw new Exception("Combo five was not earned");Capture("E-Combo5-GoldHit.png","Fifth consecutive formal swept hit; gold enlarged ring.");}
                    if(nextTarget==9){if(game.Session.Combo!=10)throw new Exception("Combo ten was not earned");
                        var edgeArt=game.viewCamera.transform.Find("V3 peripheral feedback only");
                        if(!edgeArt||!edgeArt.gameObject.activeInHierarchy)throw new Exception("Gold edge was absent");
                        var edgeMaterial=edgeArt.GetComponent<Renderer>().sharedMaterial;
                        if(edgeMaterial.color.a<.12f||edgeMaterial.GetFloat("_EdgeWidth")<.07f)throw new Exception("Gold edge was not strengthened");
                        evidence.Add("Gold edge alpha="+edgeMaterial.color.a+", width="+edgeMaterial.GetFloat("_EdgeWidth"));
                        Capture("F-Combo10-GoldEdge.png","Tenth consecutive formal swept hit; restrained gold screen edges.");}
                    nextTarget++;stage=5;return;
                }
                if(stage==5&&nextTarget<11&&game.Session.Time>nextTarget*3f+.65f)
                {if(!game.VerificationPunch(nextTarget,nextTarget%2==0))throw new Exception("Formal punch failed: "+nextTarget);stage=3;return;}
                if(stage==5&&nextTarget>=11&&game.Session.Time>33.85f)
                {if(!game.VerificationPunch(24,true))throw new Exception("Green contact failed");stage=7;return;}
                if(stage==7&&game.Session.GreenErrors==1){hitFrame=Time.frameCount;stage=8;}
                if(stage==8&&Time.frameCount-hitFrame>=3)
                {
                    if(game.Session.Combo!=0)throw new Exception("Green contact did not reset combo");
                    var edge=game.viewCamera.GetComponent<LakeEdgeFeedback>();
                    if(!edge||!edge.ErrorFlashActive)throw new Exception("Red peripheral warning was absent at green contact");
                    Capture("D-Formal-GreenWarning.png","Formal green contact; amber impact plus red edge warning, original combo reset.");stage=9;
                }
                if(stage==9&&Time.frameCount-hitFrame>=14)
                {
                    if(game.viewCamera.GetComponent<LakeEdgeFeedback>().ErrorFlashActive)throw new Exception("Red flash exceeded 0.2 simulation seconds");
                    evidence.Add("Red edge flash is inactive after fourteen 60Hz simulation frames; duration setting="+LakeEdgeFeedback.ErrorDuration);
                    File.WriteAllText(Folder+"/capture-evidence.txt",string.Join("\n",evidence)+"\nResolution: 1920x1080\nCamera position: "+game.viewCamera.transform.position+"\nCamera rotation: "+game.viewCamera.transform.eulerAngles+"\nCamera FOV: "+game.viewCamera.fieldOfView+"\nBuilt-in pipeline: "+(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null)+"\nQuality MSAA: "+QualitySettings.antiAliasing+"\nCapture MSAA: 4\nClock: fixed 60 simulation frames/s; original session timeline, no realtime performance claim.\nNo compositing, retouching or concept background.\nHeadset active: "+game.VRMode+"\nErrors: "+string.Join("\n",errors));Finish(errors.Count==0);return;
                }
            }
            catch(Exception e){File.WriteAllText(Folder+"/capture-evidence.txt",e+"\n"+string.Join("\n",errors));Finish(false);}
        }
        static void Capture(string name,string scope)
        {
            if((name.StartsWith("C-")||name.StartsWith("D-")||name.StartsWith("E-")||name.StartsWith("F-"))&&game.View.ActiveEffectCount==0)
                throw new InvalidOperationException("Contact evidence must contain active feedback.");
            var camera=game.viewCamera;var previous=camera.targetTexture;var active=RenderTexture.active;
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try{ShaderUtil.allowAsyncCompilation=false;camera.targetTexture=target;camera.Render();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(Folder+"/"+name,image.EncodeToPNG());evidence.Add(name+" | "+scope+" | phase="+game.Session.Phase+", time="+game.Session.Time+", score="+game.Session.Score+", combo="+game.Session.Combo+", hits="+game.Session.Hits+", greenErrors="+game.Session.GreenErrors+", activeFeedbackSlots="+game.View.ActiveEffectCount);}
            finally{camera.targetTexture=previous;RenderTexture.active=active;Object.DestroyImmediate(image);Object.DestroyImmediate(target);}
        }
        static void Finish(bool ok){SessionState.SetBool(Key,false);Time.captureFramerate=0;EditorApplication.Exit(ok?0:1);}
    }
}
