using System;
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
using Object = UnityEngine.Object;

namespace Game.Editor
{
    /// <summary>
    /// Génère le niveau d'exemple (scène Main) à partir de PREFABS modifiables par les étudiants.
    /// Outil de maintenance du template, sans menu (voir ProjectBootstrap.RunBatch) : il ÉCRASE la scène.
    ///
    /// - Les prefabs (Assets/_Project/Prefabs), configs (Data/Config) et upgrades (Data/Upgrades) ne sont créés
    ///   que s'ils n'existent pas : les modifications des étudiants ne sont jamais écrasées.
    /// - La SCÈNE, elle, est entièrement recréée. Après la première génération, on modifie le niveau
    ///   directement dans la scène ; ne relancer la génération que pour repartir de l'exemple.
    ///
    /// Plan (unités Unity, Y = hauteur des pieds). Deux niveaux superposés, chacun avec sa boucle et sa boutique.
    /// Pensé pour le tactile : plateformes d'au moins 1.8 de large, sauts sans précision au pixel.
    ///
    /// NIVEAU 1 (boucle 0, y = 0 → 8) :
    ///   - Bas (y=0) : départ x=3 → shaft wall-jump (x 5-8) → piques → fosse de piques → tour x 26-34
    ///   - Tour : plateformes alternées gauche/droite, +2 par étage, jusqu'au niveau haut (y=8)
    ///   - Haut (y=8) : retour vers la gauche avec trous et piques, puis chute dans le puits x -3..1 = ARRIVÉE
    ///   - Boutique 1 : x -15..-3 sous un plafond bas (on ne peut pas monter sur les boîtes).
    ///   Cibles : ~14 s pour un tour parfait au saut seul (~30 s en moyenne), ~3 s avec le wall jump.
    ///
    /// ACCÈS AU NIVEAU 2 : puits x -18..-15.5 à gauche de la boutique 1, de y=0 à y=16, entre deux murs :
    ///   on ne peut le monter qu'en wall jump. On redescend en se laissant tomber.
    ///
    /// NIVEAU 2 (boucle 1, sol y = 16, chemin du haut y = 25), score ×5 (GameConfig > Loops) :
    ///   - Boutique 2 : x -15.5..-3 (Dash, +1 Clone niv. 2, Score ×, Clones ×).
    ///   - Bas : départ x=3 → cheminée de wall jump (x 9..11) → corniche y=20 → fosse x 16..24.5
    ///     (marches pour passer sans dash, ou un dash par-dessus) → corniche y=19 → cheminée x 31.5..34 jusqu'à y=25
    ///   - Haut (y=25) : retour vers la gauche (piques, trou), puis chute dans le puits x -3..1 = ARRIVÉE.
    ///   Cibles : ~15 s pour un tour parfait (~30 s en moyenne), un peu moins avec le dash.
    /// </summary>
    public static class LevelBuilder
    {
        const string Root = ProjectBootstrap.Root;
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string MaterialsDir = Root + "/Art/Materials";
        const string SpritesDir = Root + "/Art/Sprites";
        const string UpgradesDir = Root + "/Data/Upgrades";
        const string ConfigDir = Root + "/Data/Config";
        const string WorldPrefabs = Root + "/Prefabs/World";
        const string ShopPrefabs = Root + "/Prefabs/Shop";
        const string CharacterPrefabs = Root + "/Prefabs/Characters";
        const string UiPrefabs = Root + "/Prefabs/UI";
        const float Depth = 4f;

        // Taille du joueur (le sprite provisoire fait 0.7 × 1.4 unités). Si on la change, vérifier :
        // plafond de la boutique (on ne doit pas tenir debout sur les boîtes), bas des murs du shaft,
        // hauteur de la ligne d'arrivée.
        const float PlayerHeight = 1.4f;
        const float PlayerRadius = 0.3f;

        /// <summary>Upgrades vendus dans la boutique du niveau 1 (les autres seront vendus ailleurs).</summary>
        static readonly string[] Level1ShopIds = { "score_per_lap", "clone", "wall_jump" };
        static readonly string[] Level2ShopIds = { "dash", "clone_lvl2", "score_multiplier", "clone_multiplier" };

        /// <summary>Hauteur du sol du niveau 2.</summary>
        const float F = 16f;

        static Material _ground, _platform, _wall, _hazard, _box, _pole, _flag, _gateStart, _gateFinish;
        static Sprite _whiteSprite, _characterSprite;
        static TMP_FontAsset _font;
        static GameObject _blockGround, _blockPlatform, _blockWall, _spike, _checkpoint, _gateStartPrefab, _gateFinishPrefab;
        static GameObject _upgradeBox, _player, _clone, _cloneChampion, _hud, _coin, _door;
        static Material _coinMat, _doorMat;
        static readonly List<UpgradeDefinition> _createdUpgrades = new();

