using System.IO;
using Game.Incremental;
using Game.Player;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor
{
    /// <summary>
    /// Setup initial du projet (URP + scène 2,5D de test). Relançable via Tools > Game > Bootstrap Project :
    /// ne recrée pas ce qui existe déjà, sauf la scène si on le confirme.
    /// Appelable en batchmode : -executeMethod Game.Editor.ProjectBootstrap.RunBatch
    /// </summary>
    public static class ProjectBootstrap
    {
        const string Root = "Assets/_Project";
        const string SettingsDir = Root + "/Settings";
        const string UrpAssetPath = SettingsDir + "/URP_Asset.asset";
        const string UrpRendererPath = SettingsDir + "/URP_Renderer.asset";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string PlaceholderSpritePath = Root + "/Art/Sprites/Placeholder_White.png";
        const string MaterialsDir = Root + "/Art/Materials";

        static readonly string[] Folders =
        {
            "Art/Characters", "Art/Backgrounds", "Art/Sprites", "Art/Materials", "Art/Models", "Art/VFX",
            "Audio/Music", "Audio/SFX",
            "Data/Upgrades",
            "Input",
            "Prefabs/Characters", "Prefabs/World", "Prefabs/UI",
            "Scenes",
            "Settings",
            "Scripts/Runtime/Player", "Scripts/Runtime/Incremental", "Scripts/Runtime/World",
            "Scripts/Runtime/UI", "Scripts/Editor",
        };

        [MenuItem("Tools/Game/Bootstrap Project")]
        public static void RunMenu()
        {
            bool rebuildScene = !File.Exists(ScenePath) ||
                                EditorUtility.DisplayDialog("Bootstrap", "Recréer la scène Main ?", "Oui", "Non");
            Run(rebuildScene);
        }

        public static void RunBatch() => Run(rebuildScene: true);

        static void Run(bool rebuildScene)
        {
            CreateFolders();
            var urp = SetupUrp();
            ConfigurePlayerAndQuality();
            if (rebuildScene) BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Bootstrap] Terminé. URP = {AssetDatabase.GetAssetPath(urp)}");
        }

        static void CreateFolders()
        {
            foreach (var f in Folders)
            {
                string path = Root;
                foreach (var part in f.Split('/'))
                {
                    string next = path + "/" + part;
                    if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(path, part);
                    path = next;
                }
            }
        }

        static UniversalRenderPipelineAsset SetupUrp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, UrpRendererPath);

                asset = UniversalRenderPipelineAsset.Create(renderer);
                asset.msaaSampleCount = 4;
                asset.supportsHDR = true;
                asset.shadowDistance = 60f;
                AssetDatabase.CreateAsset(asset, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            return asset;
        }

        static void ConfigurePlayerAndQuality()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        // ---------------------------------------------------------------- Scène

        static void BuildScene()
        {
            var sprite = GetOrCreatePlaceholderSprite();
            var groundMat = GetOrCreateMaterial("M_Ground", new Color(0.35f, 0.38f, 0.42f));
            var platformMat = GetOrCreateMaterial("M_Platform", new Color(0.55f, 0.45f, 0.35f));
            var pickupMat = GetOrCreateMaterial("M_Pickup", new Color(1f, 0.8f, 0.2f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lumière
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.7f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.22f);

            // Monde 3D (plan de jeu à Z = 0, profondeur des blocs = 4)
            var world = new GameObject("World").transform;
            CreateBlock("Ground", world, new Vector3(20f, -0.5f, 0f), new Vector3(60f, 1f, 4f), groundMat);
            CreateBlock("Platform_01", world, new Vector3(6f, 1.5f, 0f), new Vector3(4f, 0.5f, 4f), platformMat);
            CreateBlock("Platform_02", world, new Vector3(12f, 3f, 0f), new Vector3(3f, 0.5f, 4f), platformMat);
            CreateBlock("Platform_03", world, new Vector3(18f, 4.5f, 0f), new Vector3(4f, 0.5f, 4f), platformMat);
            CreateBlock("Wall_Left", world, new Vector3(-10.5f, 5f, 0f), new Vector3(1f, 12f, 4f), groundMat);

            // Collectibles
            var pickups = new GameObject("Pickups").transform;
            Vector3[] pickupPos = { new(3f, 1f, 0f), new(6f, 2.6f, 0f), new(12f, 4.1f, 0f), new(18f, 5.6f, 0f) };
            for (int i = 0; i < pickupPos.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"Pickup_{i:00}";
                p.transform.SetParent(pickups);
                p.transform.position = pickupPos[i];
                p.transform.localScale = Vector3.one * 0.4f;
                p.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                p.GetComponent<Renderer>().sharedMaterial = pickupMat;
                p.GetComponent<Collider>().isTrigger = true;
                p.AddComponent<CurrencyPickup>();
            }

            // Arrière-plans 2D (plans de sprites en profondeur : la caméra perspective donne la parallaxe)
            var bg = new GameObject("Background_2D").transform;
            CreateBackgroundLayer("BG_Far", bg, sprite, new Vector3(20f, 8f, 60f), new Vector3(160f, 50f, 1f), new Color(0.55f, 0.7f, 0.9f));
            CreateBackgroundLayer("BG_Mid", bg, sprite, new Vector3(20f, 3f, 30f), new Vector3(120f, 12f, 1f), new Color(0.4f, 0.5f, 0.65f));
            CreateBackgroundLayer("BG_Near", bg, sprite, new Vector3(20f, 0.5f, 12f), new Vector3(90f, 4f, 1f), new Color(0.3f, 0.38f, 0.45f));

            // Joueur : physique 3D + visuel sprite 2D
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1f, 0f);
            var rb = player.AddComponent<Rigidbody>();
            rb.mass = 1f;
            var col = player.AddComponent<CapsuleCollider>();
            col.radius = 0.35f;
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);
            var noFriction = GetOrCreatePhysicsMaterial();
            col.sharedMaterial = noFriction;
            var stats = player.AddComponent<PlayerStats>();
            var controller = player.AddComponent<PlayerController>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 1.8f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.95f, 0.35f, 0.4f);
            sr.shadowCastingMode = ShadowCastingMode.On;
            var so = new SerializedObject(controller);
            so.FindProperty("visual").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            // GameState
            var gs = new GameObject("GameState").AddComponent<GameState>();
            var gso = new SerializedObject(gs);
            gso.FindProperty("player").objectReferenceValue = stats;
            gso.ApplyModifiedPropertiesWithoutUndo();

            // Caméra : perspective + Cinemachine (vue de côté)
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
            camGo.transform.position = new Vector3(0f, 2.5f, -18f);

            var vcamGo = new GameObject("CM_FollowCamera");
            vcamGo.transform.position = camGo.transform.position;
            vcamGo.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = player.transform;
            var lens = vcam.Lens;
            lens.FieldOfView = 30f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 200f;
            vcam.Lens = lens;
            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 2.5f, -18f);
            var tracker = follow.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.4f, 0.6f, 0f);
            follow.TrackerSettings = tracker;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void CreateBlock(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        static void CreateBackgroundLayer(string name, Transform parent, Sprite sprite, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
        }

        // ---------------------------------------------------------------- Assets

        static Sprite GetOrCreatePlaceholderSprite()
        {
            if (!File.Exists(PlaceholderSpritePath))
            {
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

        static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static PhysicsMaterial GetOrCreatePhysicsMaterial()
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
    }
}
