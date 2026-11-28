using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Un son du jeu : un ou plusieurs fichiers (un est tiré au hasard), un volume et une variation de hauteur.</summary>
    [Serializable]
    public class SoundEffect
    {
        [Tooltip("Glisse un ou plusieurs sons ici. S'il y en a plusieurs, un est choisi au hasard à chaque fois (plus naturel).")]
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Variation aléatoire de la hauteur du son (0 = toujours pareil, 0.1 = ±10 %). Évite l'effet répétitif.")]
        [Range(0f, 0.5f)] public float pitchVariation = 0.05f;

        public bool IsEmpty => clips == null || clips.Length == 0;

        public AudioClip PickClip()
        {
            if (IsEmpty) return null;
            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }
    }

    /// <summary>
    /// Tous les sons et la musique du jeu. Glisse tes fichiers audio dans les champs : pas de code à écrire.
    /// L'asset est relié au GameConfig (champ Sounds). Tools > Game > Sons du jeu pour l'ouvrir.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Sons du jeu", fileName = "GameAudio")]
    public class GameAudioConfig : ScriptableObject
    {
        [Header("Volume général")]
        [Range(0f, 1f)] public float masterVolume = 1f;

        [Header("Musique")]
        [Tooltip("Jouée en boucle pendant toute la partie. Vide = pas de musique.")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        [Header("Joueur")]
        public SoundEffect jump = new();
        [Tooltip("Saut en l'air (upgrade Saut en l'air). Vide = son du saut normal.")]
        public SoundEffect airJump = new();
        [Tooltip("Vide = son du saut normal.")]
        public SoundEffect wallJump = new();
        public SoundEffect dash = new();
        public SoundEffect land = new() { volume = 0.4f };
        public SoundEffect death = new();
        public SoundEffect respawn = new() { volume = 0.5f };
        [Tooltip("Un bouclier (upgrade Seconde chance) absorbe un coup.")]
        public SoundEffect shieldUsed = new();

        [Header("Boucle")]
        public SoundEffect lapStart = new() { volume = 0.5f };
        public SoundEffect lapFinished = new();
        [Tooltip("Remplace le son de fin de tour quand on bat son record.")]
        public SoundEffect newRecord = new();
        public SoundEffect lapCancelled = new();
        public SoundEffect coin = new() { volume = 0.6f, pitchVariation = 0.1f };

        [Header("Boutique et clones")]
        public SoundEffect upgradeBought = new();
        [Tooltip("Boîte frappée sans assez de score (ou upgrade au maximum).")]
        public SoundEffect upgradeRefused = new() { volume = 0.6f };
        [Tooltip("Un clone termine un tour. Joué au plus une fois par intervalle ci-dessous, pour ne pas saturer avec beaucoup de clones.")]
        public SoundEffect cloneLap = new() { volume = 0.25f, pitchVariation = 0.15f };
        [Min(0f)] public float cloneLapMinInterval = 0.5f;
    }
}
