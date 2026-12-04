using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.SoundSystem
{
    [RequireComponent(typeof(SoundEmitter))]
    public class ObjectSoundEmitter : MonoBehaviour
    {
        [Header("Som deste objeto")]
        [SerializeField] private SoundEntry objectSound;
        [SerializeField] private float minImpactForce = 1f;
        [SerializeField] private float maxLoudnessOnImpact = 15f;

        private SoundEmitter _soundEmitter;

        private void Awake()
        {
            _soundEmitter = GetComponent<SoundEmitter>();
            _soundEmitter.ServerOnly = true;
        }

        public void EmitImpact(float impactSpeed)
        {
            if (impactSpeed < minImpactForce) return;

            var loudness = Mathf.Clamp(impactSpeed * 0.8f, 0f, maxLoudnessOnImpact);
            _soundEmitter.EmitSound(objectSound.id, loudness);
        }
    }
}