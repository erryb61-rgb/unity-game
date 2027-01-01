using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;

namespace FujiBoxing.EditorTools
{
    public static class LakesideBuild
    {
        [MenuItem("Fuji Boxing/Build Visual Rework V5.1 Windows")]
        public static void BuildVisualReworkV51()
        {
            const string directory="Builds/LakesideVisualReworkV51";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV51");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nText specification only; no supplied concept GIFs were used. Preview A is editor-only.";
            File.WriteAllText("Previews/LakesideReworkV51/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Build Visual Rework V5 Windows")]
        public static void BuildVisualReworkV5()
        {
            const string directory="Builds/LakesideVisualReworkV5";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV5");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nPreview A is editor-only and not part of the Player flow.";
            File.WriteAllText("Previews/LakesideReworkV5/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Build Visual Rework V4 Windows")]
        public static void BuildVisualReworkV4()
        {
            const string directory="Builds/LakesideVisualReworkV4";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV4");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nPreview A is editor-only and not part of the Player flow.";
            File.WriteAllText("Previews/LakesideReworkV4/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Build Visual Rework V3 Windows")]
        public static void BuildVisualReworkV3()
        {
            const string directory="Builds/LakesideVisualReworkV3";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV3");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nPreview A is editor-only and not part of the Player flow.";
            File.WriteAllText("Previews/LakesideReworkV3/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Build Visual Rework V2 Windows")]
        public static void BuildVisualReworkV2()
        {
            const string directory="Builds/LakesideVisualReworkV2";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV2");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nPreview A is editor-only and not part of the Player flow.";
            File.WriteAllText("Previews/LakesideReworkV2/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Build Visual Rework V1 Windows")]
        public static void BuildVisualRework()
        {
            const string directory="Builds/LakesideVisualReworkV1";
            Directory.CreateDirectory(directory);Directory.CreateDirectory("Previews/LakesideReworkV1");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},directory+"/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings+"\nEntry scene: Assets/Scenes/LakesideInitial.unity\nPreview A is editor-only and not part of the Player flow.";
            File.WriteAllText("Previews/LakesideReworkV1/build-report.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
        }
        [MenuItem("Fuji Boxing/Apply Lakeside Visual Polish")]
        public static void Polish()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/LakesideInitial.unity");
            LakeEnvironmentPolish.Apply();
            var cam=Camera.main;cam.allowHDR=true;
            if(!cam.GetComponent<LakeSceneLook>())cam.gameObject.AddComponent<LakeSceneLook>();
            // Keep runtime-created energy shaders available in a standalone Player.
            var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var included=graphics.FindProperty("m_AlwaysIncludedShaders");
            foreach(string name in new[]{"FujiBoxing/EnergySphere","FujiBoxing/LakeEnergySphere"})
            {
                var shader=Shader.Find(name);if(!shader)continue;bool found=false;
                for(int i=0;i<included.arraySize;i++)if(included.GetArrayElementAtIndex(i).objectReferenceValue==shader)found=true;
                if(!found){included.InsertArrayElementAtIndex(included.arraySize);included.GetArrayElementAtIndex(included.arraySize-1).objectReferenceValue=shader;}
            }
            graphics.ApplyModifiedPropertiesWithoutUndo();QualitySettings.antiAliasing=4;
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("LAKESIDE_POLISH_SCENE_SAVED");
        }
        [MenuItem("Fuji Boxing/Build Windows Player")]
        public static void BuildPlayer()
        {
            Directory.CreateDirectory("Builds/LakesidePolished");
            var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/LakesideInitial.unity"},"Builds/LakesidePolished/LakesideInitial.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
            var report="Result: "+result.summary.result+"\nBytes: "+result.summary.totalSize+"\nErrors: "+result.summary.totalErrors+"\nWarnings: "+result.summary.totalWarnings;
            File.WriteAllText("Previews/Lakeside-player-build.txt",report);
            if(result.summary.result!=BuildResult.Succeeded)throw new System.InvalidOperationException(report);
            Debug.Log("LAKESIDE_WINDOWS_BUILD_OK "+report);
        }
        [MenuItem("Fuji Boxing/Create Lakeside Initial Scene")]
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/FujiSpringWorld.unity");
            var cam=Camera.main;
            if(!cam)throw new System.InvalidOperationException("The saved landscape has no main camera.");
            foreach(var walk in Object.FindObjectsOfType<SceneWalkController>())
            { walk.enabled=false;var controller=walk.GetComponent<CharacterController>();if(controller)controller.enabled=false; }
            // Reflection and image effects use mono assumptions. Keep them off only in this XR game scene.
            foreach(var reflection in Object.FindObjectsOfType<FujiWaterReflection>())reflection.enabled=false;
            foreach(var grade in Object.FindObjectsOfType<FujiColorGrade>())grade.enabled=false;
            cam.nearClipPlane=.025f;cam.fieldOfView=62;
            var root=new GameObject("湖畔初练 · Game Session");
            var game=root.AddComponent<LakesideGame>();game.viewCamera=cam;
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/LakesideInitial.unity");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/LakesideInitial.unity",true),new EditorBuildSettingsScene("Assets/Scenes/FujiSpringWorld.unity",true)};
            PlayerSettings.companyName="bitting";PlayerSettings.productName="富士山拳击 · 湖畔初练";
            PlayerSettings.runInBackground=true;PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            AssetDatabase.SaveAssets();
            var checks=LakeRulesVerification.Run();
            Directory.CreateDirectory("Previews");File.WriteAllText("Previews/Lakeside-rules.txt",checks);
            Debug.Log("LAKESIDE_SCENE_CREATED: "+checks);
        }
    }
}
