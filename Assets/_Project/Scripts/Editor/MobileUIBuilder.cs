using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Version mobile du template :
    ///  - prefabs Prefabs/UI/TouchControls, PauseMenu et TitleMenu (créés seulement s'ils n'existent pas) ;
    ///  - scène Scenes/Title (écran titre), créée si elle n'existe pas ;
    ///  - ajoute TouchControls et PauseMenu à la scène Main s'ils n'y sont pas (sans rien y modifier d'autre) ;
    ///  - liste des scènes du build (Title puis Main) et orientation paysage.
    /// </summary>
    public static class MobileUIBuilder
    {
        const string Root = ProjectBootstrap.Root;
        const string UiPrefabs = Root + "/Prefabs/UI";
        const string UiSprites = Root + "/Art/Sprites/UI";
        const string MainScene = Root + "/Scenes/Main.unity";
        const string TitleScene = Root + "/Scenes/Title.unity";
        const string TouchPath = UiPrefabs + "/TouchControls.prefab";
        const string PausePath = UiPrefabs + "/PauseMenu.prefab";
        const string TitlePath = UiPrefabs + "/TitleMenu.prefab";

        static TMP_FontAsset _font;
        static Sprite _rounded, _circle, _arrow;

        static readonly Color Panel = new(0.08f, 0.09f, 0.14f, 0.85f);
        static readonly Color ButtonColor = new(1f, 0.78f, 0.15f);
        static readonly Color ButtonText = new(0.12f, 0.1f, 0.08f);
        static readonly Color DangerColor = new(0.9f, 0.3f, 0.3f);
        static readonly Color TouchColor = new(1f, 1f, 1f, 0.28f);

        [MenuItem("Tools/Game/Avancé/Créer les menus et contrôles mobiles (ajoute à la scène Main)", priority = 203)]
        static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run();
            EditorUtility.DisplayDialog("Mobile",
                "C'est prêt : écran titre (scène Title), menu pause et commandes tactiles.\n" +
                "Pour voir les commandes tactiles dans l'éditeur : Window > General > Device Simulator.", "OK");
        }

        /// <summary>Ligne de commande (Unity fermé) : -executeMethod Game.Editor.MobileUIBuilder.RunBatch</summary>
        public static void RunBatch() => Run();

        static void Run()
        {
            EnsurePrefabs();
            AddToScene(MainScene);
            EnsureTitleScene();
            SetBuildScenes();
            SetMobilePlayerSettings();
            AssetDatabase.SaveAssets();
        }

        // ================================================================ Points d'entrée pour LevelBuilder

        /// <summary>Crée les prefabs manquants (TouchControls, PauseMenu, TitleMenu).</summary>
        public static void EnsurePrefabs()
        {
            ProjectBootstrap.EnsureFolder(UiPrefabs);
            ProjectBootstrap.EnsureFolder(UiSprites);
            _font = TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            _rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            // Images HD lissées (les images intégrées de Unity font 32 px et pixélisent une fois agrandies).
            _circle = LevelBuilder.GetOrCreateSprite($"{UiSprites}/UI_Circle.png", 256, 256, 100f, SpriteAlignment.Center,
                (x, y) => White(Coverage(128f - Mathf.Sqrt((x + 0.5f - 128f) * (x + 0.5f - 128f) + (y + 0.5f - 128f) * (y + 0.5f - 128f)))),
                FilterMode.Bilinear);
            _arrow = LevelBuilder.GetOrCreateSprite($"{UiSprites}/UI_Arrow_HD.png", 128, 128, 100f, SpriteAlignment.Center,
                (x, y) => White(Coverage(ArrowDistance(x + 0.5f, y + 0.5f))), FilterMode.Bilinear);
            ReplaceLowResSprites();

            SavePrefab(TouchPath, BuildTouchControls);
            SavePrefab(PausePath, BuildPauseMenu);
            SavePrefab(TitlePath, BuildTitleMenu);
        }

        static float Coverage(float insideDistance) => Mathf.Clamp01(insideDistance + 0.5f); // bord anticrénelé sur 1 px
        static Color32 White(float alpha) => new(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));

        /// <summary>Distance (positive à l'intérieur) au triangle pointant vers la droite.</summary>
        static float ArrowDistance(float x, float y)
        {
            Vector2 a = new(24, 20), b = new(24, 108), c = new(108, 64), p = new(x, y);
            float d = Mathf.Min(EdgeDistance(p, a, b), Mathf.Min(EdgeDistance(p, b, c), EdgeDistance(p, c, a)));
            return d;
        }

        static float EdgeDistance(Vector2 p, Vector2 from, Vector2 to)
        {
            Vector2 e = (to - from).normalized;
            return -(e.x * (p.y - from.y) - e.y * (p.x - from.x)); // > 0 à droite du bord (sens horaire = intérieur)
        }

        /// <summary>
        /// Remplace, dans les prefabs de menus déjà créés, l'ancien cercle intégré de Unity (32 px) et l'ancienne flèche
        /// pixélisée par les versions HD. Les images choisies par les étudiants ne sont pas touchées.
        /// </summary>
        static void ReplaceLowResSprites()
        {
            var oldCircle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var oldArrow = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSprites}/UI_Arrow.png");
            foreach (var path in new[] { TouchPath, PausePath, TitlePath })
            {
                if (!File.Exists(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                bool changed = false;
                foreach (var img in root.GetComponentsInChildren<Image>(true))
                {
                    if (oldCircle != null && img.sprite == oldCircle) { img.sprite = _circle; changed = true; }
                    else if (oldArrow != null && img.sprite == oldArrow) { img.sprite = _arrow; changed = true; }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (oldArrow != null) AssetDatabase.DeleteAsset($"{UiSprites}/UI_Arrow.png");
        }

        /// <summary>Ajoute commandes tactiles et menu pause à une scène de jeu s'ils n'y sont pas (scène ouverte ou fichier).</summary>
        public static void AddToOpenScene()
        {
            EnsurePrefabs();
            if (Object.FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include) == null)
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TouchPath));
            if (Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include) == null)
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PausePath));
        }

        public static void SetBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            if (File.Exists(TitleScene)) list.Add(new EditorBuildSettingsScene(TitleScene, true));
            if (File.Exists(MainScene)) list.Add(new EditorBuildSettingsScene(MainScene, true));
            // Garde les scènes ajoutées par les étudiants (niveau 2...).
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != TitleScene && s.path != MainScene) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ================================================================ Scènes

        static void AddToScene(string path)
        {
            if (!File.Exists(path)) return;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool changed = false;
            if (Object.FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include) == null)
            {
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TouchPath), scene);
                changed = true;
            }
            if (Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include) == null)
            {
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PausePath), scene);
                changed = true;
            }
            if (changed) EditorSceneManager.SaveScene(scene);
        }

        static void EnsureTitleScene()
        {
            if (File.Exists(TitleScene)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.12f, 0.2f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TitlePath), scene);
            EditorSceneManager.SaveScene(scene, TitleScene);
        }

        static void SetMobilePlayerSettings()
        {
            // Plateformer horizontal : paysage uniquement (dans les deux sens).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        // ================================================================ Prefabs

        static void SavePrefab(string path, System.Func<GameObject> build)
        {
            if (File.Exists(path)) return; // le prefab appartient aux étudiants : on ne l'écrase pas
            var go = build();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static GameObject BuildTouchControls()
        {
            var canvas = NewCanvas("TouchControls", 10);
            var controls = canvas.AddComponent<TouchControls>();
            var root = Rect("Root", canvas.transform);
            Stretch(root);
            var safe = Rect("SafeArea", root);
            Stretch(safe);
            AddSafeArea(safe.gameObject);

            // --- Joystick : grande zone tactile invisible (le "stick" qui bouge) + visuels.
            var joyBase = Rect("Joystick", safe);
            Place(joyBase, new Vector2(0, 0), new Vector2(290, 280), new Vector2(330, 330));
            AddImage(joyBase, _circle, TouchColor);
            var stick = Rect("Stick", joyBase);
            Place(stick, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 330));
            AddImage(stick, null, new Color(1, 1, 1, 0)); // zone de toucher invisible, aussi grande que la base
            var onScreenStick = stick.gameObject.AddComponent<OnScreenStick>();
            onScreenStick.controlPath = "<Gamepad>/leftStick";
            onScreenStick.movementRange = 110;
            var knob = Rect("Knob", stick);
            Place(knob, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 160));
            AddImage(knob, _circle, new Color(1, 1, 1, 0.55f)).raycastTarget = false;

            // --- Flèches
            var arrows = Rect("Arrows", safe);
            Stretch(arrows);
            ArrowButton("Left", arrows, new Vector2(150, 300), 180f, "<Gamepad>/dpad/left");
            ArrowButton("Right", arrows, new Vector2(430, 300), 0f, "<Gamepad>/dpad/right");
            var vertical = Rect("UpDown", arrows);
            Stretch(vertical);
            ArrowButton("Up", vertical, new Vector2(290, 470), 90f, "<Gamepad>/dpad/up");
            ArrowButton("Down", vertical, new Vector2(290, 130), -90f, "<Gamepad>/dpad/down");

            // --- Saut et dash (à droite)
            var jump = TouchButton("Jump", safe, new Vector2(1, 0), new Vector2(-230, 230), 270, "SAUT", "<Gamepad>/buttonSouth");
            var dash = TouchButton("Dash", safe, new Vector2(1, 0), new Vector2(-520, 160), 200, "DASH", "<Gamepad>/buttonWest");

            SetRefs(controls, ("root", root.gameObject), ("joystick", joyBase.gameObject), ("arrows", arrows.gameObject),
                ("verticalArrows", vertical.gameObject), ("jumpButton", jump), ("dashButton", dash));
            return canvas;
        }

        static void ArrowButton(string name, RectTransform parent, Vector2 pos, float angle, string path)
        {
            var b = Rect(name, parent);
            Place(b, Vector2.zero, pos, new Vector2(190, 190));
            AddImage(b, _rounded, TouchColor);
            b.gameObject.AddComponent<OnScreenButton>().controlPath = path;
            var icon = Rect("Icon", b);
            Place(icon, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
            icon.localRotation = Quaternion.Euler(0, 0, angle);
            AddImage(icon, _arrow, new Color(1, 1, 1, 0.8f)).raycastTarget = false;
        }

        static GameObject TouchButton(string name, RectTransform parent, Vector2 anchor, Vector2 pos, float size, string label, string path)
        {
            var b = Rect(name, parent);
            Place(b, anchor, pos, new Vector2(size, size));
            AddImage(b, _circle, TouchColor);
            b.gameObject.AddComponent<OnScreenButton>().controlPath = path;
            var t = Text("Label", b, label, size * 0.2f, new Color(1, 1, 1, 0.85f));
            Stretch(t.rectTransform);
            t.raycastTarget = false;
            return b.gameObject;
        }

        static GameObject BuildPauseMenu()
        {
            var canvas = NewCanvas("PauseMenu", 50);
            var menu = canvas.AddComponent<PauseMenu>();
            var safe = Rect("SafeArea", canvas.transform);
            Stretch(safe);
            AddSafeArea(safe.gameObject);

            var pause = Button("PauseButton", safe, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(120, 100), "II", 50);

            var panel = Rect("MenuPanel", canvas.transform);
            Stretch(panel);
            AddImage(panel, null, Panel);
            var buttons = Rect("Buttons", panel);
            Stretch(buttons);
            Title("Title", buttons, "PAUSE", 330);
            var resume = Button("Resume", buttons, Center, new Vector2(0, 170), BigButton, "Reprendre");
            var settings = Button("Settings", buttons, Center, new Vector2(0, 40), BigButton, "Options");
            var reset = Button("Reset", buttons, Center, new Vector2(0, -90), BigButton, "Recommencer à zéro");
            var title = Button("MainMenu", buttons, Center, new Vector2(0, -220), BigButton, "Menu principal");
            var quit = Button("Quit", buttons, Center, new Vector2(0, -350), BigButton, "Quitter");

            var settingsPanel = BuildSettingsPanel(panel);

            var confirm = Rect("ConfirmPanel", panel);
            Stretch(confirm);
            var q = Text("Question", confirm, "Effacer toute ta progression ?\n<size=60%>Score, upgrades et record seront perdus.</size>", 60, Color.white);
            Place(q.rectTransform, Center, new Vector2(0, 150), new Vector2(1400, 260));
            var yes = Button("Yes", confirm, Center, new Vector2(-220, -80), new Vector2(380, 120), "Oui, effacer");
            yes.GetComponent<Image>().color = DangerColor;
            var no = Button("No", confirm, Center, new Vector2(220, -80), new Vector2(380, 120), "Non");

            SetRefs(menu, ("pauseButton", pause), ("menuPanel", panel.gameObject), ("buttonsGroup", buttons.gameObject),
                ("resumeButton", resume), ("settingsButton", settings), ("resetButton", reset), ("titleButton", title),
                ("quitButton", quit), ("settingsPanel", settingsPanel), ("confirmPanel", confirm.gameObject),
                ("confirmYesButton", yes), ("confirmNoButton", no));
            return canvas;
        }

        static GameObject BuildTitleMenu()
        {
            var canvas = NewCanvas("TitleMenu", 0);
            var menu = canvas.AddComponent<TitleMenu>();
            var bg = Rect("Background", canvas.transform);
            Stretch(bg);
            AddImage(bg, null, new Color(0.1f, 0.12f, 0.2f));
            var safe = Rect("SafeArea", canvas.transform);
            Stretch(safe);
            AddSafeArea(safe.gameObject);

            var main = Rect("MainPanel", safe);
            Stretch(main);
            var title = Text("GameTitle", main, PlayerSettings.productName.ToUpperInvariant(), 120, ButtonColor);
            Place(title.rectTransform, Center, new Vector2(0, 280), new Vector2(1700, 200));
            var progress = Text("Progress", main, "", 40, new Color(1, 1, 1, 0.8f));
            Place(progress.rectTransform, Center, new Vector2(0, 150), new Vector2(1400, 60));
            var play = Button("Play", main, Center, new Vector2(0, 10), BigButton, "Jouer");
            var settings = Button("Settings", main, Center, new Vector2(0, -120), BigButton, "Options");
            var quit = Button("Quit", main, Center, new Vector2(0, -250), BigButton, "Quitter");

            var settingsPanel = BuildSettingsPanel(safe);

            SetRefs(menu, ("mainPanel", main.gameObject), ("playButton", play), ("playLabel", play.GetComponentInChildren<TMP_Text>()),
                ("progressText", progress), ("settingsButton", settings), ("quitButton", quit), ("settingsPanel", settingsPanel));
            return canvas;
        }

        static SettingsPanel BuildSettingsPanel(Transform parent)
        {
            var p = Rect("SettingsPanel", parent);
            Stretch(p);
            var panel = p.gameObject.AddComponent<SettingsPanel>();
            Title("Title", p, "OPTIONS", 360);

            var musicLabel = Text("MusicLabel", p, "Musique", 44, Color.white);
            Place(musicLabel.rectTransform, Center, new Vector2(-420, 210), new Vector2(300, 80));
            var music = Slider("MusicSlider", p, new Vector2(150, 210));
            var sfxLabel = Text("SfxLabel", p, "Sons", 44, Color.white);
            Place(sfxLabel.rectTransform, Center, new Vector2(-420, 100), new Vector2(300, 80));
            var sfx = Slider("SfxSlider", p, new Vector2(150, 100));

            var layout = Button("LayoutButton", p, Center, new Vector2(0, -30), new Vector2(900, 110), "Commandes : Joystick", 42);
            var visibility = Button("VisibilityButton", p, Center, new Vector2(0, -160), new Vector2(900, 110), "Afficher les commandes : Auto", 42);
            var back = Button("Back", p, Center, new Vector2(0, -310), BigButton, "Retour");

            SetRefs(panel, ("musicSlider", music), ("sfxSlider", sfx), ("layoutButton", layout),
                ("layoutLabel", layout.GetComponentInChildren<TMP_Text>()), ("visibilityButton", visibility),
                ("visibilityLabel", visibility.GetComponentInChildren<TMP_Text>()), ("backButton", back));
            p.gameObject.SetActive(false);
            return panel;
        }

        // ================================================================ Briques d'interface

        /// <summary>
        /// Ajoute le composant Safe Area de Unity (UI (Canvas) > Safe Area) : garde ses enfants hors de l'encoche
        /// et des bords arrondis. Réglé pour le paysage, sur les quatre bords.
        /// </summary>
        public static UnityEngine.UI.SafeArea AddSafeArea(GameObject go)
        {
            var safe = go.AddComponent<UnityEngine.UI.SafeArea>();
            safe.ReferenceOrientation = ScreenOrientation.LandscapeLeft;
            safe.Edges = UnityEngine.UI.SafeArea.SafeAreaMode.Top | UnityEngine.UI.SafeArea.SafeAreaMode.Right
                         | UnityEngine.UI.SafeArea.SafeAreaMode.Bottom | UnityEngine.UI.SafeArea.SafeAreaMode.Left;
            return safe;
        }

        static readonly Vector2 Center = new(0.5f, 0.5f);
        static readonly Vector2 BigButton = new(640, 110);

        static GameObject NewCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // téléphones très larges : on garde la hauteur
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Image AddImage(RectTransform rt, Sprite sprite, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite == _rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        static void Title(string name, Transform parent, string text, float y)
        {
            var t = Text(name, parent, text, 90, ButtonColor);
            Place(t.rectTransform, Center, new Vector2(0, y), new Vector2(1200, 140));
        }

        static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, float fontSize = 48)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, pos, size);
            var img = AddImage(rt, _rounded, ButtonColor);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var t = Text("Label", rt, label, fontSize, ButtonText);
            Stretch(t.rectTransform);
            return b;
        }

        static Slider Slider(string name, Transform parent, Vector2 pos)
        {
            var res = new DefaultControls.Resources { standard = _rounded, background = _rounded, knob = _circle };
            var go = DefaultControls.CreateSlider(res);
            go.name = name;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, Center, pos, new Vector2(600, 50));
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 1;
            var fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
            if (fill != null) fill.color = ButtonColor;
            if (slider.handleRect != null) slider.handleRect.sizeDelta = new Vector2(50, 0);
            return slider;
        }

        static void SetRefs(Object target, params (string field, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in refs)
            {
                var prop = so.FindProperty(field);
                if (prop == null) { Debug.LogError($"[MobileUIBuilder] Champ '{field}' introuvable sur {target.GetType().Name}"); continue; }
                prop.objectReferenceValue = value is Component c && prop.type == "PPtr<$GameObject>" ? c.gameObject : value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
