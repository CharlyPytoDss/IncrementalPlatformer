using System;
using System.Collections;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Mort et réapparition du joueur au dernier checkpoint touché.
    /// Les obstacles appellent <see cref="Kill"/> ; tomber sous <see cref="killY"/> tue aussi.
    /// Upgrades gérés ici : boucliers (coups absorbés par tour) et réapparition rapide.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerRespawn : MonoBehaviour
    {
        [Tooltip("Délai avant de réapparaître (secondes), avant l'upgrade de réapparition rapide.")]
        [SerializeField, Min(0f)] float respawnDelay = 0.35f;
        [Tooltip("Tomber sous cette hauteur tue le joueur.")]
        [SerializeField] float killY = -15f;
        [Tooltip("Objet caché pendant la mort (le visuel du joueur).")]
        [SerializeField] GameObject visualRoot;

        [Header("Bouclier")]
        [Tooltip("Durée d'invincibilité après qu'un bouclier a absorbé un coup (secondes).")]
        [SerializeField, Min(0f)] float shieldInvulnerability = 1f;
        [Tooltip("Hauteur du petit rebond quand un bouclier absorbe un coup.")]
        [SerializeField, Min(0f)] float shieldBounceHeight = 1.5f;

        [Header("Valeurs des upgrades (calculées par le GameManager)")]
        [Tooltip("Boucliers rechargés au début de chaque tour.")]
        public int shieldsPerLap;
        [Tooltip("Multiplicateur du délai de réapparition (1 = normal, 0 = instantané).")]
        [Range(0f, 1f)] public float respawnDelayMultiplier = 1f;

        PlayerController _controller;
        bool _dead;
        float _invulnerableUntil;

        public Vector3 SpawnPoint { get; private set; }
        public Vector3 RespawnPoint { get; private set; }
        public bool IsDead => _dead;
        public int ShieldsLeft { get; private set; }
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        public event Action Died;
        public event Action Respawned;
        public event Action ShieldUsed;

        void Awake()
        {
            _controller = GetComponent<PlayerController>();
            SpawnPoint = RespawnPoint = transform.position;
        }

        void Start() => RefillShields();

        void Update()
        {
            // La chute dans le vide tue toujours, même avec un bouclier.
            if (!_dead && transform.position.y < killY) Die();
        }

        public void SetCheckpoint(Vector3 position) => RespawnPoint = position;
        public void ResetCheckpointToSpawn() => RespawnPoint = SpawnPoint;
        public void RefillShields() => ShieldsLeft = shieldsPerLap;

        /// <summary>Appelé par les obstacles. Un bouclier peut absorber le coup.</summary>
        public void Kill()
        {
            if (_dead || IsInvulnerable) return;
            if (ShieldsLeft > 0)
            {
                ShieldsLeft--;
                _invulnerableUntil = Time.time + shieldInvulnerability;
                _controller.Bounce(shieldBounceHeight);
                ShieldUsed?.Invoke();
                return;
            }
            Die();
        }

        void Die()
        {
            if (_dead) return;
            _dead = true;
            Died?.Invoke();
            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            _controller.SetControlEnabled(false);
            if (visualRoot != null) visualRoot.SetActive(false);

            float delay = respawnDelay * respawnDelayMultiplier;
            if (delay > 0f) yield return new WaitForSeconds(delay);

            _controller.Teleport(RespawnPoint);
            if (visualRoot != null) visualRoot.SetActive(true);
            _controller.SetControlEnabled(true);
            _dead = false;
            Respawned?.Invoke();
        }
    }
}
