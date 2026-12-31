using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>World-space art; target anchors and all gameplay remain owned by the session.</summary>
    public sealed class LakePresentation : MonoBehaviour
    {
        public Action<int> ButtonPressed;
        public static readonly Color Ivory=new Color(.97f,.95f,.88f);
        public static readonly Color Gold=new Color(1f,.76f,.36f);
        public static readonly Color Red=new Color(1f,.12f,.18f);
        public static readonly Color Blue=new Color(.12f,.39f,1f);
        public static readonly Color Green=new Color(.16f,.9f,.31f);
        Font font;
        readonly List<Material> materials=new List<Material>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<GameObject,TargetArt> targets=new Dictionary<GameObject,TargetArt>();
        readonly List<Effect> effects=new List<Effect>();
        readonly GameObject[] buttons=new GameObject[3];
        readonly Renderer[] buttonSurfaces=new Renderer[3];
        readonly TextMesh[] buttonLabels=new TextMesh[3];
        readonly List<Material> textMaterials=new List<Material>();
        readonly int[] touching={-1,-1};
        readonly float[] lastTouch={-10,-10};
        readonly float[] buttonPressedUntil={-10,-10,-10};
        TextMesh titleText,statusText,scoreText,comboText,progressText,noticeText,centerText;
        public int HoveredButton { get { return hover; } }
        public Vector3 ButtonCenterWorld(int index) { Build(); return buttons[Mathf.Clamp(index,0,buttons.Length-1)].transform.position; }
        GameObject centerBacking,noticeBacking;
        Material ballMaterial,lineMaterial,darkMaterial,ivoryMaterial,goldMaterial,haloMaterial;
        MaterialPropertyBlock block;
        Texture2D haloTexture;
        bool built;int hover=-1;
        int lastActivationFrame=-1;
        const int EffectLimit=6;
        long effectSequence;
        LakeContactArt contactArt;
        LakeEdgeFeedback edgeFeedback;
        void Awake(){contactArt=gameObject.AddComponent<LakeContactArt>();contactArt.Build();}
        public int PooledEffectCount { get { return effects.Count+(contactArt?contactArt.PooledCount:0); } }
        public int ActiveEffectCount { get { int count=contactArt?contactArt.ActiveCount:0;foreach(var effect in effects)if(effect.active)count++;return count; } }
        sealed class TargetArt
        {
            public BallKind kind;public Transform visual;public Renderer ball,halo;
            public LakeTargetBirthVisual birth;
            public LineRenderer timer;public Color color;public TextMesh label;public GameObject cross;
            public float size=.72f,phase;public bool wasPreview=true;
        }
        sealed class Effect
        {
            public GameObject root,art;public LineRenderer[] rings;
            public Transform[] flecks;public Renderer[] renderers;public Vector3[] directions;
            public Color color;public float age,life;public bool error,active,numberMode;public long sequence;public TextMesh number;public TextMesh[] numberOutline;public Transform flash;
        }
        public void Build()
        {
            if(built)return;built=true;block=new MaterialPropertyBlock();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},80);
            Font.textureRebuilt+=FontRebuilt;
            var overlay=Shader.Find("FujiBoxing/PanelOverlay");
            if(overlay){font.material.shader=overlay;font.material.color=Color.white;font.material.SetFloat("_AlphaOnly",1);}
            darkMaterial=PanelMaterial("Layered smoked slate",new Color(.068f,.105f,.16f,.70f),true);
            ivoryMaterial=MakeMaterial("Ivory leather",Ivory);
            goldMaterial=MakeMaterial("Champagne metal",new Color(.81f,.59f,.27f));
            lineMaterial=MakeMaterial("Luminous fine line",Color.white,true);
            if(overlay)lineMaterial.shader=overlay;
            var shader=Shader.Find("FujiBoxing/EnergySphere");
            ballMaterial=shader?new Material(shader){name="Energy sphere"}:MakeMaterial("Energy sphere fallback",Color.white);
            if(shader)materials.Add(ballMaterial);
            // The reference's glass is a wide, lightly tinted window with the title inset into its top edge.
            var glass=PanelMaterial("Blue optical glass",new Color(.27f,.42f,.61f,.105f),false);glass.renderQueue=2990;
            var pane=Rounded("Glass panel",transform,new Vector3(0,.04f,.065f),1.90f,.86f,.045f,glass);
            var paneMesh=pane.GetComponent<MeshFilter>().sharedMesh;
            var glassColors=new Color[paneMesh.vertexCount];for(int i=0;i<glassColors.Length;i++)glassColors[i]=new Color(1,1,1,i==0?.35f:1f);paneMesh.colors=glassColors;
            PanelBorder("Outer warm edge",new Vector3(0,.04f,.047f),1.90f,.86f,.045f,.269f,.0016f,new Color(1f,.82f,.55f,.95f));
            PanelBorder("Inner pearl edge",new Vector3(0,.04f,.041f),1.882f,.842f,.039f,.278f,.0009f,new Color(.80f,.91f,1f,.78f));
            PanelBorder("Edge bloom",new Vector3(0,.04f,.052f),1.902f,.862f,.047f,.267f,.008f,new Color(1f,.74f,.38f,.13f));
            PanelBorder("Broad glass aureole",new Vector3(0,.04f,.055f),1.903f,.863f,.047f,.267f,.019f,new Color(.69f,.84f,1f,.045f));
            var nameplatePoints=SoftCorners(HexPoints(.56f,.102f,.037f),.004f);
            Polygon("Inset hexagonal nameplate",transform,new Vector3(0,.455f,-.010f),nameplatePoints,darkMaterial);
            PolygonOutline("Nameplate glow",transform,new Vector3(0,.455f,-.012f),nameplatePoints,.007f,new Color(1f,.75f,.37f,.14f));
            PolygonOutline("Nameplate rim",transform,new Vector3(0,.455f,-.015f),nameplatePoints,.0019f,Gold);
            titleText=Label("Title","湖畔初练",transform,new Vector3(0,.461f,-.025f),.058f,Ivory,TextAnchor.MiddleCenter);titleText.fontStyle=FontStyle.Bold;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Polyline("Title flourish",transform,.0011f,Ivory,new[]{new Vector3(side*.235f,.451f,-.025f),new Vector3(side*.210f,.451f,-.025f),new Vector3(side*.205f,.459f,-.025f)});
                Polyline("Upper glass corner etching",transform,.0008f,new Color(.88f,.95f,1,.50f),new[]{new Vector3(side*.885f,.418f,.035f),new Vector3(side*.885f,.444f,.035f),new Vector3(side*.828f,.444f,.035f)});
                Polyline("Lower glass corner etching",transform,.0008f,new Color(.88f,.95f,1,.34f),new[]{new Vector3(side*.885f,-.337f,.035f),new Vector3(side*.885f,-.365f,.035f),new Vector3(side*.828f,-.365f,.035f)});
            }
            Plate("Score plate",new Vector3(-.65f,.385f,.018f),.34f,.075f);
            Plate("Combo plate",new Vector3(.43f,.385f,.018f),.25f,.075f);
            Plate("Time plate",new Vector3(.715f,.385f,.018f),.315f,.075f);
            Label("Score caption","得分",transform,new Vector3(-.772f,.393f,-.019f),.0295f,Ivory,TextAnchor.MiddleLeft);
            scoreText=Label("Score value","0",transform,new Vector3(-.651f,.391f,-.019f),.042f,Gold,TextAnchor.MiddleLeft);scoreText.fontStyle=FontStyle.Bold;
            Label("Combo caption","连击",transform,new Vector3(.336f,.393f,-.019f),.029f,Ivory,TextAnchor.MiddleLeft);
            comboText=Label("Combo value","0",transform,new Vector3(.446f,.391f,-.019f),.0415f,Gold,TextAnchor.MiddleLeft);comboText.fontStyle=FontStyle.Bold;
            Label("Time caption","剩余时间",transform,new Vector3(.579f,.393f,-.019f),.021f,Ivory,TextAnchor.MiddleLeft);
            progressText=Label("Time value","01:00",transform,new Vector3(.704f,.391f,-.019f),.037f,Gold,TextAnchor.MiddleLeft);progressText.fontStyle=FontStyle.Bold;
            statusText=Label("Status","",transform,new Vector3(-.04f,.385f,-.019f),.0175f,new Color(.95f,.96f,1,.86f),TextAnchor.MiddleCenter);
            // Keep the rule visible during an impact instead of replacing it with a score notification.
            var rulePoints=SoftCorners(SlantPoints(.56f,.065f,.013f),.005f);
            Polygon("Rule ribbon",transform,new Vector3(0,-.337f,.015f),rulePoints,darkMaterial);
            PolygonOutline("Rule ribbon fine edge",transform,new Vector3(0,-.337f,.011f),rulePoints,.0010f,new Color(.85f,.93f,1,.62f));
            Polyline("Rule ribbon gold left",transform,.0024f,Gold,new[]{new Vector3(-.292f,-.366f,.005f),new Vector3(-.268f,-.308f,.005f)});
            Polyline("Rule ribbon gold right",transform,.0024f,Gold,new[]{new Vector3(.268f,-.366f,.005f),new Vector3(.292f,-.308f,.005f)});
            Label("Persistent hit rule","红蓝可击打",transform,new Vector3(-.018f,-.323f,-.029f),.031f,Ivory,TextAnchor.MiddleRight);
            Label("Persistent avoid rule","绿色勿碰",transform,new Vector3(.018f,-.323f,-.029f),.031f,new Color(.32f,1f,.42f),TextAnchor.MiddleLeft);
            noticeBacking=Beveled("Notice readability backing",transform,new Vector3(0,.310f,-.015f),1.02f,.047f,.012f,darkMaterial);
            noticeText=Label("Notice","",transform,new Vector3(0,.316f,-.029f),.020f,Ivory,TextAnchor.MiddleCenter);
            centerBacking=Rounded("Menu glass",transform,new Vector3(0,.075f,.012f),1.34f,.40f,.035f,darkMaterial);
            RoundedOutline("Menu edge",centerBacking.transform,new Vector3(0,0,-.006f),1.34f,.40f,.035f,.0012f,new Color(.8f,.88f,1f,.35f));
            centerText=Label("Center","",transform,new Vector3(0,.075f,-.035f),.035f,Ivory,TextAnchor.MiddleCenter);centerText.lineSpacing=1.38f;
            for(int i=0;i<3;i++)
            {
                buttons[i]=new GameObject("World button "+i);buttons[i].transform.SetParent(transform,false);buttons[i].layer=transform.gameObject.layer;
                buttons[i].transform.localPosition=new Vector3((i-1)*.46f,-.52f,-.025f);
                buttonSurfaces[i]=Beveled("Button face",buttons[i].transform,Vector3.zero,.414f,.125f,.020f,darkMaterial).GetComponent<Renderer>();
                BevelOutline("Button trim",buttons[i].transform,new Vector3(0,0,-.006f),.414f,.125f,.020f,.0014f,new Color(.98f,.79f,.47f,.75f));
                buttonLabels[i]=Label("Button label",new[]{"开始训练","校准面板","触觉设置"}[i],buttons[i].transform,new Vector3(0,0,-.022f),.028f,Ivory,TextAnchor.MiddleCenter);
            }
            // Only the HUD is kept readable through foreground branches. Targets and punch VFX retain scene depth.
            lineMaterial=MakeMaterial("Depth tested effect line",Color.white,true);
            haloTexture=RadialTexture();haloMaterial=MakeMaterial("Sphere atmosphere",Color.white,true);haloMaterial.mainTexture=haloTexture;
            for(int i=0;i<EffectLimit;i++)CreateEffectSlot();
        }
        void Plate(string name,Vector3 p,float w,float h)
        {
            var mat=PanelMaterial(name+" layered slate",new Color(.13f,.18f,.26f,.57f),true);
            var points=SoftCorners(SlantPoints(w,h,.014f),.007f);
            Polygon(name,transform,p,points,mat);
            PolygonOutline(name+" edge",transform,p+Vector3.back*.004f,points,.001f,new Color(.80f,.90f,1,.52f));
            Polyline(name+" upper highlight",transform,.001f,new Color(.86f,.94f,1,.42f),new[]{p+new Vector3(-w*.44f,h*.5f,-.005f),p+new Vector3(w*.45f,h*.5f,-.005f)});
        }
        public void Display(string title,string status,string score,string progress,string notice,string primary,string secondary,string tertiary)
        {
            Build();SetText(titleText,title);SetText(statusText,status);
            var match=Regex.Match(score??"",@"得分\s*(\d+)\s*连击\s*(\d+)");
            SetText(scoreText,match.Success?match.Groups[1].Value:"0");
            SetText(comboText,match.Success?match.Groups[2].Value:"0");
            var time=Regex.Match(progress??"",@"剩余\s*(\d+)秒");
            if(time.Success){int seconds=int.Parse(time.Groups[1].Value);SetText(progressText,(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"));}
            else SetText(progressText,progress);
            bool defaultRule=!string.IsNullOrEmpty(notice)&&(notice.Contains("红蓝")&&notice.Contains("绿"));
            TextTint(noticeText,!string.IsNullOrEmpty(notice)&&notice.Contains("误触")?new Color(1,.70f,.22f):Ivory);
            SetText(noticeText,defaultRule||(!string.IsNullOrEmpty(notice)&&notice.StartsWith("命中"))?"":notice);noticeBacking.SetActive(!string.IsNullOrEmpty(noticeText.text));SetText(buttonLabels[0],primary);SetText(buttonLabels[1],secondary);SetText(buttonLabels[2],tertiary);
        }
        static void SetText(TextMesh m,string value){value=value??"";if(m.text!=value)m.text=value;}
        public void ShowButtons(bool a,bool b,bool c)
        {
            Build();buttons[0].SetActive(a);buttons[1].SetActive(b);buttons[2].SetActive(c);
            if(!a&&!b&&!c){touching[0]=touching[1]=-1;hover=-1;}
        }
        public void SetCenterText(string text)
        {
            Build();SetText(centerText,text);bool visible=!string.IsNullOrEmpty(text);centerText.gameObject.SetActive(visible);centerBacking.SetActive(visible);
        }
        public bool RaycastButton(Ray ray,out int index,out Vector3 worldPoint)
        {
            Build();index=-1;worldPoint=Vector3.zero;
            Vector3 origin=transform.InverseTransformPoint(ray.origin),direction=transform.InverseTransformVector(ray.direction);
            if(Mathf.Abs(direction.z)<.00001f)return false;
            float distance=(-.035f-origin.z)/direction.z;if(distance<=0)return false;
            Vector3 point=origin+direction*distance;index=ButtonAt(point,false);
            if(index<0)return false;worldPoint=transform.TransformPoint(point);return true;
        }
        public void FocusButton(int index)
        {Build();SetHover(index>=0&&index<buttons.Length&&buttons[index].activeSelf?index:-1);}
        public void FlashButton(int index)
        {Build();if(index<0||index>=buttons.Length)return;buttonPressedUntil[index]=Time.unscaledTime+.15f;ApplyButtonVisual(index);}
        public bool TryRay(Ray ray,bool click)
        {
            int index;Vector3 point;bool hit=RaycastButton(ray,out index,out point);FocusButton(index);
            if(click&&hit)ActivateButton(index);return hit;
        }
        public bool TouchButton(Vector3 worldPoint,bool left,float now)
        {
            Build();int hand=left?0:1,index=ButtonAt(transform.InverseTransformPoint(worldPoint),true);bool entered=index>=0&&touching[hand]!=index;touching[hand]=index;
            if(entered&&now-lastTouch[hand]>=.45f){lastTouch[hand]=now;return ActivateButton(index);}return false;
        }
        bool ActivateButton(int index)
        {
            if(index<0||index>=buttons.Length||!buttons[index].activeSelf||lastActivationFrame==Time.frameCount)return false;
            lastActivationFrame=Time.frameCount;FlashButton(index);ButtonPressed?.Invoke(index);return true;
        }
        int ButtonAt(Vector3 p,bool requireDepth)
        {
            if(Mathf.Abs(p.y+.52f)>.075f||(requireDepth&&Mathf.Abs(p.z+.035f)>.08f))return -1;
            for(int i=0;i<3;i++)if(buttons[i].activeSelf&&Mathf.Abs(p.x-(i-1)*.46f)<=.214f)return i;return -1;
        }
        void SetHover(int index)
        {
            if(index==hover)return;hover=index;for(int i=0;i<buttons.Length;i++)ApplyButtonVisual(i);
        }
        void ApplyButtonVisual(int index)
        {
            if(!buttonSurfaces[index]||!buttonLabels[index])return;
            bool focused=index==hover;float press=Mathf.Clamp01((buttonPressedUntil[index]-Time.unscaledTime)/.15f);
            Color tint=focused?new Color(.13f,.23f,.31f,.88f):new Color(.025f,.045f,.070f,.66f);
            SetColor(buttonSurfaces[index],Color.Lerp(tint,new Color(.37f,.27f,.13f,.94f),press));
            TextTint(buttonLabels[index],focused||press>0?Gold:Ivory);
            buttonSurfaces[index].transform.localPosition=Vector3.forward*(press*.004f);
            buttonLabels[index].transform.localPosition=new Vector3(0,0,-.022f+press*.004f);
        }
        public GameObject CreateTarget(BallKind kind,int id)
        {
            Build();Color color=ColorFor(kind);var root=new GameObject("Target "+id+" "+kind);root.transform.SetParent(transform,false);root.layer=transform.gameObject.layer;
            var visual=new GameObject("Animated energy shell").transform;visual.SetParent(root.transform,false);visual.gameObject.layer=root.layer;
            var sphere=Shape("Ball",PrimitiveType.Sphere,visual,Vector3.zero,Vector3.one*(kind==BallKind.Green?.16f:.14f),ballMaterial).GetComponent<Renderer>();SetColor(sphere,color);
            var halo=Shape("Soft energy halo",PrimitiveType.Quad,visual,new Vector3(0,0,.022f),Vector3.one*.21f,haloMaterial).GetComponent<Renderer>();SetColor(halo,new Color(color.r,color.g,color.b,.20f));
            var timer=Ring("Lifetime ring",visual,.082f,-.04f,.0010f,new Color(color.r,color.g,color.b,.25f));
            var mark=Label("Rule mark",kind==BallKind.Green?"":"打",visual,new Vector3(0,-.046f,-.102f),.017f,new Color(1,1,1,.83f),TextAnchor.MiddleCenter);
            var cross=new GameObject("Forbidden mark");cross.transform.SetParent(visual,false);cross.layer=visual.gameObject.layer;
            Polyline("Forbidden diagonal 1",cross.transform,.013f,Ivory,new[]{new Vector3(-.038f,-.038f,0),new Vector3(.038f,.038f,0)});
            Polyline("Forbidden diagonal 2",cross.transform,.013f,Ivory,new[]{new Vector3(-.038f,.038f,0),new Vector3(.038f,-.038f,0)});
            cross.SetActive(kind==BallKind.Green);
            var birth=root.AddComponent<LakeTargetBirthVisual>();visual.localScale=Vector3.one*birth.ScaleFactor;
            targets[root]=new TargetArt{kind=kind,visual=visual,ball=sphere,halo=halo,timer=timer,color=color,label=mark,cross=cross,birth=birth,phase=id*1.67f};return root;
        }
        static Color ColorFor(BallKind kind){return kind==BallKind.Red?Red:kind==BallKind.Blue?Blue:Green;}
        public void RecolorTarget(GameObject target,BallKind kind)
        {
            TargetArt art;if(!target||!targets.TryGetValue(target,out art))return;art.kind=kind;art.color=ColorFor(kind);art.size=.72f;art.wasPreview=true;
            art.birth.Begin();art.visual.localScale=Vector3.one*art.birth.ScaleFactor;
            art.ball.transform.localScale=Vector3.one*(kind==BallKind.Green?.16f:.14f);SetColor(art.ball,art.color);SetText(art.label,"");art.label.color=Ivory;art.cross.SetActive(kind==BallKind.Green);art.timer.startColor=art.timer.endColor=art.color;
        }
        public void TargetProgress(GameObject target,float normalized,bool preview,bool touched,float visualDelta=-1)
        {
            TargetArt art;if(!target||!targets.TryGetValue(target,out art))return;
            art.birth.Advance(visualDelta<0?Time.deltaTime:visualDelta);
            // Visual breathing never displaces the stable gameplay anchor.
            float breath=preview?1f:1f+.012f*Mathf.Sin(Time.time*2.2f+art.phase);
            art.visual.localScale=Vector3.one*art.birth.ScaleFactor*breath;art.visual.localPosition=Vector3.up*(Mathf.Sin(Time.time*1.5f+art.phase)*.0015f);
            Color color=touched?new Color(.16f,.28f,.19f):art.color;if(preview)color*=.48f;color.a=1;SetColor(art.ball,color);
            SetColor(art.halo,new Color(color.r,color.g,color.b,(preview?.10f:touched?.07f:.30f)+art.birth.HaloAlpha));
            art.halo.transform.localScale=Vector3.one*(.21f*art.birth.HaloScaleFactor);
            art.label.color=new Color(1,1,1,preview?.35f:.85f);SetText(art.label,"");
            art.cross.SetActive(art.kind==BallKind.Green);
            var camera=Camera.main;
            if(art.kind==BallKind.Green&&camera)
            {
                Vector3 direction=(art.visual.position-camera.transform.position).normalized;
                art.cross.transform.SetPositionAndRotation(art.visual.position-direction*.083f,Quaternion.LookRotation(direction,camera.transform.up));
            }
            int segments=64;float f=Mathf.Clamp01(normalized);art.timer.positionCount=segments+1;
            for(int i=0;i<=segments;i++){float a=(90f-360f*f*i/segments)*Mathf.Deg2Rad;art.timer.SetPosition(i,new Vector3(Mathf.Cos(a)*.082f,Mathf.Sin(a)*.082f,-.04f));}
            art.timer.startColor=art.timer.endColor=touched?new Color(1,.75f,.3f,.30f):new Color(art.color.r,art.color.g,art.color.b,.18f);
        }
        public GameObject CreateGlove(bool left)
        {
            Build();return LakeGloveArt.Create(left);
        }
        Effect CreateEffectSlot()
        {
            var root=new GameObject("Pooled impact "+effects.Count);root.transform.SetParent(transform,false);root.layer=gameObject.layer;
            var art=new GameObject("Impact art");art.transform.SetParent(root.transform,false);art.layer=gameObject.layer;
            var effect=new Effect{root=root,art=art,rings=new LineRenderer[4],life=.48f};
            effect.rings[0]=Ring("Impact white core",art.transform,.085f,-.07f,.0045f,new Color(1,.94f,.84f,.95f));
            effect.rings[1]=Ring("Impact energy wave",art.transform,.11f,-.06f,.0028f,Red);
            effect.rings[2]=Arc("Accent arc A",art.transform,.135f,-.058f,.0045f,Red,12,113);
            effect.rings[3]=Arc("Accent arc B",art.transform,.135f,-.058f,.003f,Red,195,278);
            var flash=Shape("Compressed energy flash",PrimitiveType.Sphere,art.transform,new Vector3(0,0,.035f),new Vector3(.12f,.12f,.018f),ballMaterial);effect.flash=flash.transform;
            const int count=20;effect.flecks=new Transform[count];effect.directions=new Vector3[count];effect.renderers=new Renderer[count];
            for(int i=0;i<count;i++)
            {
                float angle=2*Mathf.PI*(i+.26f*Mathf.Sin(i*4.7f))/count;effect.directions[i]=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),-.20f-.05f*(i%3));
                var shard=new GameObject("Petal spark");shard.transform.SetParent(art.transform,false);shard.layer=gameObject.layer;
                var mesh=PetalMesh(.0045f+(i%3)*.001f,.014f+(i%4)*.003f);shard.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=shard.AddComponent<MeshRenderer>();renderer.sharedMaterial=lineMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                effect.flecks[i]=shard.transform;effect.renderers[i]=renderer;
            }
            effect.number=Label("Floating score","",root.transform,Vector3.zero,.043f,Ivory,TextAnchor.MiddleCenter);
            effect.number.fontStyle=FontStyle.Bold;effect.number.GetComponent<Renderer>().sortingOrder=32;
            effect.numberOutline=new TextMesh[8];
            for(int i=0;i<effect.numberOutline.Length;i++)
            {
                float angle=i*Mathf.PI/4;
                var stroke=Label("Floating score outline","",effect.number.transform,new Vector3(Mathf.Cos(angle)*.0015f,Mathf.Sin(angle)*.0015f,.0004f),.043f,new Color(.025f,.04f,.07f,.95f),TextAnchor.MiddleCenter);
                stroke.fontStyle=FontStyle.Bold;var renderer=stroke.GetComponent<Renderer>();renderer.sortingOrder=31;renderer.sharedMaterial.SetFloat("_ZTest",8);
                effect.numberOutline[i]=stroke;
            }
            root.SetActive(false);effects.Add(effect);return effect;
        }
        Effect AcquireEffect(bool numberMode)
        {
            Build();Effect chosen=null;
            foreach(var candidate in effects)if(!candidate.active){chosen=candidate;break;}
            if(chosen==null)
            {
                chosen=effects[0];foreach(var candidate in effects)if(candidate.sequence<chosen.sequence)chosen=candidate;
            }
            chosen.active=true;chosen.numberMode=numberMode;chosen.sequence=++effectSequence;chosen.age=0;
            chosen.root.transform.localScale=Vector3.one;chosen.root.SetActive(true);
            chosen.art.SetActive(!numberMode);chosen.art.transform.localScale=Vector3.one;
            chosen.number.gameObject.SetActive(numberMode);return chosen;
        }
        public void Burst(Vector3 worldPosition,Color color,bool error,int combo=0,bool leftHand=true)
        {
            Build();contactArt.Play(worldPosition,transform.rotation,color,error,combo,leftHand);
            var camera=Camera.main;
            if(!edgeFeedback&&camera)edgeFeedback=camera.GetComponent<LakeEdgeFeedback>()??camera.gameObject.AddComponent<LakeEdgeFeedback>();
            if(edgeFeedback)edgeFeedback.Contact(error,combo);
        }
        public void ImpactNumber(Vector3 position,string text,Color color)
        {
            var effect=AcquireEffect(true);var local=transform.InverseTransformPoint(position);local.y=Mathf.Min(local.y+.055f,.235f);local.z-=.02f;effect.root.transform.position=transform.TransformPoint(local);
            effect.color=Color.Lerp(color,Ivory,.85f);effect.life=.78f;TextTint(effect.number,effect.color);SetText(effect.number,text);
            foreach(var stroke in effect.numberOutline){SetText(stroke,text);TextTint(stroke,new Color(.025f,.04f,.07f,.95f));}
        }
        public void ClearEffects(){if(contactArt)contactArt.Clear();if(edgeFeedback)edgeFeedback.Clear();foreach(var e in effects){e.active=false;e.age=0;if(e.root)e.root.SetActive(false);}}
        public void ClearTargets(){foreach(var pair in targets)if(pair.Key)Discard(pair.Key);targets.Clear();}
        void Update()
        {
            if(built)for(int i=0;i<buttons.Length;i++)ApplyButtonVisual(i);
            foreach(var e in effects)
            {
                if(!e.active)continue;e.age+=Time.deltaTime;float t=Mathf.Clamp01(e.age/e.life);
                if(!e.root||t>=1){e.active=false;if(e.root)e.root.SetActive(false);continue;}
                if(e.numberMode)
                {
                    e.root.transform.position+=transform.up*(Time.deltaTime*.05f);
                    float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,1,t));var c=e.color;c.a=alpha;TextTint(e.number,c);
                    foreach(var stroke in e.numberOutline)TextTint(stroke,new Color(.025f,.04f,.07f,.95f*alpha));continue;
                }
                float expansion=1f+.95f*(1-Mathf.Pow(1-t,3));e.art.transform.localScale=Vector3.one*expansion;
                for(int r=0;r<e.rings.Length;r++){Color c=r==0?new Color(1.8f,1.5f,1.15f):e.color*1.45f;c.a=(1-t)*(r==0?.9f:.85f);e.rings[r].startColor=e.rings[r].endColor=c;e.rings[r].widthMultiplier=1-t*.65f;}
                if(e.flash)e.flash.gameObject.SetActive(t<.22f);
                for(int j=0;j<e.flecks.Length;j++)
                {
                    e.flecks[j].localPosition=e.directions[j]*(.07f+.12f*t);e.flecks[j].localScale=Vector3.one*(.58f*(1-t*.82f));e.flecks[j].Rotate(0,0,Time.deltaTime*(j%2==0?120:-120));
                    Color c=j%4==0?new Color(1,.92f,.83f):e.color;c.a=(1-t)*(1-t);SetColor(e.renderers[j],c);
                }
            }
        }
        Material MakeMaterial(string label,Color color,bool transparent=false)
        {
            var shader=Shader.Find(transparent?"Sprites/Default":"Standard");if(!shader)shader=Shader.Find("Unlit/Color");
            var m=new Material(shader){name=label,color=color};if(!transparent){m.SetFloat("_Glossiness",.67f);m.SetFloat("_Metallic",.12f);}materials.Add(m);return m;
        }
        Material PanelMaterial(string label,Color tint,bool plate)
        {
            var shader=Shader.Find("FujiBoxing/PanelGlass");
            if(!shader)return MakeMaterial(label,tint,true);
            var material=new Material(shader){name=label,color=tint};material.SetFloat("_Plate",plate?1:0);
            material.SetColor("_EdgeColor",plate?new Color(.70f,.84f,1,.10f):new Color(.75f,.88f,1,.14f));
            materials.Add(material);return material;
        }
        GameObject Shape(string label,PrimitiveType type,Transform parent,Vector3 p,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=label;go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;go.transform.localPosition=p;go.transform.localScale=size;
            var collider=go.GetComponent<Collider>();if(collider)Discard(collider);var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return go;
        }
        TextMesh Label(string label,string text,Transform parent,Vector3 p,float height,Color color,TextAnchor anchor)
        {
            var go=new GameObject(label);go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;go.transform.localPosition=p;
            var mesh=go.AddComponent<TextMesh>();mesh.font=font;mesh.fontSize=80;mesh.characterSize=height*10/80;mesh.text=text;mesh.anchor=anchor;
            mesh.alignment=anchor==TextAnchor.MiddleLeft?TextAlignment.Left:anchor==TextAnchor.MiddleRight?TextAlignment.Right:TextAlignment.Center;mesh.color=Color.white;mesh.richText=true;
            var textShader=Shader.Find("FujiBoxing/PanelText");
            var ink=new Material(font.material){name=label+" independent ink",color=color};if(textShader)ink.shader=textShader;
            ink.SetColor("_Color",color);ink.SetFloat("_ZTest",label=="Floating score"?8:4);ink.mainTexture=font.material.mainTexture;materials.Add(ink);textMaterials.Add(ink);
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=ink;r.sortingOrder=30;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return mesh;
        }
        void TextTint(TextMesh text,Color color){text.color=Color.white;SetColor(text.GetComponent<Renderer>(),color);}
        void FontRebuilt(Font rebuilt)
        {
            if(rebuilt!=font||!font)return;
            var atlas=font.material.mainTexture;foreach(var material in textMaterials)if(material)material.mainTexture=atlas;
        }
        LineRenderer Line(string label,Transform parent,float width,Color color)
        {
            var go=new GameObject(label);go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;var l=go.AddComponent<LineRenderer>();l.sharedMaterial=lineMaterial;l.useWorldSpace=false;l.startWidth=l.endWidth=width;l.startColor=l.endColor=color;l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;l.numCornerVertices=2;l.numCapVertices=2;l.sortingOrder=8;return l;
        }
        LineRenderer Polyline(string name,Transform parent,float width,Color color,Vector3[] points){var line=Line(name,parent,width,color);line.positionCount=points.Length;line.SetPositions(points);return line;}
        LineRenderer Ring(string name,Transform parent,float radius,float z,float width,Color c){return Arc(name,parent,radius,z,width,c,0,360);}
        LineRenderer Arc(string name,Transform parent,float radius,float z,float width,Color c,float start,float end)
        {
            var line=Line(name,parent,width,c);int n=Mathf.Max(12,Mathf.RoundToInt((end-start)/5));line.positionCount=n+1;
            for(int i=0;i<=n;i++){float a=Mathf.Lerp(start,end,(float)i/n)*Mathf.Deg2Rad;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,z));}return line;
        }
        void PanelBorder(string name,Vector3 position,float width,float height,float radius,float titleGap,float lineWidth,Color color)
        {
            var root=new GameObject(name);root.transform.SetParent(transform,false);root.layer=gameObject.layer;root.transform.localPosition=position;
            var path=new List<Vector3>{new Vector3(titleGap,height/2,0)};
            path.AddRange(RoundedPoints(width,height,radius));path.Add(new Vector3(-titleGap,height/2,0));
            Polyline("Continuous glass edge",root.transform,lineWidth,color,path.ToArray());
        }
        void PolygonOutline(string name,Transform parent,Vector3 position,Vector3[] points,float width,Color color)
        {
            var root=new GameObject(name);root.transform.SetParent(parent,false);root.layer=parent.gameObject.layer;root.transform.localPosition=position;
            var path=new Vector3[points.Length+1];Array.Copy(points,path,points.Length);path[path.Length-1]=points[0];Polyline("Outline",root.transform,width,color,path);
        }
        static Vector3[] SlantPoints(float width,float height,float skew)
        {return new[]{new Vector3(-width/2+skew,height/2),new Vector3(width/2+skew,height/2),new Vector3(width/2-skew,-height/2),new Vector3(-width/2-skew,-height/2)};}
        static Vector3[] HexPoints(float width,float height,float cut)
        {return new[]{new Vector3(-width/2+cut,height/2),new Vector3(width/2-cut,height/2),new Vector3(width/2,0),new Vector3(width/2-cut,-height/2),new Vector3(-width/2+cut,-height/2),new Vector3(-width/2,0)};}
        static Vector3[] SoftCorners(Vector3[] corners,float radius)
        {
            var points=new List<Vector3>();
            for(int i=0;i<corners.Length;i++)
            {
                var corner=corners[i];var before=corners[(i+corners.Length-1)%corners.Length];var after=corners[(i+1)%corners.Length];
                var start=corner+(before-corner).normalized*Mathf.Min(radius,Vector3.Distance(before,corner)*.4f);
                var end=corner+(after-corner).normalized*Mathf.Min(radius,Vector3.Distance(after,corner)*.4f);
                for(int n=0;n<=5;n++){float t=n/5f;points.Add((1-t)*(1-t)*start+2*(1-t)*t*corner+t*t*end);}
            }
            return points.ToArray();
        }
        GameObject Rounded(string name,Transform parent,Vector3 p,float width,float height,float radius,Material material)
        {return Polygon(name,parent,p,RoundedPoints(width,height,radius),material);}
        void RoundedOutline(string name,Transform parent,Vector3 p,float width,float height,float radius,float lineWidth,Color c)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;go.transform.localPosition=p;var points=RoundedPoints(width,height,radius);var path=new Vector3[points.Length+1];for(int i=0;i<points.Length;i++)path[i]=points[i];path[path.Length-1]=points[0];Polyline("Edge",go.transform,lineWidth,c,path);}
        static Vector3[] RoundedPoints(float width,float height,float radius)
        {
            var points=new List<Vector3>();Vector2[] centers={new Vector2(width/2-radius,height/2-radius),new Vector2(width/2-radius,-height/2+radius),new Vector2(-width/2+radius,-height/2+radius),new Vector2(-width/2+radius,height/2-radius)};
            for(int k=0;k<4;k++)for(int j=0;j<=8;j++){float a=(90-k*90-j*90f/8)*Mathf.Deg2Rad;points.Add(new Vector3(centers[k].x+Mathf.Cos(a)*radius,centers[k].y+Mathf.Sin(a)*radius,0));}return points.ToArray();
        }
        static Vector3[] BevelPoints(float w,float h,float cut){return new[]{new Vector3(-w/2+cut,h/2),new Vector3(w/2-cut,h/2),new Vector3(w/2,h/2-cut),new Vector3(w/2,-h/2+cut),new Vector3(w/2-cut,-h/2),new Vector3(-w/2+cut,-h/2),new Vector3(-w/2,-h/2+cut),new Vector3(-w/2,h/2-cut)};}
        GameObject Beveled(string name,Transform parent,Vector3 p,float w,float h,float cut,Material m){return Polygon(name,parent,p,BevelPoints(w,h,cut),m);}
        void BevelOutline(string name,Transform parent,Vector3 p,float w,float h,float cut,float width,Color c)
        {var pts=BevelPoints(w,h,cut);var path=new Vector3[pts.Length+1];Array.Copy(pts,path,pts.Length);path[pts.Length]=pts[0];var root=new GameObject(name);root.transform.SetParent(parent,false);root.layer=parent.gameObject.layer;root.transform.localPosition=p;Polyline("Outline",root.transform,width,c,path);}
        GameObject Polygon(string name,Transform parent,Vector3 p,Vector3[] perimeter,Material m)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.layer=parent.gameObject.layer;go.transform.localPosition=p;
            var vertices=new Vector3[perimeter.Length+1];var uv=new Vector2[vertices.Length];var tri=new int[perimeter.Length*3];
            float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;
            foreach(var point in perimeter){minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);minY=Mathf.Min(minY,point.y);maxY=Mathf.Max(maxY,point.y);}
            uv[0]=new Vector2(Mathf.InverseLerp(minX,maxX,0),Mathf.InverseLerp(minY,maxY,0));
            for(int i=0;i<perimeter.Length;i++){vertices[i+1]=perimeter[i];uv[i+1]=new Vector2(Mathf.InverseLerp(minX,maxX,perimeter[i].x),Mathf.InverseLerp(minY,maxY,perimeter[i].y));tri[i*3]=0;tri[i*3+1]=i+1;tri[i*3+2]=(i+1)%perimeter.Length+1;}
            var mesh=new Mesh{name=name+" mesh"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return go;
        }
        Mesh PetalMesh(float w,float h)
        {
            var m=new Mesh{name="Curved energy petal"};m.vertices=new[]{new Vector3(0,-h,0),new Vector3(-w,0,.001f),new Vector3(0,h,0),new Vector3(w,0,-.001f),new Vector3(0,0,.002f)};
            m.uv=new[]{new Vector2(.5f,0),new Vector2(0,.5f),new Vector2(.5f,1),new Vector2(1,.5f),new Vector2(.5f,.5f)};
            m.triangles=new[]{4,1,0,4,2,1,4,3,2,4,0,3,4,0,1,4,1,2,4,2,3,4,3,0};m.RecalculateNormals();m.RecalculateBounds();meshes.Add(m);return m;
        }
        Texture2D RadialTexture()
        {
            int n=96;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Soft radial energy",wrapMode=TextureWrapMode.Clamp};var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float r=new Vector2((x+.5f)/n*2-1,(y+.5f)/n*2-1).magnitude;float a=Mathf.Exp(-r*r*5)*Mathf.SmoothStep(1,0,r);pixels[y*n+x]=new Color(1,1,1,a);}t.SetPixels(pixels);t.Apply();return t;
        }
        void SetColor(Renderer r,Color c){if(!r)return;if(block==null)block=new MaterialPropertyBlock();r.GetPropertyBlock(block);block.SetColor("_Color",c);r.SetPropertyBlock(block);}
        void OnDestroy(){Font.textureRebuilt-=FontRebuilt;ClearEffects();foreach(var m in materials)if(m)Discard(m);foreach(var m in meshes)if(m)Discard(m);if(font)Discard(font);if(haloTexture)Discard(haloTexture);}
        static void Discard(UnityEngine.Object o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
    }
}
