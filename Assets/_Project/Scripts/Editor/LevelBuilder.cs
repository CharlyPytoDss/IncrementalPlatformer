using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Incremental;
using Game.Loop;
using Game.Player;
using Game.UI;
using TMPro;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Construit la scène Main : greybox de la boucle, boutique, joueur, systèmes, caméra, HUD.
    ///
    /// Plan du niveau (unités Unity, Y = hauteur des pieds), boucle compacte :
    ///   - Bas (y=0) : départ x=3 → shaft wall-jump (x 5-8) → piques → fosse de piques (dash) → tour x 26-34
    ///   - Tour : plateformes alternées gauche/droite, +2 par étage, jusqu'au niveau haut (y=8)
    ///   - Haut (y=8) : retour vers la gauche avec trous et piques, puis chute dans le puits x -3..1 = ARRIVÉE
    ///   - Boutique : x -18..-3 sous un plafond bas (on ne peut pas monter sur les boîtes).
    /// Cibles : ~14 s pour un tour parfait au saut seul (~30 s en moyenne), ~3 s avec le wall jump
    /// (le shaft juste après le départ remonte directement au niveau haut, à côté de l'arrivée).
    /// </summary>
    public static class LevelBuilder
    {
        const string Root = ProjectBootstrap.Root;
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string MaterialsDir = Root + "/Art/Materials";
        const string UpgradesDir = Root + "/Data/Upgrades";
        const string PlaceholderSpritePath = Root + "/Art/Sprites/Placeholder_White.png";
        const float Depth = 4f;
        // Taille du joueur. Si on la change, vérifier : plafond de la boutique (on ne doit pas tenir
        // debout sur les boîtes), bas des murs du shaft, et hauteur de la ligne d'arrivée.
        const float PlayerHeight = 1.4f;
        const float PlayerRadius = 0.3f;
        const float PlayerWidth = 0.7f;

        /// <summary>Upgrades vendus dans la boutique du niveau 1 (les autres seront vendus ailleurs).</summary>
        static readonly string[] Level1ShopIds = { "score_per_lap", "clone", "wall_jump" };

        static Material _ground, _platform, _wall, _hazard, _box, _pole, _flag, _gateStart, _gateFinish;
        static TMP_FontAsset _font;

        public static void Build()
        {
            // La scène d'abord : NewScene décharge les assets non référencés créés juste avant.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMaterials();
            var sprite = GetOrCreatePlaceholderSprite();
            var upgrades = CreateUpgradeAssets();
            AssetDatabase.SaveAssets();
            _font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            BuildLighting();
            BuildGeometry();
            // Le GameManager connaît tous les upgrades ; la boutique du niveau 1 n'en vend qu'une partie.
            var shopBoxes = BuildShop(upgrades.FindAll(u => System.Array.IndexOf(Level1ShopIds, u.id) >= 0));
            BuildBackground(sprite);

            var player = BuildPlayer(sprite, new Vector3(-1f, 0.05f, 0f));
            var systems = new GameObject("--- Systems ---").transform;

            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.transform.SetParent(systems);
            SetRef(gm, "playerStats", player.GetComponent<PlayerStats>());
            SetRef(gm, "playerAbilities", player.GetComponent<PlayerAbilities>());
            SetList(gm, "upgrades", upgrades);

            var lap = new GameObject("LapManager").AddComponent<LapManager>();
            lap.transform.SetParent(systems);
            SetRef(lap, "player", player.GetComponent<PlayerController>());
            SetRef(lap, "respawn", player.GetComponent<PlayerRespawn>());

            var clones = new GameObject("CloneManager").AddComponent<CloneManager>();
            clones.transform.SetParent(systems);
            SetRef(clones, "sprite", sprite);

            BuildCamera(player.transform);
            BuildHud();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[LevelBuilder] Scène construite ({shopBoxes} boîtes).");
        }

        // ================================================================ Géométrie

        static void BuildGeometry()
        {
            var world = new GameObject("World").transform;
            var solid = Group("Solid", world);
            var hazards = Group("Hazards", world);
            var markers = Group("Gates & Checkpoints", world);

            // Sol, murs extérieurs
            Block("Ground", solid, -18, 34, -1, 0, _ground);
            Block("Wall_Left", solid, -19, -18, -1, 14, _wall);
            Block("Wall_Right", solid, 34, 35, -1, 14, _wall);

            // Boutique : plafond bas (empêche de monter sur les boîtes) qui sert aussi de toit au niveau haut
            // Boîtes : dessus à 4.2 ; plafond à 5.3 → 1.1 d'espace, moins que la taille du joueur (1.4).
            Block("Shop_Ceiling", solid, -18, -3, 5.3f, 8, _wall);

            // --- Shaft du wall jump, juste après le départ (raccourci ~3 s) ---------------
            // Murs suspendus sous les bords du trou x 5..8 du niveau haut. Bas des murs à 3.0 :
            // on passe dessous en marchant, et un saut depuis le sol suffit pour s'y accrocher.
            Block("Shaft_Wall_L", solid, 4.5f, 5, 3.0f, 7.5f, _wall);
            Block("Shaft_Wall_R", solid, 8, 8.5f, 3.0f, 7.5f, _wall);

            // --- Parcours bas -------------------------------------------------------------
            Spikes("Spikes_A", hazards, 11f, 12.5f, 0f);

            // Fosse de piques : petites plateformes (sans dash) ou d'une traite (avec dash)
            Spikes("Spikes_Pit", hazards, 14.5f, 22f, 0f);
            Block("Pit_Platform_1", solid, 16.1f, 17.3f, 1.0f, 1.4f, _platform);
            Block("Pit_Platform_2", solid, 19.1f, 20.3f, 1.0f, 1.4f, _platform);

            // --- Tour (montée vers le niveau haut) ---------------------------------------
            // Écart horizontal de 2.5 entre les colonnes : en sautant, le joueur a le temps de monter
            // au-dessus de la plateforme suivante avant de l'atteindre (sinon la tête cogne dessous).
            Block("Tower_R1", solid, 31, 34, 1.6f, 2.0f, _platform);
            Block("Tower_L1", solid, 26.5f, 28.5f, 3.6f, 4.0f, _platform);
            Block("Tower_R2", solid, 31, 34, 5.6f, 6.0f, _platform);

            // --- Niveau haut (y = 8), parcouru vers la gauche ----------------------------
            Block("Upper_3", solid, 20, 27.5f, 7.5f, 8, _ground);
            Block("Upper_2", solid, 8, 17, 7.5f, 8, _ground);
            Spikes("Spikes_Upper", hazards, 11f, 12f, 8f);
            Block("Upper_1", solid, 1, 5, 7.5f, 8, _ground);
            // Trous : x 17..20 (au-dessus de la fosse), x 5..8 (shaft), x -3..1 (puits → ARRIVÉE)

            // --- Départ / arrivée / checkpoints -----------------------------------------
            Gate("Gate_Start", markers, LapGateType.Start, new Vector3(3f, 2.75f, 0f), new Vector3(0.3f, 5.5f, Depth), _gateStart);
            // Hors d'atteinte depuis le sol (saut max : tête à 4.4) : on ne la traverse qu'en tombant du niveau haut.
            Gate("Gate_Finish", markers, LapGateType.Finish, new Vector3(-1f, 6.6f, 0f), new Vector3(4f, 1.4f, Depth), _gateFinish);

            CheckpointAt("Checkpoint_1", markers, new Vector3(13.5f, 0f, 0f));
            CheckpointAt("Checkpoint_2", markers, new Vector3(23.5f, 0f, 0f));
            CheckpointAt("Checkpoint_3", markers, new Vector3(24f, 8f, 0f));
            CheckpointAt("Checkpoint_4", markers, new Vector3(15.5f, 8f, 0f));

            // --- Textes d'aide ------------------------------------------------------------
            var labels = Group("Labels", world);
            Label3D("Label_Shop", labels, "BOUTIQUE\n<size=50%>Saute sous une boîte pour acheter</size>", new Vector3(-10.5f, 6.75f, -2.1f), 4f, 1.6f);
            Label3D("Label_Start", labels, "DÉPART →", new Vector3(2.4f, 5.6f, -2.1f), 2.5f, 0.8f);
            Label3D("Label_Finish", labels, "ARRIVÉE ↓", new Vector3(-1f, 9.3f, -2.1f), 3f, 0.9f);
            Label3D("Label_Shaft", labels, "<size=70%>Wall jump ?</size>", new Vector3(6.5f, 2.6f, -2.1f), 2f, 0.6f);
            Label3D("Label_Controls", labels,
                "<size=60%>Q/D ou ←/→ : bouger   Espace : sauter (maintenir = plus haut)\nSe plaquer contre un mur : glisser   F9 : effacer la sauvegarde</size>",
                new Vector3(-10.5f, 1.2f, -2.1f), 4.5f, 1.2f);
        }

        static int BuildShop(List<UpgradeDefinition> upgrades)
        {
            var shop = new GameObject("Shop").transform;
            // Boîtes centrées dans la boutique (x -18..-3), espacées de 3.
            const float spacing = 3f;
            float x = -10.5f - spacing * (upgrades.Count - 1) * 0.5f;
            int count = 0;
            foreach (var up in upgrades)
            {
                var root = new GameObject($"Box_{up.name}");
                root.transform.SetParent(shop);
                root.transform.position = new Vector3(x, 3.6f, 0f);
                var col = root.AddComponent<BoxCollider>();
                col.size = new Vector3(1.6f, 1.2f, 1.6f);

                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);

                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Mesh";
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(visual, false);
                cube.transform.localScale = new Vector3(1.6f, 1.2f, 1.6f);
                var rend = cube.GetComponent<Renderer>();
                rend.sharedMaterial = _box;

                var label = MakeTmp("Label", visual, new Vector3(0f, 0f, -0.82f), new Vector2(1.55f, 1.15f));
                label.fontSize = 2.2f;
                label.color = new Color(0.12f, 0.1f, 0.08f);

                var box = root.AddComponent<UpgradeBox>();
                box.Upgrade = up;
                SetRef(box, "visual", visual);
                SetRef(box, "boxRenderer", rend);
                SetRef(box, "label", label);

                x += spacing;
                count++;
            }
            return count;
        }

        static void BuildBackground(Sprite sprite)
        {
            var bg = new GameObject("Background_2D").transform;
            BgLayer("BG_Far", bg, sprite, new Vector3(8f, 12f, 60f), new Vector3(160f, 60f, 1f), new Color(0.55f, 0.7f, 0.9f));
            BgLayer("BG_Mid", bg, sprite, new Vector3(8f, 4f, 30f), new Vector3(110f, 14f, 1f), new Color(0.42f, 0.52f, 0.68f));
            BgLayer("BG_Near", bg, sprite, new Vector3(8f, 1f, 12f), new Vector3(80f, 5f, 1f), new Color(0.32f, 0.4f, 0.48f));
        }

        static void BuildLighting()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.7f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.22f);
        }

        // ================================================================ Joueur, caméra, HUD

        static GameObject BuildPlayer(Sprite sprite, Vector3 spawn)
        {
            var player = new GameObject("Player");
            player.transform.position = spawn;

            var rb = player.AddComponent<Rigidbody>();
            rb.mass = 1f;
            var col = player.AddComponent<CapsuleCollider>();
            col.radius = PlayerRadius;
            col.height = PlayerHeight;
            col.center = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            col.sharedMaterial = GetOrCreateNoFriction();

            player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerAbilities>();
            player.AddComponent<PlayerController>();
            var respawn = player.AddComponent<PlayerRespawn>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            visual.transform.localScale = new Vector3(PlayerWidth, PlayerHeight, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.shadowCastingMode = ShadowCastingMode.On;
            var pv = visual.AddComponent<PlayerVisual>();
            SetRef(pv, "controller", player.GetComponent<PlayerController>());
            SetRef(pv, "spriteRenderer", sr);

            SetRef(respawn, "visualRoot", visual);
            return player;
        }

        static void BuildCamera(Transform target)
        {
            var offset = new Vector3(0f, 2f, -24f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.6f, 0.75f, 0.95f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = target.position + offset;

            var vcamGo = new GameObject("CM_FollowCamera");
            vcamGo.transform.position = target.position + offset;
            vcamGo.transform.rotation = Quaternion.Euler(2f, 0f, 0f);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = target;
            var lens = vcam.Lens;
            lens.FieldOfView = 30f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 200f;
            vcam.Lens = lens;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = offset;
            var tracker = follow.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.3f, 0.5f, 0f);
            follow.TrackerSettings = tracker;
        }

        static void BuildHud()
        {
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var score = UiText("Score", canvasGo.transform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 90), 72, TextAlignmentOptions.TopLeft);
            var perLap = UiText("PerLap", canvasGo.transform, new Vector2(0, 1), new Vector2(40, -115), new Vector2(700, 50), 34, TextAlignmentOptions.TopLeft);
            var clones = UiText("Clones", canvasGo.transform, new Vector2(0, 1), new Vector2(40, -165), new Vector2(1000, 50), 30, TextAlignmentOptions.TopLeft);
            var timer = UiText("Timer", canvasGo.transform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 80), 64, TextAlignmentOptions.TopRight);
            var best = UiText("Best", canvasGo.transform, new Vector2(1, 1), new Vector2(-40, -110), new Vector2(500, 50), 34, TextAlignmentOptions.TopRight);
            var msg = UiText("Message", canvasGo.transform, new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(1200, 160), 48, TextAlignmentOptions.Top);

            var hud = canvasGo.AddComponent<HUDController>();
            SetRef(hud, "scoreText", score);
            SetRef(hud, "perLapText", perLap);
            SetRef(hud, "clonesText", clones);
            SetRef(hud, "timerText", timer);
            SetRef(hud, "bestText", best);
            SetRef(hud, "messageText", msg);
        }

        // ================================================================ Assets

        static List<UpgradeDefinition> CreateUpgradeAssets()
        {
            ProjectBootstrap.EnsureFolder(UpgradesDir);
            return new List<UpgradeDefinition>
            {
                Upgrade("Upgrade_ScorePerLap", "score_per_lap", "Score/tour", "+5 score à chaque tour", UpgradeEffect.ScorePerLap, 5f, 20, 1.55, 0),
                Upgrade("Upgrade_Clone", "clone", "+1 Clone", "Un fantôme rejoue ton meilleur tour", UpgradeEffect.AddClone, 1f, 60, 2.0, 10),
                Upgrade("Upgrade_CloneMultiplier", "clone_multiplier", "Clones ×", "+0.05× du score par tour pour chaque clone", UpgradeEffect.CloneMultiplier, 0.05f, 120, 1.8, 0),
                Upgrade("Upgrade_MoveSpeed", "move_speed", "Vitesse", "+0.5 vitesse de course", UpgradeEffect.MoveSpeed, 0.5f, 30, 1.6, 8),
                Upgrade("Upgrade_WallJump", "wall_jump", "Wall jump", "Saute depuis un mur", UpgradeEffect.UnlockWallJump, 1f, 80, 1, 1),
                Upgrade("Upgrade_Dash", "dash", "Dash", "Dash horizontal (Maj / X)", UpgradeEffect.UnlockDash, 1f, 150, 1, 1),
            };
        }

        static UpgradeDefinition Upgrade(string file, string id, string name, string desc, UpgradeEffect effect,
            float value, double cost, double growth, int max)
        {
            string path = $"{UpgradesDir}/{file}.asset";
            var def = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (def != null) return def; // ne pas écraser un asset déjà réglé à la main

            def = ScriptableObject.CreateInstance<UpgradeDefinition>();
            def.id = id;
            def.displayName = name;
            def.description = desc;
            def.effect = effect;
            def.valuePerLevel = value;
            def.baseCost = cost;
            def.costGrowth = growth;
            def.maxLevel = max;
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        static void CreateMaterials()
        {
            ProjectBootstrap.EnsureFolder(MaterialsDir);
            _ground = Mat("M_Ground", new Color(0.35f, 0.38f, 0.42f));
            _platform = Mat("M_Platform", new Color(0.55f, 0.45f, 0.35f));
            _wall = Mat("M_Wall", new Color(0.27f, 0.29f, 0.33f));
            _hazard = Mat("M_Hazard", new Color(0.85f, 0.15f, 0.15f));
            _box = Mat("M_Box", new Color(1f, 0.78f, 0.15f));
            _pole = Mat("M_CheckpointPole", new Color(0.8f, 0.8f, 0.8f));
            _flag = Mat("M_CheckpointFlag", new Color(0.6f, 0.6f, 0.6f));
            _gateStart = Mat("M_GateStart", new Color(0.3f, 0.9f, 0.4f));
            _gateFinish = Mat("M_GateFinish", new Color(1f, 1f, 1f));
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Sprite GetOrCreatePlaceholderSprite()
        {
            if (!File.Exists(PlaceholderSpritePath))
            {
                ProjectBootstrap.EnsureFolder(Path.GetDirectoryName(PlaceholderSpritePath)!.Replace('\\', '/'));
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var px = new Color32[16 * 16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                File.WriteAllBytes(PlaceholderSpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(PlaceholderSpritePath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderSpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        }

        static PhysicsMaterial GetOrCreateNoFriction()
        {
            string path = $"{MaterialsDir}/PM_PlayerNoFriction.physicMaterial";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm != null) return pm;
            pm = new PhysicsMaterial("PM_PlayerNoFriction")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }

        // ================================================================ Helpers

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent);
            return t;
        }

        static GameObject Block(string name, Transform parent, float xMin, float xMax, float yMin, float yMax, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
            go.transform.localScale = new Vector3(xMax - xMin, yMax - yMin, Depth);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        /// <summary>Rangée de piques (cubes tournés à 45°) avec un seul trigger mortel.</summary>
        static void Spikes(string name, Transform parent, float xMin, float xMax, float floorY)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = new Vector3((xMin + xMax) * 0.5f, floorY, 0f);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.2f, 0f);
            trigger.size = new Vector3(xMax - xMin - 0.1f, 0.4f, Depth);
            root.AddComponent<Hazard>();

            const float spacing = 0.5f;
            int n = Mathf.Max(1, Mathf.RoundToInt((xMax - xMin) / spacing));
            float step = (xMax - xMin) / n;
            for (int i = 0; i < n; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = "Spike";
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.transform.SetParent(root.transform);
                s.transform.position = new Vector3(xMin + step * (i + 0.5f), floorY, 0f);
                s.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                s.transform.localScale = new Vector3(0.32f, 0.32f, Depth * 0.9f);
                s.GetComponent<Renderer>().sharedMaterial = _hazard;
            }
        }

        static void Gate(string name, Transform parent, LapGateType type, Vector3 center, Vector3 size, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<LapGate>().type = type;

            // Repère visuel : bande fine, sans collider
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "Visual";
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = type == LapGateType.Start
                ? new Vector3(0.1f, size.y, 0.1f)
                : new Vector3(size.x, 0.05f, 0.1f);
            vis.transform.localPosition = new Vector3(0f, 0f, -Depth * 0.5f);
            vis.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void CheckpointAt(string name, Transform parent, Vector3 floorPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = floorPos + new Vector3(0f, 0.05f, 0f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(1f, 3f, Depth);

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(go.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1f, 1.2f);
            pole.transform.localScale = new Vector3(0.08f, 1f, 0.08f);
            pole.GetComponent<Renderer>().sharedMaterial = _pole;

            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.name = "Flag";
            Object.DestroyImmediate(flag.GetComponent<Collider>());
            flag.transform.SetParent(go.transform, false);
            flag.transform.localPosition = new Vector3(0.3f, 1.75f, 1.2f);
            flag.transform.localScale = new Vector3(0.55f, 0.35f, 0.04f);
            var rend = flag.GetComponent<Renderer>();
            rend.sharedMaterial = _flag;

            var cp = go.AddComponent<Checkpoint>();
            SetRef(cp, "flagRenderer", rend);
        }

        static void BgLayer(string name, Transform parent, Sprite sprite, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
        }

        static TextMeshPro MakeTmp(string name, Transform parent, Vector3 localPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            if (_font != null) tmp.font = _font;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.richText = true;
            tmp.rectTransform.sizeDelta = size;
            go.transform.localPosition = localPos;
            return tmp;
        }

        static void Label3D(string name, Transform parent, string text, Vector3 pos, float fontSize, float height)
        {
            var tmp = MakeTmp(name, parent, pos, new Vector2(16f, height));
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
        }

        static TextMeshProUGUI UiText(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
            float fontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = Color.white;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 200);
            t.text = "";
            return t;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[LevelBuilder] Champ '{field}' introuvable sur {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList<T>(Object target, string field, List<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