        public static void Build()
        {
            // La scène d'abord : NewScene décharge les assets non référencés créés juste avant.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            _font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            CreateMaterials();
            CreateSprites();
            var upgrades = CreateUpgradeAssets();
            var movement = GetOrCreateAsset<PlayerMovementConfig>($"{ConfigDir}/PlayerMovement.asset", _ => { });
            var gameConfig = GetOrCreateAsset<GameConfig>($"{ConfigDir}/GameConfig.asset", c => c.upgrades = new List<UpgradeDefinition>(upgrades));
            AddNewUpgradesToConfig(gameConfig);
            CreatePrefabs(movement, upgrades.Find(u => u.id == "shortcut_door"));
            TemplateContent.EnsureSoundsAndAnimations(gameConfig);
            AssetDatabase.SaveAssets();

            BuildLighting();
            BuildGeometry();
            int boxes = BuildShop("Shop_Niveau1", ShopItems(upgrades, Level1ShopIds), -9f, 3.6f)
                        + BuildShop("Shop_Niveau2", ShopItems(upgrades, Level2ShopIds), -9.25f, F + 3.6f);
            BuildBackground();
            BuildCoins();

            var player = Place(_player, null, new Vector3(-1f, 0.05f, 0f));
            player.name = "Player";

            var systems = new GameObject("--- Systems ---").transform;
            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.transform.SetParent(systems);
            SetRef(gm, "config", gameConfig);
            SetRef(gm, "playerStats", player.GetComponent<PlayerStats>());
            SetRef(gm, "playerAbilities", player.GetComponent<PlayerAbilities>());

            var lap = new GameObject("LapManager").AddComponent<LapManager>();
            lap.transform.SetParent(systems);
            SetRef(lap, "player", player.GetComponent<PlayerController>());
            SetRef(lap, "respawn", player.GetComponent<PlayerRespawn>());

            var clones = new GameObject("CloneManager").AddComponent<CloneManager>();
            clones.transform.SetParent(systems);
            SetRef(clones, "clonePrefab", _clone);
            SetRef(clones, "championPrefab", _cloneChampion);

            var coins = new GameObject("CoinManager").AddComponent<CoinManager>();
            coins.transform.SetParent(systems);
            SetRef(coins, "player", player.transform);

            BuildCamera(player.transform);
            Place(_hud, null, Vector3.zero).name = "HUD";
            MobileUIBuilder.AddToOpenScene(); // commandes tactiles + menu pause

            EditorSceneManager.SaveScene(scene, ScenePath);
            MobileUIBuilder.SetBuildScenes();
            Debug.Log($"[LevelBuilder] Scène construite ({boxes} boîtes).");
        }

        // ================================================================ Niveau

        static void BuildGeometry()
        {
            var world = new GameObject("World").transform;
            BuildLevel1(Group("Niveau 1", world));
            BuildLevel2(Group("Niveau 2", world));
        }

