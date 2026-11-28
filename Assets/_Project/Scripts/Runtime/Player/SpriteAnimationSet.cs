using System;
using UnityEngine;

namespace Game.Player
{
    /// <summary>Animation affichée selon ce que fait le personnage.</summary>
    public enum CharacterAnim
    {
        Idle,
        Run,
        Jump,
        Fall,
        WallSlide,
        Dash,
        Glide,
    }

    /// <summary>Une animation : une suite d'images jouées à une vitesse donnée.</summary>
    [Serializable]
    public class SpriteAnimation
    {
        [Tooltip("Les images de l'animation, dans l'ordre. Glisse-les ici depuis la fenêtre Project.")]
        public Sprite[] frames = Array.Empty<Sprite>();
        [Tooltip("Images par seconde.")]
        [Min(0.1f)] public float fps = 10f;
        [Tooltip("Coché : l'animation tourne en boucle. Décoché : elle reste sur la dernière image.")]
        public bool loop = true;

        public bool IsEmpty => frames == null || frames.Length == 0;

        public Sprite FrameAt(float time)
        {
            if (IsEmpty) return null;
            int i = Mathf.FloorToInt(time * fps);
            i = loop ? (int)Mathf.Repeat(i, frames.Length) : Mathf.Min(i, frames.Length - 1);
            return frames[Mathf.Max(0, i)];
        }
    }

    /// <summary>
    /// Les animations d'un personnage (joueur ou clones), sans Animator : il suffit de glisser des images.
    /// Créer via clic droit > Create > Game > Animations du personnage, puis le glisser dans le champ
    /// "Animations" du composant Player Visual.
    /// Une animation vide utilise une animation proche (Chute → Saut → Immobile, Course → Immobile…).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Animations du personnage", fileName = "Animations_")]
    public class SpriteAnimationSet : ScriptableObject
    {
        [Tooltip("Au sol, sans bouger.")] public SpriteAnimation idle = new();
        [Tooltip("Au sol, en courant.")] public SpriteAnimation run = new() { fps = 12f };
        [Tooltip("En l'air, en montant.")] public SpriteAnimation jump = new() { loop = false };
        [Tooltip("En l'air, en descendant.")] public SpriteAnimation fall = new();
        [Tooltip("Accroché à un mur, en glissant.")] public SpriteAnimation wallSlide = new();
        [Tooltip("Pendant un dash.")] public SpriteAnimation dash = new() { fps = 20f };
        [Tooltip("En planant (upgrade Planer).")] public SpriteAnimation glide = new();

        [Header("Réglages")]
        [Tooltip("Vitesse horizontale à partir de laquelle on passe d'Immobile à Course.")]
        [Min(0f)] public float runSpeedThreshold = 0.5f;
        [Tooltip("La vitesse de la course suit la vitesse du joueur (plus il va vite, plus les jambes tournent vite).")]
        public bool scaleRunWithSpeed = true;
        [Tooltip("Vitesse du joueur qui correspond aux FPS de la course (si l'option ci-dessus est cochée).")]
        [Min(0.1f)] public float referenceRunSpeed = 7f;

        public bool HasAnyFrame =>
            !(idle.IsEmpty && run.IsEmpty && jump.IsEmpty && fall.IsEmpty && wallSlide.IsEmpty && dash.IsEmpty && glide.IsEmpty);

        SpriteAnimation Raw(CharacterAnim a) => a switch
        {
            CharacterAnim.Run => run,
            CharacterAnim.Jump => jump,
            CharacterAnim.Fall => fall,
            CharacterAnim.WallSlide => wallSlide,
            CharacterAnim.Dash => dash,
            CharacterAnim.Glide => glide,
            _ => idle,
        };

        static CharacterAnim Fallback(CharacterAnim a) => a switch
        {
            CharacterAnim.Glide => CharacterAnim.Fall,
            CharacterAnim.WallSlide => CharacterAnim.Fall,
            CharacterAnim.Fall => CharacterAnim.Jump,
            CharacterAnim.Dash => CharacterAnim.Run,
            _ => CharacterAnim.Idle,
        };

        /// <summary>L'animation à jouer, en se rabattant sur une animation proche si elle est vide.</summary>
        public SpriteAnimation Get(CharacterAnim a)
        {
            for (int i = 0; i < 4; i++)
            {
                var anim = Raw(a);
                if (!anim.IsEmpty || a == CharacterAnim.Idle) return anim;
                a = Fallback(a);
            }
            return idle;
        }

        /// <summary>Choisit l'animation d'après l'état du contrôleur et la vitesse.</summary>
        public CharacterAnim Resolve(PlayerState state, Vector2 velocity) => state switch
        {
            PlayerState.Dashing => CharacterAnim.Dash,
            PlayerState.WallSliding => CharacterAnim.WallSlide,
            PlayerState.Gliding => CharacterAnim.Glide,
            PlayerState.Grounded => Mathf.Abs(velocity.x) > runSpeedThreshold ? CharacterAnim.Run : CharacterAnim.Idle,
            _ => velocity.y > 0.1f ? CharacterAnim.Jump : CharacterAnim.Fall,
        };
    }

    /// <summary>Joue un <see cref="SpriteAnimationSet"/> : garde le temps écoulé dans l'animation en cours.</summary>
    public class SpriteAnimationPlayer
    {
        CharacterAnim _current = (CharacterAnim)(-1);
        float _time;

        public CharacterAnim Current => _current;

        /// <summary>Avance l'animation et renvoie l'image à afficher (null si l'animation est vide).</summary>
        public Sprite Tick(SpriteAnimationSet set, PlayerState state, Vector2 velocity, float dt)
        {
            if (set == null) return null;
            var anim = set.Resolve(state, velocity);
            if (anim != _current)
            {
                _current = anim;
                _time = 0f;
            }
            float speed = 1f;
            if (anim == CharacterAnim.Run && set.scaleRunWithSpeed)
                speed = Mathf.Clamp(Mathf.Abs(velocity.x) / set.referenceRunSpeed, 0.3f, 3f);
            _time += dt * speed;
            return set.Get(anim).FrameAt(_time);
        }
    }
}
