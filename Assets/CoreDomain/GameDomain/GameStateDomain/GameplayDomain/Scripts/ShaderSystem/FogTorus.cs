using UnityEngine;
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class FogTorus : MonoBehaviour
{
    [Tooltip("Distância do centro (personagem) até o meio do anel de neblina, em metros.")]
    [Min(0f)] public float radius = 6f;

    [Tooltip("Espessura do anel (raio do tubo), em metros.")]
    [Min(0.05f)] public float thickness = 2f;

    [Tooltip("Suavidade da borda do anel. 1 = bem esfumaçado.")]
    [Range(0.01f, 1f)] public float softness = 0.6f;

    [Tooltip("Mantém o anel sempre deitado, mesmo se o personagem inclinar.")]
    public bool keepUpright = true;

    static readonly int ShapeId     = Shader.PropertyToID("_Shape");
    static readonly int RadiusId    = Shader.PropertyToID("_TorusRadius");
    static readonly int ThicknessId = Shader.PropertyToID("_TorusThickness");
    static readonly int SoftnessId  = Shader.PropertyToID("_TorusSoftness");

    MeshRenderer _renderer;
    MaterialPropertyBlock _mpb;

    void OnEnable()   => Apply();
    void OnValidate() => Apply();
    void LateUpdate() => Apply();

    void Apply()
    {
        if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        if (keepUpright)
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        // Cubo que envolve exatamente o torus (em metros no mundo)
        float outer = radius + thickness;
        Vector3 worldSize = new Vector3(outer * 2f, thickness * 2f, outer * 2f);

        // Compensa a escala do pai (personagem) para o tamanho ficar em metros reais
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(
            worldSize.x / Mathf.Max(Mathf.Abs(parentScale.x), 1e-4f),
            worldSize.y / Mathf.Max(Mathf.Abs(parentScale.y), 1e-4f),
            worldSize.z / Mathf.Max(Mathf.Abs(parentScale.z), 1e-4f));

        // Formato por objeto (não altera o material compartilhado)
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat(ShapeId, 1f);
        _mpb.SetFloat(RadiusId, radius);
        _mpb.SetFloat(ThicknessId, thickness);
        _mpb.SetFloat(SoftnessId, softness);
        _renderer.SetPropertyBlock(_mpb);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.8f);
        Vector3 c = transform.position;
        DrawCircle(c, radius);
        DrawCircle(c, radius + thickness);
        DrawCircle(c, Mathf.Max(radius - thickness, 0f));
    }

    static void DrawCircle(Vector3 center, float r)
    {
        const int seg = 48;
        Vector3 prev = center + new Vector3(r, 0f, 0f);
        for (int i = 1; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
