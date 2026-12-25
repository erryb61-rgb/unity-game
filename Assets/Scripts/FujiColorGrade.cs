using UnityEngine;

/// <summary>Restrained photographic tonemapping for the Built-in camera.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class FujiColorGrade : MonoBehaviour
{
    public Shader shader;
    [Range(-2f,2f)] public float exposure = 0f;
    [Range(0.8f,1.2f)] public float contrast = 1.035f;
    [Range(0f,1.4f)] public float saturation = 1.035f;
    [Range(0f,0.35f)] public float vignette = 0.12f;
    [Range(0f,0.4f)] public float bloom = 0.075f;
    private Material effect;

    private void OnEnable()
    {
        GetComponent<Camera>().allowHDR = true;
        GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (shader == null || !shader.isSupported)
        {
            Graphics.Blit(source,destination);
            return;
        }
        if (effect == null || effect.shader != shader)
        {
            ReleaseMaterial();
            effect = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        effect.SetVector("_Grade",new Vector4(Mathf.Pow(2f,exposure),contrast,saturation,vignette));
        effect.SetFloat("_Bloom",bloom);
        Graphics.Blit(source,destination,effect);
    }

    private void ReleaseMaterial()
    {
        if (effect == null) return;
        if (Application.isPlaying) Destroy(effect);
        else DestroyImmediate(effect);
        effect = null;
    }

    private void OnDisable() { ReleaseMaterial(); }
}
