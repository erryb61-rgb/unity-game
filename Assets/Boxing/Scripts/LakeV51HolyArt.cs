using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>Seventeen pooled, local reward elements; no gameplay state or real lights.</summary>
    public sealed class LakeV51HolyArt : IDisposable
    {
        const int FeatherCount=12, BeamCount=3, RingCount=2;
        const float Lifetime=.60f;
        static readonly Color Gold=new Color(1f,.68f,.15f),Ivory=new Color(1f,.94f,.70f);
        static Renderer[] terraceSurfaces;
        readonly Transform anchor,root;
        readonly Transform[] beams=new Transform[BeamCount],feathers=new Transform[FeatherCount];
        readonly MeshRenderer[] beamRenderers=new MeshRenderer[BeamCount],featherRenderers=new MeshRenderer[FeatherCount];
        readonly LineRenderer[] rings=new LineRenderer[RingCount];
        readonly Material beamMaterial,featherMaterial,ringMaterial;
        readonly Mesh beamMesh,featherMesh;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Vector3[] featherStarts=new Vector3[FeatherCount];
        readonly float[] featherSizes=new float[FeatherCount],featherAngles=new float[FeatherCount];
        Camera camera;
        bool active,disposed;
        int sequence;

        public Vector3 GroundPosition { get; private set; }
        public string GroundPlacementSource { get; private set; }

        public bool Active { get { return active; } }
        public int PooledRendererCount { get { return BeamCount+FeatherCount+RingCount; } }
        public int LiveElementCount { get { return LiveCount; } }
        public int LiveCount
        {
            get
            {
                if(!active)return 0;int count=0;
                foreach(var r in beamRenderers)if(r.enabled)count++;
                foreach(var r in featherRenderers)if(r.enabled)count++;
                foreach(var r in rings)if(r.enabled)count++;
                return count;
            }
        }

        public LakeV51HolyArt(Transform parent,Material sharedAdditive)
        {
            anchor=parent;camera=Camera.main;CacheTerraceSurfaces();
            var shader=Resources.Load<Shader>("LakeV51Holy");
            if(!shader)throw new InvalidOperationException("V5.1 holy reward shader is missing.");
            beamMaterial=new Material(shader){name="V51 holy bounded soft gold column"};beamMaterial.SetFloat("_Mode",0);beamMaterial.SetInt("_ZTest",(int)CompareFunction.Always);
            featherMaterial=new Material(shader){name="V51 holy curved feather surface"};featherMaterial.SetFloat("_Mode",1);
            ringMaterial=new Material(shader){name="V51 holy horizontal gold rings"};ringMaterial.SetFloat("_Mode",2);ringMaterial.SetColor("_Color",Color.white);
            beamMesh=MakeBeamMesh();featherMesh=MakeFeatherMesh();
            root=new GameObject("V51 holy reward pool").transform;root.SetParent(parent,false);root.gameObject.layer=5;
            for(int i=0;i<BeamCount;i++)
            {
                var go=new GameObject("V51 holy descending gold column "+i);go.layer=5;go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=beamMesh;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=beamMaterial;NoShadows(r);
                beams[i]=go.transform;beamRenderers[i]=r;
            }
            for(int i=0;i<FeatherCount;i++)
            {
                var go=new GameObject("V51 holy drifting feather "+i);go.layer=5;go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=featherMesh;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=featherMaterial;NoShadows(r);
                feathers[i]=go.transform;featherRenderers[i]=r;
            }
            for(int i=0;i<RingCount;i++)
            {
                var go=new GameObject("V51 holy world ground ring "+i);go.layer=5;go.transform.SetParent(root,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=ringMaterial;line.useWorldSpace=false;
                line.positionCount=97;line.numCapVertices=2;line.numCornerVertices=2;line.widthCurve=AnimationCurve.Linear(0,1,1,1);NoShadows(line);rings[i]=line;
            }
            Clear();
        }

        public void Begin(bool enabled)
        {
            Clear();if(!enabled||disposed)return;
            active=true;sequence++;root.gameObject.SetActive(true);camera=Camera.main;
            for(int i=0;i<FeatherCount;i++)
            {
                float angle=i*Mathf.PI*2/FeatherCount+(sequence%13)*.37f;
                float radius=.11f+.045f*Hash(i+3,sequence);
                featherStarts[i]=new Vector3(Mathf.Cos(angle)*radius,.06f+Mathf.Sin(angle)*.10f,(Hash(i+7,sequence)-.5f)*.025f);
                featherSizes[i]=.035f+.016f*Hash(i+11,sequence);featherAngles[i]=angle*Mathf.Rad2Deg;
            }
            PositionGroundRings();
        }

        public void Apply(float age,Vector3 toCamera,float visibilityScale,float panelY=0)
        {
            if(!active)return;
            if(age>=Lifetime){Clear();return;}
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,Lifetime,age));
            float appear=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.045f));
            float overall=Mathf.Clamp01(visibilityScale)*fade;
            // The upper edge remains below the HUD at every target height.
            float top=Mathf.Min(.42f,Mathf.Max(.035f,.25f-panelY));
            float bottom=Mathf.Max(-.16f,-.26f-panelY);
            float descending=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.09f));
            float lower=Mathf.Lerp(top-.008f,bottom,descending);
            for(int i=0;i<BeamCount;i++)
            {
                float width=i==1?.10f:.07f;
                beams[i].localPosition=new Vector3((i-1)*.025f,lower,.014f+(i-1)*.004f);
                beams[i].localRotation=Quaternion.identity;beams[i].localScale=new Vector3(width,Mathf.Max(.001f,top-lower),1);
                float alpha=(i==1?.20f:.13f)*appear*overall;
                Color tint=Color.Lerp(Gold,Ivory,i==1?.22f:.04f);tint.a=alpha;Tint(beamRenderers[i],tint);
                beamRenderers[i].enabled=alpha>.001f;
            }
            Quaternion facing=Quaternion.LookRotation(-toCamera,Vector3.up);
            for(int i=0;i<FeatherCount;i++)
            {
                float sway=Mathf.Sin(age*6f+featherAngles[i]*Mathf.Deg2Rad);
                var p=featherStarts[i]+new Vector3(sway*.024f,-.23f*age-.08f*age*age,Mathf.Sin(age*3f+i)*.012f);
                feathers[i].localPosition=p;
                feathers[i].localRotation=facing*Quaternion.Euler(sway*24f,Mathf.Sin(i+age*4)*22f,featherAngles[i]+age*(i%2==0?45f:-45f));
                feathers[i].localScale=Vector3.one*(featherSizes[i]*Mathf.Lerp(.3f,1,appear)*Mathf.Lerp(.55f,1,fade));
                float alpha=.69f*appear*overall*LocalVisibility(p,panelY);
                Color tint=Color.Lerp(Gold,Ivory,.38f+.28f*Hash(i,sequence));tint.a=alpha;Tint(featherRenderers[i],tint);
                featherRenderers[i].enabled=alpha>.002f;
            }
            float ringAppear=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.07f));
            for(int ring=0;ring<RingCount;ring++)
            {
                float t=Mathf.Clamp01(age/Lifetime);
                float radius=Mathf.Lerp(.25f,.69f,1-Mathf.Pow(1-t,2))*(ring==0?1:.83f);
                for(int i=0;i<97;i++){float a=i*Mathf.PI/48;rings[ring].SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
                rings[ring].widthMultiplier=(ring==0?.009f:.0038f)*Mathf.Lerp(1,.5f,t);
                Color tint=Color.Lerp(Gold,Ivory,ring==0?.15f:.48f);tint.a=(ring==0?.48f:.26f)*ringAppear*overall;
                rings[ring].startColor=rings[ring].endColor=tint;rings[ring].enabled=tint.a>.002f;
            }
        }

        void PositionGroundRings()
        {
            Vector3 ground=anchor.position;
            if(camera)
            {
                Vector3 forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
                Vector3 right=Vector3.Cross(Vector3.up,forward).normalized;
                Vector3 delta=anchor.position-camera.transform.position;
                float depth=Mathf.Max(.45f,Vector3.Dot(delta,forward));
                float bearing=Vector3.Dot(delta,right)/depth;
                // A point directly under the near hand plane is below the headset FOV.
                // Project its bearing onto visible foreground ground, then use real geometry.
                ground=camera.transform.position+forward*3.4f+right*(bearing*3.4f);
            }
            RaycastHit hit;
            Vector3 rayOrigin=ground;rayOrigin.y=anchor.position.y+.4f;
            if(Physics.Raycast(rayOrigin,Vector3.down,out hit,5f,~(1<<5),QueryTriggerInteraction.Ignore))
            {ground=hit.point+Vector3.up*.025f;GroundPlacementSource="Physics ground";}
            else if(Terrain.activeTerrain)
            {ground.y=Terrain.activeTerrain.SampleHeight(ground)+Terrain.activeTerrain.transform.position.y+.035f;GroundPlacementSource="Terrain fallback";}
            else {ground.y=(camera?camera.transform.position.y:anchor.position.y)-1.65f;GroundPlacementSource="Camera floor fallback";}
            // The authored raised paving is intentionally visual-only. Its visible top
            // takes precedence over the lower continuous terrain collider.
            float highest=float.NegativeInfinity;
            foreach(var surface in terraceSurfaces)
            {
                if(!surface||!surface.enabled||!surface.gameObject.activeInHierarchy)continue;
                Bounds bounds=surface.bounds;
                if(ground.x<bounds.min.x||ground.x>bounds.max.x||ground.z<bounds.min.z||ground.z>bounds.max.z)continue;
                float top=bounds.max.y;
                if(camera&&(top>camera.transform.position.y-.25f||top<camera.transform.position.y-2.5f))continue;
                highest=Mathf.Max(highest,top);
            }
            if(!float.IsNegativeInfinity(highest)&&highest+.015f>=ground.y)
            {ground.y=highest+.015f;GroundPlacementSource="Rendered terrace slab top";}
            GroundPosition=ground;
            for(int i=0;i<RingCount;i++)rings[i].transform.SetPositionAndRotation(ground+Vector3.up*(i*.005f),Quaternion.identity);
        }

        static void CacheTerraceSurfaces()
        {
            if(terraceSurfaces!=null&&terraceSurfaces.Length>0&&terraceSurfaces[0])return;
            var surfaces=new List<Renderer>();
            foreach(var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                string name=renderer.name;
                if(name.StartsWith("Hand laid weathered slabs",StringComparison.Ordinal)||name=="Terrace stone slab"||name=="Recessed stone terrace")surfaces.Add(renderer);
            }
            terraceSurfaces=surfaces.ToArray();
        }

        float LocalVisibility(Vector3 point,float panelY)
        {
            float y=panelY+point.y;
            float alpha=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.30f,y)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.32f,-.27f,y));
            if(camera)alpha*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.60f,Vector3.Distance(anchor.TransformPoint(point),camera.transform.position)));
            return alpha;
        }
        void Tint(Renderer renderer,Color color){block.Clear();block.SetColor("_Color",color);renderer.SetPropertyBlock(block);}
        static void NoShadows(Renderer renderer){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
        static float Hash(int i,int seed){return Mathf.Repeat(Mathf.Sin(i*127.1f+(seed%997)*311.7f)*43758.5453f,1);}

        public void Clear()
        {
            active=false;
            foreach(var r in beamRenderers)if(r)r.enabled=false;
            foreach(var r in featherRenderers)if(r)r.enabled=false;
            foreach(var r in rings)if(r)r.enabled=false;
            if(root)root.gameObject.SetActive(false);
        }
        public void Dispose()
        {
            if(disposed)return;Clear();disposed=true;
            if(root)UnityEngine.Object.Destroy(root.gameObject);
            if(beamMesh)UnityEngine.Object.Destroy(beamMesh);if(featherMesh)UnityEngine.Object.Destroy(featherMesh);
            if(beamMaterial)UnityEngine.Object.Destroy(beamMaterial);if(featherMaterial)UnityEngine.Object.Destroy(featherMaterial);if(ringMaterial)UnityEngine.Object.Destroy(ringMaterial);
        }
        static Mesh MakeBeamMesh()
        {
            var mesh=new Mesh{name="V51 holy vertical soft ribbon"};
            mesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};
            mesh.triangles=new[]{0,2,1,1,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh MakeFeatherMesh()
        {
            const int Rows=17;var vertices=new Vector3[Rows*3];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];var triangles=new int[(Rows-1)*12];
            for(int i=0;i<Rows;i++)
            {
                float t=i/(float)(Rows-1),wing=Mathf.Max(.0007f,Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.72f)*.19f*(i%2==0?1:.83f));
                float curve=Mathf.Sin(t*Mathf.PI)*Mathf.Sin((t-.5f)*Mathf.PI)*.07f;
                for(int side=0;side<3;side++)
                {
                    int index=i*3+side;vertices[index]=new Vector3((side-1)*wing,t-.5f,curve+(side==1?.006f:0));uv[index]=new Vector2(side*.5f,t);
                    colors[index]=side==1?Color.white:new Color(1,.82f,.38f,.85f);
                }
                if(i==Rows-1)continue;int at=i*12,a=i*3,b=(i+1)*3;
                triangles[at]=a;triangles[at+1]=b;triangles[at+2]=a+1;triangles[at+3]=a+1;triangles[at+4]=b;triangles[at+5]=b+1;
                triangles[at+6]=a+1;triangles[at+7]=b+1;triangles[at+8]=a+2;triangles[at+9]=a+2;triangles[at+10]=b+1;triangles[at+11]=b+2;
            }
            var mesh=new Mesh{name="V51 holy curved barbed feather"};mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