        static void BuildLevel1(Transform level)
        {
            var solid = Group("Solid", level);
            var hazards = Group("Hazards", level);
            var markers = Group("Gates & Checkpoints", level);

            // Sol, murs extérieurs (assez hauts pour les deux niveaux)
            Block(_blockGround, "Ground", solid, -18, 34, -1, 0);
            Block(_blockWall, "Wall_Left", solid, -19, -18, -1, 31);
            Block(_blockWall, "Wall_Right", solid, 34, 35, -1, 31);

            // Boutique : boîtes de 4.2 de haut, plafond à 5.3 → 1.1 d'espace, moins que la taille du joueur.
            Block(_blockWall, "Shop_Ceiling", solid, -15, -3, 5.3f, 8);

            // Puits vers le niveau 2 (x -18..-15.5) : monté uniquement en wall jump entre le mur de gauche et ce mur.
            // Bas du mur à 2 : on passe dessous en marchant depuis la boutique.
            Block(_blockWall, "Shaft_Niveau2_Wall", solid, -15.5f, -15, 2.0f, F - 0.5f);

            // Shaft du wall jump juste après le départ (raccourci ~3 s). Murs suspendus sous les bords du
            // trou x 5..8 ; bas à 3.0 : on passe dessous en marchant, un saut suffit pour s'y accrocher.
            Block(_blockWall, "Shaft_Wall_L", solid, 4.5f, 5, 3.0f, 7.5f);
            Block(_blockWall, "Shaft_Wall_R", solid, 8, 8.5f, 3.0f, 7.5f);

            // Parcours bas. Fosse : plateformes larges (1.8) et écarts de 1.3, faciles au doigt.
            Spikes("Spikes_A", hazards, 11f, 12.5f, 0f);
            Spikes("Spikes_Pit", hazards, 14.5f, 22f, 0f);
            Block(_blockPlatform, "Pit_Platform_1", solid, 15.8f, 17.6f, 1.0f, 1.4f);
            Block(_blockPlatform, "Pit_Platform_2", solid, 18.9f, 20.7f, 1.0f, 1.4f);

            // Tour : écart horizontal d'au moins 2 entre les colonnes, pour monter au-dessus de la
            // plateforme suivante avant de l'atteindre (sinon la tête cogne dessous).
            Block(_blockPlatform, "Tower_R1", solid, 31, 34, 1.6f, 2.0f);
            Block(_blockPlatform, "Tower_L1", solid, 26.5f, 28.5f, 3.6f, 4.0f);
            Block(_blockPlatform, "Tower_R2", solid, 30.5f, 34, 5.6f, 6.0f);

            // Niveau haut (y = 8), parcouru vers la gauche.
            // Trous : x 17..20 (au-dessus de la fosse), x 5..8 (shaft), x -3..1 (puits → ARRIVÉE)
            Block(_blockGround, "Upper_3", solid, 20, 27.5f, 7.5f, 8);
            Block(_blockGround, "Upper_2", solid, 8, 17, 7.5f, 8);
            Spikes("Spikes_Upper", hazards, 11f, 12f, 8f);
            Block(_blockGround, "Upper_1", solid, 1, 5, 7.5f, 8);

            // Départ / arrivée / checkpoints. L'arrivée est hors d'atteinte depuis le sol :
            // on ne la traverse qu'en tombant du niveau haut.
            Gate(_gateStartPrefab, markers, new Vector3(3f, 0f, 0f), "Gate_Start", 0);
            Gate(_gateFinishPrefab, markers, new Vector3(-1f, 6.6f, 0f), "Gate_Finish", 0);

            Place(_checkpoint, markers, new Vector3(13.5f, 0.05f, 0f)).name = "Checkpoint_1";
            Place(_checkpoint, markers, new Vector3(23.5f, 0.05f, 0f)).name = "Checkpoint_2";
            Place(_checkpoint, markers, new Vector3(24f, 8.05f, 0f)).name = "Checkpoint_3";
            Place(_checkpoint, markers, new Vector3(15.5f, 8.05f, 0f)).name = "Checkpoint_4";
            // En bas du puits du niveau 2 : quand on redescend, on réapparaît au niveau 1 (et plus en haut).
            Place(_checkpoint, markers, new Vector3(-16.75f, 0.05f, 0f)).name = "Checkpoint_Puits";

            // Textes d'aide (modifiables directement dans la scène)
            var labels = Group("Labels", level);
            Label3D("Label_Shop", labels, "BOUTIQUE\n<size=50%>Saute sous une boîte pour acheter</size>", new Vector3(-9f, 6.65f, -2.1f), 4f, 1.6f);
            Label3D("Label_Start", labels, "DÉPART →", new Vector3(2.4f, 5.6f, -2.1f), 2.5f, 0.8f);
            Label3D("Label_Finish", labels, "ARRIVÉE ↓", new Vector3(-1f, 9.3f, -2.1f), 3f, 0.9f);
            Label3D("Label_Shaft", labels, "<size=70%>Wall jump ?</size>", new Vector3(6.5f, 2.6f, -2.1f), 2f, 0.6f);
            Label3D("Label_ToLevel2", labels, "<size=70%>Niveau 2 ↑\n(wall jump)</size>", new Vector3(-16.75f, 4f, -2.1f), 2f, 1f);
            Label3D("Label_Controls", labels,
                "<size=60%>Q/D ou ←/→ : bouger   Espace : sauter (maintenir = plus haut)\nSe plaquer contre un mur : glisser   Échap : pause</size>",
                new Vector3(-9f, 1.2f, -2.1f), 4.5f, 1.2f);
        }

