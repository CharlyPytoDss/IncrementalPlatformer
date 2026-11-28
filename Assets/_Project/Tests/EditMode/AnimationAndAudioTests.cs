using Game.Core;
using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Choix de l'animation selon l'état, animations de secours, et sons.</summary>
    public class AnimationAndAudioTests
    {
        SpriteAnimationSet _set;
        Sprite _a, _b, _c;
        Texture2D _tex;

        [SetUp]
        public void SetUp()
        {
            _set = ScriptableObject.CreateInstance<SpriteAnimationSet>();
            _tex = new Texture2D(4, 4);
            _a = Sprite.Create(_tex, new Rect(0, 0, 4, 4), Vector2.zero);
            _b = Sprite.Create(_tex, new Rect(0, 0, 4, 4), Vector2.zero);
            _c = Sprite.Create(_tex, new Rect(0, 0, 4, 4), Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_set);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_c);
            Object.DestroyImmediate(_tex);
        }

        [Test]
        public void Resolve_PicksAnimationFromStateAndVelocity()
        {
            Assert.AreEqual(CharacterAnim.Idle, _set.Resolve(PlayerState.Grounded, Vector2.zero));
            Assert.AreEqual(CharacterAnim.Run, _set.Resolve(PlayerState.Grounded, new Vector2(5, 0)));
            Assert.AreEqual(CharacterAnim.Jump, _set.Resolve(PlayerState.Airborne, new Vector2(0, 3)));
            Assert.AreEqual(CharacterAnim.Fall, _set.Resolve(PlayerState.Airborne, new Vector2(0, -3)));
            Assert.AreEqual(CharacterAnim.WallSlide, _set.Resolve(PlayerState.WallSliding, Vector2.down));
            Assert.AreEqual(CharacterAnim.Dash, _set.Resolve(PlayerState.Dashing, Vector2.right));
            Assert.AreEqual(CharacterAnim.Glide, _set.Resolve(PlayerState.Gliding, Vector2.down));
        }

        [Test]
        public void EmptyAnimations_FallBackToCloseOnes()
        {
            _set.idle.frames = new[] { _a };
            _set.jump.frames = new[] { _b };
            Assert.AreSame(_set.jump, _set.Get(CharacterAnim.Glide), "Planer → Chute → Saut");
            Assert.AreSame(_set.idle, _set.Get(CharacterAnim.Dash), "Dash → Course → Immobile");
            Assert.IsTrue(_set.HasAnyFrame);
        }

        [Test]
        public void FrameAt_LoopsOrHoldsLastFrame()
        {
            var anim = new SpriteAnimation { frames = new[] { _a, _b, _c }, fps = 10f, loop = true };
            Assert.AreSame(_a, anim.FrameAt(0f));
            Assert.AreSame(_b, anim.FrameAt(0.15f));
            Assert.AreSame(_a, anim.FrameAt(0.31f), "boucle");

            anim.loop = false;
            Assert.AreSame(_c, anim.FrameAt(5f), "reste sur la dernière image");
        }

        [Test]
        public void Player_RestartsAnimationWhenStateChanges()
        {
            _set.idle.frames = new[] { _a, _b };
            _set.idle.fps = 10f;
            _set.run.frames = new[] { _c };
            var player = new SpriteAnimationPlayer();

            Assert.AreSame(_a, player.Tick(_set, PlayerState.Grounded, Vector2.zero, 0.05f));
            Assert.AreSame(_b, player.Tick(_set, PlayerState.Grounded, Vector2.zero, 0.1f));
            Assert.AreSame(_c, player.Tick(_set, PlayerState.Grounded, new Vector2(7, 0), 0.01f));
            Assert.AreEqual(CharacterAnim.Run, player.Current);
        }

        [Test]
        public void SoundEffect_EmptyPicksNothing()
        {
            var sound = new SoundEffect();
            Assert.IsTrue(sound.IsEmpty);
            Assert.IsNull(sound.PickClip());
        }
    }
}
