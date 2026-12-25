using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    [InitializeOnLoad]
    public static class LakeAnimationPreview
    {
        const string Key="Lake.AnimationPreview";
        static LakesideGame game;
        static int firstFrame, lastFrame=-1, saved, initialFrame;
        static bool started;
        static readonly HashSet<int> punched=new HashSet<int>();
        static RenderTexture rt;
        static Texture2D image;
        static readonly List<string> errors=new List<string>();
        static string Folder=>Path.GetFullPath("Previews/AnimationFrames");
        static LakeAnimationPreview(){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
        public static void Begin()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LakesideInitial.unity");
            SessionState.SetBool(Key,true);SessionState.SetString(Key+"Since",DateTime.UtcNow.ToString("O"));
            EditorApplication.EnterPlaymode();
        }
        static void Log(string msg,string trace,LogType type){if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception))errors.Add(msg);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false))return;
            if((DateTime.UtcNow-DateTime.Parse(SessionState.GetString(Key+"Since",DateTime.UtcNow.ToString("O"))).ToUniversalTime()).TotalSeconds>240){Finish(false,"Preview timeout");return;}
            if(!Application.isPlaying)return;
            try
            {
                if(!game)
                {
                    game=Object.FindObjectOfType<LakesideGame>();if(!game||game.Session==null)return;
                    game.VerificationMode=true;game.CaptureClock=true;Time.captureFramerate=30;initialFrame=Time.frameCount;
                    Directory.CreateDirectory(Folder);ShaderUtil.allowAsyncCompilation=false;
                    rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
                    image=new Texture2D(1280,720,TextureFormat.RGB24,false);return;
                }
                if(!started)
                {
                    if(Time.frameCount-initialFrame<15)return;
                    game.BeginRound();game.Session.Tick(3);started=true;firstFrame=Time.frameCount;return;
                }
                if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
                foreach(var ball in game.Session.Balls)
                    if(ball.Active&&!ball.Resolved&&ball.Kind!=BallKind.Green&&game.Session.Time>ball.ActiveAt+.42f&&!punched.Contains(ball.Id))
                    {if(game.VerificationPunch(ball.Id,ball.Slot%2==0))punched.Add(ball.Id);}
                Capture();saved++;
                if(saved>=300)Finish(errors.Count==0,"Captured 300 real Unity animation frames at 30fps; automated desktop glove input, no recorded sound, not headset footage.");
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static void Capture()
        {
            var cam=game.viewCamera;var prev=cam.targetTexture;var active=RenderTexture.active;
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Folder,$"frame-{saved:0000}.jpg"),image.EncodeToJPG(92));
                if(saved==29||saved==209)File.WriteAllBytes(Path.GetFullPath(saved==29?"Previews/Lakeside-Polished-Impact.png":"Previews/Lakeside-Polished-Judgement.png"),image.EncodeToPNG());}
            finally{cam.targetTexture=prev;RenderTexture.active=active;}
        }
        static void Finish(bool success,string message)
        {
            SessionState.SetBool(Key,false);
            if(rt)Object.DestroyImmediate(rt);if(image)Object.DestroyImmediate(image);
            File.WriteAllText("Previews/Lakeside-animation-preview.txt",message+"\nFrames: "+saved+"\nSimulationSeconds: "+(game?game.Session.Time:0)+"\nHits: "+(game?game.Session.Hits:0)+"\nErrors: "+string.Join("\n",errors));
            EditorApplication.Exit(success?0:1);
        }
    }
}
