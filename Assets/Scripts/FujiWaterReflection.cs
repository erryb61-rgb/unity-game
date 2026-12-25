using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Planar lake reflection for the Built-in Render Pipeline.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Renderer))]
public sealed class FujiWaterReflection : MonoBehaviour
{
    [Tooltip("Usually the player's Main Camera. Leave empty to use Camera.main.")]
    public Camera sourceCamera;
    [Range(256, 2048)] public int textureSize = 1024;
    [Min(0.01f)] public float clipPlaneOffset = 0.06f;
    public LayerMask reflectionLayers = -1;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;
    private Renderer waterRenderer;
    private MaterialPropertyBlock properties;
    private static bool renderingReflection;
    private static readonly int ReflectionTextureId = Shader.PropertyToID("_ReflectionTex");

    private void OnEnable()
    {
        waterRenderer = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();
        if (sourceCamera != null) sourceCamera.depthTextureMode |= DepthTextureMode.Depth;
    }

    private void OnWillRenderObject()
    {
        if (!enabled || renderingReflection || waterRenderer == null || !waterRenderer.enabled) return;
        Camera source = sourceCamera != null ? sourceCamera : Camera.main;
        if (source == null || Camera.current != source) return;
        RenderReflection(source);
    }

    public void RenderReflection(Camera source)
    {
        if (source == null || renderingReflection || !enabled) return;
        if (waterRenderer == null) waterRenderer = GetComponent<Renderer>();
        if (properties == null) properties = new MaterialPropertyBlock();
        EnsureResources();

        source.depthTextureMode |= DepthTextureMode.Depth;
        reflectionCamera.CopyFrom(source);
        reflectionCamera.enabled = false;
        reflectionCamera.cameraType = CameraType.Reflection;
        reflectionCamera.depthTextureMode = DepthTextureMode.None;
        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.cullingMask = source.cullingMask & reflectionLayers.value & ~(1 << 4);
        reflectionCamera.targetTexture = reflectionTexture;
        reflectionCamera.allowMSAA = false;
        reflectionCamera.depth = -100f;

        Vector3 normal = transform.up;
        // The lake mesh is authored in world coordinates, so its transform can
        // remain at the origin while the actual surface lies at y = 0.8.
        Vector3 point = waterRenderer.bounds.center;
        if (Vector3.Dot(source.transform.position - point, normal) < 0f) normal = -normal;
        Vector4 plane = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, point));
        Matrix4x4 reflection = ReflectionMatrix(plane);
        Vector3 reflectedPosition = reflection.MultiplyPoint(source.transform.position);
        Vector3 reflectedForward = reflection.MultiplyVector(source.transform.forward);
        Vector3 reflectedUp = reflection.MultiplyVector(source.transform.up);
        reflectionCamera.transform.SetPositionAndRotation(reflectedPosition, Quaternion.LookRotation(reflectedForward, reflectedUp));
        reflectionCamera.worldToCameraMatrix = source.worldToCameraMatrix * reflection;

        Vector3 clipPosition = point + normal * clipPlaneOffset;
        Matrix4x4 view = reflectionCamera.worldToCameraMatrix;
        Vector3 cameraSpacePoint = view.MultiplyPoint(clipPosition);
        Vector3 cameraSpaceNormal = view.MultiplyVector(normal).normalized;
        Vector4 clip = new Vector4(cameraSpaceNormal.x, cameraSpaceNormal.y, cameraSpaceNormal.z,
            -Vector3.Dot(cameraSpacePoint, cameraSpaceNormal));
        reflectionCamera.projectionMatrix = source.CalculateObliqueMatrix(clip);

        bool priorCulling = GL.invertCulling;
        renderingReflection = true;
        try
        {
            GL.invertCulling = !priorCulling;
            reflectionCamera.Render();
        }
        finally
        {
            GL.invertCulling = priorCulling;
            renderingReflection = false;
        }

        waterRenderer.GetPropertyBlock(properties);
        properties.SetTexture(ReflectionTextureId, reflectionTexture);
        waterRenderer.SetPropertyBlock(properties);
    }

    private void EnsureResources()
    {
        int size = Mathf.ClosestPowerOfTwo(Mathf.Clamp(textureSize, 256, 2048));
        if (reflectionTexture == null || reflectionTexture.width != size)
        {
            ReleaseTexture();
            reflectionTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGBHalf)
            {
                name = "Fuji Lake Planar Reflection",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                autoGenerateMips = true
            };
            reflectionTexture.Create();
        }
        if (reflectionCamera == null)
        {
            GameObject cameraObject = new GameObject("Fuji Lake Reflection Camera")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            reflectionCamera = cameraObject.AddComponent<Camera>();
            reflectionCamera.enabled = false;
        }
    }

    private static Matrix4x4 ReflectionMatrix(Vector4 p)
    {
        Matrix4x4 m = Matrix4x4.identity;
        m.m00 = 1f - 2f * p.x * p.x;
        m.m01 = -2f * p.x * p.y;
        m.m02 = -2f * p.x * p.z;
        m.m03 = -2f * p.w * p.x;
        m.m10 = -2f * p.y * p.x;
        m.m11 = 1f - 2f * p.y * p.y;
        m.m12 = -2f * p.y * p.z;
        m.m13 = -2f * p.w * p.y;
        m.m20 = -2f * p.z * p.x;
        m.m21 = -2f * p.z * p.y;
        m.m22 = 1f - 2f * p.z * p.z;
        m.m23 = -2f * p.w * p.z;
        return m;
    }

    private void ReleaseTexture()
    {
        if (reflectionTexture == null) return;
        reflectionTexture.Release();
        DestroyResource(reflectionTexture);
        reflectionTexture = null;
    }

    private static void DestroyResource(Object resource)
    {
        if (resource == null) return;
        if (Application.isPlaying) Destroy(resource);
        else DestroyImmediate(resource);
    }

    private void OnDisable()
    {
        if (waterRenderer != null && properties != null)
        {
            // SetTexture rejects null in Unity 2022. Clear our reflection
            // override before destroying its render texture on reload.
            properties.Clear();
            waterRenderer.SetPropertyBlock(properties);
        }
        ReleaseTexture();
        if (reflectionCamera != null) DestroyResource(reflectionCamera.gameObject);
        reflectionCamera = null;
    }
}
