using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Data;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface;
using UnityEngine;
using Mirror;
using DG.Tweening;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.SoundSystem;
using Zenject;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;

public class Matinta : NetworkBehaviour {
    public int cafe;
    public int hortela;
    public int cabaca;
    public int peixe;
    public int estatuas;

    public int cafeMax;
    public int hortelaMax;
    public int cabacaMax;
    public int peixeMax;
    public int estatuasMax;

    private IInventoryManager _inventoryManager;

    public int maxOferendas;
    public float walkTime;

    public float forca;

    public Vector3 posTeleporte;
    public float currentTimer;
    public float maxTimer;

    [Inject]
    public void Construct(IInventoryManager inventoryManager) {
        _inventoryManager = inventoryManager;
    }

    public void UsarRecursoMatinta() {
        _inventoryManager.TryTakeRandomOffering(0, out var taken, false);
        if (_inventoryManager.GetOfferingCount(0, 1247950724) < 0 || _inventoryManager.GetOfferingCount(0, -408475596) < 0 ||
            _inventoryManager.GetOfferingCount(0, 621972944) < 0 || _inventoryManager.GetOfferingCount(0, -881872695) < 0) {
            currentTimer = 0;
        }
    }

    [Server]
    public void ChamarMatinta() {
        posTeleporte = FindAnyObjectByType<MirrorPlayerView>().transform.position;
        transform.DOMove(posTeleporte, walkTime);
    }

    [Server]
    public void DistracaoMatinta() {
        gameObject.GetComponent<SoundEmitter>().EmitNoise(forca);
        transform.DORotate(transform.rotation.eulerAngles *1.5f, walkTime);
    }

    void Update() {
        currentTimer += Time.deltaTime;
        if ((_inventoryManager.GetOfferingCount(0, 1247950724) < 0 || _inventoryManager.GetOfferingCount(0, -408475596) < 0 ||
            _inventoryManager.GetOfferingCount(0, 621972944) < 0 || _inventoryManager.GetOfferingCount(0, -881872695) < 0)
            && currentTimer > maxTimer) {
            ChamarMatinta();
            DistracaoMatinta();
        }
        if (Input.GetKey(KeyCode.Z)) {
            //Chamar matinta
            UsarRecursoMatinta();
            ChamarMatinta();
        }

        if (Input.GetKey(KeyCode.X)) {
            UsarRecursoMatinta();
            DistracaoMatinta();
        }
    }
}
