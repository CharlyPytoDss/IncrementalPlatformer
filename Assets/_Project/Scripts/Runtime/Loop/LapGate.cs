using Game.Player;
using UnityEngine;

namespace Game.Loop
{
    public enum LapGateType
    {
        Start,
        Finish,
    }

    /// <summary>Zone trigger de départ ou d'arrivée de la boucle.</summary>
    [RequireComponent(typeof(Collider))]
    public class LapGate : MonoBehaviour
    {
        public LapGateType type;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null || LapManager.Instance == null) return;
            if (type == LapGateType.Start) LapManager.Instance.StartLap();
            else LapManager.Instance.FinishLap();
        }
    }
}
