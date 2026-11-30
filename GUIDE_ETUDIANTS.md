# Guide étudiant : modifier le plateformer incrémental

Ce projet est un **template** : tu peux changer les réglages, les visuels et le niveau sans écrire de code.
Le menu **Tools → Game** de Unity t'amène directement aux bons fichiers.

> Débutant ? Lis d'abord [GUIDE_UNITY.md](GUIDE_UNITY.md) (l'interface, le mode Play, les prefabs) et [GUIDE_GIT.md](GUIDE_GIT.md) (travailler en équipe sans perdre son travail).
> Le jeu vise les **téléphones Android, en paysage** : commandes tactiles, écran titre, menu pause et installation sont expliqués dans [GUIDE_MOBILE.md](GUIDE_MOBILE.md).

> Unity 6000.6.11f1. Ouvre la scène `Assets/_Project/Scenes/Main`, puis clique sur **▶ Play**.
> Contrôles : Q/D ou ←/→ pour bouger, **Espace** pour sauter, **Maj** (ou X) pour le dash s'il est débloqué. Z/S ou ↑/↓ orientent le dash 8 directions. **Échap** ouvre le menu pause. **F9** efface la sauvegarde.
> Sur téléphone : joystick à gauche, boutons SAUT et DASH à droite, bouton **II** pour la pause. Dans l'éditeur, tu peux les voir avec **Window → General → Device Simulator**.
> Manette : stick gauche, A pour sauter, X ou gâchette droite pour le dash.

---

## 1. Le principe du jeu

1. Tu parcours une **boucle** : de la ligne de départ (poteau vert) à la ligne d'arrivée (le trou au-dessus du départ). Si tu repasses la ligne de départ avant d'avoir atteint l'arrivée, le tour est **annulé** (pas de score).
2. Chaque tour terminé rapporte un **score fixe**, quel que soit ton temps.
3. Avec ce score, tu achètes des **upgrades** en sautant sous les boîtes de la **boutique**.
4. Les **clones** rejouent ton meilleur tour sans mort. Chacun rapporte une part de ton score par tour, ce qui fait un revenu passif.
5. Les piques te tuent, et tu réapparais au dernier **checkpoint** (drapeau) touché.
6. Il y a **deux niveaux**, l'un au-dessus de l'autre, chacun avec sa boucle, son record et sa boutique :
   - **Niveau 1** (en bas) : faisable au saut seul. Sa boutique vend Score/tour, +1 Clone et Wall jump.
   - **Niveau 2** (en haut) : on y monte par le puits à gauche de la boutique 1, **uniquement en wall jump**. Un tour y rapporte **×5**. Sa boutique vend le Dash, +1 Clone niv. 2, Score × et Clones ×.
   - Les clones achetés dans une boutique rejouent le record **de leur niveau**.

---

## 2. Changer le game design (sans code)

Tous ces réglages sont dans des **assets**, des fichiers dans `Assets/_Project/Data`. Clique sur l'un d'eux pour voir ses valeurs dans l'**Inspector**. Survole le nom d'une valeur pour afficher son explication.

> 💡 Un asset modifié pendant le Play **garde** ses valeurs quand tu arrêtes, contrairement aux objets de la scène, qui reviennent à leur état d'avant. C'est pratique pour régler le game feel en jouant.

