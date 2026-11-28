using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Fenêtre de test (Tools > Game > Debug des upgrades) : pendant le Play, donne du score
    /// et règle le niveau de n'importe quel upgrade gratuitement, pour tester sans farmer.
    /// </summary>
    public class UpgradeDebugWindow : EditorWindow
    {
        Vector2 _scroll;

        [MenuItem("Tools/Game/Debug des upgrades (Play)", priority = 41)]
        static void Open() => GetWindow<UpgradeDebugWindow>("Debug upgrades");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Lance le jeu (Play) pour utiliser cette fenêtre.", MessageType.Info);
                return;
            }
            var gm = GameManager.Instance;
            if (gm == null)
            {
                EditorGUILayout.HelpBox("Aucun GameManager dans la scène.", MessageType.Warning);
                return;
            }
            var p = gm.Progression;

            EditorGUILayout.LabelField("Score", NumberFormat.Format(p.Score), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (double amount in new double[] { 100, 1_000, 10_000, 1_000_000 })
                    if (GUILayout.Button($"+{NumberFormat.Format(amount)}"))
                        gm.DebugAddScore(amount);
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Upgrades (niveau gratuit)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Seuls les upgrades listés dans le GameConfig apparaissent ici.", MessageType.None);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var def in p.Upgrades)
            {
                int lvl = p.GetLevel(def);
                using (new EditorGUILayout.HorizontalScope())
                {
                    string max = def.maxLevel > 0 ? $"/{def.maxLevel}" : "";
                    EditorGUILayout.LabelField($"{def.displayName}", GUILayout.MinWidth(120));
                    EditorGUILayout.LabelField($"{lvl}{max}", GUILayout.Width(45));
                    using (new EditorGUI.DisabledScope(lvl <= 0))
                        if (GUILayout.Button("−", GUILayout.Width(28))) gm.DebugSetLevel(def, lvl - 1);
                    using (new EditorGUI.DisabledScope(p.IsMaxed(def)))
                        if (GUILayout.Button("+", GUILayout.Width(28))) gm.DebugSetLevel(def, lvl + 1);
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
