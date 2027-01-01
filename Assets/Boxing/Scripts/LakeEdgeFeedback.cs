using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    // Camera-local edge-only art. No screen shake, time scaling, scoring or input changes.
    public sealed class LakeEdgeFeedback : MonoBehaviour
    {
        public const float ErrorDuration=.16f;
        Camera view;GameObject art;Mesh mesh;Material material;int combo;LakesideGame game;
        float errorAt=-10,lastAspect,lastFov;
        readonly Vector3[] vertices=new Vector3[4];
        public int ComboTier { get { return combo>=10?10:combo>=5?5:0; } }
        public bool ErrorFlashActive { get { return Time.time-errorAt<ErrorDuration; } }
        void Awake()
        {
            view=GetComponent<Camera>();game=FindObjectOfType<LakesideGame>();var shader=Resources.Load<Shader>("LakeEdgeFeedback");
            if(!view||!shader)return;
            material=new Material(shader){name="V3 restrained gold/red peripheral tint"};
            mesh=new Mesh{name="V3 camera-local edge quad"};mesh.vertices=vertices;
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};
            art=new GameObject("V3 peripheral feedback only");art.layer=5;art.transform.SetParent(transform,false);
            art.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=art.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;art.SetActive(false);
        }
        public void Contact(bool error,int currentCombo){combo=currentCombo;if(error)errorAt=Time.time;}
        public void Clear(){combo=0;errorAt=-10;if(art)art.SetActive(false);}
        void LateUpdate()
        {
            if(!art)return;
            if(game&&game.Session!=null)combo=game.Session.Phase==LakePhase.Playing?game.Session.Combo:0;
            float age=Time.time-errorAt;
            bool error=age>=0&&age<ErrorDuration;
            float strength=error?.17f*Mathf.Sin(age/ErrorDuration*Mathf.PI):combo>=10?.13f:0;
            art.SetActive(strength>.0001f);if(strength<=.0001f)return;
            material.SetColor("_Color",error?new Color(1,.10f,.065f,strength):new Color(1,.73f,.24f,strength));
            material.SetFloat("_EdgeWidth",error?.045f:.075f);
            RefreshGeometry();
        }
        // Capture textures and XR can change projection after LateUpdate.
        void OnPreCull(){RefreshGeometry();}
        void RefreshGeometry()
        {
            if(!view||!mesh)return;
            if(Mathf.Abs(lastAspect-view.aspect)>.0001f||Mathf.Abs(lastFov-view.fieldOfView)>.0001f)
            {
                lastAspect=view.aspect;lastFov=view.fieldOfView;float z=Mathf.Max(.12f,view.nearClipPlane+.04f);
                float h=Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad)*z,w=h*view.aspect;
                vertices[0]=new Vector3(-w,-h,z);vertices[1]=new Vector3(w,-h,z);vertices[2]=new Vector3(w,h,z);vertices[3]=new Vector3(-w,h,z);
                mesh.vertices=vertices;mesh.RecalculateBounds();
            }
        }
        void OnDestroy(){if(art)Destroy(art);if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
