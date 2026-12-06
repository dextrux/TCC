using System;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces;
using Mirror;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.Scripts.AudioSystem
{
    public class AudioEmitter : NetworkBehaviour, IAudioEmitter
    {
        [SerializeField] private AudioEventId defaultEvent;
        [Tooltip("Ponto de onde o som sai. Se vazio, usa a posicao deste objeto")]
        [SerializeField] private Transform soundOrigin;

        private IAudioManager _audioManager;
        
        [Inject]
        public void Construct([InjectOptional] IAudioManager audioManager)
        {
            _audioManager = audioManager;
        }

        private Vector3 Origin => (soundOrigin != null ? soundOrigin : transform).position;

        /// <summary>Toca o som. Pode ser chamado de qualquer lugar do codigo.</summary>
        public void EmitAudio(AudioEventId id) => EmitAudio(id, 1f);

        private void EmitAudio(AudioEventId id, float volumeMultiplier)
        {
            if (id == AudioEventId.None) return;

            volumeMultiplier = Mathf.Clamp01(volumeMultiplier);

            if (isServer)
            {
                RpcPlay(id, Origin, volumeMultiplier); // servidor/host: espalha para todos
            }
            else if (isClient)
            {
                CmdEmit(id, volumeMultiplier); // cliente: pede ao servidor
            }
            else
            {
                PlayLocal(id, Origin, volumeMultiplier); // offline ou objeto ainda nao spawnado
            }
        }

        /// <summary>Toca o som padrao configurado no Inspector.</summary>
        public void EmitDefault() => EmitAudio(defaultEvent);

        /// <summary>Toca pelo nome do AudioEventId (ex.: "EnemyAlert"). Util em UnityEvents e botoes.</summary>
        public void EmitByName(string idName)
        {
            if (TryParseId(idName, out var id))
                EmitAudio(id);
        }

        /// <summary>
        /// Para Animation Events (passe o nome do AudioEventId como String). Emite uma unica vez,
        /// mesmo que o Animator rode em varias maquinas (veja ShouldEmitFromAnimation).
        /// </summary>
        public void EmitOnAnimation(string idName)
        {
            if (!ShouldEmitFromAnimation()) return;
            EmitByName(idName);
        }

#region AnimationEvents (compatibilidade com as animacoes ja configuradas)
        public void EmitFootstepOnAnimation() => EmitOnAnimation(nameof(AudioEventId.Footstep));
        public void EmitDoorOpenOnAnimation() => EmitOnAnimation(nameof(AudioEventId.DoorOpen));
        public void EmitDoorCloseOnAnimation() => EmitOnAnimation(nameof(AudioEventId.DoorClose));
#endregion AnimationEvents

        private bool ShouldEmitFromAnimation()
        {
            if (!isServer && !isClient) return true;
            if (isLocalPlayer) return true;
            return isServer && connectionToClient == null;
        }

#region Rede
        [Command(requiresAuthority = false)]
        private void CmdEmit(AudioEventId id, float volumeMultiplier, NetworkConnectionToClient sender = null)
        {
            var manager = GetAudioManager();
            if (manager == null || !manager.TryGetNetworkSettings(id, out _, out var allowedFromClient))
            {
                Debug.LogWarning($"[AudioEmitter] Som '{id}' nao esta no registro do servidor.", this);
                return;
            }

            if (!allowedFromClient)
            {
                Debug.LogWarning($"[AudioEmitter] Cliente pediu '{id}', mas ele so pode ser emitido pelo servidor.", this);
                return;
            }

            // A posicao vem do servidor, nao do cliente
            RpcPlay(id, Origin, Mathf.Clamp01(volumeMultiplier));
        }

        [ClientRpc]
        private void RpcPlay(AudioEventId id, Vector3 position, float volumeMultiplier)
        {
            PlayLocal(id, position, volumeMultiplier);
        }
#endregion Rede

        private void PlayLocal(AudioEventId id, Vector3 position, float volumeMultiplier)
        {
            var manager = GetAudioManager();
            if (manager == null)
            {
                Debug.LogWarning("[AudioEmitter] IAudioManager nao encontrado.", this);
                return;
            }

            manager.ReportSignal(new AudioSignal(id, position, gameObject, volumeMultiplier));
        }

        private IAudioManager GetAudioManager()
        {
            if (_audioManager != null) return _audioManager;

            if (ProjectContext.HasInstance)
                _audioManager = ProjectContext.Instance.Container.TryResolve<IAudioManager>();

            if (_audioManager != null) return _audioManager;

            foreach (var context in FindObjectsByType<SceneContext>(FindObjectsSortMode.None))
            {
                var container = context.Container;
                if (container == null) continue;

                _audioManager = container.TryResolve<IAudioManager>();
                if (_audioManager != null) break;
            }

            return _audioManager;
        }

        private bool TryParseId(string idName, out AudioEventId id)
        {
            if (Enum.TryParse(idName, true, out id) && id != AudioEventId.None)
                return true;

            Debug.LogWarning($"[AudioEmitter] '{idName}' nao e um AudioEventId valido.", this);
            return false;
        }

        [ContextMenu("Emitir audio padrao")]
        private void DebugEmitDefault()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[AudioEmitter] So funciona em Play Mode.");
                return;
            }

            EmitDefault();
        }
    }
}