using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Vai no INIMIGO. Faz a visao (cone + linha de visao) e a "deteccao" que vai enchendo enquanto ele te ve.
// Mostra:
//  - um icone de OLHO em cima da cabeca dele (shader Custom/DetectionIcon): abre e o anel enche conforme te ve,
//    fica vermelho e pulsa quando te viu de vez (alerta)
//  - na tela do jogador visto, um arco na borda apontando pro inimigo (PlayerScreenEffects)
public class EnemyVision : MonoBehaviour
{
    public static readonly List<EnemyVision> All = new List<EnemyVision>();

    [Header("Visao")]
    [Tooltip("Ponto dos olhos. Se vazio, usa a posicao do inimigo + Eye Height")]
    [SerializeField] private Transform eyes;
    [SerializeField] private float eyeHeight = 1.6f;
    [SerializeField] private float viewDistance = 15f;
    [Tooltip("Abertura total do cone de visao (graus)")]
    [SerializeField, Range(1f, 360f)] private float viewAngle = 110f;
    [Tooltip("Altura do ponto do jogador que o inimigo tenta ver (peito)")]
    [SerializeField] private float targetHeight = 1.2f;
    [Tooltip("Camadas que bloqueiam a visao (paredes etc.)")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField] private string playerTag = "Player";

    [Header("Deteccao")]
    [Tooltip("Segundos pra te detectar de vez quando voce esta perto e visivel")]
    [SerializeField] private float detectTime = 1.2f;
    [Tooltip("De longe demora mais: multiplicador no limite da distancia de visao")]
    [SerializeField] private float farDetectMultiplier = 3f;
    [Tooltip("Quanto a deteccao cai por segundo quando ele para de te ver")]
    [SerializeField] private float forgetSpeed = 0.4f;
    [Tooltip("Depois de te ver, fica em alerta por esse tempo mesmo sem te ver")]
    [SerializeField] private float alertHoldTime = 4f;

    [Header("Icone em Cima da Cabeca")]
    [SerializeField] private bool showIcon = true;
    [Tooltip("Material com o shader Custom/DetectionIcon (recomendado atribuir; obrigatorio em build)")]
    [SerializeField] private Material iconMaterial;
    [SerializeField] private float iconHeight = 2.4f;
    [SerializeField] private float iconSize = 0.6f;

    [Header("Eventos")]
    public UnityEvent<Transform> onSpotted;   // te viu de vez
    public UnityEvent<Transform> onLost;      // perdeu voce

    private class TargetState { public float awareness; public float alertUntil = -1f; public bool alerted; }
    private readonly Dictionary<Transform, TargetState> targets = new Dictionary<Transform, TargetState>();
    private readonly List<Transform> found = new List<Transform>();
    private float nextScan;
    private readonly RaycastHit[] hits = new RaycastHit[16];

    private Renderer iconRenderer;
    private MaterialPropertyBlock block;
    private static readonly int AwarenessId = Shader.PropertyToID("_Awareness");
    private static readonly int AlertId = Shader.PropertyToID("_Alert");
    private static Mesh quad;
    private static Material defaultIconMaterial;

    public Vector3 EyePosition => eyes != null ? eyes.position : transform.position + Vector3.up * eyeHeight;
    public float MaxAwareness { get; private set; }
    public bool AnyAlerted { get; private set; }

    public float GetAwareness(Transform target) =>
        target != null && targets.TryGetValue(target, out var s) ? s.awareness : 0f;

    public bool IsAlerted(Transform target) =>
        target != null && targets.TryGetValue(target, out var s) && s.alerted;

    void OnEnable() => All.Add(this);
    void OnDisable()
    {
        All.Remove(this);
        if (iconRenderer != null) iconRenderer.enabled = false;
    }

    void Awake()
    {
        if (showIcon) CreateIcon();
    }

    void Update()
    {
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 0.5f;
            found.Clear();
            foreach (GameObject go in GameObject.FindGameObjectsWithTag(playerTag)) found.Add(go.transform);
        }

        float dt = Time.deltaTime;
        MaxAwareness = 0f;
        AnyAlerted = false;

