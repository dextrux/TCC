using System.Reflection;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.ShaderSystem;
using UnityEngine;


public class PlayerScreenEffectsBinder : MonoBehaviour
{
    [Header("Qual Camera")]
    [Tooltip("Se voce ja sabe qual e a camera, arraste aqui. Se vazio, procura sozinho")]
    [SerializeField] private Camera specificCamera;
    [Tooltip("Procura primeiro uma camera dentro do player; se nao achar, usa a Main Camera (tag MainCamera)")]
    [SerializeField] private bool useMainCameraIfNoneInside = true;

    [Header("Multiplayer")]
    [Tooltip("So liga no player local (usa o isLocalPlayer do NetworkIdentity, se existir)")]
    [SerializeField] private bool onlyLocalPlayer = true;

    [Header("Teste")]
    [SerializeField] private bool debugKeys = true;

    /// <summary>O efeito ja ligado (null ate a camera aparecer).</summary>
    public PlayerScreenEffects Effects { get; private set; }

    private Component netIdentity;
    private PropertyInfo isLocalProp;

    void Awake()
    {
        // acha o NetworkIdentity do Mirror (ou parecido) sem depender do pacote
        foreach (var c in GetComponentsInParent<Component>())
        {
            if (c == null) continue;
            PropertyInfo prop = c.GetType().GetProperty("isLocalPlayer", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                netIdentity = c;
                isLocalProp = prop;
                break;
            }
        }
    }

    void Update()
    {
        if (Effects != null) return;
        if (onlyLocalPlayer && !IsLocal()) return;

        Camera cam = FindCamera();
        if (cam != null) Bind(cam);
    }

    /// <summary>Liga o efeito numa camera especifica (ex.: chamado pelo seu script que cria a camera).</summary>
    public PlayerScreenEffects Bind(Camera cam)
    {
        Effects = PlayerScreenEffects.Attach(cam, transform, debugKeys);
        return Effects;
    }

    Camera FindCamera()
    {
        if (specificCamera != null) return specificCamera;
        Camera inside = GetComponentInChildren<Camera>();
        if (inside != null && inside.enabled) return inside;
        return useMainCameraIfNoneInside ? Camera.main : null;
    }

    bool IsLocal()
    {
        if (netIdentity == null) return true; // sem rede: e sempre o local
        return (bool)isLocalProp.GetValue(netIdentity);
    }
}