        static void BuildLevel2(Transform level)
        {
            var solid = Group("Solid", level);
            var hazards = Group("Hazards", level);
            var markers = Group("Gates & Checkpoints", level);
            const float U = F + 9f; // chemin du haut (y = 25)

            // Sol du niveau 2 (sert aussi de plafond au niveau 1). Le trou x -18..-15.5 est le puits d'accès.
            Block(_blockGround, "N2_Ground", solid, -15.5f, 34, F - 0.5f, F);

            // Boutique 2 (même principe que la boutique 1)
            Block(_blockWall, "N2_Shop_Ceiling", solid, -15.5f, -3, F + 5.3f, U);

            // Cheminée de wall jump n°1 : mur suspendu (x 8.5..9) + bloc plein (x 11..16, haut à y=20).
            // On passe sous le mur suspendu en marchant, puis on rebondit entre les deux faces (écart de 2).
            Block(_blockWall, "N2_Climb_Hang", solid, 8.5f, 9, F + 2.2f, F + 6.5f);
            Block(_blockGround, "N2_Climb_Block", solid, 11, 16, F, F + 4);

            // Fosse : sans dash, on descend sur deux marches ; avec le dash, on traverse d'un coup (8.5 de vide).
            Spikes("N2_Spikes_Pit", hazards, 16f, 24.5f, F);
            Block(_blockPlatform, "N2_Step_1", solid, 18f, 19.5f, F + 1.1f, F + 1.5f);
            Block(_blockPlatform, "N2_Step_2", solid, 21.5f, 23f, F + 1.1f, F + 1.5f);
            Block(_blockGround, "N2_Ledge_B", solid, 24.5f, 34, F, F + 3);

            // Cheminée de wall jump n°2 : entre le mur de droite (x 34) et un mur suspendu (x 31..31.5),
            // jusqu'au chemin du haut. On passe sous le mur suspendu en marchant depuis la corniche.
            Block(_blockWall, "N2_Chimney_Hang", solid, 31f, 31.5f, F + 5, U);

            // Chemin du haut (y = 25), parcouru vers la gauche. Trou x 17..20.5 (retombe dans la fosse).
            Block(_blockGround, "N2_Upper_2", solid, 20.5f, 31.5f, U - 0.5f, U);
            Spikes("N2_Spikes_Upper_A", hazards, 25f, 26.5f, U);
            Block(_blockGround, "N2_Upper_1", solid, 1, 17, U - 0.5f, U);
            Spikes("N2_Spikes_Upper_B", hazards, 10f, 11.5f, U);

            // Départ / arrivée (boucle 1) et checkpoints
            Gate(_gateStartPrefab, markers, new Vector3(3f, F, 0f), "N2_Gate_Start", 1);
            Gate(_gateFinishPrefab, markers, new Vector3(-1f, U - 1.4f, 0f), "N2_Gate_Finish", 1);

            Place(_checkpoint, markers, new Vector3(-14f, F + 0.05f, 0f)).name = "N2_Checkpoint_Arrivee";
            Place(_checkpoint, markers, new Vector3(13.5f, F + 4.05f, 0f)).name = "N2_Checkpoint_1";
            Place(_checkpoint, markers, new Vector3(27f, F + 3.05f, 0f)).name = "N2_Checkpoint_2";
            Place(_checkpoint, markers, new Vector3(15f, U + 0.05f, 0f)).name = "N2_Checkpoint_3";

            var labels = Group("Labels", level);
            Label3D("N2_Label_Shop", labels, "BOUTIQUE NIVEAU 2\n<size=50%>Le dash est ici</size>", new Vector3(-9.25f, F + 7.15f, -2.1f), 4f, 1.6f);
            Label3D("N2_Label_Start", labels, "DÉPART →\n<size=60%>Niveau 2 : score ×5</size>", new Vector3(2.4f, F + 5.6f, -2.1f), 2.5f, 1.2f);
            Label3D("N2_Label_Finish", labels, "ARRIVÉE ↓", new Vector3(-1f, U + 1.3f, -2.1f), 3f, 0.9f);
            Label3D("N2_Label_Climb", labels, "<size=70%>Wall jump ↑</size>", new Vector3(10f, F + 1.6f, -2.1f), 2f, 0.6f);
            Label3D("N2_Label_Dash", labels, "<size=70%>Dash ?</size>", new Vector3(20.25f, F + 5.5f, -2.1f), 2f, 0.6f);
        }

        /// <summary>Place une ligne de départ ou d'arrivée et règle sa boucle (0 = niveau 1, 1 = niveau 2).</summary>
        static void Gate(GameObject prefab, Transform parent, Vector3 position, string name, int loop)
        {
            var go = Place(prefab, parent, position);
            go.name = name;
            var gate = go.GetComponent<LapGate>();
            if (gate == null) return;
            gate.loop = loop;
            EditorUtility.SetDirty(gate);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
        }

        /// <summary>
        /// Emplacements des pièces (upgrade "Pièces bonus") : la pièce n°k n'apparaît qu'au niveau k.
        /// Placées sur des passages un peu risqués pour récompenser la prise de risque.
        /// </summary>
        static void BuildCoins()
        {
            var group = new GameObject("Coins").transform;
            Vector3[] spots =
            {
                new(6.5f, 1.0f, 0f),   // 1 : sous le shaft, facile
                new(11.75f, 2.3f, 0f), // 2 : au-dessus des piques A
                new(18.2f, 2.6f, 0f),  // 3 : au-dessus de la fosse
                new(32.5f, 3.2f, 0f),  // 4 : dans la tour, entre R1 et R2
                new(11.5f, 9.3f, 0f),  // 5 : au-dessus des piques du niveau haut
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var c = Place(_coin, group, spots[i]);
                c.name = $"Coin_{i + 1}";
                var comp = c.GetComponent<Coin>();
                comp.order = i + 1;
                EditorUtility.SetDirty(comp);
                PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
            }
        }

        /// <summary>Les upgrades d'une boutique, dans l'ordre de la liste d'identifiants.</summary>
        static List<UpgradeDefinition> ShopItems(List<UpgradeDefinition> all, string[] ids)
        {
            var list = new List<UpgradeDefinition>();
            foreach (var id in ids)
            {
                var u = all.Find(x => x.id == id);
                if (u != null) list.Add(u);
            }
            return list;
        }

        static int BuildShop(string name, List<UpgradeDefinition> upgrades, float centerX, float y)
        {
            var shop = new GameObject(name).transform;
            const float spacing = 3f; // boîtes centrées dans la boutique
            float x = centerX - spacing * (upgrades.Count - 1) * 0.5f;
            foreach (var up in upgrades)
            {
                var box = Place(_upgradeBox, shop, new Vector3(x, y, 0f));
                box.name = $"Box_{up.name}";
                var comp = box.GetComponent<UpgradeBox>();
                comp.Upgrade = up;
                EditorUtility.SetDirty(comp);
                PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
                x += spacing;
            }
            return upgrades.Count;
        }

