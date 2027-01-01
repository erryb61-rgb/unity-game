using UnityEngine;

namespace FujiBoxing
{
    /// <summary>
    /// Offsets only visible glove meshes in desktop guard and near the punch endpoint. The root,
    /// tracked pose and swept contact path are never moved by this presentation.
    /// </summary>
    public sealed class LakeGloveVisualPose : MonoBehaviour
    {
        const float OutwardMetres = .045f;
        const float GuardDropMetres = .080f;
        const float GuardOutwardMetres = .032f;
        Transform[] parts;
        Vector3[] restPositions;
        Vector3 cameraRight;
        float reach;
        bool left;
        bool guardOffsetEnabled=true;

        public float RequestedReach { get { return reach; } }
        public float OutwardOffsetMetres { get { return OutwardMetres * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1f,reach)); } }
        public float GuardOffsetWeight { get { return guardOffsetEnabled?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.45f,reach)):0; } }
        public float GuardDropOffsetMetres { get { return GuardDropMetres*GuardOffsetWeight; } }

        public void Initialize(bool isLeft)
        {
            left=isLeft;
            var filters=GetComponentsInChildren<MeshFilter>(true);
            parts=new Transform[filters.Length];restPositions=new Vector3[filters.Length];
            for(int i=0;i<filters.Length;i++)
            {
                parts[i]=filters[i].transform;restPositions[i]=parts[i].localPosition;
            }
        }

        public void SetPunchReach(float normalizedReach,Vector3 viewRight,bool allowRestOffset=true)
        {
            reach=Mathf.Clamp01(normalizedReach);
            cameraRight=viewRight.sqrMagnitude>.0001f?viewRight.normalized:Vector3.zero;
            guardOffsetEnabled=allowRestOffset;
        }

        void LateUpdate()
        {
            if(parts==null)return;
            float guard=GuardOffsetWeight;
            Vector3 worldOffset=cameraRight*((left?-1f:1f)*(OutwardOffsetMetres+GuardOutwardMetres*guard))-Vector3.up*(GuardDropMetres*guard);
            for(int i=0;i<parts.Length;i++)if(parts[i])
            {
                // Use each parent's final transform, after root animation and squash,
                // so the small offset remains measured in world metres.
                var parent=parts[i].parent;
                Vector3 localOffset=parent?parent.InverseTransformVector(worldOffset):worldOffset;
                parts[i].localPosition=restPositions[i]+localOffset;
            }
        }

        void OnDisable()
        {
            reach=0;
            if(parts==null)return;
            for(int i=0;i<parts.Length;i++)if(parts[i])parts[i].localPosition=restPositions[i];
        }
    }
}