### Économie : `Data/Config/GameConfig` (Tools → Game → Config du jeu)
| Valeur | Effet |
|---|---|
| `Base Score Per Lap` | Score gagné par tour, avant les upgrades (10 par défaut) |
| `Base Clone Multiplier` | Part du score par tour gagnée par un clone à chaque tour qu'il termine (0.2 = 20 %) |
| `Streak Step Per Lap` | Upgrade Série : bonus ajouté par tour sans mort d'affilée (0.05 = +5 %) |
| `Coin Score Bonus` | Upgrade Pièces : bonus du tour pour chaque pièce ramassée (0.2 = +20 %) |
| `Champion Clone Multiplier` | Upgrade Clone champion : part du score par tour qu'il rapporte (1 = 100 %) |
| `Offline Max Hours` | Upgrade Revenu hors ligne : durée d'absence maximale prise en compte |
| `Max Price Discount` | Réduction de prix maximale, toutes réductions cumulées |
| `Loops` | Les niveaux (boucles) : élément 0 = niveau 1, élément 1 = niveau 2. `Score Multiplier` : combien vaut un tour de ce niveau (niveau 2 : ×5). |
| `Upgrades` | La liste de **tous** les upgrades du jeu. Un upgrade absent de cette liste n'a aucun effet. |
| `Use Save File` | À décocher pour que chaque Play reparte de zéro |

**Comment le score est calculé :**
- Score par tour = (base + bonus « Score/tour ») × (1 + bonus « Score × »)
- Score d'un tour = score par tour × (1 + bonus parfait + bonus série + pièces × bonus pièce), plus la prime de record si tu bats ton record
- Tour d'un clone = score par tour × multiplicateur des clones (pour le champion : son multiplicateur)
- Sur le niveau 2, tout est multiplié par le `Score Multiplier` de sa boucle (×5), pour le joueur comme pour ses clones

### Mouvement : `Data/Config/PlayerMovement` (Tools → Game → Config du mouvement)
Vitesse, accélération, hauteur de saut, gravité, glissade au mur, wall jump, dash…
Par exemple, `Jump Height` est la hauteur max du saut en unités, et `Gravity Scale` règle son côté plus ou moins nerveux.

> ⚠️ Si tu changes la hauteur de saut, vérifie que le niveau reste faisable : les plateformes de la tour sont espacées de 2 unités en hauteur.

### Upgrades : `Data/Upgrades/` (Tools → Game → Dossier des upgrades)
Chaque upgrade est un asset :
| Valeur | Effet |
|---|---|
| `Id` | Identifiant unique utilisé par la sauvegarde. Ne le change pas après l'avoir créé. |
| `Display Name` | Nom de l'upgrade (affiché sur la boîte si `Gain Text` est vide) |
| `Gain Text` | Texte principal de la boîte, recalculé à chaque achat. `{0}` est remplacé par ce que rapporte le **prochain** niveau, paliers compris : « +{0} score/tour » affiche +5, puis +30 juste avant un palier, puis +10 après. `{1}` donne la même valeur en %. |
| `Effect` | Ce que fait l'upgrade (voir le tableau ci-dessous) |
| `Value Per Level` | Valeur ajoutée à chaque niveau acheté |
| `Loop` | Seulement pour « +1 Clone » : le niveau dont les clones rejouent le record (0 = niveau 1, 1 = niveau 2) |
| `Milestone Every` / `Milestone Multiplier` | **Paliers** : tous les N niveaux, la valeur totale est multipliée (0 = pas de palier). Voir l'encadré ci-dessous. |
| `Base Cost` / `Cost Growth` | Prix du niveau n = `Base Cost × Cost Growth^n`, arrondi, puis réduit par « Négociateur » |
| `Max Level` | Nombre d'achats maximum (0 = illimité) |

**Les upgrades fournis.** La boutique du niveau 1 vend Score/tour, +1 Clone et Wall jump. Celle du niveau 2 vend Dash, +1 Clone niv. 2, Score × et Clones ×. Les autres sont prêts à être vendus ailleurs (un niveau 3 ?).