        foreach (Transform t in found)
        {
            if (t == null) continue;
            if (!targets.TryGetValue(t, out var s)) { s = new TargetState(); targets[t] = s; }

            bool visible = CanSee(t, out float dist);
            if (visible)
            {
                float far = Mathf.Lerp(1f, farDetectMultiplier, Mathf.Clamp01(dist / viewDistance));
                s.awareness = Mathf.Min(1f, s.awareness + dt / Mathf.Max(0.05f, detectTime * far));
                if (s.awareness >= 1f)
                {
                    if (!s.alerted) onSpotted?.Invoke(t);
                    s.alerted = true;
                    s.alertUntil = Time.time + alertHoldTime;
                }
            }
            else if (!(s.alerted && Time.time < s.alertUntil))
            {
                s.awareness = Mathf.Max(0f, s.awareness - forgetSpeed * dt);
                if (s.alerted && s.awareness < 0.5f)
                {
                    s.alerted = false;
                    onLost?.Invoke(t);
                }
            }

            MaxAwareness = Mathf.Max(MaxAwareness, s.awareness);
            AnyAlerted |= s.alerted;
        }

        UpdateIcon();
    }

    public bool CanSee(Transform target, out float distance)
    {
        Vector3 eye = EyePosition;
        Vector3 point = target.position + Vector3.up * targetHeight;
        Vector3 to = point - eye;
        distance = to.magnitude;

        if (distance > viewDistance) return false;
        Vector3 forward = eyes != null ? eyes.forward : transform.forward;
        if (Vector3.Angle(forward, to) > viewAngle * 0.5f) return false;

        // linha de visao: o primeiro obstaculo (que nao seja o proprio inimigo) precisa ser o jogador
        int n = Physics.RaycastNonAlloc(eye, to / Mathf.Max(distance, 1e-4f), hits, distance, obstacleMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Transform first = null;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue;
            if (hits[i].distance < best) { best = hits[i].distance; first = hits[i].collider.transform; }
        }
        return first == null || first.IsChildOf(target);
    }

    // ---------- icone ----------

    void CreateIcon()
    {
        var go = new GameObject("DetectionIcon");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * iconHeight;
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = iconMaterial != null ? iconMaterial : DefaultIconMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        go.transform.localScale = Vector3.one * iconSize / Mathf.Max(transform.lossyScale.y, 1e-4f);
        iconRenderer = mr;
        block = new MaterialPropertyBlock();
        mr.enabled = false;
    }

    void UpdateIcon()
    {
        if (iconRenderer == null) return;
        bool show = MaxAwareness > 0.01f;
        iconRenderer.enabled = show;
        if (!show) return;

        iconRenderer.GetPropertyBlock(block);
        block.SetFloat(AwarenessId, MaxAwareness);
        block.SetFloat(AlertId, AnyAlerted ? 1f : 0f);
        iconRenderer.SetPropertyBlock(block);
    }

    static Material DefaultIconMaterial
    {
        get
        {
            if (defaultIconMaterial == null)
            {
                Shader s = Shader.Find("Custom/DetectionIcon");
                if (s == null) Debug.LogError("[EnemyVision] Shader Custom/DetectionIcon nao encontrado. Atribua o material no campo Icon Material.");
                else defaultIconMaterial = new Material(s);
            }
            return defaultIconMaterial;
        }
    }

    static Mesh QuadMesh
    {
        get
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "DetectionIconQuad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 2f); // o shader gira pra camera
            return quad;
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 eye = Application.isPlaying ? EyePosition : (eyes != null ? eyes.position : transform.position + Vector3.up * eyeHeight);
        Vector3 fwd = eyes != null ? eyes.forward : transform.forward;
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
        Vector3 l = Quaternion.AngleAxis(-viewAngle * 0.5f, Vector3.up) * fwd;
        Vector3 r = Quaternion.AngleAxis(viewAngle * 0.5f, Vector3.up) * fwd;
        Gizmos.DrawLine(eye, eye + l * viewDistance);
        Gizmos.DrawLine(eye, eye + r * viewDistance);
        Gizmos.DrawWireSphere(eye, viewDistance);
    }
}
