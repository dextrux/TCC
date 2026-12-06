using Unity.Netcode;
using UnityEngine;


public class LocalPlayerOnly : MonoBehaviour
{
    [Tooltip("Câmera do jogador, se ela já existir dentro do prefab. Se preenchida, é a forma usada para decidir.")]
    [SerializeField] Camera ownerCamera;

    [Tooltip("Onde a câmera é colocada quando o jogo começa (ex.: CameraPivot). " +
             "Este personagem é considerado 'meu' quando a câmera principal está dentro desse objeto.")]
    [SerializeField] Transform cameraAnchor;

    [Tooltip("Renderers que só o jogador local vê. Vazio = pega todos deste objeto e dos filhos.")]
    [SerializeField] Renderer[] targets;

    [Tooltip("Objetos extras para ligar/desligar junto.")]
    [SerializeField] GameObject[] extraObjects;

    NetworkObject _netObj;
    bool _visible = true;
    bool _initialized;

    void Awake()
    {
        if (targets == null || targets.Length == 0)
            targets = GetComponentsInChildren<Renderer>(true);
        Apply(false);
    }

    void LateUpdate()
    {
        Apply(IsLocal());
    }

    bool IsLocal()
    {
        // 1. Pela câmera
        if (ownerCamera != null)
            return ownerCamera.isActiveAndEnabled;

        // 1b. Pela câmera colocada em tempo de jogo dentro do CameraPivot
        if (cameraAnchor != null)
        {
            var main = Camera.main;
            return main != null && main.transform.IsChildOf(cameraAnchor);
        }

        // 2. Pela rede (o PlayerView pode ser encaixado no objeto de rede depois de criado)
        if (_netObj == null)
            _netObj = GetComponentInParent<NetworkObject>(true);

        if (_netObj != null && _netObj.IsSpawned)
            return _netObj.IsOwner;

        // Fora de partida (ex.: testando no editor sem rede): mostra
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return true;

        return false;
    }

    void Apply(bool visible)
    {
        if (_initialized && visible == _visible) return;
        _initialized = true;
        _visible = visible;

        foreach (var r in targets)
            if (r != null) r.enabled = visible;

        if (extraObjects != null)
            foreach (var go in extraObjects)
                if (go != null) go.SetActive(visible);
    }
}
