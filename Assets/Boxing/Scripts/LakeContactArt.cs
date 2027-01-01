using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>Six pooled presentation-only elemental bursts. Gameplay, targets and haptics are external.</summary>
    public sealed class LakeContactArt : MonoBehaviour
    {
        const int Capacity=6,GreenShards=24,MaxMicro=260,MaxElemental=680,MaxGold=140,MaxTrails=16,MaxRays=16;
        const int SegmentsPerRay=14,ElectricQuadCount=MaxRays*SegmentsPerRay;
        public const float MaxTowardCameraSpeed=.35f,CameraFadeDistance=.60f,CameraClearance=.50f;
        readonly Slot[] slots=new Slot[Capacity];
        MaterialPropertyBlock block;
        Material greenMaterial,microMaterial,sparkMaterial,goldMaterial,traceMaterial,arcHaloMaterial,arcCoreMaterial,coreMaterial;
        Texture2D softTexture,crispTexture,lineTexture;
        Mesh microMesh;
        LakeV5ShellGeometry.Piece[] greenPieces;
        Camera viewCamera;
        long sequence;
        bool built;
        int pooledRenderers,peakSingle,peakConcurrent;
        Slot lastPlayed;
        static readonly Color Gold=new Color(1f,.69f,.13f),WarmWhite=new Color(1f,.95f,.78f),ElectricBlue=new Color(.13f,.53f,1f);

        sealed class ParticlePool
        {
            public ParticleSystem system;
            public ParticleSystemRenderer renderer;
            public ParticleSystem.Particle[] buffer;
            public Vector3[] direction,velocity,spin;
            public float[] size,life;
            public int count;
        }
        sealed class Slot
        {
            public Transform root,core,halo;
            public MeshRenderer coreRenderer,haloRenderer,arcHaloRenderer,arcCoreRenderer;
            public Transform[] greenShards;
            public MeshRenderer[] greenRenderers;
            public Vector3[] greenVelocity,greenSpinAxis;
            public float[] greenSpinRate;
            public ParticlePool micro,elemental,gold;
            public LineRenderer[] trails;
            public Vector3[] trailDirections,trailBend;
            public LineRenderer ring;
            public Mesh arcHaloMesh,arcCoreMesh;
            public Vector3[] arcHaloVertices,arcCoreVertices;
            public Color32[] arcHaloColors,arcCoreColors;
            public Vector3 toCamera;
            public Color color;
            public float age,life,panelX,panelY;
            public int tier,trailCount,rayCount,playFrame;
            public bool active,error,blue,microDust;
            public long order;
            public LakeV51HolyArt holy;
        }

        public int PooledCount { get { Build();return Capacity; } }
        public int TotalSlots { get { return PooledCount; } }
        public int PooledRendererCount { get { Build();return pooledRenderers; } }
        public int ActiveCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n++;return n; } }
        public float LastPlayedAge { get { return lastPlayed==null?0:lastPlayed.age; } }
        public int LastTier { get { return lastPlayed==null?0:lastPlayed.tier; } }
        public string LastElement { get { return lastPlayed==null?"None":lastPlayed.error?"Error":lastPlayed.blue?"Blue":"Red"; } }
        public int PeakSingleElements { get { return peakSingle; } }
        public int PeakConcurrentElements { get { return peakConcurrent; } }
        public int LiveMicroCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n+=s.micro.system.particleCount;return n; } }
        public int LiveShardCount { get { int n=LiveMicroCount;foreach(var s in slots)if(s!=null&&s.active)foreach(var r in s.greenRenderers)if(r.enabled)n++;return n; } }
        public int LiveElementalCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n+=s.elemental.system.particleCount;return n; } }
        public int LiveGoldCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n+=s.gold.system.particleCount;return n; } }
        public int LiveLightCount { get { return LiveElementalCount+LiveGoldCount; } }
        public int LiveTrailCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)foreach(var r in s.trails)if(r.enabled)n++;return n; } }
        // Both strokes of every main arc and its two branches are counted conservatively.
        public int LiveArcCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.arcCoreRenderer.enabled)n+=s.rayCount*3*2;return n; } }
        public int LiveCoreCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.coreRenderer.enabled)n++;return n; } }
        public int LiveHaloCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.haloRenderer.enabled)n++;return n; } }
        public int LiveRingCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.ring.enabled)n++;return n; } }
        public int LiveHolyCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n+=s.holy.LiveCount;return n; } }
        public int LiveElementCount { get { return LiveShardCount+LiveLightCount+LiveTrailCount+LiveArcCount+LiveCoreCount+LiveHaloCount+LiveRingCount+LiveHolyCount; } }

        public void Build()
        {
            if(built)return;built=true;block=new MaterialPropertyBlock();viewCamera=Camera.main;
            greenPieces=LakeV5ShellGeometry.Generate(.07f,.003f);microMesh=LakeV51MicroGeometry.Generate();
            var oldShader=Resources.Load<Shader>("LakeV5ShellShard");
            var microShader=Resources.Load<Shader>("LakeV51MicroShard");
            var addShader=Resources.Load<Shader>("LakeV5Additive");
            if(!oldShader||!microShader||!addShader)throw new System.InvalidOperationException("V5.1 contact shaders are missing.");
            greenMaterial=new Material(oldShader){name="V5 unchanged green error shells",enableInstancing=true};
            microMaterial=new Material(microShader){name="V51 translucent emissive micro shells"};
            softTexture=MakeTexture(0);crispTexture=MakeTexture(1);lineTexture=MakeTexture(2);
            sparkMaterial=new Material(addShader){name="V51 crisp separate elemental sparks"};sparkMaterial.mainTexture=crispTexture;sparkMaterial.SetColor("_Color",new Color(2.2f,2.2f,2.2f,1));
            goldMaterial=new Material(addShader){name="V51 visible layered warm gold points"};goldMaterial.mainTexture=softTexture;goldMaterial.SetColor("_Color",new Color(2.8f,2.8f,2.8f,1));
            traceMaterial=new Material(addShader){name="V51 tapered gold radial traces"};traceMaterial.mainTexture=lineTexture;traceMaterial.SetColor("_Color",new Color(2.5f,2.5f,2.5f,1));
            arcHaloMaterial=new Material(addShader){name="V51 electric blue soft line halos"};arcHaloMaterial.mainTexture=lineTexture;arcHaloMaterial.SetColor("_Color",new Color(2,2,2,1));
            arcCoreMaterial=new Material(addShader){name="V51 electric white crisp line cores"};arcCoreMaterial.mainTexture=Texture2D.whiteTexture;arcCoreMaterial.SetColor("_Color",new Color(1.8f,1.8f,1.8f,1));
            coreMaterial=new Material(goldMaterial){name="V51 restrained local contact glows"};coreMaterial.SetInt("_ZTest",(int)CompareFunction.Always);
            for(int i=0;i<Capacity;i++){slots[i]=CreateSlot(i);pooledRenderers+=slots[i].root.GetComponentsInChildren<Renderer>(true).Length;}
        }

        Slot CreateSlot(int index)
        {
            var root=new GameObject("V51 contact pool "+index).transform;root.SetParent(transform,false);root.gameObject.layer=5;
            var s=new Slot{root=root,greenShards=new Transform[GreenShards],greenRenderers=new MeshRenderer[GreenShards],greenVelocity=new Vector3[GreenShards],greenSpinAxis=new Vector3[GreenShards],greenSpinRate=new float[GreenShards],trails=new LineRenderer[MaxTrails],trailDirections=new Vector3[MaxTrails],trailBend=new Vector3[MaxTrails]};
            for(int i=0;i<GreenShards;i++)
            {
                var go=new GameObject("V5 curved shell fragment "+i);go.layer=5;go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=greenPieces[i].mesh;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=greenMaterial;NoShadows(r);s.greenShards[i]=go.transform;s.greenRenderers[i]=r;
            }
            s.micro=CreateParticles(root,"V51 micro curved shell particles",MaxMicro,microMaterial,true);
            s.elemental=CreateParticles(root,"V51 elemental points",MaxElemental,sparkMaterial,false);
            s.gold=CreateParticles(root,"V51 gold points",MaxGold,goldMaterial,false);
            for(int i=0;i<MaxTrails;i++)
            {
                var go=new GameObject("V51 golden trace "+i);go.layer=5;go.transform.SetParent(root,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=traceMaterial;line.useWorldSpace=false;line.positionCount=5;line.numCapVertices=2;line.numCornerVertices=2;line.widthCurve=AnimationCurve.Linear(0,1,1,0);NoShadows(line);s.trails[i]=line;
            }
            s.arcHaloMesh=CreateElectricMesh("V51 electric halo ribbons",root,arcHaloMaterial,out s.arcHaloRenderer,out s.arcHaloVertices,out s.arcHaloColors);
            s.arcCoreMesh=CreateElectricMesh("V51 electric white core ribbons",root,arcCoreMaterial,out s.arcCoreRenderer,out s.arcCoreVertices,out s.arcCoreColors);
            s.core=CreateQuad("V51 core local flash",root,coreMaterial,out s.coreRenderer);
            s.halo=CreateQuad("V51 gold halo local bloom",root,coreMaterial,out s.haloRenderer);
            var ringObject=new GameObject("V5 subordinate expanding shockwave");ringObject.layer=5;ringObject.transform.SetParent(root,false);
            s.ring=ringObject.AddComponent<LineRenderer>();s.ring.sharedMaterial=goldMaterial;s.ring.useWorldSpace=false;s.ring.positionCount=65;s.ring.numCapVertices=1;s.ring.widthCurve=AnimationCurve.Linear(0,1,1,1);NoShadows(s.ring);
            s.holy=new LakeV51HolyArt(root,goldMaterial);root.gameObject.SetActive(false);return s;
        }

        ParticlePool CreateParticles(Transform parent,string name,int capacity,Material material,bool mesh)
        {
            var go=new GameObject(name);go.layer=5;go.transform.SetParent(parent,false);
            var p=new ParticlePool{system=go.AddComponent<ParticleSystem>(),buffer=new ParticleSystem.Particle[capacity],direction=new Vector3[capacity],velocity=new Vector3[capacity],spin=new Vector3[capacity],size=new float[capacity],life=new float[capacity]};
            p.system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.system.main;main.loop=false;main.playOnAwake=false;main.maxParticles=capacity;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startSpeed=0;main.startLifetime=.78f;main.startSize=.01f;main.gravityModifier=0;main.duration=.8f;main.useUnscaledTime=false;main.startRotation3D=mesh;
            var emission=p.system.emission;emission.enabled=false;var shape=p.system.shape;shape.enabled=false;
            p.renderer=p.system.GetComponent<ParticleSystemRenderer>();p.renderer.renderMode=mesh?ParticleSystemRenderMode.Mesh:ParticleSystemRenderMode.Billboard;p.renderer.sharedMaterial=material;p.renderer.maxParticleSize=.05f;
            if(mesh){p.renderer.mesh=microMesh;p.renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});}
            NoShadows(p.renderer);return p;
        }

        static Transform CreateQuad(string name,Transform parent,Material material,out MeshRenderer renderer)
        {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name=name;quad.layer=5;quad.transform.SetParent(parent,false);
            var collider=quad.GetComponent<Collider>();collider.enabled=false;Destroy(collider);renderer=quad.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;NoShadows(renderer);return quad.transform;
        }
        static Mesh CreateElectricMesh(string name,Transform parent,Material material,out MeshRenderer renderer,out Vector3[] vertices,out Color32[] colors)
        {
            var go=new GameObject(name);go.layer=5;go.transform.SetParent(parent,false);var mesh=new Mesh{name=name};mesh.MarkDynamic();
            vertices=new Vector3[ElectricQuadCount*4];colors=new Color32[vertices.Length];var uv=new Vector2[vertices.Length];var triangles=new int[ElectricQuadCount*6];
            for(int i=0;i<ElectricQuadCount;i++){int v=i*4,t=i*6;uv[v]=Vector2.zero;uv[v+1]=Vector2.up;uv[v+2]=Vector2.right;uv[v+3]=Vector2.one;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v+2;triangles[t+4]=v+1;triangles[t+5]=v+3;}
            mesh.vertices=vertices;mesh.colors32=colors;mesh.uv=uv;mesh.triangles=triangles;mesh.bounds=new Bounds(Vector3.zero,Vector3.one*1.4f);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;NoShadows(renderer);return mesh;
        }

        public void Play(Vector3 point,Quaternion planeRotation,Color color,bool error,int combo=0,bool leftHand=true)
        {
            Build();Slot s=null;foreach(var candidate in slots)if(!candidate.active){s=candidate;break;}
            if(s==null){s=slots[0];foreach(var candidate in slots)if(candidate.order<s.order)s=candidate;}
            StopParticles(s);s.active=true;s.age=0;s.playFrame=Time.frameCount;s.life=error?.66f:.78f;s.error=error;s.blue=color.b>color.r;s.tier=error?-1:combo>=10?10:combo>=5?5:0;
            s.color=color;s.order=++sequence;s.microDust=false;s.micro.count=error?0:s.tier>=10?260:s.tier>=5?240:220;
            s.elemental.count=error?0:s.blue?(s.tier>=10?260:s.tier>=5?220:180):(s.tier>=10?680:s.tier>=5?650:620);
            s.gold.count=error?0:s.tier>=10?140:s.tier>=5?110:80;s.trailCount=error?0:s.tier>=10?16:s.tier>=5?14:12;s.rayCount=error||!s.blue?0:s.tier>=10?16:s.tier>=5?14:12;
            var panel=transform.InverseTransformPoint(point);s.panelX=panel.x;s.panelY=panel.y;s.root.SetPositionAndRotation(point,planeRotation);s.root.localScale=Vector3.one;s.root.gameObject.SetActive(true);lastPlayed=s;
            viewCamera=Camera.main;s.toCamera=viewCamera?Quaternion.Inverse(planeRotation)*(viewCamera.transform.position-point).normalized:Vector3.back;
            for(int i=0;i<GreenShards;i++)
            {
                var greenVelocity=greenPieces[i].normal*(.13f+.04f*Hash(i,sequence));
                if(Vector3.Dot(greenVelocity,s.toCamera)>0)greenVelocity*=1.10f;
                s.greenVelocity[i]=SafeVelocity(greenVelocity,s.toCamera);
                s.greenSpinAxis[i]=Direction(i+19,GreenShards,sequence+41);s.greenSpinRate[i]=70f*(i%2==0?1:-1);
            }
            ConfigureParticles(s,s.micro,0);ConfigureParticles(s,s.elemental,1);ConfigureParticles(s,s.gold,2);
            s.micro.renderer.renderMode=ParticleSystemRenderMode.Mesh;s.micro.renderer.sharedMaterial=microMaterial;
            for(int i=0;i<MaxTrails;i++)
            {
                s.trailDirections[i]=i<s.trailCount?SafeTraceDirection(Direction(i,s.trailCount,sequence+103),s.toCamera):Vector3.zero;
                s.trailBend[i]=Vector3.Cross(s.trailDirections[i],s.toCamera).normalized*(s.tier>=10?.027f:.004f);
            }
            s.holy.Begin(!error&&s.tier>=10);Apply(s);UpdatePeaks();
        }

        void ConfigureParticles(Slot s,ParticlePool pool,int layer)
        {
            for(int i=0;i<pool.count;i++)
            {
                var direction=Direction(i,pool.count,s.order+layer*137);pool.direction[i]=direction;
                float speed=layer==0?1.45f+.75f*Hash(i+31,s.order):layer==1?2.2f+1.15f*Hash(i+5,s.order):2.1f+.80f*Hash(i+73,s.order);
                pool.velocity[i]=SafeVelocity(direction*speed,s.toCamera);
                pool.life[i]=layer==0?.65f+.11f*Hash(i+11,s.order):layer==1?.45f+.30f*Hash(i+29,s.order):.48f+.26f*Hash(i+19,s.order);
                pool.size[i]=layer==0?.007f+.0047f*Hash(i+23,s.order):layer==1?.0027f+.0039f*Hash(i+37,s.order):i%9==0?.023f+.006f*Hash(i+61,s.order):.007f+.006f*Hash(i+41,s.order);
                pool.spin[i]=Direction(i,pool.count,s.order+251)*(180f+360f*Hash(i+43,s.order));
            }
            if(pool.count>0)pool.system.Play(false);
        }

        void Update()
        {
            if(!built)return;foreach(var s in slots)
            {
                if(!s.active)continue;if(s.playFrame==Time.frameCount){Apply(s);continue;}
                s.age=Mathf.Min(s.life,s.age+Time.deltaTime);
                if(s.age>=s.life){s.active=false;StopParticles(s);s.holy.Clear();s.root.gameObject.SetActive(false);continue;}Apply(s);
            }
            UpdatePeaks();
        }

        void Apply(Slot s)
        {
            ApplyGreen(s);
            if(s.error)
            {
                foreach(var line in s.trails)line.enabled=false;s.arcHaloRenderer.enabled=s.arcCoreRenderer.enabled=false;s.coreRenderer.enabled=s.haloRenderer.enabled=s.ring.enabled=false;s.holy.Clear();return;
            }
            if(!s.microDust&&s.age>=.30f){s.microDust=true;s.micro.renderer.renderMode=ParticleSystemRenderMode.Billboard;s.micro.renderer.sharedMaterial=sparkMaterial;}
            ApplyParticles(s,s.micro,0);ApplyParticles(s,s.elemental,1);ApplyParticles(s,s.gold,2);ApplyTraces(s);ApplyElectric(s);
            s.coreRenderer.enabled=s.age<.10f;s.haloRenderer.enabled=s.age<.15f;
            if(s.coreRenderer.enabled){s.core.localPosition=Vector3.zero;s.core.localScale=Vector3.one*.19f;var c=Color.Lerp(s.color,WarmWhite,.64f);c.a=.21f*Mathf.Sin(s.age/.10f*Mathf.PI)*Visibility(s,Vector3.zero);Tint(s.coreRenderer,c);}
            if(s.haloRenderer.enabled){s.halo.localPosition=Vector3.zero;s.halo.localScale=Vector3.one*.28f;var c=Gold;c.a=.14f*Mathf.Sin(s.age/.15f*Mathf.PI)*Visibility(s,Vector3.zero);Tint(s.haloRenderer,c);}
            s.ring.enabled=s.age<.28f;
            if(s.ring.enabled)
            {
                float t=s.age/.28f,radius=Mathf.Lerp(.035f,s.tier>=5?.16f:.14f,1-Mathf.Pow(1-t,3)),vertical=s.panelY>.12f?-.055f:s.panelY<-.12f?.055f:0;
                for(int i=0;i<65;i++){float a=i*Mathf.PI/32;s.ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+vertical,-.025f));}
                Color c=Gold;c.a=.11f*(1-t)*(1-t);s.ring.startColor=s.ring.endColor=c;s.ring.widthMultiplier=.0014f*(1-t*.75f);
            }
            s.holy.Apply(s.age,s.toCamera,Visibility(s,Vector3.zero),s.panelY);
        }

        void ApplyGreen(Slot s)
        {
            float age=s.age,fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.66f,age)),shrink=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.66f,age)),travel=(1-Mathf.Exp(-3f*age))/3f;
            for(int i=0;i<GreenShards;i++)
            {
                var r=s.greenRenderers[i];r.enabled=s.error&&age<.66f&&fade>.001f;if(!s.error)continue;
                var position=greenPieces[i].center+s.greenVelocity[i]*travel+Vector3.down*(.34f*age*age);
                s.greenShards[i].localPosition=position;s.greenShards[i].localRotation=Quaternion.AngleAxis(s.greenSpinRate[i]*age,s.greenSpinAxis[i]);
                float near=Vector3.Dot(greenPieces[i].normal,s.toCamera)>0?1+.12f*Mathf.SmoothStep(0,1,age/.06f):1;s.greenShards[i].localScale=Vector3.one*(near*shrink);
                float safe=Visibility(s,position);r.enabled&=fade*safe>.001f;
                block.Clear();block.SetColor("_Color",i%4==0?new Color(.34f,.19f,.065f):new Color(.065f,.19f,.10f));block.SetFloat("_Fade",fade*safe);block.SetFloat("_EdgeGold",0);block.SetFloat("_GoldAmount",0);block.SetFloat("_Emission",.015f);r.SetPropertyBlock(block);
            }
        }

        void ApplyParticles(Slot s,ParticlePool pool,int layer)
        {
            float age=s.age;int alive=0;
            for(int i=0;i<pool.count;i++)
            {
                float life=pool.life[i];if(age>=life)continue;float t=age/life;
                float drag=layer==0?5.8f:layer==1?6.5f:6f;
                var p=pool.direction[i]*(layer==0?.055f:layer==1?.035f:.070f)+pool.velocity[i]*((1-Mathf.Exp(-drag*age))/drag);
                if(!s.blue&&layer==1)p+=AwayDrift(Vector3.up,s.toCamera)*(.20f*age*age);
                if(layer==0)p+=AwayDrift(Vector3.down,s.toCamera)*(.025f*age*age);
                float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(layer==0?.38f:.20f,1,t));
                float size=pool.size[i]*(layer==0?(age<.28f?1:Mathf.Lerp(1,.30f,Mathf.Clamp01((age-.28f)/.09f))):Mathf.Lerp(1.15f,.15f,Mathf.SmoothStep(0,1,t)));
                Color color;
                if(layer==0)
                {
                    color=age<.30f?Color.Lerp(s.color,s.blue?ElectricBlue:new Color(1,.43f,.045f),Mathf.Clamp01(age/.30f)*.45f):s.blue?Color.Lerp(ElectricBlue,Color.white,.72f):new Color(1,.53f,.09f);
                    color.a=(age<.30f?.66f:.9f)*fade;
                }
                else if(layer==1)
                {
                    if(s.blue)color=Color.Lerp(ElectricBlue,new Color(.85f,.95f,1f),.45f+.45f*Hash(i+7,s.order));
                    else
                    {
                        Color start=i%7<2?new Color(1,.93f,.46f):i%7<5?new Color(1,.36f,.055f):new Color(1,.08f,.018f);
                        color=age<.24f?Color.Lerp(start,new Color(1,.36f,.04f),age/.24f*.50f):Color.Lerp(new Color(1,.40f,.045f),new Color(.85f,.045f,.008f),Mathf.Clamp01((age-.24f)/.42f));
                    }
                    color.a=.92f*fade;
                }
                else {color=Color.Lerp(Gold,WarmWhite,Mathf.Clamp01(age/.42f)*.55f);color.a=(i%9==0?.34f:.88f)*fade;}
                color.a*=Visibility(s,p);
                var particle=new ParticleSystem.Particle{position=p,velocity=Vector3.zero,startLifetime=life,remainingLifetime=life-age,startSize=size,startColor=color,randomSeed=(uint)(i+1)};
                if(layer==0)particle.rotation3D=pool.spin[i]*age+pool.direction[i]*180f;
                pool.buffer[alive++]=particle;
            }
            pool.system.SetParticles(pool.buffer,alive);
        }

        void ApplyTraces(Slot s)
        {
            float t=Mathf.Clamp01(s.age/.25f),length=.14f*Mathf.Sin(t*Mathf.PI);
            for(int i=0;i<MaxTrails;i++)
            {
                var line=s.trails[i];line.enabled=i<s.trailCount&&s.age<.25f;if(!line.enabled)continue;float visible=1;
                for(int j=0;j<5;j++){float u=j*.25f;var p=s.trailDirections[i]*(.075f+.17f*(1-Mathf.Exp(-14*s.age))+length*u)+s.trailBend[i]*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(t*Mathf.PI);line.SetPosition(j,p);visible=Mathf.Min(visible,Visibility(s,p));}
                Color c=Color.Lerp(Gold,WarmWhite,.26f);c.a=.9f*Mathf.Sqrt(1-t)*visible;line.startColor=c;c.a=0;line.endColor=c;line.widthMultiplier=.007f*(1-t*.73f);
            }
        }

        void ApplyElectric(Slot s)
        {
            bool active=s.blue&&s.age<.30f;s.arcHaloRenderer.enabled=s.arcCoreRenderer.enabled=active;if(!active)return;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.30f,s.age));
            float length=(.10f+.23f*Mathf.SmoothStep(0,1,s.age/.065f))*(s.tier>=10?1.18f:s.tier>=5?1.10f:1);
            int quad=0;
            for(int i=0;i<s.rayCount;i++)
            {
                float angle=i*Mathf.PI*2/s.rayCount+(s.order%17)*.19f;
                var direction=SafeTraceDirection(new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),Mathf.Sin(angle*2.3f)*.25f),s.toCamera);
                var perpendicular=Vector3.Cross(direction,s.toCamera).normalized;
                Vector3 previous=ElectricPoint(s,direction,perpendicular,length,0,i);
                for(int j=1;j<=8;j++){var next=ElectricPoint(s,direction,perpendicular,length,j/8f,i);ElectricQuad(s,quad++,previous,next,fade);previous=next;}
                for(int branch=0;branch<2;branch++)
                {
                    float at=branch==0?.40f:.68f;var origin=ElectricPoint(s,direction,perpendicular,length,at,i);
                    var branchDirection=SafeTraceDirection((direction*.55f+perpendicular*(branch==0?1:-1)*.84f).normalized,s.toCamera);previous=origin;
                    for(int j=1;j<=3;j++){float u=j/3f;var next=origin+branchDirection*(u*length*.34f)+perpendicular*(j%2==0?-.009f:.009f)*Mathf.Sin(u*Mathf.PI);ElectricQuad(s,quad++,previous,next,fade*.76f);previous=next;}
                }
            }
            for(int q=quad;q<ElectricQuadCount;q++)for(int j=0;j<4;j++){int v=q*4+j;s.arcCoreColors[v]=s.arcHaloColors[v]=new Color32(0,0,0,0);}
            s.arcHaloMesh.vertices=s.arcHaloVertices;s.arcHaloMesh.colors32=s.arcHaloColors;s.arcCoreMesh.vertices=s.arcCoreVertices;s.arcCoreMesh.colors32=s.arcCoreColors;
        }
        Vector3 ElectricPoint(Slot s,Vector3 direction,Vector3 perpendicular,float length,float u,int ray)
        {
            float jag=(Mathf.Sin(ray*1.9f+u*49f+s.age*8f)*.009f+(Mathf.RoundToInt(u*8)%2==0?1:-1)*.008f)*Mathf.Sin(u*Mathf.PI);
            return direction*(u*length)+perpendicular*jag;
        }
        void ElectricQuad(Slot s,int quad,Vector3 a,Vector3 b,float fade)
        {
            var side=Vector3.Cross(b-a,s.toCamera).normalized;int v=quad*4;float width=(s.tier>=5?.0046f:.0038f)*(1-s.age*.8f);
            Color halo=ElectricBlue;halo.a=.55f*fade;Color core=new Color(.86f,.96f,1f,.92f*fade);
            float visibleA=Visibility(s,a),visibleB=Visibility(s,b);
            s.arcHaloVertices[v]=a-side*width*1.8f;s.arcHaloVertices[v+1]=a+side*width*1.8f;s.arcHaloVertices[v+2]=b-side*width*1.8f;s.arcHaloVertices[v+3]=b+side*width*1.8f;
            s.arcCoreVertices[v]=a-side*width*.28f;s.arcCoreVertices[v+1]=a+side*width*.28f;s.arcCoreVertices[v+2]=b-side*width*.28f;s.arcCoreVertices[v+3]=b+side*width*.28f;
            Color ca=halo;ca.a*=visibleA;Color cb=halo;cb.a*=visibleB;s.arcHaloColors[v]=s.arcHaloColors[v+1]=ca;s.arcHaloColors[v+2]=s.arcHaloColors[v+3]=cb;
            ca=core;ca.a*=visibleA;cb=core;cb.a*=visibleB;s.arcCoreColors[v]=s.arcCoreColors[v+1]=ca;s.arcCoreColors[v+2]=s.arcCoreColors[v+3]=cb;
        }

        float Visibility(Slot s,Vector3 local)
        {
            float x=s.panelX+local.x,y=s.panelY+local.y;
            float result=Mathf.Min(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.265f,.315f,y)),Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.335f,-.275f,y)));
            result*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,.94f,Mathf.Abs(x)));
            if(viewCamera){float distance=Vector3.Distance(s.root.TransformPoint(local),viewCamera.transform.position);result*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(CameraClearance,CameraFadeDistance,distance));}
            return Mathf.Clamp01(result);
        }
        static Vector3 SafeVelocity(Vector3 v,Vector3 toCamera){float toward=Vector3.Dot(v,toCamera);if(toward>MaxTowardCameraSpeed)v-=toCamera*(toward-MaxTowardCameraSpeed);return v;}
        static Vector3 AwayDrift(Vector3 direction,Vector3 toCamera){return direction-toCamera*Mathf.Max(0,Vector3.Dot(direction,toCamera));}
        static Vector3 SafeTraceDirection(Vector3 direction,Vector3 toCamera){const float maxPathSpeed=6.5f;float depth=Vector3.Dot(direction,toCamera),limit=MaxTowardCameraSpeed/maxPathSpeed;return direction+toCamera*(Mathf.Clamp(depth,-limit,limit)-depth);}
        static Vector3 Direction(int index,int count,long seed){float z=1-2*(index+.5f)/count,a=index*2.39996323f+(seed%101)*.413f,r=Mathf.Sqrt(Mathf.Max(0,1-z*z));return new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);}
        static float Hash(int index,long seed){return Mathf.Repeat(Mathf.Sin(index*127.1f+(seed%997)*311.7f)*43758.5453f,1);}
        void UpdatePeaks()
        {
            int concurrent=0;foreach(var s in slots)if(s!=null&&s.active)
            {
                int n=s.micro.system.particleCount+s.elemental.system.particleCount+s.gold.system.particleCount+s.holy.LiveCount;
                foreach(var r in s.greenRenderers)if(r.enabled)n++;foreach(var r in s.trails)if(r.enabled)n++;
                if(s.arcCoreRenderer.enabled)n+=s.rayCount*3*2;if(s.coreRenderer.enabled)n++;if(s.haloRenderer.enabled)n++;if(s.ring.enabled)n++;
                peakSingle=Mathf.Max(peakSingle,n);concurrent+=n;
            }
            peakConcurrent=Mathf.Max(peakConcurrent,concurrent);
        }
        void Tint(Renderer renderer,Color color){block.Clear();block.SetColor("_Color",color);renderer.SetPropertyBlock(block);}
        static void NoShadows(Renderer renderer){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
        static void StopParticles(Slot s){s.micro.system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);s.elemental.system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);s.gold.system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        public void Clear(){if(!built)return;foreach(var s in slots){s.active=false;StopParticles(s);s.holy.Clear();s.root.gameObject.SetActive(false);}}
        void OnDisable(){Clear();}
        void OnDestroy()
        {
            foreach(var s in slots)if(s!=null){s.holy.Dispose();if(s.arcHaloMesh)Destroy(s.arcHaloMesh);if(s.arcCoreMesh)Destroy(s.arcCoreMesh);if(s.root)Destroy(s.root.gameObject);}
            if(greenPieces!=null)foreach(var piece in greenPieces)if(piece.mesh)Destroy(piece.mesh);
            if(microMesh)Destroy(microMesh);
            foreach(var material in new[]{greenMaterial,microMaterial,sparkMaterial,goldMaterial,traceMaterial,arcHaloMaterial,arcCoreMaterial,coreMaterial})if(material)Destroy(material);
            foreach(var texture in new[]{softTexture,crispTexture,lineTexture})if(texture)Destroy(texture);
        }
        static Texture2D MakeTexture(int kind)
        {
            const int size=64;var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size*2-1,v=(y+.5f)/size*2-1,r=Mathf.Sqrt(u*u+v*v),alpha;
                if(kind==0)alpha=Mathf.Exp(-r*r*5)*Mathf.SmoothStep(1,0,r);
                else if(kind==1)alpha=1-Mathf.SmoothStep(.56f,.90f,r);
                else alpha=Mathf.Exp(-v*v*4.5f)*Mathf.SmoothStep(1,.55f,Mathf.Abs(v));
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name=kind==0?"V51 soft gold point":kind==1?"V51 crisp individual spark":"V51 line cross-section",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }
    }
}
