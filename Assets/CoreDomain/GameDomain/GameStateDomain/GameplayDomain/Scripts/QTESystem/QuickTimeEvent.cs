using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.Events;

public enum QTEType
{
    Individual,
    World
}

public class QuickTimeEvent : NetworkBehaviour
{
    [Header("Configuração do QTE")]
    [SerializeField] private QTEType qteMode = QTEType.Individual;
    [SerializeField] private int sequenceLength = 5;
    [SerializeField] private float timePerKey = 1f;

    [Header("Referências")]
    [SerializeField] private QuickTimeEventUI qteUI;

    private readonly KeyCode[] possibleKeys =
    {
        KeyCode.W,
        KeyCode.A,
        KeyCode.S,
        KeyCode.D
    };

    private class PlayerProgress
    {
        public NetworkConnectionToClient Connection;
        public int CurrentStep;
        public float Deadline;
        public bool Completed;
    }

    private readonly Dictionary<int, PlayerProgress> participants = new();

    private KeyCode[] sequence;

    [SerializeField] private bool serverQTEActive;
    [SerializeField] private bool localQTEActive;
    private bool inputSent;

    private float localDeadline;

    /// <summary>
    ///  Area (QteTrigger) que iniciou o QTE em andamento. Vazio = iniciado sem area (tecla F)
    /// </summary>
    private string activeAreaId;
    
    public event System.Action<string> QteSucceeded;
    
    public event System.Action<string> QteSucceededOnClients;

    private void Update()
    {
        // Controle do tempo no servidor.
        if (isServer && serverQTEActive)
            CheckTimeouts();

        // Entrada do jogador no cliente.
        if (!isClient)
            return;

        if (!localQTEActive)
        {
            if (Input.GetKeyDown(KeyCode.F))
                CmdStartQTE(string.Empty);

            return;
        }

        UpdateLocalInput();
    }

    public void StartQTE()
    {
        CmdStartQTE(string.Empty);
    }

    // Chamado pelo QteTrigger da area: o servidor guarda quem iniciou para avisar a area certa no fim
    public void StartQTE(string areaId)
    {
        CmdStartQTE(areaId ?? string.Empty);
    }

    [Command(requiresAuthority = false)]
    private void CmdStartQTE(string areaId, NetworkConnectionToClient sender = null)
    {
        if (sender == null || sender.identity == null)
            return;

        if (serverQTEActive)
            return;

        if (sequenceLength <= 0 || timePerKey <= 0f)
            return;

        participants.Clear();

        // Seleciona os participantes.
        if (qteMode == QTEType.Individual)
        {
            AddParticipant(sender);
        }
        else
        {
            foreach (NetworkConnectionToClient connection
                     in NetworkServer.connections.Values)
            {
                if (connection != null && connection.identity != null)
                    AddParticipant(connection);
            }
        }

        if (participants.Count == 0)
            return;

        // O servidor gera a sequência.
        sequence = new KeyCode[sequenceLength];

        for (int i = 0; i < sequenceLength; i++)
        {
            sequence[i] = possibleKeys[
                Random.Range(0, possibleKeys.Length)
            ];
        }

        activeAreaId = areaId;
        serverQTEActive = true;

        // Envia a primeira tecla para cada participante.
        foreach (PlayerProgress progress in participants.Values)
        {
            progress.CurrentStep = 0;
            progress.Completed = false;
            SendNextKey(progress);
        }

        Debug.Log("QTE iniciado: " + qteMode);
    }

    [Server]
    private void AddParticipant(NetworkConnectionToClient connection)
    {
        if (connection == null)
            return;

        if (participants.ContainsKey(connection.connectionId))
            return;

        participants.Add(
            connection.connectionId,
            new PlayerProgress
            {
                Connection = connection,
                CurrentStep = 0,
                Deadline = 0f,
                Completed = false
            }
        );
    }

