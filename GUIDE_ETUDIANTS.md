# Guide étudiant : modifier le plateformer incrémental

Ce projet est un **template** : tu peux changer les réglages, les visuels et le niveau sans écrire de code.
Le menu **Tools → Game** de Unity t'amène directement aux bons fichiers.

> Unity 6000.6.11f1. Ouvre la scène `Assets/_Project/Scenes/Main`, puis clique sur **▶ Play**.
> Contrôles : Q/D ou ←/→ pour bouger, Espace pour sauter, Maj pour le dash (s'il est débloqué). **F9** efface la sauvegarde.

---

## 1. Le principe du jeu

1. Tu parcours une **boucle** : de la ligne de départ (poteau vert) à la ligne d'arrivée (le trou au-dessus du départ).
2. Chaque tour terminé rapporte un **score fixe**, quel que soit ton temps.
3. Avec ce score, tu achètes des **upgrades** en sautant sous les boîtes de la **boutique**.
4. Les **clones** rejouent ton meilleur tour sans mort. Chacun rapporte une part de ton score par tour, ce qui fait un revenu passif.
5. Les piques te tuent, et tu réapparais au dernier **checkpoint** (drapeau) touché.

---

## 2. Changer le game design (sans code)

Tous ces réglages sont dans des **assets**, des fichiers dans `Assets/_Project/Data`. Clique sur l'un d'eux pour voir ses valeurs dans l'**Inspector**. Survole le nom d'une valeur pour afficher son explication.

> 💡 Un asset modifié pendant le Play **garde** ses valeurs quand tu arrêtes, contrairement aux objets de la scène, qui reviennent à leur état d'avant. C'est pratique pour régler le game feel en jouant.

### Économie : `Data/Config/GameConfig` (Tools → Game → Config du jeu)
| Valeur | Effet |
|---|---|
| `Base Score Per Lap` | Score gagné par tour, avant les upgrades (10 par défaut) |
| `Base Clone Multiplier` | Part du score par tour gagnée par un clone à chaque tour qu'il termine (0.1 = 10 %) |
| `Upgrades` | La liste de **tous** les upgrades du jeu. Un upgrade absent de cette liste n'a aucun effet. |
| `Use Save File` | À décocher pour que chaque Play reparte de zéro |

### Mouvement : `Data/Config/PlayerMovement` (Tools → Game → Config du mouvement)
Vitesse, accélération, hauteur de saut, gravité, glissade au mur, wall jump, dash…
Par exemple, `Jump Height` est la hauteur max du saut en unités, et `Gravity Scale` règle son côté plus ou moins nerveux.

> ⚠️ Si tu changes la hauteur de saut, vérifie que le niveau reste faisable : les plateformes de la tour sont espacées de 2 unités en hauteur.

### Upgrades : `Data/Upgrades/` (Tools → Game → Dossier des upgrades)
Chaque upgrade est un asset :
| Valeur | Effet |
|---|---|
| `Id` | Identifiant unique utilisé par la sauvegarde. Ne le change pas après l'avoir créé. |
| `Display Name` | Texte affiché sur la boîte |
| `Effect` | Ce que fait l'upgrade : score par tour, +clone, multiplicateur des clones, wall jump, dash, vitesse |
| `Value Per Level` | Valeur ajoutée à chaque niveau acheté |
| `Base Cost` / `Cost Growth` | Prix du niveau n = `Base Cost × Cost Growth^n`, arrondi |
| `Max Level` | Niveau maximum (0 = illimité) |

**Créer un nouvel upgrade :**
1. Clic droit dans `Data/Upgrades`, puis **Create → Game → Upgrade**.
2. Remplis ses valeurs, avec un `Id` unique.
3. Ajoute-le à la liste `Upgrades` du **GameConfig**.
4. Pour le vendre, place une boîte dans le niveau (voir section 3).

---

## 3. Modifier le niveau

Le niveau est construit avec des **prefabs**, des objets modèles réutilisables, rangés dans `Assets/_Project/Prefabs`.
Si tu modifies un prefab, **tous** ses exemplaires dans la scène changent.

| Prefab | Rôle | Comment l'utiliser |
|---|---|---|
| `World/Block_Ground`, `Block_Platform`, `Block_Wall` | Sol, plateformes, murs | Fais-le glisser dans la scène, puis règle sa taille avec le **Scale X/Y** de l'objet |
| `World/Spike` | Une pique (0.5 de large) | Duplique-la (Ctrl+D) pour faire une rangée |
| `World/Checkpoint` | Point de réapparition | Pose-le au sol |
| `World/Gate_Start` | Ligne de départ | **Un seul** par niveau |
| `World/Gate_Finish` | Ligne d'arrivée | **Une seule** par niveau. Place-la pour qu'on ne puisse pas l'atteindre sans finir la boucle. |
| `Shop/UpgradeBox` | Boîte de la boutique | Fais-la glisser dans la scène, puis glisse un asset d'upgrade dans son champ `Upgrade` |

**Règles pour que le niveau fonctionne :**
- Tout se joue sur le plan **Z = 0**. Garde la position Z de tes objets à 0.
- La boucle doit **revenir près du départ**, et il ne doit pas exister de raccourci du départ vers l'arrivée, sinon les joueurs trichent.
- Le premier niveau doit être **faisable avec le saut seul**. Les capacités (wall jump…) servent à ouvrir des **raccourcis**.
- Repères de taille : le joueur fait **1.4** de haut, et son saut monte d'environ **2.6** au-dessus de ses pieds.
- Ne pose pas une boîte de boutique trop près d'un plafond : il faut pouvoir sauter dessous.
- Les textes du décor (BOUTIQUE, DÉPART…) sont dans `World/Labels`. Sélectionne-les pour changer leur contenu.

> ⚠️ **Tools → Game → Avancé → Générer le niveau d'exemple** recrée la scène depuis zéro : **tes modifications dans la scène seront perdues**. Les prefabs, configs et upgrades, eux, ne sont jamais modifiés. Avant de tester des choses risquées, fais un commit dans GitHub Desktop.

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
3. Ouvre le prefab **Player** (Tools → Game → Prefab du joueur), sélectionne `Visual`, et glisse ton sprite dans le champ `Sprite` du **Sprite Renderer**.
4. Fais pareil dans le prefab **Clone**. Sa couleur semi-transparente se règle dans le champ `Color`.
5. La teinte du joueur selon son état (normal, glissade, dash) se règle dans le composant **Player Visual**. Mets du blanc pour garder les couleurs d'origine de ton sprite.

> Les fonds sont des Sprite Renderers dans `Background_2D`, placés à différentes profondeurs (Z) pour créer un effet de parallaxe. Remplace leur sprite et leur couleur.

### Modèles 3D (blocs, boîtes, décor)
1. Mets ton modèle (`.fbx`, `.obj`, `.blend`…) dans `Assets/_Project/Art/Models`.
2. Ouvre le prefab concerné (par exemple `Block_Platform`). Désactive ou supprime l'enfant `Mesh`, puis glisse ton modèle **comme enfant** à la place.
3. **Ne touche pas au Box Collider** de la racine : c'est lui qui gère les collisions. Ajuste ton modèle pour qu'il remplisse le collider, qui fait 1 × 1 × 4 pour les blocs.
4. Pour changer seulement une couleur, modifie les matériaux dans `Art/Materials` (champ `Base Map`).

---

## 5. Où est le code ? (pour aller plus loin)

`Assets/_Project/Scripts/Runtime` :
- `Player/` : mouvement (`PlayerController`), mort et respawn, visuel
- `Loop/` : départ et arrivée, chrono, checkpoints, piques, enregistrement des tours
- `Incremental/` : économie (`Progression`), upgrades, boîtes, clones
- `Core/` : `GameManager`, sauvegarde, config
- `UI/` : interface (HUD)

Les tests automatiques sont dans `Assets/_Project/Tests`. Pour les lancer : **Window → General → Test Runner → EditMode → Run All**.
