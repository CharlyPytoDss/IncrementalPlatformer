using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor
{
    /// <summary>
    /// Setup du projet : dossiers, URP, réglages, ressources TextMeshPro, puis construction de la scène.
    /// Menu : Tools > Game. En batchmode :
    ///   -executeMethod Game.Editor.ProjectBootstrap.ImportTmpEssentials   (une fois, avant le reste)
    ///   -executeMethod Game.Editor.ProjectBootstrap.RunBatch
    /// </summary>
    public static class ProjectBootstrap
    {
        public const string Root = "Assets/_Project";
        const string SettingsDir = Root + "/Settings";
        const string UrpAssetPath = SettingsDir + "/URP_Asset.asset";
        const string UrpRendererPath = SettingsDir + "/URP_Renderer.asset";
        const string TmpEssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        static readonly string[] Folders =
        {
            "Art/Characters", "Art/Backgrounds", "Art/Sprites", "Art/Materials", "Art/Models", "Art/VFX",
            "Audio/Music", "Audio/SFX",
            "Data/Upgrades",
            "Input",
            "Prefabs/Characters", "Prefabs/World", "Prefabs/UI",
            "Scenes",
            "Settings",
        };

        [MenuItem("Tools/Game/Avancé/Setup Project (URP, dossiers, TMP)", priority = 200)]
        public static void SetupMenu()
        {
            ImportTmpEssentials();
            Setup();
        }

        [MenuItem("Tools/Game/Avancé/Générer le niveau d'exemple (ÉCRASE la scène Main)", priority = 201)]
        public static void RebuildLevelMenu()
        {
            if (!EditorUtility.DisplayDialog("Générer le niveau d'exemple",
                    "La scène Main va être ENTIÈREMENT recréée : toutes les modifications faites dans la scène seront perdues.\n\n" +
                    "Les prefabs, configs et upgrades existants ne sont PAS modifiés.",
                    "Recréer la scène", "Annuler"))
                return;
            Setup();
            LevelBuilder.Build();
        }

        public static void RunBatch()
        {
            Setup();
            LevelBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Bootstrap] Terminé.");
        }

        public static void ImportTmpEssentials()
        {
            if (File.Exists(TmpSettingsPath)) return;
            AssetDatabase.ImportPackage(TmpEssentialsPackage, false);
            AssetDatabase.Refresh();
            Debug.Log("[Bootstrap] TMP Essential Resources importées.");
        }

        static void Setup()
        {
            CreateFolders();
            SetupUrp();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void CreateFolders()
        {
            foreach (var f in Folders) EnsureFolder($"{Root}/{f}");
        }

        static void SetupUrp()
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
        }
    }
}
