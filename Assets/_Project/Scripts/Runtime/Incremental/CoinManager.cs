using System;
using System.Collections.Generic;
using Game.Core;
using Game.Loop;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Gère les pièces de la scène : active les N premières (N = niveau de l'upgrade "Pièces"),
    /// les fait réapparaître à chaque tour et compte celles ramassées pendant le tour en cours.
    /// </summary>
    public class CoinManager : MonoBehaviour
    {
        public static CoinManager Instance { get; private set; }

        [Tooltip("Le joueur (pour l'aimant).")]
        [SerializeField] Transform player;

        readonly List<Coin> _coins = new();
        int _activeCount = -1;

        public Transform Player => player;
        public int CollectedThisLap { get; private set; }
        public int ActiveCount => Mathf.Max(0, _activeCount);
        public float MagnetRange => GameManager.Instance != null ? GameManager.Instance.Progression.MagnetRange : 0f;

        public event Action<Coin> CoinCollected;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void Start()
        {
            _coins.AddRange(FindObjectsByType<Coin>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            _coins.Sort((a, b) => a.order.CompareTo(b.order));
            if (LapManager.Instance != null) LapManager.Instance.LapStarted += ResetCoins;
            ResetCoins();
        }

        void OnDestroy()
        {
            if (LapManager.Instance != null) LapManager.Instance.LapStarted -= ResetCoins;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            // Un achat de l'upgrade fait apparaître la nouvelle pièce tout de suite.
            int wanted = GameManager.Instance != null ? GameManager.Instance.Progression.CoinCount : 0;
            if (wanted != _activeCount) ResetCoins();
        }

        /// <summary>Fait réapparaître les pièces débloquées et remet le compteur du tour à zéro.</summary>
        public void ResetCoins()
        {
            _activeCount = GameManager.Instance != null ? GameManager.Instance.Progression.CoinCount : 0;
            CollectedThisLap = 0;
            foreach (var c in _coins) c.SetAvailable(c.order <= _activeCount);
        }

        public void Collect(Coin coin)
        {
            CollectedThisLap++;
            CoinCollected?.Invoke(coin);
        }
    }
}
