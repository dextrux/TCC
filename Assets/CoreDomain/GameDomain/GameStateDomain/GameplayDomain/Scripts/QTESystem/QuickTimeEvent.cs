
using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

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

    private bool serverQTEActive;
    private bool localQTEActive;
    private bool inputSent;

    private float localDeadline;
    private string currentAreaId;

    public bool IsQTEActive => localQTEActive;

    public event Action<string> QteSucceeded;
    public event Action<string> QteSucceededOnClients;
    public event Action<string, bool> QteFinished;

    public void ShowInteractionPrompt()
    {
        if (qteUI != null)
            qteUI.ShowInteractionPrompt();
    }
    public void HideInteractionPrompt()
    {
        if (qteUI != null)
            qteUI.HideInteractionPrompt();
    }

    // Chama pelo QteTrigger quando o jogador aperta F.
    public void StartQTE(string areaId)
    {
        if (!isClient || string.IsNullOrEmpty(areaId))
            return;

        CmdStartQTE(areaId);
    }

    private void Update()
    {
        if (isServer && serverQTEActive)
            CheckTimeouts();

        if (!isClient || !localQTEActive)
            return;

        // CANCELA O QTE COM A TECLA F AQUI.
        // A implementação do cancelamento será adicionada depois.

        UpdateLocalInput();
    }

    [Command(requiresAuthority = false)]
    private void CmdStartQTE(
        string areaId,
        NetworkConnectionToClient sender = null)
    {
        if (sender == null || sender.identity == null)
            return;

        if (serverQTEActive)
            return;

        if (string.IsNullOrEmpty(areaId))
            return;

        if (sequenceLength <= 0 || timePerKey <= 0f)
            return;

        participants.Clear();

        currentAreaId = areaId;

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

        sequence = new KeyCode[sequenceLength];

        for (int i = 0; i < sequenceLength; i++)
        {
            sequence[i] = possibleKeys[
                UnityEngine.Random.Range(0, possibleKeys.Length)
            ];
        }

        serverQTEActive = true;

        foreach (PlayerProgress progress in participants.Values)
        {
            progress.CurrentStep = 0;
            progress.Completed = false;

            SendNextKey(progress);
        }

        Debug.Log(
            $"[QTE] Iniciado | Modo: {qteMode} | Área: {currentAreaId}"
        );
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
            HandlePlayerFailure(progress);
            return;
        }

        KeyCode expectedKey = sequence[progress.CurrentStep];

        if ((KeyCode)pressedKey != expectedKey)
        {
            HandlePlayerFailure(progress);
            return;
        }

        progress.CurrentStep++;

        // Jogador terminou a sequência.
        if (progress.CurrentStep >= sequenceLength)
        {
            progress.Completed = true;

            TargetShowWaiting(progress.Connection);

            if (qteMode == QTEType.Individual)
            {
                FinishServerQTE(true);
                return;
            }

            CheckWorldSuccess();
            return;
        }

        SendNextKey(progress);
    }

    [Server]
    private void HandlePlayerFailure(PlayerProgress progress)
    {
        if (!serverQTEActive)
            return;

        if (qteMode == QTEType.World)
        {
            FinishServerQTE(false);
            return;
        }

        if (progress.Connection != null &&
            progress.Connection.identity != null)
        {
            TargetShowResult(
                progress.Connection,
                "VOCÊ FALHOU! TENTE NOVAMENTE",
                false,
                currentAreaId
            );
        }

        Debug.Log("[QTE] Jogador falhou no modo Individual.");

        StopServerQTE();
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
        PlayerProgress failedPlayer = null;

        foreach (PlayerProgress progress in participants.Values)
        {
            if (progress.Completed)
                continue;

            if (progress.Connection == null ||
                progress.Connection.identity == null ||
                Time.time > progress.Deadline)
            {
                failedPlayer = progress;
                break;
            }
        }

        if (failedPlayer != null)
            HandlePlayerFailure(failedPlayer);
    }

    [Server]
    private void FinishServerQTE(bool success)
    {
        if (!serverQTEActive)
            return;

        string result = success ? "SUCESSO!" : "VOCÊ FALHOU! TENTE NOVAMENTE";

        foreach (PlayerProgress progress in participants.Values)
        {
            if (progress.Connection == null ||
                progress.Connection.identity == null)
                continue;

            TargetShowResult(
                progress.Connection,
                result,
                success,
                currentAreaId
            );
        }

        if (success)
            RpcNotifyQteSucceededOnClients(currentAreaId);

        Debug.Log("[QTE] Resultado: " + result);

        StopServerQTE();
    }

    [Server]
    private void StopServerQTE()
    {
        serverQTEActive = false;

        participants.Clear();
        sequence = null;
        currentAreaId = null;
    }

    [TargetRpc]
    private void TargetShowResult(
        NetworkConnectionToClient target,
        string message,
        bool success,
        string areaId)
    {
        localQTEActive = false;
        inputSent = false;

        if (qteUI != null)
            qteUI.ShowResult(message);

        if (success)
            QteSucceeded?.Invoke(areaId);

        QteFinished?.Invoke(areaId, success);
    }

    [ClientRpc]
    private void RpcNotifyQteSucceededOnClients(string areaId)
    {
        QteSucceededOnClients?.Invoke(areaId);
    }
}
