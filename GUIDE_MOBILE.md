# Guide mobile : tester et installer le jeu sur un téléphone Android

Le jeu est prévu pour **téléphone, en paysage**. Il a des commandes tactiles à l'écran, un écran titre et un menu pause.
Sur PC, il se joue aussi au clavier ou à la manette : les commandes tactiles sont alors cachées.

---

## 1. Tester dans l'éditeur, sans téléphone

Unity peut simuler un téléphone :
1. **Window → General → Device Simulator**. Un onglet **Simulator** apparaît à côté de l'onglet Game.
2. En haut de cet onglet, choisis un modèle de téléphone, puis tourne-le en paysage avec le bouton de rotation.
3. Lance **Play** : les commandes tactiles apparaissent, et la souris joue le rôle du doigt.
   - L'encoche et les bords arrondis du téléphone sont simulés : vérifie que rien d'important n'est caché.
4. Pour revenir à l'onglet **Game** normal, clique dessus.

> Pour voir les commandes tactiles même dans l'onglet Game : menu pause (bouton **II** ou Échap) → **Options** → **Afficher les commandes : Toujours**.

**Limite** : avec la souris, tu ne peux pas appuyer sur deux boutons à la fois (courir et sauter). Pour tester vraiment au doigt :
- **Unity Remote** : le jeu tourne dans l'éditeur, mais tu joues avec l'écran de ton téléphone, sans build (section 8) ;
- ou **installe le jeu** sur le téléphone (sections 2 à 5) : c'est le seul test fidèle à 100 %.

---

## 2. Installer le module Android (une seule fois)

1. Ferme Unity.
2. Dans **Unity Hub → Installs**, clique sur ⚙ à côté de **6000.7.0b11**, puis **Add modules**.
3. Coche **Android Build Support**, avec ses deux sous-options : **OpenJDK** et **Android SDK & NDK Tools**. Clique sur **Install** et accepte les licences.
4. Le téléchargement est gros (plusieurs Go) : prévois du temps et de la place.

---

## 3. Préparer le téléphone (une seule fois)

1. Active les **options pour les développeurs** :
   - **Paramètres → À propos du téléphone**, puis touche **7 fois** le **Numéro de build**.
   - Sur certains téléphones, il est dans **Informations sur le logiciel**.
2. Dans **Paramètres → Options pour les développeurs**, active **Débogage USB**.
3. Branche le téléphone au PC avec un **câble qui transfère des données** (certains câbles ne font que charger).
4. Sur le téléphone, accepte le message **« Autoriser le débogage USB ? »**. Coche « Toujours autoriser sur cet ordinateur ».

---

## 4. Régler le projet pour Android (une seule fois)

1. **File → Build Profiles**.
2. Dans la liste de gauche, choisis **Android**, puis **Switch Platform**. La première fois, c'est long : Unity réimporte tout.
3. Vérifie la **Scene List** : **Title** en premier, puis **Main**. Coche toutes les scènes du jeu.
4. Clique sur **Player Settings** et règle :

