using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class PlayerScreenEffects : MonoBehaviour
{
    [Header("Jogador")]
    [Tooltip("Raiz do jogador desta camera (usada pelos inimigos). Se vazio, procura um CharacterController nos pais, senao usa a raiz")]
    [SerializeField] private Transform playerRoot;

    [Header("Sangue")]
    [Tooltip("Quanto tempo cada mancha fica na tela")]
    [SerializeField] private float bloodLifetime = 6f;
    [Tooltip("Tamanho base das manchas (fracao da altura da tela)")]
    [SerializeField] private float bloodSize = 0.22f;
    [SerializeField, Range(0f, 1f)] private float bloodSizeRandom = 0.35f;
    [Tooltip("Quanto o flash vermelho aparece no golpe")]
    [SerializeField] private float hitFlashAmount = 0.8f;
    [SerializeField] private float hitFlashFade = 3f;

    [Header("Vida Baixa (0 = ok, 1 = quase morrendo)")]
    [Range(0f, 1f)] public float lowHealth;

    [Header("Sanidade (0 = normal, 1 = totalmente insano)")]
    [Range(0f, 1f)] public float insanity;
    [Tooltip("Velocidade da transicao da visao turva")]
    [SerializeField] private float insanitySmoothing = 1.5f;

    [Header("Morte")]
    [Tooltip("Quanto tempo leva da hora que morre ate a tela ficar preta")]
    [SerializeField] private float deathDuration = 3f;
    [Tooltip("Chamado quando a tela termina de apagar (bom pra mostrar 'Voce morreu', respawn etc.)")]
    public UnityEvent onDeathFinished;

    [Header("Inimigos Te Vendo")]
    [SerializeField] private bool showWatchers = true;
    [Tooltip("Abaixo disso o arco nao aparece")]
    [SerializeField, Range(0f, 1f)] private float watchMinAwareness = 0.05f;

    [Header("Teste (teclado)")]
    [Tooltip("H = levar dano | J/K = -/+ sanidade | L = liga/desliga vida baixa | M = morrer / reviver")]
    [SerializeField] private bool debugKeys = true;

    // ---------- estado ----------
    private const int MaxSplats = 6;
    private const int MaxWatchers = 4;

    private struct Splat { public Vector2 pos; public float size, rot, seed, age, strength; }
    private readonly List<Splat> splats = new List<Splat>();

    private Camera cam;
    private float hitFlash;
    private float shownInsanity;
    private bool dying;
    private float death;          // 0..1
    private bool deathFinished;

    private readonly Vector4[] splatA = new Vector4[MaxSplats];
    private readonly Vector4[] splatB = new Vector4[MaxSplats];
    private readonly Vector4[] watchers = new Vector4[MaxWatchers];
    private int watcherCount;

    public Transform PlayerRoot => playerRoot;

    /// <summary>O efeito da camera do jogador local (o ultimo ligado). Ex.: PlayerScreenEffects.Local?.TakeHit(1f);</summary>
    public static PlayerScreenEffects Local { get; private set; }

    /// <summary>Coloca (ou reaproveita) o efeito numa camera criada durante o jogo e liga ao jogador.</summary>
    public static PlayerScreenEffects Attach(Camera camera, Transform player, bool debugKeys = false)
    {
        if (camera == null) return null;
        if (!camera.TryGetComponent(out PlayerScreenEffects fx)) fx = camera.gameObject.AddComponent<PlayerScreenEffects>();
        fx.SetPlayerRoot(player);
        fx.debugKeys = debugKeys;
        return fx;
    }

    public void SetPlayerRoot(Transform root) { if (root != null) playerRoot = root; }
    public void SetDebugKeys(bool on) => debugKeys = on;
    public bool IsDying => dying;
    public bool IsDead => deathFinished;
    public Camera Camera => cam;

    // ---------- API ----------

    /// <summary>Leva um golpe. strength 0..1. hitFrom = posicao do atacante (opcional): a mancha aparece desse lado da tela.</summary>
    public void TakeHit(float strength = 1f, Vector3? hitFrom = null)
    {
        strength = Mathf.Clamp01(strength);
        hitFlash = Mathf.Max(hitFlash, hitFlashAmount * Mathf.Lerp(0.5f, 1f, strength));

        int count = strength > 0.7f ? 2 : 1; // golpe forte = mais sangue
        for (int i = 0; i < count; i++) AddSplat(strength, hitFrom);
    }

    public void SetInsanity(float value) => insanity = Mathf.Clamp01(value);
    public void AddInsanity(float delta) => insanity = Mathf.Clamp01(insanity + delta);
    public void SetLowHealth(float value) => lowHealth = Mathf.Clamp01(value);
    public void ClearBlood() { splats.Clear(); hitFlash = 0f; }

    /// <summary>Comeca o efeito de morte. duration (opcional) sobrescreve o Death Duration.</summary>
    public void Die(float duration = -1f)
    {
        if (dying) return;
        if (duration > 0f) deathDuration = duration;
        dying = true;
        deathFinished = false;
        death = 0f;
        TakeHit(1f);
        lowHealth = 1f;
    }

    /// <summary>Volta tudo ao normal (respawn).</summary>
    public void Revive()
    {
        dying = false;
        deathFinished = false;
        death = 0f;
        lowHealth = 0f;
        insanity = 0f;
        shownInsanity = 0f;
        ClearBlood();
    }

    // ---------- ciclo ----------

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (playerRoot == null)
        {
            var cc = GetComponentInParent<CharacterController>();
            playerRoot = cc != null ? cc.transform : transform.root;
        }
    }

    void OnEnable()
    {
        EnsureHook();
        Local = this;
    }

    void OnDisable()
    {
        if (Local == this) Local = null;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (debugKeys) DebugInput();

        // manchas envelhecendo: ficam fortes e somem nos ultimos 40% da vida
        for (int i = splats.Count - 1; i >= 0; i--)
        {
            Splat s = splats[i];
            s.age += dt;
            if (s.age >= bloodLifetime) { splats.RemoveAt(i); continue; }
            splats[i] = s;
        }

        hitFlash = Mathf.MoveTowards(hitFlash, 0f, hitFlashFade * dt);
        shownInsanity = Mathf.MoveTowards(shownInsanity, insanity, insanitySmoothing * dt);

        if (dying && !deathFinished)
        {
            death = Mathf.Min(1f, death + dt / Mathf.Max(0.1f, deathDuration));
            if (death >= 1f)
            {
                deathFinished = true;
                onDeathFinished?.Invoke();
            }
        }

        UpdateWatchers();
    }

    void AddSplat(float strength, Vector3? hitFrom)
    {
        if (splats.Count >= MaxSplats) splats.RemoveAt(0); // tira a mais antiga

        Vector2 dir;
        if (hitFrom.HasValue && cam != null)
        {
            Vector3 local = cam.transform.InverseTransformPoint(hitFrom.Value);
            dir = new Vector2(local.x, local.y);
            if (dir.sqrMagnitude < 1e-4f) dir = Random.insideUnitCircle;
            dir.Normalize();
            dir = (dir + Random.insideUnitCircle * 0.35f).normalized;
        }
        else
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        // perto das bordas / cantos
        Vector2 pos = new Vector2(0.5f, 0.5f) + new Vector2(dir.x * Random.Range(0.33f, 0.47f), dir.y * Random.Range(0.3f, 0.45f));
        pos.x = Mathf.Clamp(pos.x, 0.04f, 0.96f);
        pos.y = Mathf.Clamp(pos.y, 0.08f, 0.96f);

        splats.Add(new Splat
        {
            pos = pos,
            size = bloodSize * Random.Range(1f - bloodSizeRandom, 1f + bloodSizeRandom) * Mathf.Lerp(0.7f, 1.1f, strength),
            rot = Random.Range(0f, Mathf.PI * 2f),
            seed = Random.Range(0f, 100f),
            age = 0f,
            strength = Mathf.Lerp(0.6f, 1f, strength)
        });
    }

    void UpdateWatchers()
    {
        watcherCount = 0;
        if (!showWatchers || cam == null || playerRoot == null) return;

        float aspect = cam.aspect;
        foreach (EnemyVision enemy in EnemyVision.All)
        {
            if (enemy == null) continue;
            float a = enemy.GetAwareness(playerRoot);
            if (a < watchMinAwareness) continue;

            Vector3 vp = cam.WorldToViewportPoint(enemy.EyePosition);
            float dx = vp.x - 0.5f, dy = vp.y - 0.5f;
            if (vp.z < 0f) { dx = -dx; dy = -dy; } // atras da camera
            float angle = Mathf.Atan2(dy, dx * aspect);

            var w = new Vector4(angle, a, enemy.IsAlerted(playerRoot) ? 1f : 0f, 0f);

            if (watcherCount < MaxWatchers) watchers[watcherCount++] = w;
            else
            {
                // mantem os 4 que mais te veem
                int weakest = 0;
                for (int i = 1; i < MaxWatchers; i++) if (watchers[i].y < watchers[weakest].y) weakest = i;
                if (watchers[weakest].y < a) watchers[weakest] = w;
            }
        }
    }

    void DebugInput()
    {
        if (Input.GetKeyDown(KeyCode.H)) TakeHit(Random.Range(0.5f, 1f));
        if (Input.GetKeyDown(KeyCode.J)) AddInsanity(-0.2f);
        if (Input.GetKeyDown(KeyCode.K)) AddInsanity(0.2f);
        if (Input.GetKeyDown(KeyCode.L)) lowHealth = lowHealth > 0.5f ? 0f : 1f;
        if (Input.GetKeyDown(KeyCode.M)) { if (dying) Revive(); else Die(); }
    }

    // ---------- envio por camera ----------

    private static bool hooked;
    private static readonly int SplatAId = Shader.PropertyToID("_PFX_SplatA");
    private static readonly int SplatBId = Shader.PropertyToID("_PFX_SplatB");
    private static readonly int SplatCountId = Shader.PropertyToID("_PFX_SplatCount");
    private static readonly int HitFlashId = Shader.PropertyToID("_PFX_HitFlash");
    private static readonly int LowHealthId = Shader.PropertyToID("_PFX_LowHealth");
    private static readonly int InsanityId = Shader.PropertyToID("_PFX_Insanity");
    private static readonly int WatchersId = Shader.PropertyToID("_PFX_Watchers");
    private static readonly int WatcherCountId = Shader.PropertyToID("_PFX_WatcherCount");
    private static readonly int DeathId = Shader.PropertyToID("_PFX_Death");
    private static readonly Vector4[] zeroSplats = new Vector4[MaxSplats];
    private static readonly Vector4[] zeroWatchers = new Vector4[MaxWatchers];

    static void EnsureHook()
    {
        if (hooked) return;
        hooked = true;
        PushZero();
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
    }

    // antes de CADA camera renderizar: se ela tem PlayerScreenEffects, manda os valores dela; senao, zera.
    static void OnBeginCamera(ScriptableRenderContext ctx, Camera camera)
    {
        if (camera != null && camera.TryGetComponent(out PlayerScreenEffects fx) && fx.isActiveAndEnabled)
            fx.Push();
        else
            PushZero();
    }

    void Push()
    {
        int n = Mathf.Min(splats.Count, MaxSplats);
        for (int i = 0; i < MaxSplats; i++)
        {
            if (i < n)
            {
                Splat s = splats[i];
                float fadeStart = bloodLifetime * 0.6f;
                float fade = s.age < fadeStart ? 1f : 1f - (s.age - fadeStart) / (bloodLifetime - fadeStart);
                splatA[i] = new Vector4(s.pos.x, s.pos.y, s.size, s.rot);
                splatB[i] = new Vector4(s.seed, s.age, s.strength * Mathf.Clamp01(fade), 0f);
            }
            else
            {
                splatA[i] = Vector4.zero;
                splatB[i] = Vector4.zero;
            }
        }

        Shader.SetGlobalVectorArray(SplatAId, splatA);
        Shader.SetGlobalVectorArray(SplatBId, splatB);
        Shader.SetGlobalFloat(SplatCountId, n);
        Shader.SetGlobalFloat(HitFlashId, hitFlash);
        Shader.SetGlobalFloat(LowHealthId, lowHealth);
        Shader.SetGlobalFloat(InsanityId, shownInsanity);
        Shader.SetGlobalVectorArray(WatchersId, watcherCount > 0 ? watchers : zeroWatchers);
        Shader.SetGlobalFloat(WatcherCountId, watcherCount);
        Shader.SetGlobalFloat(DeathId, death);
    }

    static void PushZero()
    {
        Shader.SetGlobalVectorArray(SplatAId, zeroSplats);
        Shader.SetGlobalVectorArray(SplatBId, zeroSplats);
        Shader.SetGlobalFloat(SplatCountId, 0f);
        Shader.SetGlobalFloat(HitFlashId, 0f);
        Shader.SetGlobalFloat(LowHealthId, 0f);
        Shader.SetGlobalFloat(InsanityId, 0f);
        Shader.SetGlobalVectorArray(WatchersId, zeroWatchers);
        Shader.SetGlobalFloat(WatcherCountId, 0f);
        Shader.SetGlobalFloat(DeathId, 0f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic()
    {
        if (hooked) RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        hooked = false;
    }
}