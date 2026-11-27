using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Loop
{
    /// <summary>
    /// Point de réapparition. Le dernier checkpoint touché devient le point de respawn.
    /// Les checkpoints sont réinitialisés à chaque fin de tour.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        static readonly List<Checkpoint> All = new();

        [Tooltip("Point de réapparition (par défaut : la position du checkpoint).")]
        [SerializeField] Transform respawnPoint;
        [SerializeField] Renderer flagRenderer;
        [SerializeField] Color inactiveColor = new(0.6f, 0.6f, 0.6f);
        [SerializeField] Color activeColor = new(0.3f, 0.9f, 0.4f);

        MaterialPropertyBlock _mpb;
        bool _active;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnEnable()
        {
            All.Add(this);
            SetActive(false);
        }

        void OnDisable() => All.Remove(this);

        void OnTriggerEnter(Collider other)
        {
            if (_active) return;
            var respawn = other.GetComponentInParent<PlayerRespawn>();
            if (respawn == null || respawn.IsDead) return;

            DeactivateAll();
            SetActive(true);
            respawn.SetCheckpoint(respawnPoint != null ? respawnPoint.position : transform.position);
        }

        public static void DeactivateAll()
        {
            foreach (var cp in All) cp.SetActive(false);
        }

        void SetActive(bool active)
        {
            _active = active;
            if (flagRenderer == null) return;
            _mpb ??= new MaterialPropertyBlock();
            flagRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", active ? activeColor : inactiveColor);
            flagRenderer.SetPropertyBlock(_mpb);
        }
    }
}
