using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class FujiRuntimeCheck
{
    const string Key="FujiRuntimeCheck.Active";
    static double began;
    static int startFrame;
    static float startSimulation;
    static Vector3 startPosition;
    static List<string> errors=new List<string>();
    [Serializable] class Report
    {
        public int advancingFrames,renderers,groundChecks,groundHits;
        public float realtimeSeconds,simulationSeconds;
        public bool playerGrounded,allMaterialsSupported;
        public Vector3 playerStart,playerEnd;
        public string[] errors;
    }
    static FujiRuntimeCheck(){EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}
    public static void BatchBegin()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FujiSpringWorld.unity");
        FujiScenePreview.Capture();
        SessionState.SetBool(Key+"Batch",true);
        Begin();
    }
    [MenuItem("Fuji Scene/Verify Runtime and Ground")]
    public static void Begin()
    {
        if(EditorApplication.isPlaying)return;
        SessionState.SetBool(Key,true);SessionState.SetBool(Key+"Started",false);
        EditorApplication.isPlaying=true;
    }
    static void Log(string text,string trace,LogType type)
    {
        if(SessionState.GetBool(Key,false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))errors.Add(text);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||!Application.isPlaying||EditorApplication.isCompiling)return;
        if(SessionState.GetBool(Key+"Batch",false))Time.captureFramerate=60;
        var p=UnityEngine.Object.FindObjectOfType<SceneWalkController>();if(p==null)return;
        if(Time.frameCount<20||Time.timeSinceLevelLoad<.5f)return;
        if(!SessionState.GetBool(Key+"Started",false))
        {
            began=EditorApplication.timeSinceStartup;startFrame=Time.frameCount;startPosition=p.transform.position;startSimulation=Time.time;
            SessionState.SetBool(Key+"Started",true);return;
        }
        if(Time.frameCount-startFrame<90||Time.time-startSimulation<2f)return;
        var report=new Report();report.advancingFrames=Time.frameCount-startFrame;report.realtimeSeconds=(float)(EditorApplication.timeSinceStartup-began);
        report.simulationSeconds=Time.time-startSimulation;
        report.playerStart=startPosition;report.playerEnd=p.transform.position;report.playerGrounded=p.GetComponent<CharacterController>().isGrounded;
        var renders=UnityEngine.Object.FindObjectsOfType<Renderer>();report.renderers=renders.Length;report.allMaterialsSupported=true;
        foreach(var r in renders)foreach(var m in r.sharedMaterials)if(m==null||m.shader==null||!m.shader.isSupported||ShaderUtil.ShaderHasError(m.shader))report.allMaterialsSupported=false;
        Vector2[] spots={new Vector2(0,-54),new Vector2(-83,-285),new Vector2(-53,-150),new Vector2(-174,38),new Vector2(-238,-61),new Vector2(175,82),new Vector2(205,30),new Vector2(205,88),new Vector2(0,194),new Vector2(130,-170)};
        foreach(var s in spots){report.groundChecks++;if(Physics.Raycast(new Vector3(s.x,100,s.y),Vector3.down,150,~(1<<4)))report.groundHits++;}
        report.errors=errors.ToArray();Directory.CreateDirectory("Previews");File.WriteAllText("Previews/runtime-check.json",JsonUtility.ToJson(report,true));
        SessionState.SetBool(Key,false);
        if(SessionState.GetBool(Key+"Batch",false))
        {
            SessionState.SetBool(Key+"Batch",false);
            EditorApplication.Exit(report.errors.Length==0&&report.allMaterialsSupported&&report.groundHits==report.groundChecks&&report.playerGrounded?0:1);
            return;
        }
        EditorApplication.isPlaying=false;
        Debug.Log("FUJI_RUNTIME_CHECK_SAVED");
    }
}
