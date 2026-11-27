using Game.Player;
using UnityEngine;

namespace Game.Loop
{
    /// <summary>Obstacle mortel (piques, lave…). Le collider doit être en trigger.</summary>
    [RequireComponent(typeof(Collider))]
    public class Hazard : MonoBehaviour
    {
        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other) => TryKill(other);
        void OnTriggerStay(Collider other) => TryKill(other);

        static void TryKill(Collider other)
        {
            var respawn = other.GetComponentInParent<PlayerRespawn>();
            if (respawn != null) respawn.Kill();
        }
    }
}
