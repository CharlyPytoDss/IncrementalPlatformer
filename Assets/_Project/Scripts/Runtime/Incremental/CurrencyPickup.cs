using Game.Player;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>Collectible qui donne de la monnaie au contact du joueur.</summary>
    [RequireComponent(typeof(Collider))]
    public class CurrencyPickup : MonoBehaviour
    {
        public double value = 1;
        public float spinSpeed = 90f;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponentInParent<PlayerController>()) return;
            if (GameState.Instance != null) GameState.Instance.AddCurrency(value);
            Destroy(gameObject);
        }
    }
}