        static void BuildBackground()
        {
            var bg = new GameObject("Background_2D").transform;
            BgLayer("BG_Far", bg, new Vector3(8f, 12f, 60f), new Vector3(160f, 60f, 1f), new Color(0.55f, 0.7f, 0.9f));
            BgLayer("BG_Mid", bg, new Vector3(8f, 4f, 30f), new Vector3(110f, 14f, 1f), new Color(0.42f, 0.52f, 0.68f));
            BgLayer("BG_Near", bg, new Vector3(8f, 1f, 12f), new Vector3(80f, 5f, 1f), new Color(0.32f, 0.4f, 0.48f));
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

        // ================================================================ Prefabs (créés une seule fois)

        static void CreatePrefabs(PlayerMovementConfig movement, UpgradeDefinition doorUpgrade)
        {
            _coin = GetOrCreatePrefab($"{WorldPrefabs}/Coin.prefab", MakeCoin);
            _door = GetOrCreatePrefab($"{WorldPrefabs}/Door_Shortcut.prefab", () => MakeDoor(doorUpgrade));
            _cloneChampion = GetOrCreatePrefab($"{CharacterPrefabs}/Clone_Champion.prefab",
                () => MakeClone("Clone_Champion", new Color(1f, 0.82f, 0.25f, 0.8f)));
            foreach (var dir in new[] { WorldPrefabs, ShopPrefabs, CharacterPrefabs, UiPrefabs })
                ProjectBootstrap.EnsureFolder(dir);

            _blockGround = GetOrCreatePrefab($"{WorldPrefabs}/Block_Ground.prefab", () => MakeBlock("Block_Ground", _ground));
            _blockPlatform = GetOrCreatePrefab($"{WorldPrefabs}/Block_Platform.prefab", () => MakeBlock("Block_Platform", _platform));
            _blockWall = GetOrCreatePrefab($"{WorldPrefabs}/Block_Wall.prefab", () => MakeBlock("Block_Wall", _wall));
            _spike = GetOrCreatePrefab($"{WorldPrefabs}/Spike.prefab", MakeSpike);
            _checkpoint = GetOrCreatePrefab($"{WorldPrefabs}/Checkpoint.prefab", MakeCheckpoint);
            _gateStartPrefab = GetOrCreatePrefab($"{WorldPrefabs}/Gate_Start.prefab", () => MakeGate("Gate_Start", LapGateType.Start));
            _gateFinishPrefab = GetOrCreatePrefab($"{WorldPrefabs}/Gate_Finish.prefab", () => MakeGate("Gate_Finish", LapGateType.Finish));
            _upgradeBox = GetOrCreatePrefab($"{ShopPrefabs}/UpgradeBox.prefab", MakeUpgradeBox);
            _player = GetOrCreatePrefab($"{CharacterPrefabs}/Player.prefab", () => MakePlayer(movement));
            _clone = GetOrCreatePrefab($"{CharacterPrefabs}/Clone.prefab", () => MakeClone("Clone", new Color(0.45f, 0.85f, 1f, 0.55f)));
            _hud = GetOrCreatePrefab($"{UiPrefabs}/HUD.prefab", MakeHud);
        }

        static GameObject GetOrCreatePrefab(string path, Func<GameObject> create)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = create();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Bloc de 1×1 (profondeur 4) : on règle sa taille avec le Scale X/Y de la racine.</summary>
        static GameObject MakeBlock(string name, Material mat)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 1f, Depth);
            var mesh = Primitive(PrimitiveType.Cube, "Mesh", root.transform, mat);
            mesh.transform.localScale = new Vector3(1f, 1f, Depth);
            root.isStatic = true;
            mesh.isStatic = true;
            return root;
        }

