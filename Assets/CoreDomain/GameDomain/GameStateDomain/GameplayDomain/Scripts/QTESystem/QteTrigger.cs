using System;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public class QteTrigger : MonoBehaviour
    {
        private QuickTimeEvent _event;

        private void Start()
        {
            _event = FindAnyObjectByType(typeof(QuickTimeEvent)) as QuickTimeEvent;
        }

        private void OnTriggerEnter(Collider other)
        {
            Debug.Log("QteTrigger");
            _event.StartQTE();
        }
    }
}
