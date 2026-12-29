using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    /// <summary>Reference composition pass on the open lakeside scene. It never rewrites the large source meshes.</summary>
    public static class LakeReferenceEnvironment
    {
        const string Out="Assets/Boxing/Art/ReferenceEnvironment";

        [MenuItem("Fuji Boxing/Apply Reference Environment")]
        public static void Apply()
        {
            if(!Camera.main||Camera.main.gameObject.scene.path!="Assets/Scenes/LakesideInitial.unity")
                throw new InvalidOperationException("Open the saved LakesideInitial scene first; this pass is limited to level one.");
            Directory.CreateDirectory(Out);AssetDatabase.Refresh();
            ReframeBlossoms();
            ReframeMountain();
            ReframePagoda();
            RefineMeadow();
            BuildForegroundBeds();
            RefineMaterialsAndLighting();
            AssetDatabase.SaveAssets();
            Debug.Log("LAKE_REFERENCE_ENVIRONMENT_OK: clear HUD margins, wider Fuji, eastern pagoda, softer phlox and open blue water.");
        }

        static Material Copy(Material source,string name)
        {
            if(!source)return null;
            string path=Out+"/"+name+".mat";
            var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!saved){saved=new Material(source);AssetDatabase.CreateAsset(saved,path);}
            else if(source!=saved)EditorUtility.CopySerialized(source,saved);
            saved.name=name;saved.enableInstancing=true;EditorUtility.SetDirty(saved);return saved;
        }

        static void ReframeBlossoms()
        {
            foreach(string name in new[]{"Cherry branches framing the view","Soft pink five petal blossoms","Ivory five petal blossoms","Blossom golden stamens"})
            {
                var go=GameObject.Find(name);if(!go)continue;
                go.transform.localPosition=new Vector3(0,.42f,0);
                go.transform.localScale=new Vector3(1.14f,1,1);
            }
            var cloud=GameObject.Find("Thin spring clouds beyond the lake");
            if(cloud)cloud.SetActive(false); // The earlier low opaque discs read as hovering white streaks through the HUD.
        }

        static void ReframeMountain()
        {
            var go=GameObject.Find("Mount Fuji | real DEM ridges and crater");if(!go)return;
            go.transform.localScale=new Vector3(2.08f,.96f,1);
            var renderer=go.GetComponent<MeshRenderer>();if(!renderer)return;
            // Reframe the distant visible Fuji mass for the fixed 7-degree gameplay heading.
            // The DEM includes off-screen peaks, so its maximum-height vertex is not a camera target.
            go.transform.position=new Vector3(155f,0,2200f);
            var m=Copy(renderer.sharedMaterial,"Reference_FujiBlueSnow");
            var shader=Shader.Find("FujiBoxing/ReferenceFujiSnow");if(shader)m.shader=shader;
            m.SetColor("_RockColor",new Color(.22f,.32f,.46f));
            m.SetColor("_SnowColor",new Color(.88f,.93f,.98f));m.SetFloat("_SnowLevel",185);
            renderer.sharedMaterial=m;
        }

        static readonly List<Vector3> towerSilhouette=new List<Vector3>();
        static void ReframePagoda()
        {
            // Source vertices are authored in world coordinates. Use their immutable local
            // mesh bounds rather than Renderer.bounds, which can still contain a previous
            // transform during an editor-only reframe. The long approach stairway is moved
            // with the tower, but must not determine the roof-and-spire silhouette's size.
            var batches=new List<MeshRenderer>();towerSilhouette.Clear();
            Bounds sourceBounds=new Bounds();bool hasBounds=false;
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                if(!renderer.name.StartsWith("Pagoda_",StringComparison.Ordinal))continue;
                var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                batches.Add(renderer);
                if(renderer.name.IndexOf("StonePlinthAndStairway",StringComparison.Ordinal)>=0)continue;
                var vertices=filter.sharedMesh.vertices;int stride=Mathf.Max(1,vertices.Length/10000);
                for(int i=0;i<vertices.Length;i+=stride)towerSilhouette.Add(vertices[i]);
                if(!hasBounds){sourceBounds=filter.sharedMesh.bounds;hasBounds=true;}
                else sourceBounds.Encapsulate(filter.sharedMesh.bounds);
            }
            if(batches.Count==0||!hasBounds)return;
            var camera=Camera.main;
            var oldSite=new Vector3(205,FujiRealism.Ground(205,88),88);
            var anchor=new Vector3(245,FujiRealism.Ground(245,190),190);
            float scale=1.8f,tangent=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            Rect projected=new Rect();
            for(int pass=0;pass<4;pass++)
            {
                var matrix=Matrix4x4.TRS(anchor-oldSite*scale,Quaternion.identity,Vector3.one*scale);
                projected=ProjectTowerBounds(camera,sourceBounds,matrix);
                float factor=Mathf.Min(.094f/Mathf.Max(projected.width,.001f),.44f/Mathf.Max(projected.height,.001f));
                if(pass<2&&Mathf.Abs(factor-1)>.012f){scale*=Mathf.Clamp(factor,.55f,1.8f);continue;}
                float depth=camera.transform.InverseTransformPoint(matrix.MultiplyPoint3x4(sourceBounds.center)).z;
                anchor+=camera.transform.right*((.934f-projected.center.x)*2*tangent*(16f/9f)*depth);
            }
            var finalMatrix=Matrix4x4.TRS(anchor-oldSite*scale,Quaternion.identity,Vector3.one*scale);
            projected=ProjectTowerBounds(camera,sourceBounds,finalMatrix);
            // Keep the anchored tower on the hillside; only reduce around its foot if
            // the roof/spire would otherwise cross the image's upper safe margin.
            for(int pass=0;pass<3&&projected.yMax>.94f;pass++)
            {
                scale*=.90f;
                finalMatrix=Matrix4x4.TRS(anchor-oldSite*scale,Quaternion.identity,Vector3.one*scale);
                projected=ProjectTowerBounds(camera,sourceBounds,finalMatrix);
                float depth=camera.transform.InverseTransformPoint(finalMatrix.MultiplyPoint3x4(sourceBounds.center)).z;
                anchor+=camera.transform.right*((.934f-projected.center.x)*2*tangent*(16f/9f)*depth);
            }
            foreach(var batch in batches)
            {
                batch.transform.SetPositionAndRotation(anchor-oldSite*scale,Quaternion.identity);
                batch.transform.localScale=Vector3.one*scale;batch.enabled=true;
            }
            finalMatrix=Matrix4x4.TRS(anchor-oldSite*scale,Quaternion.identity,Vector3.one*scale);
            projected=ProjectTowerBounds(camera,sourceBounds,finalMatrix);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/tower-fit.txt","Batches: "+batches.Count+"\nSource silhouette bounds: "+sourceBounds+"\nAnchor: "+anchor+"\nScale: "+scale+"\nViewport silhouette at 16:9: "+projected+"\nStairway excluded from framing bounds, transformed with the tower.\n");
        }

        static Rect ProjectTowerBounds(Camera camera,Bounds source,Matrix4x4 matrix)
        {
            float tangent=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
            for(int corner=0;corner<towerSilhouette.Count;corner++)
            {
                var local=towerSilhouette[corner];
                var p=camera.transform.InverseTransformPoint(matrix.MultiplyPoint3x4(local));
                if(p.z<=.01f)throw new InvalidOperationException("Pagoda framing crossed the camera plane.");
                float x=.5f+p.x/(2*tangent*(16f/9f)*p.z),y=.5f+p.y/(2*tangent*p.z);
                minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);
            }
            return Rect.MinMaxRect(minX,minY,maxX,maxY);
        }

        static void RefineMeadow()
        {
            var swaps=new Dictionary<Material,Material>();
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                string name=renderer.name;
                if(name=="Raised phlox flower stems"||name.StartsWith("Shibazakura ground foliage",StringComparison.Ordinal)||name.StartsWith("Wild meadow grasses",StringComparison.Ordinal))
                {renderer.enabled=false;continue;}
                bool greenery=name.StartsWith("Shibazakura ground foliage",StringComparison.Ordinal);
                bool flowers=name.StartsWith("Shibazakura flowers",StringComparison.Ordinal);
                if(!greenery&&!flowers)continue;
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    if(!mats[i])continue;
                    Material m;
                    if(!swaps.TryGetValue(mats[i],out m))
                    {
                        string id=greenery?"Reference_SoftGroundcover":"Reference_"+mats[i].name.Replace("Reference_","");
                        m=Copy(mats[i],id);var shader=Shader.Find("FujiBoxing/Soft Spring Foliage");if(shader)m.shader=shader;
                        m.SetColor("_Color",greenery?new Color(.74f,.86f,.64f):new Color(1,.93f,.98f));
                        m.SetFloat("_Saturation",greenery?.66f:.64f);m.SetFloat("_Translucency",greenery?.12f:.045f);
                        m.SetFloat("_Wind",.012f);m.SetFloat("_Cutoff",.40f);swaps[mats[i]]=m;
                    }
                    mats[i]=m;
                }
                renderer.sharedMaterials=mats;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }

        static void BuildForegroundBeds()
        {
            var frame=GameObject.Find("Lake | Polished spring foreground");if(!frame)return;
            var previous=frame.transform.Find("Reference | Side flowerbeds");if(previous)Object.DestroyImmediate(previous.gameObject);
            var root=new GameObject("Reference | Side flowerbeds").transform;root.SetParent(frame.transform,false);
            float floor=FujiRealism.Ground(Camera.main.transform.position.x,Camera.main.transform.position.z)-Camera.main.transform.position.y;
            var soil=Copy(AssetDatabase.LoadAssetAtPath<Material>("Assets/FujiRealism/Materials/Scanned grass earth.mat"),"Reference_BedSoil");
            if(soil){soil.color=new Color(.40f,.43f,.33f);soil.mainTextureScale=new Vector2(1.3f,1.3f);}
            var flower=Copy(AssetDatabase.LoadAssetAtPath<Material>("Assets/Boxing/Art/Environment/Lake_PhloxCushion.mat"),"Reference_CloseFlowerCushions");
            if(flower)
            {
                flower.shader=Shader.Find("FujiBoxing/Soft Spring Foliage");flower.SetColor("_Color",new Color(1,.88f,.96f));
                flower.SetFloat("_Saturation",.63f);flower.SetFloat("_Translucency",.035f);flower.SetFloat("_Wind",.006f);flower.SetFloat("_Cutoff",.40f);
            }
            var stone=Copy(AssetDatabase.LoadAssetAtPath<Material>("Assets/FujiRealism/Materials/Photoscanned boulder.mat"),"Reference_BedEdgestone");
            if(stone)stone.color=new Color(.61f,.60f,.57f);
            var boulder=GameObject.Find("Shore boulder");var filter=boulder?boulder.GetComponent<MeshFilter>():null;
            var random=new System.Random(286);
            for(int side=-1;side<=1;side+=2)
            {
                var groundV=new List<Vector3>();var groundUV=new List<Vector2>();var groundT=new List<int>();
                var petalV=new List<Vector3>();var petalUV=new List<Vector2>();var petalT=new List<int>();var colors=new List<Color>();
                const int rows=24,columns=7;
                for(int z=0;z<=rows;z++)for(int x=0;x<=columns;x++)
                {
                    float forward=Mathf.Lerp(-.65f,5.3f,z/(float)rows),u=x/(float)columns;
                    float inner=1.37f+.07f*Mathf.Sin(forward*.8f),px=side*Mathf.Lerp(inner,3.57f,u);
                    float y=floor+.14f+Mathf.Sin(u*Mathf.PI)*.075f;
                    groundV.Add(new Vector3(px,y,forward));groundUV.Add(new Vector2(px,forward));
                    if(z<rows&&x<columns){int a=z*(columns+1)+x,b=a+1,c=a+columns+1,d=c+1;groundT.AddRange(side<0?new[]{a,b,c,b,d,c}:new[]{a,c,b,b,c,d});}
                }
                for(int z=0;z<rows;z++)for(int x=0;x<columns;x++)
                {
                    float forward=Mathf.Lerp(-.60f,5.2f,(z+.5f)/(float)rows)+(float)(random.NextDouble()-.5)*.16f;
                    float u=(x+.5f)/(float)columns,inner=1.37f+.07f*Mathf.Sin(forward*.8f);
                    float px=side*Mathf.Lerp(inner,3.5f,u)+(float)(random.NextDouble()-.5)*.11f;
                    float y=floor+.21f+Mathf.Sin(u*Mathf.PI)*.075f;
                    float radius=.24f+(float)random.NextDouble()*.10f,angle=(float)random.NextDouble()*Mathf.PI*2;
                    var right=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
                    var along=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                    Vector3 center=new Vector3(px,y,forward);int at=petalV.Count;
                    petalV.AddRange(new[]{center-right-along,center+right-along,center+right+along,center-right+along});
                    petalUV.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});petalT.AddRange(new[]{at,at+2,at+1,at,at+3,at+2});
                    Color tint=Color.Lerp(new Color(.83f,.73f,.88f),Color.white,(float)random.NextDouble());for(int i=0;i<4;i++)colors.Add(tint);
                }
                MeshObject("Soft planted bed "+side,Mesh("Reference_BedSoil_"+side,groundV,groundUV,groundT,null),soil,root);
                MeshObject("Layered phlox cushions "+side,Mesh("Reference_BedFlowers_"+side,petalV,petalUV,petalT,colors),flower,root);
                if(filter&&filter.sharedMesh&&stone)for(int i=0;i<18;i++)
                {
                    float z=-.55f+i*.34f,inner=1.34f+.07f*Mathf.Sin(z*.8f);
                    var edge=MeshObject("Side bed border pebble",filter.sharedMesh,stone,root);
                    edge.transform.localPosition=new Vector3(side*inner,floor+.16f,z);
                    edge.transform.localScale=new Vector3(.19f+(float)random.NextDouble()*.07f,.10f,.22f);
                    edge.transform.localRotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                }
            }
        }

        static Mesh Mesh(string name,List<Vector3> vertices,List<Vector2> uv,List<int> triangles,List<Color> colors)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            if(colors!=null)mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            string path=Out+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);return saved;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }

        static GameObject MeshObject(string name,Mesh mesh,Material material,Transform parent)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;return go;
        }

        static void RefineMaterialsAndLighting()
        {
            var swaps=new Dictionary<Material,Material>();
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                string name=renderer.name;
                if(name=="Lake | planar reflected water")
                {
                    var water=Copy(renderer.sharedMaterial,"Reference_BlueLake");
                    var shader=Shader.Find("FujiBoxing/ReferenceWater");if(shader)water.shader=shader;
                    water.SetColor("_DeepColor",new Color(.065f,.20f,.29f));
                    water.SetColor("_ShallowColor",new Color(.17f,.33f,.39f));water.SetFloat("_ReflectionStrength",.52f);water.SetFloat("_WaveStrength",.045f);
                    renderer.sharedMaterial=water;
                    continue;
                }
                if(name.StartsWith("Hand laid weathered slabs",StringComparison.Ordinal))
                {
                    var m=Copy(renderer.sharedMaterial,"Reference_"+renderer.sharedMaterial.name.Replace("Reference_",""));
                    m.color=new Color(.72f,.74f,.74f);m.SetFloat("_BumpScale",.35f);m.SetFloat("_Glossiness",.25f);renderer.sharedMaterial=m;
                }
                else if(name=="Lake_WoodenBalustrade")
                {
                    var m=Copy(renderer.sharedMaterial,"Reference_WarmBalustrade");m.color=new Color(.61f,.45f,.29f);m.SetFloat("_Glossiness",.25f);renderer.sharedMaterial=m;
                }
                else if(name.StartsWith("Forest needle branch sprays",StringComparison.Ordinal))
                {
                    var source=renderer.sharedMaterial;Material m;
                    if(!source)continue;
                    if(!swaps.TryGetValue(source,out m)){m=Copy(source,"Reference_ForestNeedles");m.color=new Color(.63f,.70f,.62f);swaps[source]=m;}
                    renderer.sharedMaterial=m;
                }
            }
            var sun=RenderSettings.sun;
            if(sun)
            {
                sun.color=new Color(1,.958f,.90f);sun.intensity=1.13f;sun.shadowStrength=.61f;
                sun.shadows=LightShadows.Soft;sun.shadowBias=.035f;sun.shadowNormalBias=.32f;
                sun.shadowCustomResolution=2048;
            }
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.52f,.65f,.80f);
            RenderSettings.ambientEquatorColor=new Color(.43f,.50f,.57f);
            RenderSettings.ambientGroundColor=new Color(.28f,.28f,.26f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.00043f;RenderSettings.fogColor=new Color(.61f,.74f,.87f);
            if(RenderSettings.skybox)
            {
                var sky=Copy(RenderSettings.skybox,"Reference_SpringSky");
                if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",1.20f);
                if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",new Color(.56f,.66f,.80f));
                if(sky.HasProperty("_AtmosphereThickness"))sky.SetFloat("_AtmosphereThickness",.88f);
                RenderSettings.skybox=sky;
            }
        }
    }
}