        /// <summary>Une pique de 0.5 de large. Pour une rangée, dupliquer le prefab.</summary>
        static GameObject MakeSpike()
        {
            var root = new GameObject("Spike");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.2f, 0f);
            col.size = new Vector3(0.45f, 0.4f, Depth);
            root.AddComponent<Hazard>();
            var mesh = Primitive(PrimitiveType.Cube, "Mesh", root.transform, _hazard);
            mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            mesh.transform.localScale = new Vector3(0.32f, 0.32f, Depth * 0.9f);
            return root;
        }

        static GameObject MakeCheckpoint()
        {
            var root = new GameObject("Checkpoint");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(1f, 3f, Depth);

            var pole = Primitive(PrimitiveType.Cylinder, "Pole", root.transform, _pole);
            pole.transform.localPosition = new Vector3(0f, 1f, 1.2f);
            pole.transform.localScale = new Vector3(0.08f, 1f, 0.08f);

            var flag = Primitive(PrimitiveType.Cube, "Flag", root.transform, _flag);
            flag.transform.localPosition = new Vector3(0.3f, 1.75f, 1.2f);
            flag.transform.localScale = new Vector3(0.55f, 0.35f, 0.04f);

            var cp = root.AddComponent<Checkpoint>();
            SetRef(cp, "flagRenderer", flag.GetComponent<Renderer>());
            return root;
        }

        /// <summary>Départ : poteau vertical posé au sol. Arrivée : bande horizontale (centrée).</summary>
        static GameObject MakeGate(string name, LapGateType type)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            root.AddComponent<LapGate>().type = type;

            var vis = Primitive(PrimitiveType.Cube, "Visual", root.transform, type == LapGateType.Start ? _gateStart : _gateFinish);
            if (type == LapGateType.Start)
            {
                col.center = new Vector3(0f, 2.75f, 0f);
                col.size = new Vector3(0.3f, 5.5f, Depth);
                vis.transform.localPosition = new Vector3(0f, 2.75f, -Depth * 0.5f);
                vis.transform.localScale = new Vector3(0.1f, 5.5f, 0.1f);
            }
            else
            {
                col.size = new Vector3(4f, 1.4f, Depth);
                vis.transform.localPosition = new Vector3(0f, 0f, -Depth * 0.5f);
                vis.transform.localScale = new Vector3(4f, 0.05f, 0.1f);
            }
            return root;
        }

        static GameObject MakeUpgradeBox()
        {
            var root = new GameObject("UpgradeBox");
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 1.2f, 1.6f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var mesh = Primitive(PrimitiveType.Cube, "Mesh", visual, _box);
            mesh.transform.localScale = new Vector3(1.6f, 1.2f, 1.6f);

            var label = MakeTmp("Label", visual, new Vector3(0f, 0f, -0.82f), new Vector2(1.55f, 1.15f));
            label.fontSize = 2.2f;
            label.color = new Color(0.12f, 0.1f, 0.08f);

            var box = root.AddComponent<UpgradeBox>();
            SetRef(box, "visual", visual);
            SetRef(box, "boxRenderer", mesh.GetComponent<Renderer>());
            SetRef(box, "label", label);
            return root;
        }

        static GameObject MakePlayer(PlayerMovementConfig movement)
        {
            var player = new GameObject("Player");
            var rb = player.AddComponent<Rigidbody>();
            rb.mass = 1f;
            var col = player.AddComponent<CapsuleCollider>();
            col.radius = PlayerRadius;
            col.height = PlayerHeight;
            col.center = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            col.sharedMaterial = GetOrCreateNoFriction();

            var stats = player.AddComponent<PlayerStats>();
            stats.Config = movement;
            player.AddComponent<PlayerAbilities>();
            var controller = player.AddComponent<PlayerController>();
            var respawn = player.AddComponent<PlayerRespawn>();

            // Visuel : sprite avec pivot en bas (aux pieds). Remplacer le sprite ici par celui du personnage.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = _characterSprite;
            sr.shadowCastingMode = ShadowCastingMode.On;
            var pv = visual.AddComponent<PlayerVisual>();
            SetRef(pv, "controller", controller);
            SetRef(pv, "spriteRenderer", sr);

            SetRef(respawn, "visualRoot", visual);
            return player;
        }

        static GameObject MakeCoin()
        {
            var root = new GameObject("Coin");
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.4f;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var mesh = Primitive(PrimitiveType.Cylinder, "Mesh", visual.transform, _coinMat);
            mesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mesh.transform.localScale = new Vector3(0.5f, 0.04f, 0.5f);
            var coin = root.AddComponent<Coin>();
            SetRef(coin, "visual", visual);
            return root;
        }

        /// <summary>Porte de raccourci : un mur (1 × 3) qui disparaît quand l'upgrade est acheté.</summary>
        static GameObject MakeDoor(UpgradeDefinition doorUpgrade)
        {
            var root = new GameObject("Door_Shortcut");
            var door = new GameObject("Door");
            door.transform.SetParent(root.transform, false);
            door.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var col = door.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 3f, Depth);
            var mesh = Primitive(PrimitiveType.Cube, "Mesh", door.transform, _doorMat);
            mesh.transform.localScale = new Vector3(1f, 3f, Depth);

            var unlock = root.AddComponent<UpgradeUnlockable>();
            unlock.Upgrade = doorUpgrade;
            var so = new SerializedObject(unlock);
            var locked = so.FindProperty("activeWhenLocked");
            locked.arraySize = 1;
            locked.GetArrayElementAtIndex(0).objectReferenceValue = door;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static GameObject MakeClone(string name, Color color)
        {
            var root = new GameObject(name);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0f, 0.3f); // légèrement derrière le joueur
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = _characterSprite;
            sr.color = color;
            return root;
        }

        static GameObject MakeHud()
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
            var status = UiText("Status", canvasGo.transform, new Vector2(1, 1), new Vector2(-40, -160), new Vector2(500, 140), 29, TextAlignmentOptions.TopRight);
            var msg = UiText("Message", canvasGo.transform, new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(1200, 160), 48, TextAlignmentOptions.Top);

            var hud = canvasGo.AddComponent<HUDController>();
            SetRef(hud, "scoreText", score);
            SetRef(hud, "perLapText", perLap);
            SetRef(hud, "clonesText", clones);
            SetRef(hud, "timerText", timer);
            SetRef(hud, "bestText", best);
            SetRef(hud, "statusText", status);
            SetRef(hud, "messageText", msg);
            return canvasGo;
        }

        // ================================================================ Assets de données

        static List<UpgradeDefinition> CreateUpgradeAssets()
        {
            ProjectBootstrap.EnsureFolder(UpgradesDir);
            _createdUpgrades.Clear();
            // Fichier, id, nom affiché, description, effet, valeur/niveau, prix de base, croissance du prix, max (0 = ∞)
            return new List<UpgradeDefinition>
            {
                // Économie
                Upgrade("Upgrade_ScorePerLap", "score_per_lap", "+5 Score/tour", "+5 score à chaque tour. Le total double tous les 5 niveaux", UpgradeEffect.ScorePerLap, 5f, 15, 1.4, 0, milestoneEvery: 5, gainText: "+{0} score/tour"),
                Upgrade("Upgrade_ScoreMultiplier", "score_multiplier", "Score ×", "+10 % de score par tour. Le total double tous les 10 niveaux", UpgradeEffect.ScoreMultiplier, 0.1f, 200, 1.35, 0, milestoneEvery: 10, gainText: "+{1} de score"),
                Upgrade("Upgrade_PerfectLap", "perfect_lap", "Tour parfait", "+10 % pour un tour sans mort", UpgradeEffect.PerfectLapBonus, 0.1f, 75, 1.9, 5),
                Upgrade("Upgrade_RecordBonus", "record_bonus", "Prime de record", "Record battu : +1× le score par tour", UpgradeEffect.RecordBonus, 1f, 90, 2.0, 5),
                Upgrade("Upgrade_Streak", "streak", "Série", "+5 % par tour sans mort d'affilée (max +10 % par niveau)", UpgradeEffect.StreakBonus, 0.1f, 120, 1.9, 5),
                Upgrade("Upgrade_PriceDiscount", "price_discount", "Négociateur", "−5 % sur tous les prix", UpgradeEffect.PriceDiscount, 0.05f, 150, 2.2, 5),
                Upgrade("Upgrade_OfflineIncome", "offline_income", "Revenu hors ligne", "Les clones gagnent +10 % hors ligne (8 h max)", UpgradeEffect.OfflineIncome, 0.1f, 200, 2.0, 5),
                Upgrade("Upgrade_Coins", "coins", "Pièces bonus", "+1 pièce sur la boucle (+20 % du tour)", UpgradeEffect.Coins, 1f, 50, 2.0, 5),
                Upgrade("Upgrade_Magnet", "magnet", "Aimant", "Attire les pièces (de près, puis de loin)", UpgradeEffect.MagnetRange, 2.5f, 150, 2.5, 2),
                // Clones
                Upgrade("Upgrade_Clone", "clone", "+1 Clone", "Un fantôme rejoue ton meilleur tour du niveau 1", UpgradeEffect.AddClone, 1f, 50, 1.5, 0, gainText: "+{0} clone"),
                Upgrade("Upgrade_Clone2", "clone_lvl2", "+1 Clone niv. 2", "Un fantôme rejoue ton meilleur tour du niveau 2", UpgradeEffect.AddClone, 1f, 300, 1.5, 0, gainText: "+{0} clone niv. 2", loop: 1),
                Upgrade("Upgrade_CloneMultiplier", "clone_multiplier", "Clones ×", "+0.05× du score par tour pour chaque clone. Le total double tous les 10 niveaux", UpgradeEffect.CloneMultiplier, 0.05f, 300, 1.4, 0, milestoneEvery: 10, gainText: "+{0}× par clone"),
                Upgrade("Upgrade_CloneSpeed", "clone_speed", "Clones rapides", "Les clones rejouent +10 % plus vite", UpgradeEffect.CloneSpeed, 0.1f, 150, 2.0, 5),
                Upgrade("Upgrade_ChampionClone", "champion_clone", "Clone champion", "Un clone doré qui rapporte 100 % du score par tour", UpgradeEffect.ChampionClone, 1f, 500, 1, 1),
                // Mouvement
                Upgrade("Upgrade_WallJump", "wall_jump", "Wall jump", "Saute depuis un mur", UpgradeEffect.UnlockWallJump, 1f, 80, 1, 1),
                Upgrade("Upgrade_Dash", "dash", "Dash", "Dash horizontal (Maj / X, ou bouton DASH)", UpgradeEffect.UnlockDash, 1f, 500, 1, 1),
                Upgrade("Upgrade_MoveSpeed", "move_speed", "Vitesse", "+0.5 vitesse de course", UpgradeEffect.MoveSpeed, 0.5f, 30, 1.6, 5),
                Upgrade("Upgrade_AirJump", "air_jump", "Saut en l'air", "Niv. 1 : double saut. Niv. 2 : triple saut", UpgradeEffect.AirJump, 1f, 200, 3.0, 2),
                Upgrade("Upgrade_ExtraDash", "extra_dash", "Dash +1", "+1 dash avant de toucher le sol", UpgradeEffect.ExtraDash, 1f, 250, 3.0, 2),
                Upgrade("Upgrade_DirectionalDash", "directional_dash", "Dash 8 directions", "Le dash suit la direction tenue", UpgradeEffect.DirectionalDash, 1f, 300, 1, 1),
                Upgrade("Upgrade_WallGrip", "wall_grip", "Grip renforcé", "Niv. 1 : glissade 2× plus lente. Niv. 2 : accroché", UpgradeEffect.WallGrip, 0.5f, 60, 2.5, 2),
                Upgrade("Upgrade_Glide", "glide", "Planer", "Maintiens Saut en tombant pour planer", UpgradeEffect.Glide, 1f, 180, 1, 1),
                Upgrade("Upgrade_JumpHeight", "jump_height", "Super saut", "+0.2 de hauteur de saut", UpgradeEffect.JumpHeight, 0.2f, 80, 1.8, 5),
                // Survie / niveau
                Upgrade("Upgrade_Shield", "shield", "Seconde chance", "+1 coup absorbé par tour", UpgradeEffect.Shield, 1f, 100, 2.0, 5),
                Upgrade("Upgrade_FastRespawn", "fast_respawn", "Respawn rapide", "Niv. 1 : 2× plus rapide. Niv. 2 : instantané", UpgradeEffect.FastRespawn, 0.5f, 40, 2.5, 2),
                Upgrade("Upgrade_ShortcutDoor", "shortcut_door", "Porte de raccourci", "Ouvre les portes de raccourci", UpgradeEffect.Unlock, 1f, 100, 1, 1),
            };
        }

        /// <summary>
        /// Ajoute au GameConfig les upgrades que le générateur vient de créer (sinon ils n'auraient aucun effet).
        /// Les upgrades déjà présents ou retirés volontairement par les étudiants ne sont pas touchés.
        /// </summary>
        static void AddNewUpgradesToConfig(GameConfig config)
        {
            bool changed = false;
            foreach (var u in _createdUpgrades)
            {
                if (config.upgrades.Contains(u)) continue;
                config.upgrades.Add(u);
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(config);
        }

        static UpgradeDefinition Upgrade(string file, string id, string name, string desc, UpgradeEffect effect,
            float value, double cost, double growth, int max, int milestoneEvery = 0, float milestoneMultiplier = 2f, string gainText = "", int loop = 0)
        {
            return GetOrCreateAsset<UpgradeDefinition>($"{UpgradesDir}/{file}.asset", def =>
            {
                _createdUpgrades.Add(def);
                def.id = id;
                def.displayName = name;
                def.description = desc;
                def.effect = effect;
                def.valuePerLevel = value;
                def.baseCost = cost;
                def.costGrowth = growth;
                def.maxLevel = max;
                def.milestoneEvery = milestoneEvery;
                def.milestoneMultiplier = milestoneMultiplier;
                def.gainText = gainText;
                def.loop = loop;
            });
        }

        /// <summary>Charge l'asset s'il existe (sans le modifier), sinon le crée et l'initialise.</summary>
        static T GetOrCreateAsset<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            ProjectBootstrap.EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            var asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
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
            _coinMat = Mat("M_Coin", new Color(1f, 0.85f, 0.2f));
            _doorMat = Mat("M_Door", new Color(0.45f, 0.3f, 0.6f));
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

        static void CreateSprites()
        {
            ProjectBootstrap.EnsureFolder(SpritesDir);

            // Carré blanc 1×1 unité, pivot centré (fonds).
            _whiteSprite = GetOrCreateSprite($"{SpritesDir}/Placeholder_White.png", 16, 16, 16f, SpriteAlignment.Center,
                (x, y) => new Color32(255, 255, 255, 255));

            // Personnage provisoire 0.7 × 1.4 unités, pivot en bas, avec un "œil" pour voir l'orientation.
            _characterSprite = GetOrCreateSprite($"{SpritesDir}/Placeholder_Character.png", 14, 28, 20f, SpriteAlignment.BottomCenter,
                (x, y) => x is >= 9 and <= 11 && y is >= 20 and <= 22
                    ? new Color32(30, 30, 40, 255)
                    : new Color32(255, 255, 255, 255));
        }

        internal static Sprite GetOrCreateSprite(string path, int w, int h, float ppu, SpriteAlignment pivot, Func<int, int, Color32> pixel,
            FilterMode filter = FilterMode.Point)
        {
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, pixel(x, y));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = filter;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent);
            return t;
        }

        /// <summary>Place un prefab de bloc et l'étire pour couvrir le rectangle donné.</summary>
        static void Block(GameObject prefab, string name, Transform parent, float xMin, float xMax, float yMin, float yMax)
        {
            var go = Place(prefab, parent, new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f));
            go.name = name;
            go.transform.localScale = new Vector3(xMax - xMin, yMax - yMin, 1f);
        }

        /// <summary>Rangée de piques (prefab Spike dupliqué) entre xMin et xMax.</summary>
        static void Spikes(string name, Transform parent, float xMin, float xMax, float floorY)
        {
            var row = Group(name, parent);
            const float spikeWidth = 0.5f;
            int n = Mathf.Max(1, Mathf.RoundToInt((xMax - xMin) / spikeWidth));
            float step = (xMax - xMin) / n;
            for (int i = 0; i < n; i++)
                Place(_spike, row, new Vector3(xMin + step * (i + 0.5f), floorY, 0f)).name = $"Spike_{i:00}";
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void BgLayer(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _whiteSprite;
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
    }
}
