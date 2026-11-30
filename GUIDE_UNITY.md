# Guide Unity pour débutants

Ce guide t'apprend juste ce qu'il faut pour travailler sur le template. Lis-le une fois en entier avant de commencer, puis garde-le sous la main.

Ordre conseillé :
1. Ce guide.
2. [GUIDE_GIT.md](GUIDE_GIT.md), pour travailler en équipe sans rien perdre.
3. [GUIDE_ETUDIANTS.md](GUIDE_ETUDIANTS.md), pour modifier le jeu.
4. [GUIDE_MOBILE.md](GUIDE_MOBILE.md), pour tester comme sur un téléphone et installer le jeu sur Android.

---

## 1. Ouvrir le projet

1. Installe **Unity Hub**, puis la version **6000.7.0b11** de Unity. Prends exactement celle-là : une autre version peut abîmer le projet.
   C'est une version **bêta** (le « b ») : dans Unity Hub, elle se trouve dans **Installs → Install Editor**, onglet **Pre-releases**. Ajoute le module **Android Build Support** au même moment (voir [GUIDE_MOBILE.md](GUIDE_MOBILE.md)).
2. Dans Unity Hub : **Add → Add project from disk**, puis choisis le dossier du projet. C'est le dossier qui contient `Assets`, `Packages` et `ProjectSettings`.
3. **La première ouverture prend plusieurs minutes.** Unity reconstruit le dossier `Library`, son cache. C'est normal, ne ferme pas Unity.
4. Dans la fenêtre **Project**, ouvre `Assets/_Project/Scenes`, puis double-clique sur **Main** (le jeu). La scène **Title** contient l'écran titre : dans le jeu installé, c'est elle qui s'ouvre en premier.
5. Clique sur **▶ Play** en haut au centre pour jouer, puis reclique dessus pour arrêter.

> Si la scène paraît vide (juste un ciel), c'est que tu n'as pas ouvert la scène `Main` (étape 4).

---

## 2. L'interface

| Fenêtre | À quoi elle sert |
|---|---|
| **Scene** | La vue de travail : tu y places et déplaces les objets |
| **Game** | Ce que voit le joueur. Elle s'affiche quand tu cliques sur Play |
| **Hierarchy** | La liste de tous les objets de la scène ouverte |
| **Inspector** | Les réglages de l'objet ou du fichier sélectionné |
| **Project** | Tous les fichiers du projet (le dossier `Assets`) |
| **Console** | Les messages et les **erreurs**. Ouvre-la avec **Window → General → Console** si elle n'est pas visible |

Si tu as fermé une fenêtre par erreur, retrouve-la dans le menu **Window**. Pour remettre la disposition par défaut : **Window → Layouts → Default**.

### Se déplacer dans la vue Scene
| Action | Comment |
|---|---|
| Zoomer | Molette |
| Déplacer la vue | Clic molette maintenu, ou outil main (**Q**) |
| Tourner / voler | Clic droit maintenu, puis Z/Q/S/D (ou W/A/S/D) |
| Centrer sur l'objet sélectionné | **F** (la souris doit être au-dessus de la vue Scene) |
| Vue de face, comme le jeu | Clique sur le bouton **2D** de la barre d'outils de la vue Scene |

> Le jeu est en 2,5D : tout se passe sur un plan vertical. Le bouton **2D** est le plus confortable pour faire du level design.

### Les outils de transformation
| Touche | Outil |
|---|---|
| **W** | Déplacer |
| **E** | Tourner |
| **R** | Redimensionner |
| **T** | Rectangle (pratique en vue 2D) |

**Astuce** : maintiens **Ctrl** pendant un déplacement pour avancer par crans. La taille du cran se règle dans **Edit → Grid and Snap Settings**.

---

## 3. ⚠️ Le piège n°1 : le mode Play

**Tout ce que tu modifies dans la scène pendant le Play est annulé quand tu arrêtes.**

C'est voulu : tu peux tester des réglages sans risque. Mais si tu oublies que tu es en Play, tu perds ton travail.

- **Pour le voir tout de suite** : ajoute une couleur au mode Play. Va dans **Edit → Preferences → Colors**, puis règle **Playmode tint**, par exemple en rouge clair. Toute l'interface se colorera pendant le Play.
- **Pour garder un réglage trouvé pendant le Play** :
  1. clic droit sur le composant dans l'Inspector, puis **Copy Component** ;
  2. arrête le Play ;
  3. clic droit sur le même composant, puis **Paste Component Values**.
- **Exception** : les fichiers de réglages (`Data/Config`, `Data/Upgrades`) **gardent** leurs modifications faites pendant le Play. C'est pratique pour régler le game feel en jouant, mais pense à noter tes valeurs d'origine.

---

## 4. Enregistrer

- **Ctrl+S** enregistre la scène. Une étoile `*` à côté du nom de la scène, dans la Hierarchy, veut dire « pas enregistrée ».
- **File → Save Project** enregistre aussi les fichiers de réglages et les prefabs.
- **GitHub Desktop ne voit que ce qui est enregistré.** Enregistre toujours avant de faire un commit (voir le guide git).

---

## 5. Objets, composants et prefabs

