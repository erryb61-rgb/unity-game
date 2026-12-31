using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FujiBoxing.EditorTools
{
    /// <summary>Small V3 look adjustments; never rebuilds the approved V2 landscape or flowerbeds.</summary>
    public static class LakeV3Environment
    {
        const string Output="Assets/Boxing/Art/V3Environment";
        const string Reference="Assets/Boxing/Art/ReferenceEnvironment/";

        [MenuItem("Fuji Boxing/Apply V3 Environment Details")]
        public static void Apply()
        {
            if(!Camera.main||Camera.main.gameObject.scene.path!="Assets/Scenes/LakesideInitial.unity")
                throw new InvalidOperationException("V3 details are limited to the saved LakesideInitial scene.");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            RefinePaving();RefineFuji();EnlargeTower();LayerMiddleSakura();
            AssetDatabase.SaveAssets();
            Debug.Log("LAKE_V3_ENVIRONMENT_OK: softer varied paving, local Fuji haze, tower +8%, two-tone middle sakura; V2 flowerbeds and near framing retained.");
        }

        static Material Copy(string sourcePath,string name)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
            if(!source)throw new InvalidOperationException("Missing approved source material: "+sourcePath);
            string path=Output+"/"+name+".mat";
            var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!saved){saved=new Material(source);AssetDatabase.CreateAsset(saved,path);}
            else EditorUtility.CopySerialized(source,saved);
            saved.name=name;saved.enableInstancing=true;EditorUtility.SetDirty(saved);return saved;
        }

        static Shader Required(string name)
        {
            var shader=Shader.Find(name);
            if(!shader)throw new InvalidOperationException("Import V3 shader first: "+name);
            return shader;
        }

        static void RefinePaving()
        {
            var shader=Required("FujiBoxing/V3 Soft Paving");
            var tones=new[]{new Color(.72f,.74f,.73f),new Color(.78f,.75f,.70f),new Color(.68f,.71f,.74f)};
            for(int i=0;i<3;i++)
            {
                var go=GameObject.Find("Hand laid weathered slabs "+i);if(!go)continue;
                var renderer=go.GetComponent<MeshRenderer>();if(!renderer)continue;
                var material=Copy(Reference+"Reference_Lake_PavingTone_"+i+".mat","V3_PavingTone_"+i);
                material.shader=shader;material.SetColor("_Color",tones[i]);
                material.SetFloat("_TextureContrast",.46f);material.SetFloat("_BumpScale",.15f);
                material.SetFloat("_Glossiness",.20f);renderer.sharedMaterial=material;
            }
            var terrace=GameObject.Find("Recessed stone terrace");
            if(terrace)
            {
                var mortar=Copy("Assets/Boxing/Art/Environment/Lake_RecessedMortar.mat","V3_SofterMortar");
                mortar.color=new Color(.34f,.35f,.33f);terrace.GetComponent<MeshRenderer>().sharedMaterial=mortar;
            }
            var pebbles=new List<Transform>();
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
                if(renderer.name=="V2 scattered bed-edge pebble")pebbles.Add(renderer.transform);
            pebbles.Sort((a,b)=>a.localPosition.x.CompareTo(b.localPosition.x)==0?a.localPosition.z.CompareTo(b.localPosition.z):a.localPosition.x.CompareTo(b.localPosition.x));
            for(int i=0;i<pebbles.Count;i++)
            {
                // Absolute dimensions keep repeated Apply calls stable.
                float variation=.5f+.5f*Mathf.Sin(i*2.63f+1.1f);
                pebbles[i].localScale=new Vector3(Mathf.Lerp(.095f,.19f,variation),Mathf.Lerp(.05f,.09f,1-variation),Mathf.Lerp(.115f,.21f,Mathf.Repeat(i*.382f,1)));
            }
        }

        static void RefineFuji()
        {
            var go=GameObject.Find("Mount Fuji | real DEM ridges and crater");if(!go)return;
            var material=Copy(Reference+"Reference_FujiBlueSnow.mat","V3_FujiAtmosphere");
            material.shader=Required("FujiBoxing/V3 Fuji Atmosphere");
            material.SetColor("_HazeColor",new Color(.61f,.74f,.87f));
            material.SetColor("_LowerRock",new Color(.25f,.34f,.45f));
            material.SetFloat("_HazeStrength",.13f);go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }

        static void EnlargeTower()
        {
            // Exact approved V2 local pose. The source tower meshes use world coordinates;
            // enlarge around their original feet, not around mesh origin or renderer bounds.
            var baselinePosition=new Vector3(52.8721f,-17.169428f,87.82919f);
            const float baselineScale=1.1112504f,extra=1.08f;
            var sourceFeet=new Vector3(205,FujiRealism.Ground(205,88),88);
            var feet=baselinePosition+sourceFeet*baselineScale;
            var position=feet+(baselinePosition-feet)*extra;
            var towers=new List<Transform>();
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
            {
                if(!renderer.name.StartsWith("Pagoda_",StringComparison.Ordinal))continue;
                var t=renderer.transform;t.localPosition=position;t.localRotation=Quaternion.identity;t.localScale=Vector3.one*(baselineScale*extra);towers.Add(t);
            }
            if(towers.Count==0)return;
            var camera=Camera.main;float right=float.NegativeInfinity,depth=0;
            foreach(var t in towers)
            {
                if(t.name.IndexOf("StonePlinthAndStairway",StringComparison.Ordinal)>=0)continue;
                var vertices=t.GetComponent<MeshFilter>().sharedMesh.vertices;int step=Mathf.Max(1,vertices.Length/12000);
                for(int i=0;i<vertices.Length;i+=step)
                {
                    var world=t.TransformPoint(vertices[i]);var p=camera.transform.InverseTransformPoint(world);
                    if(p.z<=0)throw new InvalidOperationException("Tower left the camera's forward half-space.");
                    float x=.5f+p.x/(2*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)*(16f/9f)*p.z);
                    right=Mathf.Max(right,x);depth=Mathf.Max(depth,p.z);
                }
            }
            if(right>.984f)
            {
                float displacement=(right-.984f)*2*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)*(16f/9f)*depth;
                foreach(var t in towers)t.position-=camera.transform.right*displacement;
            }
        }

        static void LayerMiddleSakura()
        {
            var material=Copy("Assets/FujiRealism/Materials/Sakura petals - clustered five petal blossoms.mat","V3_MiddleSakuraLayers");
            material.shader=Required("FujiBoxing/V3 Layered Sakura");material.SetColor("_Color",Color.white);
            material.SetColor("_PinkShadow",new Color(.91f,.57f,.69f));
            material.SetColor("_PinkLight",new Color(1f,.82f,.88f));material.SetFloat("_Cutoff",.36f);
            foreach(var renderer in Object.FindObjectsOfType<MeshRenderer>())
                if(renderer.name.StartsWith("Sakura individual blossom sprays ",StringComparison.Ordinal))renderer.sharedMaterial=material;
            // The four separately authored near-corner framing objects are deliberately untouched.
        }
    }
}
