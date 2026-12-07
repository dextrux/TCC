using System;
using CoreDomain.Scripts.Services.NetworkServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.ShaderSystem
{
    [RequireComponent(typeof(Camera))]
    public class PlayerScreenEffects : MonoBehaviour
    {
        [Header("Jogador")]
        [Tooltip("Raiz do jogador desta camera. Se vazio, procura um CharacterController nos pais, senao usa a raiz")]
        [SerializeField] private Transform playerRoot;

        [Header("Sanidade (0 = normal, 1 = totalmente insano)")]
        [Range(0f, 1f)] public float insanity;
        [Tooltip("Velocidade da transicao da visao turva")]
        [SerializeField] private float insanitySmoothing = 1.5f;

        [Header("Morte")]
        [Tooltip("Quanto tempo leva da hora que morre ate a tela ficar preta")]
        [SerializeField] private float deathDuration = 3f;
        [Tooltip("Chamado quando a tela termina de apagar")]
        public UnityEvent onDeathFinished;

        [Header("Teste (teclado)")]
        [Tooltip("J/K = -/+ sanidade | M = morrer / reviver")]
        [SerializeField] private bool debugKeys = false;

        // ---------- estado ----------
        private Camera cam;
        private SanityPlayerView boundSanity;
        private INetworkDeathService deathService;
        private float shownInsanity;
        private bool dying;
        private float death;
        private bool deathFinished;

        public Transform PlayerRoot => playerRoot;
        public bool IsDying => dying;
        public bool IsDead => deathFinished;
        public Camera Camera => cam;

        /// <summary>O efeito da camera do jogador local (o ultimo ligado).</summary>
        public static PlayerScreenEffects Local { get; private set; }

        /// <summary>Coloca (ou reaproveita) o efeito numa camera criada durante o jogo e liga ao jogador.</summary>
        public static PlayerScreenEffects Attach(Camera camera, Transform player, bool debugKeys = false, INetworkDeathService deathService = null)
        {
            if (camera == null) return null;
            if (!camera.TryGetComponent(out PlayerScreenEffects fx)) fx = camera.gameObject.AddComponent<PlayerScreenEffects>();
            fx.SetPlayerRoot(player);
            fx.debugKeys = debugKeys;
            fx.Revive();
            if (deathService != null) fx.BindDeathService(deathService);
            return fx;
        }
        public Func<int, bool> DeathFilter;

        public void SetPlayerRoot(Transform root)
        {
            if (root == null) return;
            playerRoot = root;
            if (isActiveAndEnabled) BindSanity(FindSanity());
        }

        public void SetDebugKeys(bool on) => debugKeys = on;

        // ---------- ligacao por eventos ----------
        public void BindSanity(SanityPlayerView sanity)
        {
            if (boundSanity == sanity) return;

            UnbindSanity();
            boundSanity = sanity;
            if (boundSanity == null) return;

            boundSanity.SanityChanged += OnSanityChanged;
            RefreshInsanity(); // valor atual, caso o hook nao tenha disparado ainda
        }

        public void UnbindSanity()
        {
            if (boundSanity == null) return;
            boundSanity.SanityChanged -= OnSanityChanged;
            boundSanity = null;
        }

        private void OnSanityChanged(float _) => RefreshInsanity();

        // sanidade 1 = sao, 0 = sem sanidade -> insanity e o inverso
        private void RefreshInsanity()
        {
            if (boundSanity != null)
                SetInsanity(1f - boundSanity.NormalizedSanity);
        }

        private SanityPlayerView FindSanity()
        {
            return playerRoot != null ? playerRoot.GetComponentInChildren<SanityPlayerView>(true) : null;
        }
    
        private void BindDeathService(INetworkDeathService service)
        {
            if (deathService == service) return;
        
            if (isActiveAndEnabled) UnsubscribeDeath();
            deathService = service;
            if (isActiveAndEnabled) SubscribeDeath();
        }

        private void SubscribeDeath()
        {
            if (deathService == null) return;
            
            deathService.GameOver += OnGameOver;
        }

        private void UnsubscribeDeath()
        {
            if (deathService != null) deathService.GameOver -= OnGameOver;
        }

        private void OnGameOver(int killedConnectionId)
        {
            if (DeathFilter != null && !DeathFilter(killedConnectionId))
                return;
            
            Die();
        }

        // ---------- API ----------

        private void SetInsanity(float value) => insanity = Mathf.Clamp01(value);

        /// <summary>Comeca o efeito de morte. duration (opcional) sobrescreve o Death Duration.</summary>
        public void Die(float duration = -1f)
        {
            if (dying) return;
            if (duration > 0f) deathDuration = duration;
            dying = true;
            deathFinished = false;
            death = 0f;
        }

        /// <summary>Volta a tela ao normal (respawn). A insanidade continua vindo da sanidade do jogador.</summary>
        public void Revive()
        {
            dying = false;
            deathFinished = false;
            death = 0f;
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
            Revive();
            BindSanity(FindSanity());
            SubscribeDeath();
        }

        void OnDisable()
        {
            UnbindSanity();
            UnsubscribeDeath();
            if (Local == this) Local = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (debugKeys) DebugInput();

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
        }

        void DebugInput()
        {
            if (Input.GetKeyDown(KeyCode.J)) insanity = Mathf.Clamp01(insanity - 0.2f);
            if (Input.GetKeyDown(KeyCode.K)) insanity = Mathf.Clamp01(insanity + 0.2f);
            if (Input.GetKeyDown(KeyCode.M)) { if (dying) Revive(); else Die(); }
        }

        // ---------- envio por camera ----------

        private const int MaxSplats = 6;
        private const int MaxWatchers = 4;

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

        // Sangue, vida baixa e inimigos ficam zerados por enquanto; so sanidade e morte sao enviadas.
        void Push()
        {
            PushZero();
            Shader.SetGlobalFloat(InsanityId, shownInsanity);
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
}