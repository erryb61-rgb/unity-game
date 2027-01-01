using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    /// <summary>V4 atmosphere, middle-tree definition and grouped fallen petals. Approved paving and phlox are untouched.</summary>
    public static class LakeV4Environment
    {
        const string Output="Assets/Boxing/Art/V4Environment";
        [MenuItem("Fuji Boxing/Apply V4 Environment Details")]
        public static void Apply()
        {
            var camera=Camera.main;
            if(!camera||camera.gameObject.scene.path!="Assets/Scenes/LakesideInitial.unity")throw new InvalidOperationException("V4 details require saved LakesideInitial.");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            var previous=GameObject.Find("V4 | Clouds trunks and clustered petals");if(previous)Object.DestroyImmediate(previous);
            var root=new GameObject("V4 | Clouds trunks and clustered petals").transform;
            RefineFuji();DefineCrowns();AddClouds(root,camera);
            var treeFeet=new List<Vector3>();AddTrunkSleeves(root,treeFeet);ClusterPetals(root,camera,treeFeet);VaryPebbles();
            AssetDatabase.SaveAssets();Debug.Log("LAKE_V4_ENVIRONMENT_OK: three soft clouds, feathered snow and foot mist, defined mid-sakura, +8% main-trunk sleeves and grouped fallen petals. Paving/phlox/corner framing preserved.");
        }
        static Shader Required(string name){var shader=Shader.Find(name);if(!shader)throw new InvalidOperationException("Missing V4 shader: "+name);return shader;}
        static Material Material(string name,Shader shader,string source=null)
        {
            string path=Output+"/"+name+".mat";var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
            var basis=source==null?null:AssetDatabase.LoadAssetAtPath<Material>(source);
            if(source!=null&&!basis)throw new InvalidOperationException("Missing V3 material: "+source);
            if(!saved){saved=basis?new Material(basis):new Material(shader);AssetDatabase.CreateAsset(saved,path);}
            else if(basis)EditorUtility.CopySerialized(basis,saved);
            saved.name=name;saved.shader=shader;saved.enableInstancing=true;EditorUtility.SetDirty(saved);return saved;
        }
        static void RefineFuji()
        {
            var go=GameObject.Find("Mount Fuji | real DEM ridges and crater");if(!go)return;
            var material=Material("V4_SoftFujiAtmosphere",Required("FujiBoxing/V4 Soft Fuji Atmosphere"),"Assets/Boxing/Art/V3Environment/V3_FujiAtmosphere.mat");
            material.SetFloat("_SnowFeather",26);material.SetFloat("_FootHaze",.21f);material.SetFloat("_HazeStrength",.15f);
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        static void DefineCrowns()
        {
            var material=Material("V4_DefinedMiddleSakura",Required("FujiBoxing/V4 Defined Sakura"),"Assets/Boxing/Art/V3Environment/V3_MiddleSakuraLayers.mat");
            material.SetColor("_Color",Color.white);material.SetColor("_PinkShadow",new Color(.86f,.43f,.58f));material.SetColor("_PinkLight",new Color(1,.78f,.86f));material.SetFloat("_Cutoff",.45f);
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())if(renderer.name.StartsWith("Sakura individual blossom sprays ",StringComparison.Ordinal))renderer.sharedMaterial=material;
        }
        static void AddClouds(Transform root,Camera camera)
        {
            var material=Material("V4_QuietClouds",Required("FujiBoxing/V4 Quiet Spring Clouds"));material.SetColor("_Color",new Color(.92f,.96f,1,.28f));
            var quad=SaveMesh("V4_CloudCard",new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)},new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},new[]{0,1,2,0,2,3},null);
            var uv=new[]{new Vector2(.22f,.72f),new Vector2(.74f,.77f),new Vector2(.82f,.91f)};
            for(int i=0;i<3;i++)
            {
                const float depth=850;float h=depth*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad),w=h*(16f/9f);
                var cloud=MeshObject("V4 quiet distant cloud "+i,quad,material,root);
                cloud.transform.SetPositionAndRotation(camera.transform.position+camera.transform.forward*depth+camera.transform.right*((uv[i].x-.5f)*2*w)+camera.transform.up*((uv[i].y-.5f)*2*h),camera.transform.rotation);
                cloud.transform.localScale=new Vector3(i==1?175:145,i==2?68:88,1);
            }
        }
        static void AddTrunkSleeves(Transform root,List<Vector3> feet)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();Material bark=null;
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                if(!renderer.name.StartsWith("Sakura branching trunks ",StringComparison.Ordinal))continue;
                var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                var source=filter.sharedMesh;var points=source.vertices;var triangles=source.triangles;bark=renderer.sharedMaterial;
                // Every original Limb has two independent vertex rings. Only the explicit
                // 9/10-sided main trunk segments receive a modest sleeve; fine twigs stay intact.
                for(int at=0;at+2<triangles.Length;)
                {
                    int first=triangles[at],sides=triangles[at+2]-first-1;
                    if(sides<3||sides>16||first+2*(sides+1)>points.Length)break;
                    if(sides==9||sides==10)
                    {
                        Vector3 a=Vector3.zero,b=Vector3.zero;for(int s=0;s<sides;s++){a+=points[first+s];b+=points[first+sides+1+s];}a/=sides;b/=sides;
                        float ra=renderer.transform.TransformVector(points[first]-a).magnitude,rb=renderer.transform.TransformVector(points[first+sides+1]-b).magnitude;
                        a=renderer.transform.TransformPoint(a);b=renderer.transform.TransformPoint(b);
                        Limb(a,b,ra*1.08f,rb*1.08f,vertices,uv,indices);
                        if(sides==10)feet.Add(a);
                    }
                    at+=6*sides;
                }
            }
            if(vertices.Count>0&&bark)MeshObject("V4 slightly fuller middle-tree trunks",SaveMesh("V4_MainTrunkSleeves",vertices.ToArray(),uv.ToArray(),indices.ToArray(),null),bark,root);
        }
        static void Limb(Vector3 a,Vector3 b,float ra,float rb,List<Vector3> v,List<Vector2> uv,List<int> t)
        {
            const int sides=12;int first=v.Count;var direction=(b-a).normalized;var normal=Vector3.Cross(direction,Mathf.Abs(direction.y)>.92f?Vector3.forward:Vector3.up).normalized;var tangent=Vector3.Cross(direction,normal);
            for(int row=0;row<2;row++)for(int s=0;s<=sides;s++){float angle=s*Mathf.PI*2/sides;v.Add((row==0?a:b)+(normal*Mathf.Cos(angle)+tangent*Mathf.Sin(angle))*(row==0?ra:rb));uv.Add(new Vector2(s/(float)sides,row*Vector3.Distance(a,b)/Mathf.Max(.2f,ra*9)));}
            for(int s=0;s<sides;s++){int x=first+s,y=x+sides+1;t.AddRange(new[]{x,x+1,y,x+1,y+1,y});}
        }
        static void ClusterPetals(Transform root,Camera camera,List<Vector3> feet)
        {
            var old=GameObject.Find("Fallen blossom petals");if(old)old.GetComponent<MeshRenderer>().enabled=false;
            var material=Material("V4_ClusteredFallenPetals",Required("FujiBoxing/V4 Clustered Fallen Petals"));material.SetColor("_Color",new Color(1,.92f,.95f));
            var frame=GameObject.Find("Lake | Polished spring foreground");if(!frame)throw new InvalidOperationException("Missing approved foreground frame.");
            var v=new List<Vector3>();var colors=new List<Color>();var uv=new List<Vector2>();var t=new List<int>();var rng=new System.Random(412731);
            var clusters=new List<Vector3>{frame.transform.TransformPoint(new Vector3(-2.7f,0,1.5f)),frame.transform.TransformPoint(new Vector3(2.9f,0,2.5f))};
            foreach(var foot in feet)if(Vector3.Distance(camera.transform.position,foot)<95&&Vector3.Dot(foot-camera.transform.position,camera.transform.forward)>0)clusters.Add(foot);
            for(int cluster=0;cluster<clusters.Count;cluster++)for(int i=0;i<(cluster<2?360:180);i++)
            {
                float a=(float)rng.NextDouble()*Mathf.PI*2,r=Mathf.Pow((float)rng.NextDouble(),1.7f)*(cluster<2?1.2f:3.2f);
                var point=clusters[cluster]+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);point.y=PetalGround(point,frame.transform,camera)+.012f;
                Petal(point,.008f+(float)rng.NextDouble()*.010f,a,Color.Lerp(new Color(.94f,.65f,.76f),new Color(1,.90f,.93f),(float)rng.NextDouble()),v,uv,t,colors);
            }
            // Deliberately fewer along the stone edges: scattered groups rather than a uniform grid.
            for(int i=0;i<130;i++)
            {
                float side=i%2==0?-1:1,z=-.6f+(float)rng.NextDouble()*6;
                var point=frame.transform.TransformPoint(new Vector3(side*(1.19f+(float)rng.NextDouble()*.45f),0,z));point.y=PetalGround(point,frame.transform,camera)+.015f;
                Petal(point,.007f+(float)rng.NextDouble()*.009f,(float)rng.NextDouble()*6.28f,new Color(.97f,.77f,.84f),v,uv,t,colors);
            }
            MeshObject("V4 fallen petals dense beneath trees and sparse beside path",SaveMesh("V4_GroupedFallenPetals",v.ToArray(),uv.ToArray(),t.ToArray(),colors.ToArray()),material,root);
        }
        static float PetalGround(Vector3 point,Transform frame,Camera camera)
        {
            var local=frame.InverseTransformPoint(point);float floor=FujiRealism.Ground(camera.transform.position.x,camera.transform.position.z)-frame.position.y;
            float terrain=FujiRealism.Ground(point.x,point.z),inside=1-Mathf.Max(Mathf.InverseLerp(3.5f,4.4f,Mathf.Abs(local.x)),Mathf.InverseLerp(4.9f,6.6f,local.z));
            if(local.z< -1.5f)inside=0;return Mathf.Lerp(terrain,frame.TransformPoint(new Vector3(local.x,floor+.205f,local.z)).y,inside);
        }
        static void Petal(Vector3 center,float radius,float angle,Color tint,List<Vector3> v,List<Vector2> uv,List<int> t,List<Color> colors)
        {
            var right=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var forward=new Vector3(-right.z,0,right.x);int first=v.Count;
            v.Add(center+Vector3.up*.002f);uv.Add(Vector2.one*.5f);colors.Add(tint*.82f);
            for(int i=0;i<=8;i++){float a=i*Mathf.PI*.25f;var p=center+right*(Mathf.Cos(a)*radius*.56f)+forward*(Mathf.Sin(a)*radius);p.y+=Mathf.Sin(a)*.002f+Mathf.Abs(Mathf.Cos(a))*.001f;v.Add(p);uv.Add(new Vector2(.5f+.5f*Mathf.Cos(a),.5f+.5f*Mathf.Sin(a)));colors.Add(tint);if(i<8)t.AddRange(new[]{first,first+i+2,first+i+1});}
        }
        static void VaryPebbles()
        {
            var stones=new List<Transform>();foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())if(renderer.name=="V2 scattered bed-edge pebble")stones.Add(renderer.transform);
            stones.Sort((a,b)=>a.localPosition.x==b.localPosition.x?a.localPosition.z.CompareTo(b.localPosition.z):a.localPosition.x.CompareTo(b.localPosition.x));
            for(int i=0;i<stones.Count;i++){float variation=Mathf.Repeat(i*.618033f+.14f,1);stones[i].localScale=new Vector3(Mathf.Lerp(.065f,.235f,variation),Mathf.Lerp(.043f,.10f,Mathf.Repeat(i*.382f,.99f)),Mathf.Lerp(.085f,.26f,1-variation));}
        }
        static Mesh SaveMesh(string name,Vector3[] v,Vector2[] uv,int[] triangles,Color[] colors)
        {
            string path=Output+"/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=!mesh;if(create)mesh=new Mesh{name=name};else mesh.Clear();
            mesh.indexFormat=v.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16;mesh.vertices=v;mesh.uv=uv;mesh.triangles=triangles;if(colors!=null)mesh.colors=colors;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            if(create)AssetDatabase.CreateAsset(mesh,path);else EditorUtility.SetDirty(mesh);return mesh;
        }
        static GameObject MeshObject(string name,Mesh mesh,Material material,Transform parent)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;return go;
        }
    }
}
