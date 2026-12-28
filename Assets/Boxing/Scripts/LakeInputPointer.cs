using UnityEngine;
using UnityEngine.Rendering;

namespace FujiBoxing
{
    /// <summary>One active world-space menu ray or a desktop aiming ring; no per-frame object creation.</summary>
    public sealed class LakeInputPointer : MonoBehaviour
    {
        LineRenderer beam, ring;
        Material material;
        public bool IsVisible { get { return ring && ring.enabled; } }
        public void Build()
        {
            if(material)return;
            material=new Material(Shader.Find("Sprites/Default")){name="Lake input pointer"};
            beam=Line("Controller menu ray",.0014f,2);
            ring=Line("Input focus ring",.0013f,33);
            Hide();
        }
        LineRenderer Line(string label,float width,int points)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);go.layer=5;
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=true;
            line.positionCount=points;line.startWidth=line.endWidth=width;line.numCapVertices=3;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;return line;
        }
        public void Show(Vector3 origin,Vector3 point,Vector3 normal,bool withBeam,bool focused)
        {
            Build();Color color=focused?LakePresentation.Gold:new Color(.94f,.97f,1,.85f);
            ring.enabled=true;beam.enabled=withBeam;
            ring.startColor=ring.endColor=color;
            beam.startColor=new Color(color.r,color.g,color.b,.12f);beam.endColor=color;
            point-=normal*.010f;beam.SetPosition(0,origin);beam.SetPosition(1,point);
            Vector3 right=Vector3.Cross(normal,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;
            Vector3 up=Vector3.Cross(right,normal).normalized;
            float radius=focused?.011f:.008f;
            for(int i=0;i<33;i++){float angle=2*Mathf.PI*i/32;ring.SetPosition(i,point+(right*Mathf.Cos(angle)+up*Mathf.Sin(angle))*radius);}
        }
        public void Hide(){if(beam)beam.enabled=false;if(ring)ring.enabled=false;}
        void OnDestroy(){if(material)Destroy(material);}
    }
}