| Upgrade | Effect | Limite | Ce que donne chaque niveau |
|---|---|---|---|
| Score/tour | `ScorePerLap` | ∞ | +5 score par tour, et le total **double tous les 5 niveaux** (niv. 4 : +20, niv. 5 : +50, niv. 10 : +200) |
| Score × | `ScoreMultiplier` | ∞ | +10 % de score par tour, le total double tous les 10 niveaux |
| Tour parfait | `PerfectLapBonus` | 5 | +10 % pour un tour sans mort (jusqu'à +50 %) |
| Prime de record | `RecordBonus` | 5 | Battre son record rapporte +1× le score par tour (jusqu'à 5×) |
| Série | `StreakBonus` | 5 | Plafond de série +10 % (jusqu'à +50 %). Chaque tour sans mort d'affilée ajoute +5 %, et une mort remet à 0. |
| Négociateur | `PriceDiscount` | 5 | −5 % sur tous les prix (jusqu'à −25 %) |
| Revenu hors ligne | `OfflineIncome` | 5 | Les clones gagnent 10 % de leur gain normal quand le jeu est fermé (jusqu'à 50 %), sur 8 h max |
| Pièces bonus | `Coins` | 5 | +1 pièce sur la boucle. Chaque pièce ramassée donne +20 % au tour. |
| Aimant | `MagnetRange` | 2 | Attire les pièces dans un rayon de 2.5, puis de 5 |
| +1 Clone | `AddClone` (Loop 0) | ∞ | +1 clone sur le niveau 1 |
| +1 Clone niv. 2 | `AddClone` (Loop 1) | ∞ | +1 clone sur le niveau 2 |
| Clones × | `CloneMultiplier` | ∞ | +0.05× du score par tour pour chaque clone (base 0.2×), le total double tous les 10 niveaux |
| Clones rapides | `CloneSpeed` | 5 | Les clones rejouent 10 % plus vite (jusqu'à +50 %) |
| Clone champion | `ChampionClone` | 1 | Un clone doré qui rapporte 100 % du score par tour |
| Wall jump | `UnlockWallJump` | 1 | Saut depuis un mur |
| Dash | `UnlockDash` | 1 | Dash horizontal |
| Vitesse | `MoveSpeed` | 5 | +0.5 de vitesse de course |
| Saut en l'air | `AirJump` | 2 | Niveau 1 : double saut. Niveau 2 : triple saut. |
| Dash +1 | `ExtraDash` | 2 | +1 dash avant de toucher le sol ou un mur |
| Dash 8 directions | `DirectionalDash` | 1 | Le dash suit la direction tenue (↑, ↓, diagonales) |
| Grip renforcé | `WallGrip` | 2 | Niveau 1 : glissade 2× plus lente. Niveau 2 : on reste accroché. |
| Planer | `Glide` | 1 | Maintenir Espace en tombant ralentit la chute |
| Super saut | `JumpHeight` | 5 | +0.2 de hauteur de saut ⚠️ peut casser le niveau |
| Seconde chance | `Shield` | 5 | +1 coup absorbé par tour. Le tour reste « sans mort » et peut donc devenir un record. La chute dans le vide tue quand même. |
| Respawn rapide | `FastRespawn` | 2 | Niveau 1 : réapparition 2× plus rapide. Niveau 2 : instantanée. |
| Porte de raccourci | `Unlock` | 1 | Ouvre les portes `Door_Shortcut` du niveau |

> 📈 **Équilibrer un upgrade (prix et paliers).** Le prix monte à chaque achat (×`Cost Growth`), mais un bonus fixe comme « +5 » ne grandit pas. Sans palier, ce bonus devient vite ridicule : à 2 700 de prix, +5 ne rapporte plus que quelques %.
> Les jeux incrémentaux classiques règlent ça de la même façon :
> - **un prix qui monte doucement** : `Cost Growth` entre 1.07 et 1.5 pour un upgrade illimité ;
> - **des paliers** qui multiplient le bonus : ×2 à certains seuils, comme dans AdVenture Capitalist, Cookie Clicker ou Clicker Heroes.
>
> Réglages fournis :
> - **Score/tour** : prix 15 × 1.4^n, ×2 tous les 5 niveaux. On achète souvent, et chaque palier fait doubler le revenu.
> - **+1 Clone** : prix 50 × 1.5^n, sans palier.
>
> ⚠️ Ne mets pas de palier sur un effet qui compte quelque chose (clones, sauts, pièces) : le palier doublerait aussi ce nombre.
> Repère simple : le prochain achat doit coûter **quelques tours à quelques dizaines de tours** de revenu. Au-delà, le joueur décroche. La boîte affiche le prochain palier (par exemple « ×2 au niv. 10 »).

**Créer un nouvel upgrade (avec un effet existant) :**
1. Clic droit dans `Data/Upgrades`, puis **Create → Game → Upgrade**. Tu peux aussi dupliquer un upgrade existant avec Ctrl+D.
2. Remplis ses valeurs, avec un `Id` unique.
3. Ajoute-le à la liste `Upgrades` du **GameConfig**.
4. Pour le vendre, place une boîte dans le niveau (voir section 3).

> 🧪 **Tester sans farmer** : pendant le Play, ouvre **Tools → Game → Debug des upgrades**. Tu peux t'y donner du score et régler gratuitement le niveau de chaque upgrade.

---

## 3. Modifier le niveau

Le niveau est construit avec des **prefabs**, des objets modèles réutilisables, rangés dans `Assets/_Project/Prefabs`.
Si tu modifies un prefab, **tous** ses exemplaires dans la scène changent.

| Prefab | Rôle | Comment l'utiliser |
|---|---|---|
| `World/Block_Ground`, `Block_Platform`, `Block_Wall` | Sol, plateformes, murs | Fais-le glisser dans la scène, puis règle sa taille avec le **Scale X/Y** de l'objet |
| `World/Spike` | Une pique (0.5 de large) | Duplique-la (Ctrl+D) pour faire une rangée |
| `World/Checkpoint` | Point de réapparition | Pose-le au sol |
| `World/Gate_Start` | Ligne de départ | **Une seule** par niveau. Le tour démarre quand on la franchit vers le parcours, et il est annulé si on revient dessus. Décoche `Course Is To The Right` si le parcours part vers la gauche. Règle son champ **`Loop`** : 0 = niveau 1, 1 = niveau 2. |
| `World/Gate_Finish` | Ligne d'arrivée | **Une seule** par niveau, avec le même `Loop` que son départ. Place-la pour qu'on ne puisse pas l'atteindre sans finir la boucle. |
| `Shop/UpgradeBox` | Boîte de la boutique | Fais-la glisser dans la scène, puis glisse un asset d'upgrade dans son champ `Upgrade` |
| `World/Coin` | Pièce (upgrade « Pièces bonus ») | Règle son champ `Order` : la pièce n°1 apparaît au niveau 1 de l'upgrade, la n°2 au niveau 2, etc. Le niveau d'exemple en contient 5. |
| `World/Door_Shortcut` | Porte qui disparaît une fois l'upgrade acheté | Place-la pour bloquer un raccourci. Son composant `Upgrade Unlockable` indique l'upgrade qui l'ouvre (par défaut « Porte de raccourci »). Tu peux aussi l'utiliser pour faire **apparaître** des objets (champ `Active When Unlocked`). |

**Règles pour que le niveau fonctionne :**
- Tout se joue sur le plan **Z = 0**. Garde la position Z de tes objets à 0.
- La boucle doit **revenir près du départ**, et il ne doit pas exister de raccourci du départ vers l'arrivée, sinon les joueurs trichent.
- Le premier niveau doit être **faisable avec le saut seul**. Les capacités (wall jump…) servent à ouvrir des **raccourcis**, ou l'accès au niveau suivant.
- **Pense au doigt** : le jeu se joue sur téléphone. Prévois des plateformes d'au moins **1.8** de large et évite les sauts au pixel près.
- **Ajouter un niveau 3** :
  1. Ajoute un élément à `Loops` dans le GameConfig.
  2. Pose un départ et une arrivée avec `Loop = 2`.
  3. Si tu veux des clones dédiés, duplique « +1 Clone niv. 2 » avec `Loop = 2` et un nouvel `Id`.
  4. Construis sa boutique avec des UpgradeBox.
- Les deux niveaux sont rangés dans `World/Niveau 1` et `World/Niveau 2`.
- Repères de taille : le joueur fait **1.4** de haut, et son saut monte d'environ **2.6** au-dessus de ses pieds.
- Ne pose pas une boîte de boutique trop près d'un plafond : il faut pouvoir sauter dessous.
- Les textes du décor (BOUTIQUE, DÉPART…) sont dans les dossiers `Labels` de chaque niveau. Sélectionne-les pour changer leur contenu.

> 💾 **Ta scène, c'est ton niveau.** Avant de tester des choses risquées, fais un commit dans GitHub Desktop.
> Si tu casses la scène, reviens à un ancien commit (section 7 de [GUIDE_GIT.md](GUIDE_GIT.md)) : tu retrouves ta version qui marchait.

---

## 4. Remplacer les visuels

### Sprites 2D (personnage, clones, fonds)
1. Mets ton image dans `Assets/_Project/Art/Characters` (ou `Art/Backgrounds`).
2. Sélectionne-la et règle dans l'Inspector :
   - **Texture Type** : `Sprite (2D and UI)`
   - **Pivot** : `Bottom` pour un personnage (le pivot doit être aux pieds)
   - **Pixels Per Unit** : réglé pour que le personnage fasse environ **1.4 unité de haut**. Par exemple, pour une image de 56 px de haut : 56 / 1.4 = **40**.
   - **Filter Mode** : `Point` pour du pixel art
   - Clique sur **Apply**
3. Pour un personnage **animé**, suis la section « Animations » juste en dessous. Pour une **image fixe** : ouvre le prefab **Player** (Tools → Game → Prefab du joueur), sélectionne `Visual`, **décoche le composant `Animator`**, puis glisse ton sprite dans le champ `Sprite` du **Sprite Renderer**.
4. Les clones utilisent le même Animator Controller que le joueur. Leur couleur semi-transparente se règle dans le champ `Color` du prefab **Clone**.
5. La teinte du joueur selon son état (normal, glissade, dash) se règle dans le composant **Player Visual**. Mets du **blanc** pour garder les couleurs d'origine de ton sprite.

### Animations du personnage (Animator)
Le personnage est animé avec les outils **standard de Unity**, ceux qu'on utilise en studio :
- des **clips** d'animation, un par mouvement ;
- un **Animator Controller**, qui choisit le clip à jouer selon ce que fait le personnage.

Tout est dans `Art/Characters/Animations`. **Tools → Game → Animator du joueur** sélectionne le controller. Les images d'exemple sont dans `Art/Characters/Placeholder`.

**Comment ça marche.** À chaque image, le jeu envoie à l'Animator un paramètre **`State`** qui dit ce que fait le personnage. Chaque état de l'Animator se déclenche quand `State` a sa valeur :

| État (clip) | `State` | Quand |
|---|---|---|
| `Idle` (`Player_Idle`) | 0 | Au sol, immobile |
| `Run` (`Player_Run`) | 1 | Au sol, en courant. Le clip accélère avec la vitesse du joueur (paramètre `RunSpeed`). |
| `Jump` (`Player_Jump`) | 2 | En l'air, en montant |
| `Fall` (`Player_Fall`) | 3 | En l'air, en descendant |
| `WallSlide` (`Player_WallSlide`) | 4 | En glissant contre un mur |
| `Dash` (`Player_Dash`) | 5 | Pendant un dash |
| `Glide` (`Player_Glide`) | 6 | En planant |

Le jeu envoie aussi `SpeedX` (vitesse horizontale), `SpeedY` (vitesse verticale, positive en montant) et `Grounded` (au sol). Tu peux t'en servir pour tes propres transitions.

**Remplacer une animation par tes images**
1. Importe tes images (voir les réglages ci-dessus : **Pivot Bottom**, même **Pixels Per Unit** pour toutes).
   - Si tes images sont sur une **planche** (sprite sheet) : **Sprite Mode = Multiple**, puis **Sprite Editor → Slice**. Clique sur la flèche de la planche dans la fenêtre Project pour voir les images découpées.
2. Ouvre le prefab **Player** (Tools → Game → Prefab du joueur) et sélectionne l'objet **`Visual`**.
3. Ouvre la fenêtre **Animation** : **Window → Animation → Animation** (Ctrl+6).
4. En haut à gauche de cette fenêtre, choisis le clip à remplacer, par exemple `Player_Run`.
5. Sélectionne les images d'exemple dans la timeline (encadre-les à la souris), puis **Suppr**.
6. Dans la fenêtre Project, sélectionne **tes** images dans l'ordre, puis **glisse-les dans la timeline**. Unity crée une image clé par sprite.
7. **Vitesse** : menu **⋮** en haut à droite de la fenêtre Animation, puis **Show Sample Rate**. Règle `Samples` : c'est le nombre d'images par seconde, par exemple 12.
8. **Boucle** : sélectionne le clip dans la fenêtre Project, puis coche ou décoche **Loop Time** dans l'Inspector. Décoché, l'animation reste bloquée sur la dernière image, ce qui est pratique pour un saut.
9. Enregistre le prefab (**Ctrl+S**), puis lance **Play**.

**Voir et modifier la logique** : **Window → Animation → Animator** montre les états et leurs transitions (les flèches depuis `Any State`, chacune avec sa condition `State = …`).
- Pour ajouter une animation (par exemple un atterrissage), crée un état, mets-y ton clip, puis ajoute une transition avec une condition sur les paramètres.
- Une transition **avec temps de sortie** (Has Exit Time) laisse le clip se finir avant de passer au suivant.

> 🦴 **Pour aller plus loin** : comme tout passe par l'Animator, tu peux changer de technique sans toucher au jeu.
> - **Animation 2D à os** : les packages **2D Animation** et **PSD Importer** sont déjà installés. Importe ton personnage découpé en calques (`.psb`), crée son squelette, anime-le dans des clips, puis mets ces clips dans les états de l'Animator à la place des clips image par image.
> - **Personnage 3D** : un modèle 3D avec son Animator et ses clips peut remplacer le sprite. Il reçoit les mêmes paramètres. L'orientation gauche/droite d'un modèle 3D demande une petite adaptation du code (demande à ton enseignant).

### Sons et musique
Tout est dans **un seul asset** : **Tools → Game → Sons du jeu** (`Data/Config/GameAudio`, relié au GameConfig). Les sons d'exemple sont dans `Audio/SFX` et `Audio/Music`.

1. Importe ton son (`.wav` ou `.ogg`, de préférence `.ogg` pour la musique) dans `Audio/SFX` ou `Audio/Music`.
2. Glisse-le dans le champ voulu : `Jump`, `Dash`, `Coin`, `Upgrade Bought`, `New Record`…
   - Tu peux mettre **plusieurs sons** dans un même champ : un sera choisi au hasard à chaque fois, ce qui sonne plus naturel.
3. Règle son `Volume`, et `Pitch Variation` (une légère variation de hauteur évite l'effet répétitif).
4. `Master Volume` règle tout le jeu. `Music Volume` règle la musique.
5. Un champ vide reste muet. Pour couper tous les sons, vide le champ `Sounds` du GameConfig.

> Le son « Clone Lap » est limité à un par `Clone Lap Min Interval` : avec 30 clones, ce serait sinon une cacophonie.

> Les fonds sont des Sprite Renderers dans `Background_2D`, placés à différentes profondeurs (Z) pour créer un effet de parallaxe. Remplace leur sprite et leur couleur.

### Modèles 3D (blocs, boîtes, décor)
1. Mets ton modèle (`.fbx`, `.obj`, `.blend`…) dans `Assets/_Project/Art/Models`.
2. Ouvre le prefab concerné (par exemple `Block_Platform`). Désactive ou supprime l'enfant `Mesh`, puis glisse ton modèle **comme enfant** à la place.
3. **Ne touche pas au Box Collider** de la racine : c'est lui qui gère les collisions. Ajuste ton modèle pour qu'il remplisse le collider, qui fait 1 × 1 × 4 pour les blocs.
4. Pour changer seulement une couleur, modifie les matériaux dans `Art/Materials` (champ `Base Map`).

---

## 5. Où est le code ? (pour aller plus loin)

`Assets/_Project/Scripts/Runtime` :
- `Player/` : mouvement (`PlayerController`), mort et respawn, visuel et animations (`PlayerVisual`, `CharacterAnimation` : paramètres envoyés à l'Animator)
- `Loop/` : départ et arrivée, chrono, checkpoints, piques, enregistrement des tours
- `Incremental/` : économie (`Progression`), upgrades, boîtes, clones
- `Core/` : `GameManager`, sauvegarde, config
- `UI/` : interface (HUD)

Les tests automatiques sont dans `Assets/_Project/Tests`. Pour les lancer : **Window → General → Test Runner → EditMode → Run All**.

---

## 6. Créer un effet ou une mécanique vraiment nouvelle (avec du code)

Quand aucun `Effect` existant ne convient, il faut un peu de code. C'est toujours le même schéma en 4 étapes.
Exemple : un upgrade **« Dash plus long »** qui allonge la durée du dash de 0.03 s par niveau.

**Étape 1 : déclarer l'effet** dans `Incremental/UpgradeDefinition.cs`. Ajoute une ligne **à la fin** de la liste `UpgradeEffect`, juste après le dernier effet, avec le numéro suivant :
```csharp
[Tooltip("+valeur secondes à la durée du dash.")]
DashDuration = 25,
```
> ⚠️ Toujours à la fin : les assets enregistrent l'effet par son numéro. Insérer au milieu changerait l'effet de tous les upgrades existants.

**Étape 2 : calculer sa valeur** dans `Incremental/Progression.cs`, dans la partie « Mouvement / survie ». `Sum(effet)` additionne `Value Per Level × niveau` de tous les upgrades qui ont cet effet :
```csharp
public float DashDurationBonus => (float)Sum(UpgradeEffect.DashDuration);
```

**Étape 3 : le donner au joueur.** Ajoute un champ dans `Player/PlayerStats.cs` :
```csharp
public float dashDurationBonus;
```
puis, dans `Core/GameManager.cs`, méthode `ApplyUpgrades()`, dans le bloc `if (playerStats != null)` :
```csharp
playerStats.dashDurationBonus = p.DashDurationBonus;
```

**Étape 4 : coder la mécanique** dans `Player/PlayerController.cs`. Là où le dash démarre :
```csharp
_dashEndTime = now + Cfg.dashDuration + _stats.dashDurationBonus;
```

Il ne reste qu'à créer l'asset d'upgrade avec `Effect = DashDuration` (section 2) et à l'ajouter au GameConfig.

**Pour un effet d'économie** (qui ne touche pas au joueur), seules les étapes 1 et 2 servent. Utilise ensuite ta valeur dans la formule de score de `Progression.RegisterLap()`.

**Pour une mécanique de niveau** (un objet qui apparaît, une porte…), pas besoin de code : utilise le composant `Upgrade Unlockable` avec un upgrade d'effet `Unlock`.

> 💡 Les upgrades existants sont de bons modèles. Cherche par exemple `AirJump` dans le code pour voir les 4 étapes d'une vraie mécanique (dans `Progression`, `GameManager`, `PlayerAbilities` et `PlayerController`).