| Réglage | À mettre |
|---|---|
| **Company Name** | Le nom de ton groupe |
| **Product Name** | Le nom de ton jeu (affiché sous l'icône du téléphone) |
| **Default Icon** | Ton icône (image carrée, 512 × 512 conseillé) |
| **Other Settings → Package Name** | Un identifiant unique, en minuscules et sans accents, par exemple `com.groupe3.monjeu` |
| **Version** | `0.1`, puis augmente-la à chaque nouvelle version que tu partages |

L'orientation **paysage** est déjà réglée (**Resolution and Presentation**).

---

## 5. Construire et installer le jeu

1. Téléphone branché et déverrouillé : **File → Build Profiles**, puis vérifie que ton téléphone apparaît dans **Run Device**. Sinon, clique sur **Refresh**.
2. Clique sur **Build And Run**.
3. Choisis où enregistrer le fichier `.apk`. Crée un dossier **`Builds`** à la racine du projet : il est ignoré par git, et c'est voulu, car un `.apk` est trop gros pour GitHub.
4. Attends la fin. La première fois, ça prend plusieurs minutes. Le jeu s'installe et se lance tout seul sur le téléphone.

### Faire tester ton jeu à d'autres
- **Le plus simple** : envoie le fichier `.apk` (par lien de téléchargement, Discord, etc.). Sur son téléphone, la personne l'ouvre et accepte l'installation d'**applications de sources inconnues**.
- **Google Play** demande un compte développeur payant et un fichier `.aab` au lieu de `.apk`. C'est hors du cadre de ce template.

---

## 6. Personnaliser les menus et les commandes

Tout est en prefabs dans `Prefabs/UI`. Ouvre-les comme les autres prefabs (voir [GUIDE_UNITY.md](GUIDE_UNITY.md)).

| Prefab | Ce que tu peux changer |
|---|---|
| `TouchControls` | Position, taille et couleur des boutons et du joystick. `Default Layout` : disposition de départ (Joystick ou Flèches). |
| `PauseMenu` | Textes, couleurs, position des boutons. `Title Scene` : nom de la scène de l'écran titre. |
| `TitleMenu` | Titre du jeu (`GameTitle`), fond (`Background`), boutons. `Game Scene` : scène lancée par « Jouer ». |

- La scène **Title** (`Scenes/Title`) contient l'écran titre. Tu peux y ajouter un décor, une image de fond, une musique…
- Les options du joueur (volumes, commandes) sont gardées sur le téléphone. **Recommencer à zéro**, dans le menu pause, efface la progression mais garde les options.
- Les éléments placés dans un objet **SafeArea** restent dans la zone visible, même sur un téléphone à encoche. Garde-y tes boutons.
  Cet objet utilise le composant **Safe Area** fourni par Unity (**Add Component → UI (Canvas) → Safe Area**). Son champ **Edges** choisit les bords à protéger : les quatre par défaut.
  Pour protéger un nouveau menu, ajoute ce composant sur un objet étiré sur tout le Canvas, et mets tes éléments dedans.

> ⚠️ **Le texte doit être lisible sur un petit écran.** Teste toujours sur un vrai téléphone ou dans le Device Simulator avant de valider une taille de texte ou de bouton. Repère : un bouton fait au moins **1 cm**, soit environ **120 unités** dans les prefabs.

---

## 7. Problèmes fréquents

| Problème | Solution |
|---|---|
| Le téléphone n'apparaît pas dans Run Device | Câble de données, débogage USB activé, message d'autorisation accepté sur le téléphone, puis **Refresh** |
| « Android SDK not found » ou « JDK not found » | Réinstalle le module Android avec ses sous-options (section 2) |
| Le build échoue sur le Package Name | Il doit ressembler à `com.nom.jeu` : minuscules, sans espaces ni accents, au moins un point |
| Le jeu est saccadé | Vérifie `Target Frame Rate` (60) dans le **GameConfig**. Sur un vieux téléphone, baisse la qualité dans **Edit → Project Settings → Quality**. |
| Les boutons sont cachés par l'encoche | Ils doivent être dans l'objet `SafeArea` du prefab |
| Je n'arrive pas à courir et sauter en même temps | Normal dans l'éditeur avec la souris. Teste au doigt avec Unity Remote (section 8) ou sur un vrai téléphone. |
| Unity Remote : le téléphone reste noir ou affiche le logo de l'app | Module Android installé, débogage USB accepté, `Device = Any Android Device` dans Project Settings → Editor. Ouvre l'app **avant** de lancer Play. |
| L'installation est refusée sur le téléphone | Désinstalle l'ancienne version du jeu, ou vérifie que le Package Name n'a pas changé |

---

## 8. Tester au doigt sans build : Unity Remote

**Unity Remote** est une application gratuite pour téléphone. Le jeu tourne **dans Unity, sur le PC**, mais il s'affiche sur le téléphone et tu joues avec son écran tactile.
On modifie un réglage, on relance Play, et on reteste au doigt tout de suite, sans attendre une build.

**Une seule fois :**
1. Installe le **module Android** (section 2) : Unity Remote en a besoin pour parler au téléphone.
2. Prépare le téléphone : options pour les développeurs et **débogage USB** (section 3).
3. Installe l'app **Unity Remote 5** sur le téléphone (Play Store).
4. Dans Unity : **Edit → Project Settings → Editor**, rubrique **Unity Remote**, puis **Device = Any Android Device**.
   Ce réglage est à faire sur chaque ordinateur.

**À chaque test :**
1. Branche le téléphone en USB, déverrouille-le et ouvre l'app **Unity Remote 5**.
2. Dans Unity, mets l'onglet **Game** en paysage. Dans le menu de taille en haut de l'onglet, choisis un format proche du téléphone, par exemple 16:9 ou 20:9.
3. Lance **Play**. Le jeu apparaît sur le téléphone, avec le joystick et les boutons SAUT et DASH.
   - Si l'image n'arrive pas : arrête Play, débranche et rebranche le câble, relance l'app, puis relance Play.

**Ses limites :**
- **L'image est une vidéo compressée** envoyée par le câble : elle est floue et peut saccader. Ce n'est pas ce que verra le joueur.
- **La fluidité ne veut rien dire** : c'est le PC qui fait tourner le jeu. Pour juger les performances, fais une vraie build (section 5).
- **Le son sort du PC**, pas du téléphone.
- Un **bug du tactile avec Unity Remote** existait sur Unity 6.6 ; il est corrigé en 6.7, la version du projet. Si les touches ne répondent quand même pas bien, ce n'est pas ton projet : utilise le Device Simulator et la build.

---

## Annexe : iPhone (iOS)

Pour installer sur un iPhone, il faut **un Mac avec Xcode** et un **identifiant Apple** :
1. Sur le Mac, ajoute le module **iOS Build Support** dans Unity Hub.
2. **File → Build Profiles → iOS → Switch Platform**, puis **Build**. Unity crée un projet Xcode.
3. Ouvre ce projet dans Xcode. Dans **Signing & Capabilities**, choisis ton équipe (ton identifiant Apple), branche l'iPhone, puis clique sur ▶.
4. Sur l'iPhone, autorise le développeur dans **Réglages → Général → VPN et gestion de l'appareil**.

Sans compte développeur payant, l'app installée expire au bout de 7 jours.
