using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace CoreDomain.GameDomain.Scripts.AudioSystem
{
    public class AudioSlider : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private AudioCategory category;

        private IAudioManager _audioManager;

        [Inject]
        public void Construct(IAudioManager audioManager)
        {
            _audioManager = audioManager;

            Debug.Log($"AudioManager recebido: {_audioManager != null}");
        }

        private void Start()
        {
            if (!AudioConfigure()) return;
            
            slider.minValue = 0f;
            slider.maxValue = 1f;

            slider.onValueChanged.AddListener(SetVolume);
            SetVolume(slider.value);
        }

        private bool AudioConfigure()
        {
            if (_audioManager != null) return true;

            foreach (var context in FindObjectsByType<SceneContext>(FindObjectsSortMode.None))
            {
                var container = context.Container;
                if (container == null) continue;

                var manager = container.TryResolve<IAudioManager>();
                if (manager == null) continue;

                _audioManager = manager;
                return true;
            }

            return false;
        }

        private void SetVolume(float value)
        {
            _audioManager.SetCategoryVolume(category, value);
        }

        private void OnDestroy()
        {
            slider.onValueChanged.RemoveListener(SetVolume);
        }
    }
}