using UnityEngine;
using UnityEngine.XR;

namespace FujiBoxing
{
    // Light bloom is desktop-only; VR uses the explicit world-space halos instead.
    [RequireComponent(typeof(Camera))]
    public sealed class LakeSceneLook : MonoBehaviour
    {
        Material bloom;
        FujiWaterReflection[] waters;
        bool configured, wasVR;
        Transform petalRoot;
        Transform[] petals;
        Vector3[] petalStarts;
        Material petalMaterial;
        Mesh petalMesh;
        float began;
        void Start()
        {
            var shader=Resources.Load<Shader>("LakeSoftBloom");
            if(shader&&shader.isSupported)bloom=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            GetComponent<Camera>().allowHDR=true;
            waters=FindObjectsOfType<FujiWaterReflection>(true);
            CreatePetals();
            Configure();
        }
        void Update()
        {
            if(!configured||wasVR!=XRSettings.isDeviceActive)Configure();
            if(petals==null)return;
            float time=Time.time-began;
            for(int i=0;i<petals.Length;i++)
            {
                float age=(time+i*.61f)%18;
                petals[i].localPosition=petalStarts[i]+new Vector3(age*.075f+Mathf.Sin(age*.8f+i)*.18f,-age*.13f,Mathf.Sin(age*.5f+i)*.14f);
                petals[i].localRotation=Quaternion.Euler(age*75+i*37,age*42+i*61,age*64+i*17);
            }
        }
        void CreatePetals()
        {
            began=Time.time;petalRoot=new GameObject("Drifting sakura petals").transform;
            petalRoot.position=transform.position;petalRoot.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
            petalMesh=new Mesh{name="Curved falling blossom petal"};
            petalMesh.vertices=new[]{new Vector3(0,-.015f,0),new Vector3(-.009f,-.003f,.002f),new Vector3(-.010f,.009f,.003f),new Vector3(-.004f,.015f,0),new Vector3(0,.011f,.002f),new Vector3(.004f,.015f,0),new Vector3(.010f,.009f,.003f),new Vector3(.009f,-.003f,.002f),new Vector3(0,0,.005f)};
            petalMesh.triangles=new[]{8,0,1,8,1,2,8,2,3,8,3,4,8,4,5,8,5,6,8,6,7,8,7,0};petalMesh.RecalculateNormals();
            petalMaterial=new Material(Shader.Find("Sprites/Default")){color=new Color(1,.75f,.80f,.78f)};
            var rng=new System.Random(53);petals=new Transform[18];petalStarts=new Vector3[18];
            for(int i=0;i<petals.Length;i++)
            {
                var go=new GameObject("Sakura petal "+i);go.layer=5;go.transform.SetParent(petalRoot,false);
                go.AddComponent<MeshFilter>().sharedMesh=petalMesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=petalMaterial;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                petals[i]=go.transform;petalStarts[i]=new Vector3((float)rng.NextDouble()*5-2.8f,1.25f+(float)rng.NextDouble(),2+(float)rng.NextDouble()*3);
            }
        }
        void Configure()
        {
            wasVR=XRSettings.isDeviceActive;configured=true;
            if(waters==null)return;
            foreach(var water in waters)
            {
                water.textureSize=1024;water.reflectionLayers=~((1<<4)|(1<<5));water.sourceCamera=GetComponent<Camera>();
                water.enabled=!wasVR;
                var r=water.GetComponent<Renderer>();
                var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);block.SetFloat("_ReflectionStrength",wasVR?.04f:.52f);block.SetFloat("_WaveStrength",.055f);r.SetPropertyBlock(block);
            }
        }
        void OnRenderImage(RenderTexture source,RenderTexture dest)
        {
            if(!bloom||XRSettings.isDeviceActive){Graphics.Blit(source,dest);return;}
            var a=RenderTexture.GetTemporary(Mathf.Max(1,source.width/2),Mathf.Max(1,source.height/2),0,RenderTextureFormat.DefaultHDR);
            var b=RenderTexture.GetTemporary(a.width,a.height,0,RenderTextureFormat.DefaultHDR);
            a.filterMode=b.filterMode=FilterMode.Bilinear;
            Graphics.Blit(source,a,bloom,0);
            bloom.SetVector("_BlurDirection",new Vector4(1f/a.width,0,0,0));Graphics.Blit(a,b,bloom,1);
            bloom.SetVector("_BlurDirection",new Vector4(0,1f/a.height,0,0));Graphics.Blit(b,a,bloom,1);
            bloom.SetTexture("_BloomTex",a);Graphics.Blit(source,dest,bloom,2);
            RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
        }
        void OnDestroy(){if(bloom)Destroy(bloom);if(petalRoot)Destroy(petalRoot.gameObject);if(petalMaterial)Destroy(petalMaterial);if(petalMesh)Destroy(petalMesh);}
    }
}
