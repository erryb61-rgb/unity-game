using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>Bounded, depth-tested contact flashes. Local +Z points away from the player.</summary>
    public sealed class LakeContactArt : MonoBehaviour
    {
        const int Capacity=6;
        const int Shards=28;
        readonly Slot[] slots=new Slot[Capacity];
        MaterialPropertyBlock block;
        Material sparkMaterial,glowMaterial,shellMaterial;
        Texture2D glowTexture;
        Mesh petal;
        long sequence;
        bool built;

        sealed class Slot
        {
            public Transform root,shell,glow;
            public Renderer shellRenderer,glowRenderer;
            public LineRenderer[] arcs;
            public Transform[] petals;
            public Renderer[] petalRenderers;
            public Vector3[] directions;
            public float age,life,verticalOffset;
            public long order;
            public Color color,ringColor;
            public bool active,error,gold,leftHand;
        }

        public int PooledCount { get { Build(); return Capacity; } }
        public int ActiveCount { get { int count=0;foreach(var slot in slots)if(slot!=null&&slot.active)count++;return count; } }

        public void Build()
        {
            if(built)return;built=true;block=new MaterialPropertyBlock();
            sparkMaterial=new Material(Shader.Find("Sprites/Default")){name="Contact petal emission"};
            glowTexture=GlowTexture();
            glowMaterial=new Material(sparkMaterial){name="Contact soft local halo",mainTexture=glowTexture};
            var energy=Shader.Find("FujiBoxing/EnergySphere");
            shellMaterial=new Material(energy?energy:Shader.Find("Sprites/Default")){name="Contact compressed energy shell"};
            petal=PetalMesh();
            for(int i=0;i<Capacity;i++)slots[i]=CreateSlot(i);
        }

        public void Play(Vector3 point,Quaternion planeRotation,Color color,bool error,int combo=0,bool leftHand=true)
        {
            Build();Slot chosen=null;
            foreach(var slot in slots)if(!slot.active){chosen=slot;break;}
            if(chosen==null){chosen=slots[0];foreach(var slot in slots)if(slot.order<chosen.order)chosen=slot;}
            chosen.active=true;chosen.age=0;chosen.life=.46f;chosen.color=color;
            chosen.order=++sequence;chosen.error=error;
            chosen.leftHand=leftHand;
            chosen.gold=!error&&combo>=5;chosen.ringColor=chosen.gold?new Color(1,.73f,.22f):color;
            float panelY=transform.InverseTransformPoint(point).y;
            float inward=chosen.gold?.085f:.055f;
            chosen.verticalOffset=panelY>.12f?-inward:panelY<-.12f?inward:0f;
            chosen.root.SetPositionAndRotation(point,planeRotation);chosen.root.localScale=Vector3.one;
            chosen.root.gameObject.SetActive(true);
            Apply(chosen);
        }

        Slot CreateSlot(int index)
        {
            var root=new GameObject("Contact flash pool "+index).transform;root.SetParent(transform,false);root.gameObject.layer=5;
            var slot=new Slot{root=root,arcs=new LineRenderer[6],petals=new Transform[Shards],petalRenderers=new Renderer[Shards],directions=new Vector3[Shards]};
            var shell=GameObject.CreatePrimitive(PrimitiveType.Sphere);shell.name="Brief compressed struck ball";
            shell.transform.SetParent(root,false);shell.layer=5;
            var collider=shell.GetComponent<Collider>();if(collider){collider.enabled=false;Destroy(collider);}
            slot.shell=shell.transform;slot.shellRenderer=shell.GetComponent<Renderer>();slot.shellRenderer.sharedMaterial=shellMaterial;
            slot.shellRenderer.shadowCastingMode=ShadowCastingMode.Off;slot.shellRenderer.receiveShadows=false;
            var glow=GameObject.CreatePrimitive(PrimitiveType.Quad);glow.name="Contact point bright core";
            glow.transform.SetParent(root,false);glow.layer=5;
            collider=glow.GetComponent<Collider>();if(collider){collider.enabled=false;Destroy(collider);}
            slot.glow=glow.transform;slot.glowRenderer=glow.GetComponent<Renderer>();slot.glowRenderer.sharedMaterial=glowMaterial;
            slot.glowRenderer.shadowCastingMode=ShadowCastingMode.Off;slot.glowRenderer.receiveShadows=false;
            for(int i=0;i<6;i++)
            {
                var go=new GameObject(i==0?"Contact expansion ring":i<3?"Contact broken bright arc":"Contact soft arc bloom");go.transform.SetParent(root,false);go.layer=5;
                var line=go.AddComponent<LineRenderer>();line.sharedMaterial=sparkMaterial;line.useWorldSpace=false;
                line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.numCapVertices=3;line.numCornerVertices=2;
                line.widthCurve=AnimationCurve.Linear(0,1,1,1);slot.arcs[i]=line;
                int arc=i%3;bool full=arc==0;int segments=full?64:28;line.positionCount=segments+1;
                float start=full?0:arc==1?18:203,end=full?360:start+112;
                float radius=full?.132f:arc==1?.143f:.149f;
                for(int j=0;j<=segments;j++)
                {
                    float a=Mathf.Lerp(start,end,j/(float)segments)*Mathf.Deg2Rad;
                    line.SetPosition(j,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.115f-(i<3?.002f:0)));
                }
            }
            for(int i=0;i<Shards;i++)
            {
                var go=new GameObject("Short contact petal "+i);go.transform.SetParent(root,false);go.layer=5;
                go.AddComponent<MeshFilter>().sharedMesh=petal;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=sparkMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                slot.petals[i]=go.transform;slot.petalRenderers[i]=renderer;
                float a=(i+.21f*Mathf.Sin(i*5.8f))*2*Mathf.PI/Shards;
                slot.directions[i]=new Vector3(Mathf.Cos(a),Mathf.Sin(a),-.22f-.03f*(i%3));
            }
            root.gameObject.SetActive(false);return slot;
        }

        void Update()
        {
            if(!built)return;
            foreach(var slot in slots)
            {
                if(!slot.active)continue;
                slot.age+=Time.deltaTime;
                if(slot.age>=slot.life){slot.active=false;slot.root.gameObject.SetActive(false);continue;}
                Apply(slot);
            }
        }

        void Apply(Slot slot)
        {
            float t=Mathf.Clamp01(slot.age/slot.life),fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1,t));
            if(slot.error)fade*=.60f+.40f*Mathf.Pow(Mathf.Cos(t*Mathf.PI*2),2);
            float compression=Mathf.Sin(Mathf.Clamp01(t/.52f)*Mathf.PI);
            slot.shell.gameObject.SetActive(t<.60f);
            slot.shell.localPosition=new Vector3(slot.leftHand?.080f:-.080f,.025f,.005f);
            // Retain a genuinely round 140mm shell: only 5.5% depth compression,
            // with small lateral give. The logical ball and hit radius are untouched.
            slot.shell.localScale=new Vector3(.140f*(1+compression*.018f),.140f*(1-compression*.009f),.140f*(1-compression*.055f));
            var shellColor=slot.color;shellColor.a=Mathf.Clamp01((.60f-t)/.22f)*.92f;Tint(slot.shellRenderer,shellColor);
            slot.glow.localPosition=new Vector3(.025f,.015f,-.125f);
            slot.glow.localScale=Vector3.one*(.19f+.035f*t);
            var glowColor=Color.Lerp(slot.ringColor,new Color(1,.94f,.83f),.36f);glowColor.a=fade*(slot.error?.65f:.78f);
            Tint(slot.glowRenderer,glowColor);
            for(int i=0;i<6;i++)
            {
                // The annulus grows outside the glove silhouette, with a hard maximum
                // extent below the approved HUD. All contact art still uses depth testing.
                float expansion=(1+.11f*(1-Mathf.Pow(1-t,3)))*(slot.gold?1.12f:1);
                slot.arcs[i].transform.localScale=Vector3.one*expansion;
                slot.arcs[i].transform.localPosition=Vector3.up*slot.verticalOffset;
                var color=i<3?Color.Lerp(slot.ringColor,Color.white,i==0?.63f:.38f):slot.ringColor;
                color.a=fade*(i<3?1f:.34f);
                slot.arcs[i].startColor=slot.arcs[i].endColor=color;
                slot.arcs[i].widthMultiplier=(i<3?.008f:.019f)*(1-t*.35f);
            }
            for(int i=0;i<Shards;i++)
            {
                bool visible=!slot.error||i<20;slot.petals[i].gameObject.SetActive(visible);if(!visible)continue;
                float distance=.100f+(i%5)*.016f+.020f*(1-Mathf.Pow(1-t,2));
                var position=slot.directions[i]*distance;
                position.y=Mathf.Clamp(position.y,-.138f,.138f);
                slot.petals[i].localPosition=position+new Vector3(0,slot.verticalOffset,-.105f);
                float angle=Mathf.Atan2(slot.directions[i].y,slot.directions[i].x)*Mathf.Rad2Deg-90;
                slot.petals[i].localRotation=Quaternion.Euler((i%3-1)*12,(i%4-1)*10,angle+(i%2==0?1:-1)*t*35);
                slot.petals[i].localScale=new Vector3(.72f+(i%3)*.20f,.85f+(i%4)*.20f,1)*(1-t*.55f);
                var color=i%6==0?new Color(1,.95f,.87f):Color.Lerp(slot.ringColor,Color.white,.38f);
                color.r*=1.4f;color.g*=1.4f;color.b*=1.4f;color.a=fade;Tint(slot.petalRenderers[i],color);
            }
        }

        void Tint(Renderer renderer,Color color){block.Clear();block.SetColor("_Color",color);renderer.SetPropertyBlock(block);}
        public void Clear(){if(!built)return;foreach(var slot in slots){slot.active=false;slot.root.gameObject.SetActive(false);}}
        void OnDisable(){Clear();}
        void OnDestroy()
        {
            foreach(var slot in slots)if(slot!=null&&slot.root)Destroy(slot.root.gameObject);
            if(sparkMaterial)Destroy(sparkMaterial);if(glowMaterial)Destroy(glowMaterial);if(shellMaterial)Destroy(shellMaterial);
            if(glowTexture)Destroy(glowTexture);if(petal)Destroy(petal);
        }
        static Texture2D GlowTexture()
        {
            const int size=96;var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float r=new Vector2((x+.5f)/size*2-1,(y+.5f)/size*2-1).magnitude;
                float alpha=Mathf.Exp(-r*r*9)*Mathf.SmoothStep(1,0,r);
                pixels[y*size+x]=new Color(1,1,1,alpha);
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Compact contact halo",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }
        static Mesh PetalMesh()
        {
            var mesh=new Mesh{name="Contact petal shared mesh"};
            mesh.vertices=new[]{new Vector3(0,-.010f,0),new Vector3(.0038f,-.001f,0),new Vector3(0,.010f,0),new Vector3(-.0038f,-.001f,0)};
            mesh.uv=new[]{new Vector2(.5f,0),new Vector2(1,.5f),new Vector2(.5f,1),new Vector2(0,.5f)};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
