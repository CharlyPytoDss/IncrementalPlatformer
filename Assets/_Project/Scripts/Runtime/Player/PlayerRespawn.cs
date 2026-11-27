using System;
using System.Collections;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Mort et réapparition du joueur au dernier checkpoint touché.
    /// Les obstacles appellent <see cref="Kill"/> ; tomber sous <see cref="killY"/> tue aussi.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerRespawn : MonoBehaviour
    {
        [SerializeField] float respawnDelay = 0.35f;
        [SerializeField] float killY = -15f;
        [Tooltip("Objet caché pendant la mort (le visuel du joueur).")]
        [SerializeField] GameObject visualRoot;

        PlayerController _controller;
        bool _dead;

        public Vector3 SpawnPoint { get; private set; }
        public Vector3 RespawnPoint { get; private set; }
        public bool IsDead => _dead;

        public event Action Died;
        public event Action Respawned;

        void Awake()
        {
            _controller = GetComponent<PlayerController>();
            SpawnPoint = RespawnPoint = transform.position;
        }

        void Update()
        {
            if (!_dead && transform.position.y < killY) Kill();
        }

        public void SetCheckpoint(Vector3 position) => RespawnPoint = position;
        public void ResetCheckpointToSpawn() => RespawnPoint = SpawnPoint;

        public void Kill()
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

            yield return new WaitForSeconds(respawnDelay);

            _controller.Teleport(RespawnPoint);
            if (visualRoot != null) visualRoot.SetActive(true);
            _controller.SetControlEnabled(true);
            _dead = false;
            Respawned?.Invoke();
        }
    }
}
