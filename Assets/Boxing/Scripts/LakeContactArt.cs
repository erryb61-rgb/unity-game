using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>Six reusable, five-layer 3D contact bursts. No gameplay state, lights or camera motion.</summary>
    public sealed class LakeContactArt : MonoBehaviour
    {
        const int Capacity=6,ShardCount=24,MaxLights=120,MaxTrails=14;
        public const float MaxTowardCameraSpeed=.35f;
        public const float CameraFadeDistance=.60f;
        public const float CameraClearance=.50f;
        readonly Slot[] slots=new Slot[Capacity];
        MaterialPropertyBlock block;
        Material shardMaterial,additiveMaterial,traceMaterial,coreMaterial;
        Texture2D softTexture;
        LakeV5ShellGeometry.Piece[] pieces;
        Camera viewCamera;
        long sequence;
        bool built;
        Slot lastPlayed;
        int peakSingle,peakConcurrent;
        static readonly Color Gold=new Color(1f,.72f,.20f),WarmWhite=new Color(1f,.94f,.77f);

        sealed class Slot
        {
            public Transform root,core;
            public MeshRenderer coreRenderer;
            public Transform[] shards;
            public MeshRenderer[] shardRenderers;
            public Vector3[] shardVelocity,spinAxis;
            public float[] spinRate;
            public ParticleSystem lights;
            public ParticleSystem.Particle[] particleBuffer;
            public Vector3[] lightVelocity;
            public float[] lightLife,lightSize;
            public bool[] lightGold;
            public LineRenderer[] trails;
            public Vector3[] trailDirections,trailBend;
            public LineRenderer ring;
            public Vector3 toCamera;
            public Color color;
            public float age,life,panelX,panelY;
            public int tier,lightCount,trailCount,playFrame;
            public bool active,error;
            public long order;
        }

        public int PooledCount { get { Build();return Capacity; } }
        public int TotalSlots { get { return PooledCount; } }
        public int ActiveCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n++;return n; } }
        public float LastPlayedAge { get { return lastPlayed==null?0:lastPlayed.age; } }
        public int LastTier { get { return lastPlayed==null?0:lastPlayed.tier; } }
        public int PeakSingleElements { get { return peakSingle; } }
        public int PeakConcurrentElements { get { return peakConcurrent; } }
        public int PooledRendererCount { get { Build();return Capacity*(ShardCount+MaxTrails+3); } }
        public int LiveShardCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)foreach(var r in s.shardRenderers)if(r.enabled)n++;return n; } }
        public int LiveLightCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)n+=s.lights.particleCount;return n; } }
        public int LiveTrailCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active)foreach(var r in s.trails)if(r.enabled)n++;return n; } }
        public int LiveCoreCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.coreRenderer.enabled)n++;return n; } }
        public int LiveRingCount { get { int n=0;foreach(var s in slots)if(s!=null&&s.active&&s.ring.enabled)n++;return n; } }
        public int LiveElementCount { get { return LiveShardCount+LiveLightCount+LiveTrailCount+LiveCoreCount+LiveRingCount; } }

        public void Build()
        {
            if(built)return;
            built=true;block=new MaterialPropertyBlock();viewCamera=Camera.main;
            pieces=LakeV5ShellGeometry.Generate(.07f,.003f);
            if(pieces==null||pieces.Length!=ShardCount)throw new System.InvalidOperationException("V5 requires exactly 24 thick shell pieces.");
            var shardShader=Resources.Load<Shader>("LakeV5ShellShard");
            if(!shardShader)shardShader=Shader.Find("FujiBoxing/V5 Shell Shard");
            var additiveShader=Resources.Load<Shader>("LakeV5Additive");
            if(!additiveShader)additiveShader=Shader.Find("FujiBoxing/V5 Additive");
            if(!shardShader||!additiveShader)throw new System.InvalidOperationException("V5 contact shaders are missing.");
            shardMaterial=new Material(shardShader){name="V5 thick curved shell shards",enableInstancing=true};
            additiveMaterial=new Material(additiveShader){name="V5 additive soft points and gold traces"};
            additiveMaterial.SetColor("_Color",new Color(1.55f,1.55f,1.55f,1));
            softTexture=MakeSoftTexture();additiveMaterial.mainTexture=softTexture;
            traceMaterial=new Material(additiveMaterial){name="V5 thin readable golden light traces"};
            traceMaterial.SetColor("_Color",new Color(2.4f,2.4f,2.4f,1));
            coreMaterial=new Material(additiveMaterial){name="V5 restrained local contact core"};
            coreMaterial.SetInt("_ZTest",(int)CompareFunction.Always);
            for(int i=0;i<Capacity;i++)slots[i]=CreateSlot(i);
        }

        Slot CreateSlot(int index)
        {
            var root=new GameObject("V5 contact pool "+index).transform;root.SetParent(transform,false);root.gameObject.layer=5;
            var s=new Slot{root=root,shards=new Transform[ShardCount],shardRenderers=new MeshRenderer[ShardCount],shardVelocity=new Vector3[ShardCount],spinAxis=new Vector3[ShardCount],spinRate=new float[ShardCount],particleBuffer=new ParticleSystem.Particle[MaxLights],lightVelocity=new Vector3[MaxLights],lightLife=new float[MaxLights],lightSize=new float[MaxLights],lightGold=new bool[MaxLights],trails=new LineRenderer[MaxTrails],trailDirections=new Vector3[MaxTrails],trailBend=new Vector3[MaxTrails]};
            for(int i=0;i<ShardCount;i++)
            {
                var go=new GameObject("V5 curved shell fragment "+i);go.layer=5;go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=pieces[i].mesh;
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=shardMaterial;NoShadows(r);
                s.shards[i]=go.transform;s.shardRenderers[i]=r;
            }
            var pointObject=new GameObject("V5 spherical additive light particles");pointObject.layer=5;pointObject.transform.SetParent(root,false);
            s.lights=pointObject.AddComponent<ParticleSystem>();s.lights.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=s.lights.main;main.loop=false;main.playOnAwake=false;main.maxParticles=MaxLights;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startSpeed=0;main.startLifetime=.72f;main.startSize=.01f;main.gravityModifier=0;main.duration=.8f;main.useUnscaledTime=false;
            var emission=s.lights.emission;emission.enabled=false;
            var shape=s.lights.shape;shape.enabled=false;
            var pointRenderer=s.lights.GetComponent<ParticleSystemRenderer>();pointRenderer.renderMode=ParticleSystemRenderMode.Billboard;pointRenderer.sharedMaterial=additiveMaterial;pointRenderer.maxParticleSize=.06f;NoShadows(pointRenderer);
            for(int i=0;i<MaxTrails;i++)
            {
                var go=new GameObject("V5 golden radial light trace "+i);go.layer=5;go.transform.SetParent(root,false);
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=traceMaterial;line.useWorldSpace=false;line.positionCount=5;line.numCapVertices=2;line.numCornerVertices=2;line.widthCurve=AnimationCurve.Linear(0,1,1,0);NoShadows(line);s.trails[i]=line;
            }
            var core=GameObject.CreatePrimitive(PrimitiveType.Quad);core.name="V5 single soft contact flash";core.layer=5;core.transform.SetParent(root,false);
            var collider=core.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            s.core=core.transform;s.coreRenderer=core.GetComponent<MeshRenderer>();s.coreRenderer.sharedMaterial=coreMaterial;NoShadows(s.coreRenderer);
            var ringObject=new GameObject("V5 subordinate expanding shockwave");ringObject.layer=5;ringObject.transform.SetParent(root,false);
            s.ring=ringObject.AddComponent<LineRenderer>();s.ring.sharedMaterial=additiveMaterial;s.ring.useWorldSpace=false;s.ring.positionCount=65;s.ring.numCapVertices=1;s.ring.widthCurve=AnimationCurve.Linear(0,1,1,1);NoShadows(s.ring);
            root.gameObject.SetActive(false);return s;
        }

        public void Play(Vector3 point,Quaternion planeRotation,Color color,bool error,int combo=0,bool leftHand=true)
        {
            Build();Slot s=null;foreach(var candidate in slots)if(!candidate.active){s=candidate;break;}
            if(s==null){s=slots[0];foreach(var candidate in slots)if(candidate.order<s.order)s=candidate;}
            s.lights.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            s.active=true;s.age=0;s.playFrame=Time.frameCount;s.life=error?.66f:.72f;s.error=error;s.tier=error?-1:combo>=10?10:combo>=5?5:0;
            s.color=color;s.order=++sequence;s.lightCount=error?0:s.tier>=10?120:s.tier>=5?90:60;s.trailCount=error?0:s.tier>=10?14:s.tier>=5?12:8;
            var panel=transform.InverseTransformPoint(point);s.panelX=panel.x;s.panelY=panel.y;
            s.root.SetPositionAndRotation(point,planeRotation);s.root.localScale=Vector3.one;s.root.gameObject.SetActive(true);lastPlayed=s;
            viewCamera=Camera.main;
            s.toCamera=viewCamera?Quaternion.Inverse(planeRotation)*(viewCamera.transform.position-point).normalized:Vector3.back;
            for(int i=0;i<ShardCount;i++)
            {
                float speed=error?.13f+.04f*Hash(i,sequence):.72f+.24f*Hash(i+31,sequence);
                var velocity=pieces[i].normal*speed;
                if(Vector3.Dot(velocity,s.toCamera)>0)velocity*=1.10f;
                s.shardVelocity[i]=SafeVelocity(velocity,s.toCamera);
                s.spinAxis[i]=Direction(i+19,ShardCount,sequence+41);s.spinRate[i]=(error?70f:230f+210f*Hash(i+63,sequence))*(i%2==0?1:-1);
            }
            s.lights.Play(false);
            for(int i=0;i<s.lightCount;i++)
            {
                var direction=Direction(i,s.lightCount,sequence);
                s.lightVelocity[i]=SafeVelocity(direction*(.90f+.40f*Hash(i+5,sequence)),s.toCamera);
                s.lightLife[i]=.44f+.28f*Hash(i+11,sequence);
                bool large=i%11==0;s.lightSize[i]=large?.025f+.014f*Hash(i+23,sequence):.0055f+.0055f*Hash(i+27,sequence);
                s.lightGold[i]=s.tier>=10||Hash(i+91,sequence)<(s.tier>=5?.60f:.30f);
                var ep=new ParticleSystem.EmitParams{position=direction*.008f,velocity=Vector3.zero,startLifetime=s.lightLife[i],startSize=s.lightSize[i]*.25f,startColor=s.tier>=10?Gold:s.lightGold[i]?Gold:color,randomSeed=(uint)(i+1)};
                s.lights.Emit(ep,1);
            }
            for(int i=0;i<MaxTrails;i++)
            {
                s.trailDirections[i]=i<s.trailCount?SafeTraceDirection(Direction(i,s.trailCount,sequence+103),s.toCamera):Vector3.zero;
                s.trailBend[i]=Vector3.Cross(s.trailDirections[i],s.toCamera).normalized*(s.tier>=10?.027f:.004f);
            }
            Apply(s);UpdatePeaks();
        }

        void Update()
        {
            if(!built)return;
            foreach(var s in slots)
            {
                if(!s.active)continue;
                if(s.playFrame==Time.frameCount){Apply(s);continue;}
                s.age=Mathf.Min(s.life,s.age+Time.deltaTime);
                if(s.age>=s.life){s.active=false;s.lights.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);s.root.gameObject.SetActive(false);continue;}
                Apply(s);
            }
            UpdatePeaks();
        }

        void Apply(Slot s)
        {
            float age=s.age;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(s.error?.25f:.28f,s.error?.66f:.70f,age));
            float shrink=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,s.error?.66f:.70f,age));
            float travel=s.error?(1-Mathf.Exp(-3f*age))/3f:(1-Mathf.Exp(-5f*age))/5f;
            float gold=s.tier>=10?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,s.tier>=5?.30f:.39f,age));
            for(int i=0;i<ShardCount;i++)
            {
                var p=pieces[i].center+s.shardVelocity[i]*travel;
                if(s.error)p+=Vector3.down*(.34f*age*age);
                s.shards[i].localPosition=p;s.shards[i].localRotation=Quaternion.AngleAxis(s.spinRate[i]*age,s.spinAxis[i]);
                float near=Vector3.Dot(pieces[i].normal,s.toCamera)>0?1+.12f*Mathf.SmoothStep(0,1,age/.06f):1;
                s.shards[i].localScale=Vector3.one*(near*shrink);
                float safe=Visibility(s,p);s.shardRenderers[i].enabled=age<(s.error?.66f:.70f)&&fade*safe>.001f;
                Color c=s.error?(i%4==0?new Color(.34f,.19f,.065f):new Color(.065f,.19f,.10f)):s.color;
                block.Clear();block.SetColor("_Color",c);block.SetFloat("_Fade",fade*safe);block.SetFloat("_EdgeGold",s.error?0:gold);block.SetFloat("_GoldAmount",s.error?0:s.tier>=10?1:s.tier>=5?gold*.28f:gold*.06f);block.SetFloat("_Emission",s.error?.015f:s.tier>=10?.14f:.065f);s.shardRenderers[i].SetPropertyBlock(block);
            }
            ApplyLights(s);
            float traceTime=Mathf.Clamp01(age/.25f),traceLength=.14f*Mathf.Sin(traceTime*Mathf.PI),traceFade=1-traceTime;
            for(int i=0;i<MaxTrails;i++)
            {
                bool active=!s.error&&i<s.trailCount&&age<.25f;s.trails[i].enabled=active;if(!active)continue;
                Vector3 dir=s.trailDirections[i];float distance=.065f+.16f*(1-Mathf.Exp(-14*age));
                float visible=1;
                for(int j=0;j<5;j++)
                {
                    float u=j*.25f;
                    var p=dir*(distance+traceLength*u)+s.trailBend[i]*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(traceTime*Mathf.PI);
                    s.trails[i].SetPosition(j,p);visible=Mathf.Min(visible,Visibility(s,p));
                }
                Color c=Color.Lerp(Gold,WarmWhite,.30f);c.a=.95f*Mathf.Sqrt(traceFade)*visible;
                s.trails[i].startColor=c;c.a=0;s.trails[i].endColor=c;s.trails[i].widthMultiplier=.0065f*(1-traceTime*.75f);
            }
            bool flash=!s.error&&age<.10f;s.coreRenderer.enabled=flash;
            if(flash)
            {
                // A short contact halo overlays only the local shell/glove contact patch.
                // It shares the same modest 13 cm radius and camera clearance policy in desktop and XR.
                var corePosition=Vector3.zero;
                float coreSize=.23f+.025f*Mathf.Sin(age/.10f*Mathf.PI);
                s.core.localPosition=corePosition;s.core.localScale=Vector3.one*coreSize;
                float coreVisible=Visibility(s,corePosition);
                coreVisible=Mathf.Min(coreVisible,Visibility(s,corePosition+Vector3.up*coreSize*.30f));
                coreVisible=Mathf.Min(coreVisible,Visibility(s,corePosition-Vector3.up*coreSize*.30f));
                Color c=Color.Lerp(s.tier>=10?Gold:s.color,WarmWhite,.58f);c.a=.24f*Mathf.Sin(Mathf.Clamp01(age/.10f)*Mathf.PI)*coreVisible;Tint(s.coreRenderer,c);
            }
            bool wave=!s.error&&age<.28f;s.ring.enabled=wave;
            if(wave)
            {
                float t=age/.28f,radius=Mathf.Lerp(.035f,s.tier>=5?.16f:.14f,1-Mathf.Pow(1-t,3));
                float vertical=s.panelY>.12f?-.055f:s.panelY<-.12f?.055f:0;
                for(int i=0;i<65;i++){float a=i*Mathf.PI/32;s.ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+vertical,-.025f));}
                Color c=s.tier>=5?Gold:Color.Lerp(s.color,Gold,.18f);c.a=.13f*(1-t)*(1-t);s.ring.startColor=s.ring.endColor=c;s.ring.widthMultiplier=.0014f*(1-t*.75f);
            }
        }

        void ApplyLights(Slot s)
        {
            int count=s.lights.GetParticles(s.particleBuffer);
            for(int i=0;i<count;i++)
            {
                var p=s.particleBuffer[i];int index=(int)p.randomSeed-1;if(index<0||index>=s.lightCount){p.remainingLifetime=0;s.particleBuffer[i]=p;continue;}
                float life=s.lightLife[index],age=s.age,t=Mathf.Clamp01(age/life);
                p.remainingLifetime=Mathf.Max(0,life-age);p.velocity=Vector3.zero;
                p.position=s.lightVelocity[index]*((1-Mathf.Exp(-7f*age))/7f);
                float size=t<.12f?Mathf.Lerp(.25f,1.3f,t/.12f):1.3f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,t)));
                p.startSize=s.lightSize[index]*size;
                Color start=s.tier>=10||s.lightGold[index]?Gold:s.color;
                Color c=age<.18f?Color.Lerp(start,Gold,Mathf.Clamp01(age/.18f)):Color.Lerp(Gold,WarmWhite,Mathf.Clamp01((age-.18f)/.24f));
                c.a=(index%11==0?.26f:.72f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,1,t)))*Visibility(s,p.position);
                p.startColor=c;s.particleBuffer[i]=p;
            }
            s.lights.SetParticles(s.particleBuffer,count);
        }

        float Visibility(Slot s,Vector3 local)
        {
            float x=s.panelX+local.x,y=s.panelY+local.y;
            float result=Mathf.Min(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.265f,.315f,y)),Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.335f,-.275f,y)));
            result*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,.94f,Mathf.Abs(x)));
            if(viewCamera)
            {
                float distance=Vector3.Distance(s.root.TransformPoint(local),viewCamera.transform.position);
                result*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(CameraClearance,CameraFadeDistance,distance));
            }
            return Mathf.Clamp01(result);
        }
        static Vector3 SafeVelocity(Vector3 v,Vector3 toCamera)
        {
            float toward=Vector3.Dot(v,toCamera);if(toward>MaxTowardCameraSpeed)v-=toCamera*(toward-MaxTowardCameraSpeed);return v;
        }
        // The trace head travels at most 2.24 + 1.76 m/s along its radial path.
        // Clamp both depth directions because a contracting rear trace also approaches the camera.
        // Keep the shorter 3D depth component; normalizing here would undo this limit.
        static Vector3 SafeTraceDirection(Vector3 direction,Vector3 toCamera)
        {
            const float maxPathSpeed=4.30f;
            float depth=Vector3.Dot(direction,toCamera),limit=MaxTowardCameraSpeed/maxPathSpeed;
            return direction+toCamera*(Mathf.Clamp(depth,-limit,limit)-depth);
        }
        static Vector3 Direction(int index,int count,long seed)
        {
            float z=1-2*(index+.5f)/count,a=index*2.39996323f+(seed%101)*.413f,r=Mathf.Sqrt(Mathf.Max(0,1-z*z));return new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
        }
        static float Hash(int index,long seed){return Mathf.Repeat(Mathf.Sin(index*127.1f+(seed%997)*311.7f)*43758.5453f,1);}
        void UpdatePeaks(){int concurrent=0;foreach(var s in slots)if(s!=null&&s.active){int count=0;foreach(var r in s.shardRenderers)if(r.enabled)count++;count+=s.lights.particleCount;foreach(var r in s.trails)if(r.enabled)count++;if(s.coreRenderer.enabled)count++;if(s.ring.enabled)count++;peakSingle=Mathf.Max(peakSingle,count);concurrent+=count;}peakConcurrent=Mathf.Max(peakConcurrent,concurrent);}
        void Tint(Renderer r,Color color){block.Clear();block.SetColor("_Color",color);r.SetPropertyBlock(block);}
        static void NoShadows(Renderer r){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
        public void Clear(){if(!built)return;foreach(var s in slots){s.active=false;s.lights.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);s.root.gameObject.SetActive(false);}}
        void OnDisable(){Clear();}
        void OnDestroy(){foreach(var s in slots)if(s!=null&&s.root)Destroy(s.root.gameObject);if(pieces!=null)foreach(var p in pieces)if(p.mesh)Destroy(p.mesh);if(shardMaterial)Destroy(shardMaterial);if(additiveMaterial)Destroy(additiveMaterial);if(traceMaterial)Destroy(traceMaterial);if(coreMaterial)Destroy(coreMaterial);if(softTexture)Destroy(softTexture);}
        static Texture2D MakeSoftTexture()
        {
            const int size=64;var pixels=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){float r=new Vector2((x+.5f)/size*2-1,(y+.5f)/size*2-1).magnitude;float a=Mathf.Exp(-r*r*6)*Mathf.SmoothStep(1,0,r);pixels[y*size+x]=new Color(1,1,1,a);}var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="V5 procedural soft light point",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }
    }
}
