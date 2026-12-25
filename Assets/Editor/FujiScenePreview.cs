using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Captures the actual Unity renderer; also available for later scene reviews.
public static class FujiScenePreview
{
    [MenuItem("Fuji Scene/Save Four Direction Previews")]
    public static void Capture()
    {
        if(Camera.main==null)EditorSceneManager.OpenScene("Assets/Scenes/FujiSpringWorld.unity");
        var cam=Camera.main;if(cam==null)return;
        string folder=Path.GetFullPath("Previews");Directory.CreateDirectory(folder);
        Vector3 pos=cam.transform.position;Quaternion rot=cam.transform.rotation;var oldTarget=cam.targetTexture;
        var oldActive=RenderTexture.active;float oldFov=cam.fieldOfView;bool oldAsync=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        try
        {
            var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.antiAliasing=4;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            cam.targetTexture=rt;
            Vector3[] spots={pos,new Vector3(205,FujiRealism.Ground(205,-9)+2,-9),new Vector3(-70,FujiRealism.Ground(-70,-180)+2,-180),new Vector3(-237,FujiRealism.Ground(-237,-52)+2,-52)};
            Vector3[] targets={pos+Quaternion.Euler(3,7,0)*Vector3.forward*100,new Vector3(205,FujiRealism.Ground(205,88)+23,88),new Vector3(-140,8,-225),new Vector3(-260,5,-100)};
            string[] names={"North-Fuji-Lake","East-Pagoda","South-Village","West-Forest"};
            for(int i=0;i<4;i++)
            {
                cam.transform.position=spots[i];cam.transform.LookAt(targets[i]);cam.fieldOfView=i==0?66:65;
                foreach(var water in Object.FindObjectsOfType<FujiWaterReflection>())water.RenderReflection(cam);
                cam.Render();cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(folder,names[i]+".png"),image.EncodeToPNG());
            }
            Object.DestroyImmediate(image);Object.DestroyImmediate(rt);
        }
        finally{cam.transform.position=pos;cam.transform.rotation=rot;cam.targetTexture=oldTarget;cam.fieldOfView=oldFov;RenderTexture.active=oldActive;ShaderUtil.allowAsyncCompilation=oldAsync;}
        Debug.Log("FUJI_PREVIEWS_SAVED "+folder);
    }
}
