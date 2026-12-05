
using System.Collections.Generic;
using UnityEngine;
using Mirror;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem.Models
{
    public class QTEPlayerModel
    {
        public NetworkConnectionToClient Connection { get; private set; }
        public List<KeyCode> Sequence { get; private set; }
        public int CurrentStep { get; private set; }
        public float Deadline { get; set; }
        public bool Completed { get; private set; }

        public QTEPlayerModel(NetworkConnectionToClient connection, float deadline)
        {
            Connection = connection;
            Deadline = deadline;
            Sequence = new List<KeyCode>();
            CurrentStep = 0;
            Completed = false;
        }

        public void AddKey(KeyCode key)
        {
            Sequence.Add(key);
        }

        public bool IsFinished()
        {
            return CurrentStep >= Sequence.Count;
        }

        public bool SubmitKey(KeyCode key)
        {
            if (Completed || IsFinished())
                return false;

            if (Sequence[CurrentStep] != key)
                return false;

            CurrentStep++;

            if (IsFinished())
                Completed = true;

            return true;
        }
    }
}
