using System;
using Game.Core;
using Game.Incremental;
using Game.Player;
using UnityEngine;

namespace Game.Loop
{
    /// <summary>
    /// Gère la boucle : départ (lance le chrono + l'enregistrement), arrivée (valide le tour),
    /// et marque le tour comme "non propre" si le joueur meurt.
    /// </summary>
    public class LapManager : MonoBehaviour
    {
        public static LapManager Instance { get; private set; }

        [SerializeField] PlayerController player;
        [SerializeField] PlayerRespawn respawn;
        [Tooltip("Intervalle d'enregistrement du trajet (secondes). 0.02 = 50 positions/seconde.")]
        [SerializeField] float sampleInterval = 0.02f;

        LapRecording _recording;
        float _sampleTimer;

        public bool IsRunning { get; private set; }
        public bool IsClean { get; private set; }
        public float CurrentTime { get; private set; }

        public event Action LapStarted;
        public event Action<LapResult> LapFinished;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnEnable() { if (respawn != null) respawn.Died += OnPlayerDied; }
        void OnDisable() { if (respawn != null) respawn.Died -= OnPlayerDied; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnPlayerDied()
        {
            if (IsRunning) IsClean = false;
        }

        void Update()
        {
            if (IsRunning) CurrentTime += Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (!IsRunning) return;
            _sampleTimer += Time.fixedDeltaTime;
            while (_sampleTimer >= sampleInterval)
            {
                _sampleTimer -= sampleInterval;
                Sample();
            }
        }

        void Sample()
        {
            Vector3 p = player.transform.position;
            _recording.AddSample(new Vector2(p.x, p.y), player.FacingLeft, (byte)player.State);
        }

        /// <summary>Appelé par la ligne de départ. Repasser la ligne relance un tour à zéro.</summary>
        public void StartLap()
        {
            IsRunning = true;
            IsClean = true;
            CurrentTime = 0f;
            _sampleTimer = 0f;
            _recording = new LapRecording(sampleInterval);
            Sample();
            if (respawn != null) respawn.RefillShields();
            LapStarted?.Invoke();
        }

        /// <summary>Appelé par la ligne d'arrivée. Ignoré si aucun tour n'est en cours.</summary>
        public void FinishLap()
        {
            if (!IsRunning) return;
            Sample();
            IsRunning = false;

            int coins = CoinManager.Instance != null ? CoinManager.Instance.CollectedThisLap : 0;
            var result = new LapResult(CurrentTime, IsClean, _recording, coins);
            _recording = null;

            if (respawn != null) respawn.ResetCheckpointToSpawn();
            Checkpoint.DeactivateAll();

            if (GameManager.Instance != null) GameManager.Instance.CompleteLap(result);
            LapFinished?.Invoke(result);
        }
    }
}
