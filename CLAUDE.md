# IncrementalPlatformer — notes pour Claude

## Contexte
- **Jeu mobile Android en paysage** (iOS en annexe), jouable aussi au clavier et à la manette sur PC. Plateformer incrémental en 2,5D (personnages et fonds en sprites 2D, monde en 3D). Unity **6000.6.11f1**, URP (Universal Renderer, pas le renderer 2D), physique **3D** avec le joueur bloqué sur le plan X/Y.
- L'utilisateur débute sur Unity et git (il utilise GitHub Desktop). Lui répondre **en français**, expliquer simplement et donner les étapes dans l'éditeur.
- Le jeu doit rester une création originale : reprendre des mécaniques du genre, mais jamais le nom, les visuels ou les niveaux d'un jeu existant.

## Boucle de jeu
- Le joueur parcourt une boucle (de la ligne de départ à la ligne d'arrivée). Chaque tour rapporte un score fixe (`ScorePerLap`, base 10), quel que soit le temps mis.
- Le tour démarre en sortant de la ligne de départ côté parcours (`LapGate.courseIsToTheRight`). Revenir sur la ligne de départ pendant un tour l'**annule** (`LapManager.CancelLap` : pas de score, la série n'est pas cassée).
- Le chrono mesure chaque tour. Un tour avec une mort rapporte le score mais ne peut pas devenir le record.
- Les **clones** rejouent en boucle le meilleur tour sans mort, décalés dans le temps. Chaque tour de clone rapporte `ScorePerLap × CloneMultiplier` (base 0.2). Après un nouveau record, chaque clone change de trajet à la fin de son tour en cours.
- La **boutique** est faite de boîtes frappées par en dessous (`UpgradeBox`). Les upgrades sont des ScriptableObjects (`UpgradeDefinition`) : effet + coût `round(base × growth^niveau)`. Valeur = `valuePerLevel × niveau × milestoneMultiplier^(niveau / milestoneEvery)` (paliers, recette des jeux incrémentaux classiques). Équilibrage du niveau 1 choisi par simulation : Score/tour +5, prix 15 × 1.4^n, ×2 tous les 5 niveaux ; Clone 50 × 1.5^n. Garder des bonus fixes avec des prix qui montent vite rend les achats inintéressants.
- **Capacités** : saut variable et accroche au mur dès le départ. Wall jump et dash horizontal (1 par saut, rechargé au sol ou au mur) se débloquent.
- **25 effets d'upgrade** (`UpgradeEffect`) : économie (score ×, tour parfait, prime de record, série, négociateur, revenu hors ligne, pièces, aimant), clones (vitesse, champion), mouvement (sauts en l'air, dashs supplémentaires, dash 8 directions, grip, planer, super saut), survie (bouclier, respawn rapide), `Unlock` (portes via `UpgradeUnlockable`). Les formules sont en tête de `Progression`. Le catalogue (limites et paliers) est dans `GUIDE_ETUDIANTS.md`. **Ajouter les nouveaux effets à la fin de l'enum** : les assets stockent l'effet par son numéro.
- Contrôles : saut sur **Espace uniquement** au clavier (Z/W/↑ servent à viser le dash 8 directions), dash sur Maj/X, pause sur Échap (= Retour Android).
- **Mobile** : commandes tactiles (`UI/TouchControls`, prefab `Prefabs/UI/TouchControls`) faites d'On-Screen Stick/Button de l'Input System, qui imitent une manette (stick gauche, buttonSouth = saut, buttonWest = dash, dpad pour la disposition Flèches) : `PlayerInputReader` n'a pas de code tactile. Disposition par défaut : **joystick**. Options joueur (volumes, disposition, affichage) dans `Core/GameSettings` (PlayerPrefs, séparées de la sauvegarde). Menus : `UI/PauseMenu` (Time.timeScale = 0), `UI/TitleMenu` (scène `Scenes/Title`, première du build), `UI/SettingsPanel`, `UI/SafeArea`. `GameConfig.targetFrameRate` = 60 (le mobile est à 30 par défaut). Le module Android n'était pas installé dans l'éditeur de l'utilisateur au moment de l'ajout du mobile.
- Debug : **Tools → Game → Debug des upgrades** (en Play) pour se donner du score et régler les niveaux gratuitement.
- **Deux niveaux superposés dans la scène Main**, chacun avec sa boucle (`LapGate.loop` : 0 = niveau 1, 1 = niveau 2), son record (`Progression.GetBestLap(loop)`), ses clones (upgrades `AddClone` avec `UpgradeDefinition.loop`) et sa boutique. Un tour du niveau 2 vaut ×5 (`GameConfig.loops[i].scoreMultiplier`). Le clone champion rejoue le niveau 1. Les records des boucles > 0 sont dans `SaveData.loopRecords` (version 3).
- Boutique du niveau 1 : **Score/tour, +1 Clone et Wall jump** (`Level1ShopIds`). Boutique du niveau 2 : **Dash, +1 Clone niv. 2, Score ×, Clones ×** (`Level2ShopIds`). Les autres upgrades existent et sont connus du GameManager, mais seront vendus ailleurs.
- Le niveau 2 (sol y=16, chemin du haut y=25) n'est accessible **qu'en wall jump**, par le puits x -18..-15.5 à gauche de la boutique 1. Il se parcourt avec des cheminées de wall jump ; le dash ouvre un raccourci au-dessus de la fosse. Plan détaillé en tête de `LevelBuilder`.
- Le jeu est **tactile** : plateformes ≥ 1.8 de large, coyote time 0.15 s et buffer de saut 0.18 s (`PlayerMovementConfig`).
- Le premier niveau doit rester **faisable avec le saut seul**. Les capacités ouvrent des raccourcis (shaft du wall jump, fosse du dash).
- Durées visées pour le premier niveau : **~30 s en moyenne** au saut seul (~14 s pour un tour parfait) et **~3 s avec le wall jump** (le shaft juste après le départ remonte directement à côté de l'arrivée). Le plan détaillé est en commentaire en tête de `LevelBuilder`.

## Code (`Assets/_Project/Scripts`)
- `Runtime/` → assembly `Game.Runtime`
  - `Player/` : `PlayerController` (mouvement), `PlayerMovementConfig` (asset de réglages), `PlayerStats` (lien vers la config et bonus des upgrades), `PlayerAbilities` (capacités), `PlayerInputReader` (entrées définies en code), `PlayerRespawn`, `PlayerVisual`, `IHeadBumpable`
  - `Loop/` : `LapManager` (chrono et enregistrement), `LapGate` (départ et arrivée), `Checkpoint`, `Hazard`, `LapRecording`, `LapResult`
  - `Incremental/` : `Progression` (toute la logique d'économie, en C# pur et testable), `UpgradeDefinition`, `UpgradeBox`, `CloneManager`, `Coin` / `CoinManager`, `UpgradeUnlockable`
  - `Core/` : `GameConfig` (asset d'économie), `GameManager` (singleton : possède la Progression, applique les upgrades au joueur, gère la sauvegarde), `SaveSystem` / `SaveData` (JSON dans persistentDataPath), `NumberFormat`
  - `UI/` : `HUDController`
  - Animations : `Player/SpriteAnimationSet` (asset d'images par état, sans Animator, joué par `PlayerVisual` et par `CloneManager` pour les clones à partir de l'état enregistré). Sons : `Core/GameAudioConfig` (asset relié à `GameConfig.sounds`) et `Core/AudioManager`, créé à l'exécution par le GameManager et abonné aux événements du jeu.
- `Editor/` → `Game.Editor` : `ProjectBootstrap` (setup URP et dossiers), `LevelBuilder` (génère prefabs et scène d'exemple), `GameMenu` (raccourcis du menu Tools → Game), `MobileUIBuilder` (crée les prefabs TouchControls/PauseMenu/TitleMenu s'ils manquent, la scène Title, les ajoute à Main sans rien y modifier d'autre, liste des scènes du build et orientation paysage ; menu Tools → Game → Avancé → Créer les menus et contrôles mobiles ; batch : `Game.Editor.MobileUIBuilder.RunBatch`), `TemplateContent` (crée les sons et animations d'exemple et les relie au GameConfig et au prefab Player, sans toucher la scène ; batch : `-executeMethod Game.Editor.TemplateContent.RunBatch`)
- Les sons d'exemple (`Audio/SFX`, `Audio/Music`) ont été synthétisés par un script Python (pas d'assets externes) ; les images d'animation d'exemple sont dessinées en code par `TemplateContent`.
- `Assets/_Project/Tests/EditMode` → tests NUnit sur Progression, sauvegarde, LapRecording et NumberFormat.

## Workflow avec l'utilisateur
- Le projet est un **template pour des étudiants**. Tout doit rester modifiable sans code : configs en assets (`Data/Config/GameConfig`, `Data/Config/PlayerMovement`), upgrades en assets (`Data/Upgrades`), niveau fait de prefabs (`Prefabs/World`, `Prefabs/Shop`, `Prefabs/Characters`, `Prefabs/UI`). Garder `GUIDE_ETUDIANTS.md` à jour à chaque changement de ce qui est configurable. Documentation étudiante : `README.md` (point d'entrée), `GUIDE_UNITY.md` (bases de Unity), `GUIDE_GIT.md` (GitHub Desktop et travail en équipe), `GUIDE_ETUDIANTS.md` (modifier le jeu), `GUIDE_MOBILE.md` (Device Simulator, build Android, menus). Les étudiants débutent sur Unity et git : garder ces guides simples et à jour (menus, contrôles).
- `LevelBuilder` ne crée prefabs, configs et upgrades **que s'ils n'existent pas** (les modifications des étudiants sont préservées). Il recrée en revanche toute la scène. Depuis la version à prefabs, **la scène est la référence** : on modifie le niveau dans la scène, et on ne régénère que pour repartir de l'exemple. Si on change un prefab dans `LevelBuilder`, l'asset existant n'est pas mis à jour : il faut supprimer le prefab ou le modifier directement.
- L'utilisateur garde Unity ouvert. Pour reconstruire la scène ou lancer les tests, **lui demander de le faire lui-même** dans l'éditeur, au lieu de lui faire fermer Unity :
  - scène : menu **Tools → Game → Avancé → Générer le niveau d'exemple** ;
  - tests : **Window → General → Test Runner**, onglet **EditMode**, puis **Run All**.
- Après une modification de scripts, il suffit qu'il revienne sur Unity, qui recompile tout seul. Vérifier les erreurs dans `Logs/Editor.log` (le journal de l'éditeur ouvert).
- Les commandes batch ci-dessous ne servent que si Unity est fermé (vérifier `Temp/UnityLockfile` avant).

## Commandes (Unity doit être FERMÉ : le projet est verrouillé sinon)
```powershell
$u = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
# Reconstruire la scène Main (écrase la scène !)
& $u -batchmode -quit -projectPath . -executeMethod Game.Editor.ProjectBootstrap.RunBatch -logFile build.log
# Tests EditMode (pas de -quit avec -runTests)
& $u -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile tests.log
```
- `AssetDatabase.ImportPackage` est asynchrone et ne fonctionne pas avec `-quit`. Les ressources TMP ont été extraites à la main du `.unitypackage` (archive tar.gz) vers `Assets/TextMesh Pro`.
- Dans `LevelBuilder.Build`, créer la scène **avant** les assets : `NewScene` décharge les assets créés juste avant.
- Une capture faite avec `Camera.Render` en batchmode peut montrer de mauvaises couleurs de matériaux (artefact). Le rendu dans l'éditeur est correct.

## Conventions
- Namespaces `Game.*`. Commentaires et textes du jeu en français.
- Les réglages de game feel sont dans l'asset `PlayerMovementConfig`, avec des Tooltips. Les upgrades ne modifient jamais un asset : ils passent par des bonus à l'exécution (`PlayerStats.moveSpeedBonus`).
- Si l'utilisateur a modifié la scène à la main, ne pas relancer `LevelBuilder` sans lui demander (ça écrase la scène).
- Un commit par étape significative, avec un message en français.