- Un **GameObject** est un objet de la scène : un bloc, le joueur, une boîte… Il est fait de **composants**, les blocs de réglages que tu vois dans l'Inspector (Transform, Box Collider, scripts…).
- Un **prefab** est un modèle d'objet réutilisable, rangé dans `Assets/_Project/Prefabs`. Les objets créés à partir d'un prefab ont une **icône bleue** dans la Hierarchy.

| Ce que tu veux | Comment faire |
|---|---|
| Ajouter un objet | Glisse un prefab depuis la fenêtre Project vers la vue Scene ou la Hierarchy |
| Modifier **un seul** objet | Sélectionne-le dans la scène et change ses valeurs dans l'Inspector |
| Modifier **tous** les objets de ce type | Double-clique sur le prefab dans Project pour l'ouvrir, modifie-le, puis reviens avec la flèche **<** en haut de la Hierarchy |
| Appliquer à tous la modif faite sur un objet | Dans l'Inspector de l'objet : **Overrides → Apply All** |
| Dupliquer | **Ctrl+D** |

> ⚠️ Évite **Unpack Prefab** : l'objet ne serait plus relié à son modèle.

### Règle du 2,5D : garde Z = 0
Le joueur se déplace uniquement sur le plan **Z = 0**. Les blocs, piques, boîtes et checkpoints doivent avoir leur **Position Z à 0** dans le Transform, sinon le joueur passe à côté. Le décor de fond peut avoir un autre Z.

---

## 6. Lire la Console (les erreurs)

| Icône | Signification | Que faire |
|---|---|---|
| ⚪ Message | Information | Rien |
| 🟡 Warning | Avertissement | Le jeu marche, mais lis-le, il signale parfois un oubli |
| 🔴 Erreur | Quelque chose est cassé | À corriger |

- **Double-clique sur une erreur** pour ouvrir le script à la bonne ligne. Lis la première ligne : elle dit souvent quel objet ou quel champ pose problème.
- **« All compiler errors have to be fixed before you can enter playmode »** : un script ne compile pas, donc le jeu ne peut pas se lancer. Corrige d'abord les erreurs **rouges** de la Console.
- **NullReferenceException** : souvent un champ vide dans l'Inspector, par exemple une boîte sans upgrade ou un prefab sans sprite.
- **Clear** vide la Console. **Collapse** regroupe les messages identiques.

---

## 7. Les fichiers du projet

- **Ne déplace, ne renomme et ne supprime jamais un fichier depuis l'Explorateur Windows.** Fais-le dans la fenêtre **Project** de Unity. Chaque fichier a un compagnon `.meta` qui garde ses liens. Si tu les sépares, les objets perdent leurs références (champ « Missing »).
- Tes fichiers vont dans `Assets/_Project/...` (Art, Audio, Prefabs…). Ne touche pas aux dossiers `Library`, `Temp` et `Logs`. Unity les gère, et ils ne vont pas sur git.
- Pour importer une image ou un son, glisse-le depuis l'Explorateur vers la fenêtre Project, dans le bon dossier.

---

## 8. Le menu Tools → Game

| Menu | Usage |
|---|---|
| **Config du jeu** | Économie : score, clones, liste des upgrades |
| **Config du mouvement** | Game feel : vitesse, saut, dash… |
| **Dossier des upgrades** | Les upgrades vendus dans les boîtes |
| **Prefabs du niveau / du joueur / des clones / des boîtes** | Ouvre directement le bon prefab |
| **Debug des upgrades (Play)** | Pendant le Play : se donner du score et monter les upgrades gratuitement |
| **Effacer la sauvegarde** | Repartir de zéro (en Play : touche **F9**) |

---

## 9. Raccourcis à connaître

| Raccourci | Action |
|---|---|
| **Ctrl+S** | Enregistrer la scène |
| **Ctrl+Z / Ctrl+Y** | Annuler / Rétablir |
| **Ctrl+D** | Dupliquer |
| **Ctrl+P** | Play / Stop |
| **F** | Centrer la vue sur la sélection |
| **Suppr** | Supprimer l'objet sélectionné |
| **W / E / R / T** | Déplacer / Tourner / Redimensionner / Rectangle |

---

## 10. Dépannage

| Problème | Solution |
|---|---|
| La scène est vide, il n'y a qu'un ciel | Ouvre `Assets/_Project/Scenes/Main` |
| Play ne démarre pas | Il y a une erreur rouge dans la Console (section 6) |
| Mes modifs ont disparu | Tu étais en mode Play (section 3), ou tu n'as pas enregistré (Ctrl+S) |
| Le joueur traverse un bloc | Le bloc n'est pas à Z = 0, ou son collider a été supprimé |
| Un champ affiche « Missing » | Un fichier a été déplacé ou supprimé hors de Unity. Glisse à nouveau le bon fichier dans le champ |
| Une fenêtre a disparu | Menu **Window**, ou **Window → Layouts → Default** |
| Unity est très lent après un pull | Il réimporte les fichiers modifiés. Attends la fin de la barre de progression |
| Mon sprite est énorme ou minuscule | Règle son **Pixels Per Unit** (voir la section 4 de [GUIDE_ETUDIANTS.md](GUIDE_ETUDIANTS.md)) |
