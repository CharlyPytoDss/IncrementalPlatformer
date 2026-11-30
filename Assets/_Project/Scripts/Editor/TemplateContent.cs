using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Crée les sons et les animations d'exemple, et les relie au jeu, sans toucher à la scène :
    ///  - Data/Config/GameAudio.asset (sons provisoires de Audio/SFX et Audio/Music), relié au GameConfig ;
    ///  - Art/Characters/Placeholder/*.png (images d'animation provisoires) ;
    ///  - Art/Characters/Animations : un clip par animation (Player_Idle.anim...) et l'Animator Controller Player.controller
    ///    (paramètre State → un état par animation), relié aux prefabs Player, Clone et Clone_Champion.
    /// Comme le reste du template : un asset qui existe déjà n'est jamais modifié, un champ déjà rempli est gardé.
    /// </summary>
    public static class TemplateContent
    {
        const string Root = ProjectBootstrap.Root;
        const string ConfigDir = Root + "/Data/Config";
        const string AnimDir = Root + "/Art/Characters/Animations";
        const string ControllerPath = AnimDir + "/Player.controller";
        const string FramesDir = Root + "/Art/Characters/Placeholder";
        const string SfxDir = Root + "/Audio/SFX";
        const string MusicDir = Root + "/Audio/Music";
        const string PlayerPrefab = Root + "/Prefabs/Characters/Player.prefab";
        static readonly string[] ClonePrefabs =
        {
            Root + "/Prefabs/Characters/Clone.prefab",
            Root + "/Prefabs/Characters/Clone_Champion.prefab",
        };

        [MenuItem("Tools/Game/Avancé/Créer les sons et animations d'exemple (sans toucher à la scène)", priority = 202)]
        static void Menu()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{ConfigDir}/GameConfig.asset");
            EnsureSoundsAndAnimations(config);
            EditorUtility.DisplayDialog("Sons et animations",
                "C'est prêt : Tools > Game > Sons du jeu et Tools > Game > Animator du joueur.", "OK");
        }

        /// <summary>Pour la ligne de commande (Unity fermé) : -executeMethod Game.Editor.TemplateContent.RunBatch</summary>
        public static void RunBatch()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{ConfigDir}/GameConfig.asset");
            EnsureSoundsAndAnimations(config);
        }

        public static void EnsureSoundsAndAnimations(GameConfig config)
        {
            ProjectBootstrap.EnsureFolder(AnimDir);
            ProjectBootstrap.EnsureFolder(FramesDir);

            var audio = GetOrCreateAudio();
            if (config != null && config.sounds == null)
            {
                config.sounds = audio;
                EditorUtility.SetDirty(config);
            }

            var controller = GetOrCreateAnimatorController();
            AddAnimator(PlayerPrefab, controller, isPlayer: true);
            foreach (var clone in ClonePrefabs) AddAnimator(clone, controller, isPlayer: false);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ Sons

        static GameAudioConfig GetOrCreateAudio()
        {
            string path = $"{ConfigDir}/GameAudio.asset";
            var a = AssetDatabase.LoadAssetAtPath<GameAudioConfig>(path);
            if (a != null) return a;

            a = ScriptableObject.CreateInstance<GameAudioConfig>();
            a.music = Clip($"{MusicDir}/Music_Placeholder.wav");
            Fill(a.jump, "Jump");
            Fill(a.airJump, "AirJump");
            Fill(a.wallJump, "WallJump");
            Fill(a.dash, "Dash");
            Fill(a.land, "Land");
            Fill(a.death, "Death");
            Fill(a.respawn, "Respawn");
            Fill(a.shieldUsed, "ShieldUsed");
            Fill(a.lapStart, "LapStart");
            Fill(a.lapFinished, "LapFinished");
            Fill(a.newRecord, "NewRecord");
            Fill(a.lapCancelled, "LapCancelled");
            Fill(a.coin, "Coin");
            Fill(a.upgradeBought, "UpgradeBought");
            Fill(a.upgradeRefused, "UpgradeRefused");
            Fill(a.cloneLap, "CloneLap");
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void Fill(SoundEffect s, string file)
        {
            var clip = Clip($"{SfxDir}/{file}.wav");
            s.clips = clip != null ? new[] { clip } : new AudioClip[0];
        }

        static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[TemplateContent] Son introuvable : {path}");
            return clip;
        }

        // ------------------------------------------------------------------ Animations

        /// <summary>Une animation d'exemple : nom de l'état, valeur du paramètre State, images, vitesse, boucle.</summary>
        struct AnimSpec
        {
            public CharacterAnim anim;
            public Sprite[] frames;
            public float fps;
            public bool loop;
        }

        static AnimatorController GetOrCreateAnimatorController()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing; // appartient aux étudiants : on n'y touche pas

            var specs = new[]
            {
                new AnimSpec { anim = CharacterAnim.Idle, frames = Frames("Idle", 2, IdlePose), fps = 2f, loop = true },
                new AnimSpec { anim = CharacterAnim.Run, frames = Frames("Run", 4, RunPose), fps = 10f, loop = true },
                new AnimSpec { anim = CharacterAnim.Jump, frames = Frames("Jump", 1, (f, d) => JumpPose(d)), fps = 10f, loop = false },
                new AnimSpec { anim = CharacterAnim.Fall, frames = Frames("Fall", 2, FallPose), fps = 8f, loop = true },
                new AnimSpec { anim = CharacterAnim.WallSlide, frames = Frames("WallSlide", 1, (f, d) => WallPose(d)), fps = 10f, loop = true },
                new AnimSpec { anim = CharacterAnim.Dash, frames = Frames("Dash", 2, DashPose), fps = 16f, loop = true },
                new AnimSpec { anim = CharacterAnim.Glide, frames = Frames("Glide", 2, GlidePose), fps = 4f, loop = true },
            };

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(CharacterAnimatorDriver.StateParam, AnimatorControllerParameterType.Int);
            controller.AddParameter(CharacterAnimatorDriver.SpeedXParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimatorDriver.SpeedYParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimatorDriver.GroundedParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimatorDriver.RunSpeedParam, AnimatorControllerParameterType.Float);
            var parameters = controller.parameters;
            foreach (var p in parameters)
                if (p.name == CharacterAnimatorDriver.RunSpeedParam) p.defaultFloat = 1f;
            controller.parameters = parameters;

            // Un état par animation, disposés en arc autour de « Any State ». Chaque état s'atteint depuis
            // Any State quand State = sa valeur : simple à lire, et facile à compléter par les étudiants.
            var sm = controller.layers[0].stateMachine;
            sm.anyStatePosition = new Vector3(50, 250, 0);
            sm.entryPosition = new Vector3(50, 120, 0);
            sm.exitPosition = new Vector3(50, 400, 0);
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                string name = spec.anim.ToString();
                var clip = CreateClip($"{AnimDir}/Player_{name}.anim", spec.frames, spec.fps, spec.loop);

                var state = sm.AddState(name, new Vector3(380, 40 + i * 70, 0));
                state.motion = clip;
                if (spec.anim == CharacterAnim.Run)
                {
                    // Les jambes tournent plus vite quand le joueur va plus vite (paramètre RunSpeed).
                    state.speedParameterActive = true;
                    state.speedParameter = CharacterAnimatorDriver.RunSpeedParam;
                }
                if (spec.anim == CharacterAnim.Idle) sm.defaultState = state;

                var t = sm.AddAnyStateTransition(state);
                t.AddCondition(AnimatorConditionMode.Equals, (int)spec.anim, CharacterAnimatorDriver.StateParam);
                t.hasExitTime = false;
                t.duration = 0f;
                t.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>Clip image par image : chaque clé change le Sprite du Sprite Renderer.</summary>
        static AnimationClip CreateClip(string path, Sprite[] frames, float fps, bool loop)
        {
            var clip = new AnimationClip { frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            // Une clé de plus à la fin, pour que la dernière image dure aussi longtemps que les autres.
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        /// <summary>
        /// Ajoute un Animator sur l'objet du Sprite Renderer d'un prefab, s'il n'en a pas déjà un.
        /// Pour le joueur, le relie aussi au champ Animator de son Player Visual.
        /// </summary>
        static void AddAnimator(string prefabPath, RuntimeAnimatorController controller, bool isPlayer)
        {
            if (controller == null || !File.Exists(prefabPath)) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.GetComponentInChildren<Animator>(true) != null) return; // déjà fait, ou choisi par l'étudiant
                var sr = root.GetComponentInChildren<SpriteRenderer>(true);
                if (sr == null) return;

                var animator = sr.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                if (isPlayer)
                {
                    var visual = root.GetComponentInChildren<PlayerVisual>(true);
                    if (visual != null)
                    {
                        var so = new SerializedObject(visual);
                        so.FindProperty("animator").objectReferenceValue = animator;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // --- Images provisoires : 20 × 28 pixels à 20 pixels/unité = 1 × 1.4 unités, pivot en bas.
        const int W = 20, H = 28;

        /// <summary>Un dessin de pose : liste de rectangles blancs (x, y, largeur, hauteur) et la position de l'œil.</summary>
        class Pose
        {
            public readonly List<RectInt> body = new();
            public Vector2Int eye;
            public Pose Rect(int x, int y, int w, int h) { body.Add(new RectInt(x, y, w, h)); return this; }
            public Pose Eye(int x, int y) { eye = new Vector2Int(x, y); return this; }
        }

        delegate void PoseBuilder(int frame, Pose p);

        static Sprite[] Frames(string name, int count, PoseBuilder build)
        {
            var sprites = new Sprite[count];
            for (int f = 0; f < count; f++)
            {
                var pose = new Pose();
                build(f, pose);
                sprites[f] = LevelBuilder.GetOrCreateSprite($"{FramesDir}/Player_{name}_{f}.png", W, H, 20f,
                    SpriteAlignment.BottomCenter, (x, y) => Pixel(pose, x, y));
            }
            return sprites;
        }

        static Color32 Pixel(Pose p, int x, int y)
        {
            if (x >= p.eye.x && x <= p.eye.x + 1 && y >= p.eye.y && y <= p.eye.y + 1) return new Color32(30, 30, 40, 255);
            foreach (var r in p.body)
                if (x >= r.x && x < r.x + r.width && y >= r.y && y < r.y + r.height) return new Color32(255, 255, 255, 255);
            return new Color32(0, 0, 0, 0);
        }

        // Le personnage regarde vers la droite (le jeu retourne l'image quand il va à gauche).
        static void Upper(Pose p, int dy) => p.Rect(5, 7 + dy, 10, 13).Rect(6, 20 + dy, 8, 8 - Mathf.Max(0, dy)).Eye(11, 22 + dy);

        static void IdlePose(int f, Pose p)
        {
            p.Rect(7, 0, 2, 7).Rect(11, 0, 2, 7);
            Upper(p, f == 0 ? 0 : -1);
        }

        static void RunPose(int f, Pose p)
        {
            switch (f)
            {
                case 0: p.Rect(5, 0, 2, 6).Rect(12, 2, 2, 5); break; // grande foulée
                case 1: p.Rect(8, 0, 2, 7).Rect(10, 1, 2, 6); break; // jambes croisées
                case 2: p.Rect(12, 0, 2, 6).Rect(5, 2, 2, 5); break; // foulée inverse
                default: p.Rect(10, 0, 2, 7).Rect(8, 1, 2, 6); break;
            }
            Upper(p, f % 2 == 1 ? 0 : -1);
        }

        static void JumpPose(Pose p)
        {
            p.Rect(7, 2, 2, 5).Rect(11, 3, 2, 4);          // jambes repliées
            p.Rect(6, 7, 8, 14).Rect(6, 21, 8, 7).Eye(11, 23); // corps étiré
            p.Rect(4, 16, 2, 6).Rect(14, 16, 2, 6);         // bras levés
        }

        static void FallPose(int f, Pose p)
        {
            p.Rect(5, 0, 2, 7).Rect(13, 0, 2, 7);           // jambes écartées
            Upper(p, -1);
            int a = f == 0 ? 0 : 1;
            p.Rect(2, 16 + a, 3, 2).Rect(15, 17 - a, 3, 2); // bras qui battent
        }

        static void WallPose(Pose p)
        {
            p.Rect(8, 1, 2, 6).Rect(12, 0, 2, 7);
            Upper(p, -1);
            p.Rect(15, 17, 2, 8);                           // main contre le mur
        }

        static void DashPose(int f, Pose p)
        {
            p.Rect(4, 5, 12, 10).Rect(12, 9, 7, 9).Eye(16, 13); // corps penché vers l'avant
            p.Rect(2, 2, 6, 2);                                // jambe tendue derrière
            if (f == 0) p.Rect(0, 8, 3, 1).Rect(0, 12, 2, 1); // traits de vitesse
            else p.Rect(0, 10, 3, 1).Rect(1, 6, 2, 1);
        }

        static void GlidePose(int f, Pose p)
        {
            p.Rect(7, 1, 2, 6).Rect(11, 1, 2, 6);
            Upper(p, -1);
            p.Rect(0, 17 + f, 5, 2).Rect(15, 17 + f, 5, 2); // bras écartés
        }
    }
}
