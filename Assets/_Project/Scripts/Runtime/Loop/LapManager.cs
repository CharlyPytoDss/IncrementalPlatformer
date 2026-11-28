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
        /// <summary>Boucle du tour en cours, ou du dernier tour (0 = niveau 1).</summary>
        public int CurrentLoop { get; private set; }

        /// <summary>Point de réapparition après la fin ou l'annulation d'un tour : la ligne de départ de cette boucle.</summary>
        Vector3? _loopStartPoint;

        public event Action LapStarted;
        /// <summary>Tour annulé : le joueur est revenu sur la ligne de départ sans passer par l'arrivée.</summary>
        public event Action LapCancelled;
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

        /// <summary>Appelé par la ligne de départ quand le joueur la franchit vers le parcours.</summary>
        public void StartLap() => StartLap(0, null);

        /// <summary>
        /// Démarre un tour de la boucle donnée. La position de la ligne de départ devient le point de réapparition
        /// (en cas de mort avant le premier checkpoint). Démarrer une autre boucle annule le tour en cours.
        /// </summary>
        public void StartLap(int loop, Vector3? startPoint)
        {
            if (IsRunning && loop != CurrentLoop) CancelLap();
            CurrentLoop = loop;
            _loopStartPoint = startPoint;
            if (respawn != null && startPoint.HasValue) respawn.SetCheckpoint(startPoint.Value);
            Checkpoint.DeactivateAll();

            IsRunning = true;
            IsClean = true;
            CurrentTime = 0f;
            _sampleTimer = 0f;
            _recording = new LapRecording(sampleInterval);
            Sample();
            if (respawn != null) respawn.RefillShields();
            LapStarted?.Invoke();
        }

        /// <summary>
        /// Appelé quand le joueur revient sur la ligne de départ pendant un tour :
        /// le tour ne rapporte rien et ne peut pas devenir le record. La série n'est pas cassée.
        /// </summary>
        public void CancelLap()
        {
            if (!IsRunning) return;
            IsRunning = false;
            _recording = null;
            ResetRespawnToLoopStart();
            LapCancelled?.Invoke();
        }

        void ResetRespawnToLoopStart()
        {
            if (respawn != null)
            {
                if (_loopStartPoint.HasValue) respawn.SetCheckpoint(_loopStartPoint.Value);
                else respawn.ResetCheckpointToSpawn();
            }
            Checkpoint.DeactivateAll();
        }

        /// <summary>Appelé par la ligne d'arrivée du niveau 1.</summary>
        public void FinishLap() => FinishLap(0);

        /// <summary>Appelé par une ligne d'arrivée. Ignoré si aucun tour de cette boucle n'est en cours.</summary>
        public void FinishLap(int loop)
        {
            if (!IsRunning || loop != CurrentLoop) return;
            Sample();
            IsRunning = false;

            int coins = CoinManager.Instance != null ? CoinManager.Instance.CollectedThisLap : 0;
            var result = new LapResult(CurrentTime, IsClean, _recording, coins, loop);
            _recording = null;

            ResetRespawnToLoopStart();

            if (GameManager.Instance != null) GameManager.Instance.CompleteLap(result);
            LapFinished?.Invoke(result);
        }
    }
}
