using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    /// <summary>Edits only the open game scene; all new visual assets have durable project references.</summary>
    public static class LakeEnvironmentPolish
    {
        const string Out="Assets/Boxing/Art/Environment";
        const string RootName="Lake | Polished spring foreground";
        static Transform frame;
        static Vector3 cameraPosition;
        static System.Random random;
        static float ground;
        static readonly List<Mesh> generated=new List<Mesh>();

        public static void Apply()
        {
            var cam=Camera.main;
            if(!cam)throw new InvalidOperationException("Lakeside polish needs the saved main camera.");
            var old=GameObject.Find(RootName);if(old)Object.DestroyImmediate(old);
            Directory.CreateDirectory(Out);AssetDatabase.Refresh();
            random=new System.Random(4283);generated.Clear();cameraPosition=cam.transform.position;
            ground=FujiRealism.Ground(cameraPosition.x,cameraPosition.z);
            frame=new GameObject(RootName).transform;
            frame.position=cameraPosition;
            Vector3 heading=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            if(heading.sqrMagnitude<.5f)heading=Vector3.forward;
            frame.rotation=Quaternion.LookRotation(heading);
            RetintAndClipMeadow();
            BuildTerrace();
            BuildBranchFrame();
            TuneLakeAndLight();
            BuildDistantClouds();
            AssetDatabase.SaveAssets();
            Debug.Log("LAKE_ENVIRONMENT_POLISH_OK: terrace, blossom framing, restrained meadow palette, softer water and daylight.");
        }

        static float Rand(float a,float b){return Mathf.Lerp(a,b,(float)random.NextDouble());}
        static Material SaveMaterial(Material source,string label)
        {
            string p=Out+"/"+label+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(!material){material=source?new Material(source):new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,p);}
            else if(source&&source!=material)EditorUtility.CopySerialized(source,material);
            material.name=label;material.enableInstancing=true;EditorUtility.SetDirty(material);return material;
        }
        static Mesh SaveMesh(Mesh source,string label)
        {
            source.name=label;source.RecalculateBounds();
            if(source.uv.Length==source.vertexCount)source.RecalculateTangents();
            string path=Out+"/"+label+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset){EditorUtility.CopySerialized(source,asset);Object.DestroyImmediate(source);EditorUtility.SetDirty(asset);return asset;}
            AssetDatabase.CreateAsset(source,path);return source;
        }
        static GameObject MeshObject(string label,Mesh mesh,Material material,Transform parent)
        {
            var go=new GameObject(label);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
            return go;
        }
        static Material Source(string name){return AssetDatabase.LoadAssetAtPath<Material>("Assets/FujiRealism/Materials/"+name+".mat");}

        static void RetintAndClipMeadow()
        {
            var shader=Shader.Find("FujiBoxing/Soft Spring Foliage");
            var swaps=new Dictionary<Material,Material>();int index=0;
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                string n=renderer.gameObject.name.ToLowerInvariant();
                if(!n.Contains("phlox")&&!n.Contains("shibazakura"))continue;
                var mats=renderer.sharedMaterials;
                bool flowerSurface=!n.Contains("ground foliage");
                for(int i=0;i<mats.Length;i++)if(mats[i]&&flowerSurface)
                {
                    Material softened;
                    if(!swaps.TryGetValue(mats[i],out softened))
                    {
                        string label=mats[i].name.IndexOf("cushion",StringComparison.OrdinalIgnoreCase)>=0?"Lake_PhloxCushion":"Lake_PhloxPetals";
                        softened=SaveMaterial(mats[i],label);
                        if(shader)softened.shader=shader;
                        softened.SetColor("_Color",new Color(.94f,.92f,.96f,1));
                        softened.SetFloat("_Saturation",.52f);softened.SetFloat("_Wind",.017f);softened.SetFloat("_Translucency",.035f);
                        swaps[mats[i]]=softened;
                    }
                    mats[i]=softened;
                }
                renderer.sharedMaterials=mats;
                var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                Mesh original=filter.sharedMesh;var v=original.vertices;var t=original.triangles;var kept=new List<int>(t.Length);
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 world=renderer.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3);
                    Vector3 p=frame.InverseTransformPoint(world);
                    if(p.x>-3.65f&&p.x<3.65f&&p.z>-1.8f&&p.z<5.4f)continue;
                    kept.Add(t[i]);kept.Add(t[i+1]);kept.Add(t[i+2]);
                }
                if(kept.Count==t.Length)continue;
                var clipped=Object.Instantiate(original);clipped.triangles=kept.ToArray();
                filter.sharedMesh=SaveMesh(clipped,"Lake_MeadowClipped_"+index++);
            }
        }

        static void BuildTerrace()
        {
            float y=ground-cameraPosition.y+.065f;
            var stone=SaveMaterial(Source("Weathered terrace stone"),"Lake_WeatheredPaving");
            stone.color=new Color(.64f,.66f,.65f);stone.SetFloat("_Glossiness",.22f);stone.SetFloat("_BumpScale",.55f);
            var mortar=SaveMaterial(null,"Lake_RecessedMortar");mortar.color=new Color(.23f,.25f,.23f);mortar.SetFloat("_Glossiness",.12f);
            var baseMesh=new Geometry();baseMesh.Box(new Vector3(0,y-.115f,1.8f),new Vector3(7.3f,.17f,7.25f),Quaternion.identity);
            MeshObject("Recessed stone terrace",SaveMesh(baseMesh.Mesh(),"Lake_TerraceMortarMesh"),mortar,frame);
            var groups=new[]{new Geometry(),new Geometry(),new Geometry()};
            for(int z=0;z<11;z++)for(int x=0;x<10;x++)
            {
                float px=(x-4.5f)*.72f+(z%2==0?.06f:-.06f);
                float pz=-1.45f+z*.64f;
                var p=new Vector3(px,y+Rand(-.006f,.006f),pz);
                groups[(x+z*2)%3].BeveledSlab(p,new Vector3(.695f,.11f,.612f),.027f,Quaternion.Euler(0,Rand(-.9f,.9f),0));
            }
            for(int i=0;i<3;i++)
            {
                var m=SaveMaterial(stone,"Lake_PavingTone_"+i);m.color=Color.Lerp(new Color(.58f,.61f,.63f),new Color(.77f,.75f,.69f),i*.45f);
                MeshObject("Hand laid weathered slabs "+i,SaveMesh(groups[i].Mesh(),"Lake_PavingMesh_"+i),m,frame);
            }
            // The paving is visual only: the original continuous terrain remains the sole ground collider.
            var rockSource=GameObject.Find("Shore boulder");
            if(rockSource&&rockSource.GetComponent<MeshFilter>())
            {
                var mesh=rockSource.GetComponent<MeshFilter>().sharedMesh;
                var m=SaveMaterial(Source("Photoscanned boulder"),"Lake_TerraceEdgestone");m.color=new Color(.60f,.62f,.59f);
                for(int i=0;i<30;i++)
                {
                    bool side=i<20;float sign=i%2==0?-1:1;
                    var p=side?new Vector3(sign*3.75f,y-.12f,-1.5f+(i/2)*.69f):new Vector3(-3.2f+(i-20)*.72f,y-.12f,5.63f);
                    var go=MeshObject("Irregular terrace border stone",mesh,m,frame);go.transform.localPosition=p;
                    go.transform.localScale=new Vector3(Rand(.27f,.45f),Rand(.16f,.25f),Rand(.23f,.38f));go.transform.localRotation=Quaternion.Euler(Rand(-9,9),Rand(0,360),Rand(-10,10));
                }
            }
        }

        static void BuildBranchFrame()
        {
            var bark=SaveMaterial(Source("Cherry and pine ridged bark"),"Lake_NearCherryBark");bark.color=new Color(.34f,.25f,.21f);bark.SetFloat("_Glossiness",.18f);
            var pink=SaveMaterial(null,"Lake_NearCherryPink");pink.color=new Color(.99f,.74f,.82f);pink.SetFloat("_Glossiness",.28f);
            var white=SaveMaterial(null,"Lake_NearCherryIvory");white.color=new Color(1,.91f,.91f);white.SetFloat("_Glossiness",.30f);
            var pollen=SaveMaterial(null,"Lake_CherryPollen");pollen.color=new Color(.93f,.65f,.29f);pollen.SetFloat("_Glossiness",.15f);
            var branches=new Geometry();var a=new Geometry();var b=new Geometry();var centers=new Geometry();
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 start=new Vector3(side*2.25f,.47f,2.50f),bend=new Vector3(side*1.77f,1.03f,2.64f),end=new Vector3(side*.55f,1.52f,2.67f);
                branches.Limb(new Vector3(side*3.8f,-.12f,2.40f),start,.12f,.075f,12);
                branches.Limb(start,bend,.075f,.050f,10);branches.Limb(bend,end,.05f,.018f,10);
                for(int i=0;i<13;i++)
                {
                    float t=(i+.4f)/13;Vector3 on=t<.4f?Vector3.Lerp(start,bend,t/.4f):Vector3.Lerp(bend,end,(t-.4f)/.6f);
                    var twig=on+new Vector3(Rand(-.19f,.19f),Rand(-.30f,.23f),Rand(-.25f,.13f));
                    branches.Limb(on,twig,.017f,.004f,7);
                    for(int j=0;j<22;j++)
                    {
                        Vector3 c=Vector3.Lerp(on,twig,Rand(.30f,1.15f))+new Vector3(Rand(-.11f,.11f),Rand(-.10f,.10f),Rand(-.07f,.07f));
                        float radius=Rand(.027f,.049f);Quaternion rot=Quaternion.Euler(Rand(-35,35),Rand(-30,30),Rand(0,360));
                        (j%3==0?b:a).Flower(c,radius,rot);centers.FlowerCenter(c, radius*.12f,rot);
                    }
                }
            }
            MeshObject("Cherry branches framing the view",SaveMesh(branches.Mesh(),"Lake_CherryBranches"),bark,frame);
            MeshObject("Soft pink five petal blossoms",SaveMesh(a.Mesh(),"Lake_CherryPinkBlossoms"),pink,frame);
            MeshObject("Ivory five petal blossoms",SaveMesh(b.Mesh(),"Lake_CherryIvoryBlossoms"),white,frame);
            MeshObject("Blossom golden stamens",SaveMesh(centers.Mesh(),"Lake_CherryStamens"),pollen,frame);
        }

        static void TuneLakeAndLight()
        {
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                if(renderer.gameObject.name.StartsWith("Lake | planar"))
                {
                    var m=SaveMaterial(renderer.sharedMaterial,"Lake_SofterWater");
                    m.SetColor("_DeepColor",new Color(.025f,.14f,.23f));m.SetColor("_ShallowColor",new Color(.12f,.30f,.35f));
                    m.SetFloat("_WaveStrength",.075f);m.SetFloat("_ReflectionStrength",.45f);renderer.sharedMaterial=m;
                }
                if(renderer.gameObject.name=="Lake_WoodenBalustrade")
                {
                    var m=SaveMaterial(renderer.sharedMaterial,"Lake_CloseBalustrade");m.color=new Color(.49f,.35f,.23f);m.SetFloat("_Glossiness",.26f);renderer.sharedMaterial=m;
                }
            }
            var sun=RenderSettings.sun;
            if(sun){sun.color=new Color(1,.956f,.90f);sun.intensity=1.20f;sun.shadowStrength=.73f;sun.shadowBias=.035f;}
            RenderSettings.ambientSkyColor=new Color(.47f,.61f,.78f);RenderSettings.ambientEquatorColor=new Color(.44f,.47f,.49f);RenderSettings.ambientGroundColor=new Color(.24f,.23f,.20f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00035f;RenderSettings.fogColor=new Color(.63f,.75f,.86f);
            if(RenderSettings.skybox){var sky=SaveMaterial(RenderSettings.skybox,"Lake_ClearMorningSky");if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",1.14f);if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",new Color(.48f,.62f,.79f));RenderSettings.skybox=sky;}
        }

        static void BuildDistantClouds()
        {
            var mat=SaveMaterial(null,"Lake_ThinClouds");mat.shader=Shader.Find("Sprites/Default");mat.color=new Color(1,.99f,.98f,.27f);mat.renderQueue=2900;
            var mesh=new Geometry();
            for(int group=0;group<3;group++)
            {
                float cx=group==0?-165:group==1?160:280;float cy=group==0?112:group==1?160:95;float cz=group==0?440:group==1?600:660;
                for(int p=0;p<9;p++)
                {
                    Vector3 center=new Vector3(cx+Rand(-35,35),cy+Rand(-4,6),cz+Rand(-8,8));
                    mesh.SoftDisc(center,Rand(16,27),Rand(3,7));
                }
            }
            var go=MeshObject("Thin spring clouds beyond the lake",SaveMesh(mesh.Mesh(),"Lake_ThinCloudMesh"),mat,frame);
            var r=go.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }

        sealed class Geometry
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<Color> color=new List<Color>();readonly List<int> t=new List<int>();
            void Vertex(Vector3 p,Vector2 u,Color c){v.Add(p);uv.Add(u);color.Add(c);}
            public Mesh Mesh(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(color);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {int n=v.Count;Vertex(a,new Vector2(a.x,a.z),Color.white);Vertex(b,new Vector2(b.x,b.z),Color.white);Vertex(c,new Vector2(c.x,c.z),Color.white);Vertex(d,new Vector2(d.x,d.z),Color.white);t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            public void Box(Vector3 center,Vector3 size,Quaternion q)
            {
                Vector3 h=size*.5f;Vector3[] p={new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,-h.y,h.z),new Vector3(-h.x,-h.y,h.z),new Vector3(-h.x,h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z)};
                for(int i=0;i<p.Length;i++)p[i]=center+q*p[i];
                Quad(p[4],p[7],p[6],p[5]);Quad(p[0],p[1],p[2],p[3]);Quad(p[0],p[4],p[5],p[1]);Quad(p[1],p[5],p[6],p[2]);Quad(p[2],p[6],p[7],p[3]);Quad(p[3],p[7],p[4],p[0]);
            }
            public void BeveledSlab(Vector3 center,Vector3 size,float bevel,Quaternion q)
            {
                float x=size.x*.5f,z=size.z*.5f,h=size.y*.5f;
                Vector3[] ring={new Vector3(-x+bevel,0,-z),new Vector3(x-bevel,0,-z),new Vector3(x,0,-z+bevel),new Vector3(x,0,z-bevel),new Vector3(x-bevel,0,z),new Vector3(-x+bevel,0,z),new Vector3(-x,0,z-bevel),new Vector3(-x,0,-z+bevel)};
                for(int i=0;i<8;i++)
                {
                    int j=(i+1)%8;Vector3 a=ring[i],b=ring[j];Vector3 ai=a.normalized*bevel,bi=b.normalized*bevel;
                    Vector3 lowA=center+q*(a+Vector3.down*h),lowB=center+q*(b+Vector3.down*h),edgeA=center+q*(a+Vector3.up*(h-bevel)),edgeB=center+q*(b+Vector3.up*(h-bevel));
                    Vector3 topA=center+q*(a-ai+Vector3.up*h),topB=center+q*(b-bi+Vector3.up*h);
                    Quad(lowB,lowA,edgeA,edgeB);Quad(edgeB,edgeA,topA,topB);
                    int n=v.Count;Vertex(center+q*(Vector3.up*h),new Vector2(center.x,center.z),Color.white);Vertex(topB,new Vector2(topB.x,topB.z),Color.white);Vertex(topA,new Vector2(topA.x,topA.z),Color.white);t.AddRange(new[]{n,n+1,n+2});
                }
            }
            public void Limb(Vector3 a,Vector3 b,float r1,float r2,int sides)
            {
                Vector3 d=(b-a).normalized,u=Vector3.Cross(d,Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up).normalized,w=Vector3.Cross(d,u);int n=v.Count;
                for(int row=0;row<2;row++)for(int i=0;i<=sides;i++){float angle=2*Mathf.PI*i/sides;Vertex((row==0?a:b)+(u*Mathf.Cos(angle)+w*Mathf.Sin(angle))*(row==0?r1:r2),new Vector2(i/(float)sides,row*Vector3.Distance(a,b)*3),Color.white);}
                for(int i=0;i<sides;i++){int j=n+i,k=j+sides+1;t.AddRange(new[]{j,j+1,k,j+1,k+1,k});}
            }
            public void Flower(Vector3 center,float radius,Quaternion q)
            {
                for(int p=0;p<5;p++)
                {
                    float angle=p*2*Mathf.PI/5;Vector3 d=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0),s=new Vector3(-d.y,d.x,0);Vector3 petal=center+q*(d*radius*.46f);int n=v.Count;
                    Vertex(petal+q*new Vector3(0,0,-radius*.055f),new Vector2(.5f,.5f),Color.white);
                    for(int k=0;k<=10;k++){float a=-2*Mathf.PI*k/10;Vector3 off=d*(Mathf.Cos(a)*radius*.48f)+s*(Mathf.Sin(a)*radius*.29f);off.z=radius*.065f;Vertex(petal+q*off,new Vector2((Mathf.Cos(a)+1)*.5f,(Mathf.Sin(a)+1)*.5f),Color.white);}
                    for(int k=0;k<10;k++)t.AddRange(new[]{n,n+k+1,n+k+2});
                }
            }
            public void FlowerCenter(Vector3 center,float radius,Quaternion q)
            {
                int n=v.Count;Vertex(center+q*new Vector3(0,0,-.004f),Vector2.one*.5f,Color.white);
                for(int k=0;k<=8;k++){float a=-2*Mathf.PI*k/8;Vertex(center+q*new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.003f),new Vector2(.5f,.5f),Color.white);}
                for(int k=0;k<8;k++)t.AddRange(new[]{n,n+k+1,n+k+2});
            }
            public void SoftDisc(Vector3 center,float width,float height)
            {
                int n=v.Count;Vertex(center,new Vector2(.5f,.5f),Color.white);
                for(int k=0;k<=20;k++){float a=-2*Mathf.PI*k/20;Vertex(center+new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*height,0),new Vector2(.5f,.5f),new Color(1,1,1,0));}
                for(int k=0;k<20;k++)t.AddRange(new[]{n,n+k+1,n+k+2});
            }
        }
    }
}
