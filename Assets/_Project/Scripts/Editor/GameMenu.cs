using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Raccourcis pour les étudiants : menu Tools > Game sélectionne directement les fichiers à modifier.
    /// </summary>
    public static class GameMenu
    {
        const string Root = ProjectBootstrap.Root;

        [MenuItem("Tools/Game/Config du jeu (économie, upgrades)", priority = 0)]
        static void SelectGameConfig() => Select($"{Root}/Data/Config/GameConfig.asset");

        [MenuItem("Tools/Game/Config du mouvement (game feel)", priority = 1)]
        static void SelectMovement() => Select($"{Root}/Data/Config/PlayerMovement.asset");

        [MenuItem("Tools/Game/Dossier des upgrades", priority = 2)]
        static void SelectUpgrades() => Select($"{Root}/Data/Upgrades");

        [MenuItem("Tools/Game/Sons du jeu", priority = 3)]
        static void SelectAudio() => Select($"{Root}/Data/Config/GameAudio.asset");

        [MenuItem("Tools/Game/Animator du joueur (animations)", priority = 4)]
        static void SelectAnimations() => Select($"{Root}/Art/Characters/Animations/Player.controller");

        [MenuItem("Tools/Game/Prefabs du niveau", priority = 20)]
        static void SelectWorldPrefabs() => Select($"{Root}/Prefabs/World");

        [MenuItem("Tools/Game/Prefab du joueur", priority = 21)]
        static void SelectPlayer() => Select($"{Root}/Prefabs/Characters/Player.prefab");

        [MenuItem("Tools/Game/Prefab des clones", priority = 22)]
        static void SelectClone() => Select($"{Root}/Prefabs/Characters/Clone.prefab");

        [MenuItem("Tools/Game/Prefab des boîtes de la boutique", priority = 23)]
        static void SelectBox() => Select($"{Root}/Prefabs/Shop/UpgradeBox.prefab");

        [MenuItem("Tools/Game/Effacer la sauvegarde", priority = 40)]
        static void DeleteSave()
        {
            Game.Core.SaveSystem.Delete();
            Debug.Log($"[Save] Sauvegarde effacée ({Game.Core.SaveSystem.FilePath}).");
        }

        static void Select(string path)
        {
            var obj = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (obj == null)
            {
                EditorUtility.DisplayDialog("Introuvable",
                    $"{path} n'existe pas.\nIl a peut-être été déplacé ou supprimé : récupère-le depuis un ancien commit dans GitHub Desktop.", "OK");
                return;
            }
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
            EditorUtility.FocusProjectWindow();
        }
    }
}