    [Server]
    private void SendNextKey(PlayerProgress progress)
    {
        progress.Deadline = Time.time + timePerKey;

        KeyCode key = sequence[progress.CurrentStep];

        TargetShowPrompt(
            progress.Connection,
            key.ToString(),
            timePerKey
        );
    }

    [TargetRpc]
    private void TargetShowPrompt(
        NetworkConnectionToClient target,
        string letter,
        float duration)
    {
        localQTEActive = true;
        inputSent = false;
        localDeadline = Time.time + duration;

        if (qteUI != null)
            qteUI.ShowLetter(letter);
    }

    private void UpdateLocalInput()
    {
        float remaining = localDeadline - Time.time;

        if (qteUI != null)
            qteUI.UpdateTimer(remaining / timePerKey);

        if (inputSent)
            return;

        foreach (KeyCode key in possibleKeys)
        {
            if (Input.GetKeyDown(key))
            {
                inputSent = true;
                localQTEActive = false;

                CmdSubmitKey((int)key);
                return;
            }
        }
    }

    [Command(requiresAuthority = false)]
    private void CmdSubmitKey(
        int pressedKey,
        NetworkConnectionToClient sender = null)
    {
        if (!serverQTEActive || sender == null)
            return;

        if (!participants.TryGetValue(
                sender.connectionId,
                out PlayerProgress progress))
            return;

        if (progress.Completed)
            return;

        if (Time.time > progress.Deadline)
        {
            FinishServerQTE(false);
            return;
        }

        KeyCode expectedKey = sequence[progress.CurrentStep];

        if ((KeyCode)pressedKey != expectedKey)
        {
            FinishServerQTE(false);
            return;
        }

        progress.CurrentStep++;

        // Este jogador terminou a sequência.
        if (progress.CurrentStep >= sequenceLength)
        {
            progress.Completed = true;

            TargetShowWaiting(progress.Connection);

            CheckWorldSuccess();
            return;
        }

        // Envia a próxima tecla somente para este jogador.
        SendNextKey(progress);
    }

    [TargetRpc]
    private void TargetShowWaiting(NetworkConnectionToClient target)
    {
        localQTEActive = false;

        if (qteUI != null)
            qteUI.ShowWaiting();
    }

    [Server]
    private void CheckWorldSuccess()
    {
        foreach (PlayerProgress progress in participants.Values)
        {
            if (!progress.Completed)
                return;
        }

        FinishServerQTE(true);
    }

    [Server]
    private void CheckTimeouts()
    {
        foreach (PlayerProgress progress in participants.Values)
        {
            if (!progress.Completed && Time.time > progress.Deadline)
            {
                FinishServerQTE(false);
                return;
            }
        }
    }

    [Server]
    private void FinishServerQTE(bool success)
    {
        if (!serverQTEActive)
            return;

        serverQTEActive = false;

        string result = success ? "SUCESSO!" : "FALHOU!";

        foreach (PlayerProgress progress in participants.Values)
        {
            if (progress.Connection != null)
            {
                TargetShowResult(progress.Connection, result);
            }
        }

        Debug.Log("Resultado do QTE: " + result);

        participants.Clear();
        sequence = null;

        // Avisa a area que iniciou este QTE (so no sucesso)
        string finishedAreaId = activeAreaId;
        activeAreaId = null;

        if (success && !string.IsNullOrEmpty(finishedAreaId))
        {
            QteSucceeded?.Invoke(finishedAreaId);
            RpcQteSucceeded(finishedAreaId);
        }
    }

    [ClientRpc]
    private void RpcQteSucceeded(string areaId)
    {
        QteSucceededOnClients?.Invoke(areaId);
    }

    [TargetRpc]
    private void TargetShowResult(
        NetworkConnectionToClient target,
        string message)
    {
        localQTEActive = false;
        inputSent = false;

        if (qteUI != null)
            qteUI.ShowResult(message);
    }
}