using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.PlayerLoop;
using Mirror;
using DG.Tweening;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.SoundSystem;

public class Matinta : NetworkBehaviour
{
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

    public int maxOferendas;
    public float walkTime;

    public float forca;

    public Vector3 posTeleporte;
    public float currentTimer;
    public float maxTimer;

    public void UsarRecursoMatinta()
    {
        cafe = Random.Range(0, cafeMax);
        hortela = Random.Range(0, hortelaMax);
        cabaca = Random.Range(0, cabacaMax);
        peixe = Random.Range(0, peixeMax);
        estatuas = Random.Range(0, estatuasMax);

        if (cafe < 0 || hortela < 0 || cabaca < 0 || peixe < 0 || estatuas < 0) {
            currentTimer = 0;
        }
    }

    [Server]
    public void ChamarMatinta()
    {
        posTeleporte = FindAnyObjectByType<MirrorPlayerView>().transform.position;
        transform.DOMove(posTeleporte, walkTime);
    }

    [Server]
    public void DistracaoMatinta()
    {
        gameObject.GetComponent<SoundEmitter>().EmitNoise(forca);
    }

    void Update()
    {
        currentTimer += Time.deltaTime;
        if ((cafe < 0 || hortela < 0 || cabaca < 0 || peixe < 0 || estatuas < 0) && currentTimer > maxTimer) {
            ChamarMatinta();
            DistracaoMatinta();
        }
            if (Input.GetKey(KeyCode.Z))
        {
            //Chamar matinta
            UsarRecursoMatinta();
            ChamarMatinta();
        }

        if (Input.GetKey(KeyCode.X))
        {
            UsarRecursoMatinta();
            DistracaoMatinta();
        }
    }
}
