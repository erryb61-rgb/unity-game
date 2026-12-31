using UnityEngine;

namespace FujiBoxing
{
    /// <summary>
    /// Offsets only visible glove meshes near the desktop punch endpoint. The root,
    /// tracked pose and swept contact path are never moved by this presentation.
    /// </summary>
    public sealed class LakeGloveVisualPose : MonoBehaviour
    {
        const float OutwardMetres = .045f;
        Transform[] parts;
        Vector3[] restPositions;
        Vector3 cameraRight;
        float reach;
        bool left;

        public float RequestedReach { get { return reach; } }
        public float OutwardOffsetMetres { get { return OutwardMetres * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1f,reach)); } }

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

        public void SetPunchReach(float normalizedReach,Vector3 viewRight)
        {
            reach=Mathf.Clamp01(normalizedReach);
            cameraRight=viewRight.sqrMagnitude>.0001f?viewRight.normalized:Vector3.zero;
        }

        void LateUpdate()
        {
            if(parts==null)return;
            Vector3 worldOffset=cameraRight*((left?-1f:1f)*OutwardOffsetMetres);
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
