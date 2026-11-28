# Guide git et GitHub Desktop pour débutants

Git garde l'historique de ton projet, un peu comme des **points de sauvegarde** dans un jeu. Tu peux revenir en arrière si tu casses quelque chose, et ton équipe peut travailler sur le même projet.

On utilise **GitHub Desktop**, une application avec des boutons, sans ligne de commande.

---

## 1. Le vocabulaire

| Mot | Ce que ça veut dire |
|---|---|
| **Dépôt** (repository, « repo ») | Le projet suivi par git, avec tout son historique |
| **Commit** | Un point de sauvegarde, avec un message qui dit ce que tu as fait |
| **Push** | Envoyer tes commits sur GitHub, pour que l'équipe les reçoive |
| **Pull** | Récupérer les commits de l'équipe depuis GitHub |
| **Fetch** | Demander à GitHub s'il y a du nouveau, sans rien télécharger |
| **Clone** | Télécharger le dépôt sur ton ordinateur, la première fois |
| **Conflit** | Deux personnes ont modifié le même fichier : git ne sait pas quelle version garder |
| **Branche** | Une copie parallèle du projet pour tester une idée (optionnel, section 8) |

> 💡 Un commit reste **sur ton ordinateur** tant que tu n'as pas fait **Push**. Si ton PC tombe en panne, seuls les commits pushés sont à l'abri.

---

## 2. Récupérer le projet (une seule fois)

### Une personne du groupe crée le dépôt de l'équipe
1. Sur la page GitHub du template, clique sur **Use this template**, puis **Create a new repository**.
2. Donne-lui un nom, par exemple `plateformer-groupe3`, puis valide.
3. Ajoute les autres membres : **Settings → Collaborators → Add people**. Chacun doit accepter l'invitation reçue par e-mail.

### Chaque membre clone le dépôt
1. Dans GitHub Desktop : **File → Clone repository**, puis choisis le dépôt de l'équipe.
2. **Choisis un dossier local hors de OneDrive, Dropbox ou Google Drive**, par exemple `C:\Projets\`. Ces services de synchronisation abîment les projets Unity.
3. Clique sur **Clone**.
4. Dans Unity Hub : **Add → Add project from disk**, puis choisis le dossier cloné. La première ouverture est longue (voir [GUIDE_UNITY.md](GUIDE_UNITY.md)).

---

## 3. La routine de chaque séance

```
 Avant de travailler          Pendant                     À la fin
 ───────────────────          ───────                     ────────
 1. Fetch origin              3. Travaille dans Unity     5. Ctrl+S dans Unity
 2. Pull origin               4. Commit souvent           6. Commit
    (s'il y a du nouveau)                                 7. Push origin
```

### 1-2. Récupérer le travail de l'équipe
- Clique sur **Fetch origin**, le bouton en haut à droite.
- S'il devient **Pull origin**, clique dessus pour récupérer les changements.
- Si Unity est ouvert, enregistre d'abord (**Ctrl+S**). Unity rechargera tout seul les fichiers reçus.

### 4-6. Faire un commit
1. **Enregistre dans Unity** : Ctrl+S, et **File → Save Project**. GitHub Desktop ne voit pas ce qui n'est pas enregistré.
2. Dans GitHub Desktop, l'onglet **Changes** liste les fichiers modifiés. Coche ceux à inclure (en général, tous).
3. En bas à gauche, écris un **résumé** clair, par exemple « Ajout de la section de piques après la tour ». Évite « modif » ou « test ».
4. Clique sur **Commit to main**.

**Quand faire un commit ?** Dès que quelque chose marche : une section du niveau finie, un réglage validé, un sprite intégré. Il vaut mieux plusieurs petits commits qu'un gros en fin de journée. Et **toujours avant un essai risqué**.

### 7. Envoyer sur GitHub
Clique sur **Push origin**. Tes commits sont maintenant sur GitHub, et ton équipe peut les récupérer.

> Si GitHub Desktop refuse le push parce que quelqu'un a pushé avant toi : fais **Pull origin**, puis **Push origin**.

---

## 4. Ce qui va (ou pas) dans git

- **Les fichiers `.meta`** vont toujours avec leur fichier. Ne les décoche jamais. Sans eux, les références se cassent chez les autres (« Missing »).
- `Library`, `Temp`, `Logs`, `UserSettings` sont ignorés automatiquement grâce au fichier `.gitignore`. Tu ne les verras pas dans GitHub Desktop, et c'est normal.
- **Les gros fichiers** : GitHub refuse les fichiers de plus de **100 Mo** et prévient dès 50 Mo.
  - Garde tes fichiers sources (`.psd`, `.blend`, `.kra`, projets audio) **hors du dossier du projet**.
  - N'importe dans Unity que les exports : `.png`, `.fbx`, `.wav` ou `.ogg`.
  - Pour une musique longue, préfère le `.ogg` au `.wav`.
- **Avant un commit, vérifie qu'il n'y a pas d'erreur rouge** dans la Console de Unity. Sinon toute l'équipe récupère un projet qui ne se lance pas.

> 🤔 GitHub Desktop montre parfois des fichiers modifiés que tu n'as pas touchés, par exemple la scène ou des `ProjectSettings`. Unity réécrit parfois ses fichiers tout seul. Tu peux les inclure dans ton commit. Si tu as un doute, demande avant de les annuler.

---

## 5. ⚠️ Travailler à plusieurs sans conflit

Les fichiers Unity (`.unity`, `.prefab`, `.asset`) sont des fichiers texte très difficiles à fusionner à la main. **Si deux personnes modifient la même scène en même temps, l'un des deux perdra son travail.** Pour l'éviter :

1. **Une scène, un responsable à la fois.** Avant de modifier `Main`, préviens l'équipe (« je prends la scène »), et pushe dès que tu as fini.
2. **Travaille dans des prefabs.** Modifier un prefab ne modifie pas la scène.
   - Chacun peut construire **sa section de niveau** dans un prefab à lui : crée un objet vide, mets-y tes blocs, puis glisse-le dans `Prefabs/World`.
   - Le responsable de la scène n'a plus qu'à placer les sections.
3. **Pour expérimenter**, duplique la scène dans la fenêtre Project (**Ctrl+D**) et renomme la copie, par exemple `Main_Lea`. Teste dans ta copie, personne d'autre ne la touche.
4. **Répartissez-vous les fichiers** : une personne sur le game feel (`PlayerMovement`), une sur les upgrades, une sur les sprites…
5. **Pull souvent, push souvent.** Plus vous restez longtemps sans synchroniser, plus le risque de conflit grandit.

---

## 6. Si un conflit arrive quand même

GitHub Desktop affiche « Resolve conflicts » avec la liste des fichiers en conflit.

- **Fichier Unity** (`.unity`, `.prefab`, `.asset`) : **ne fusionne pas à la main**. Garde **une** des deux versions entières. Dans la fenêtre de conflit, ouvre le menu du fichier et choisis la version de l'équipe ou la tienne. Ensuite, refais à la main les changements de la version perdue.
- **Script** (`.cs`) : tu peux l'ouvrir dans l'éditeur de code. Garde ce qu'il faut entre les marqueurs `<<<<<<<`, `=======` et `>>>>>>>`, puis supprime les marqueurs.
- Termine avec **Continue merge**, puis **Push origin**.

> Pas sûr de toi ? Avant de résoudre, copie ton dossier de projet ailleurs, ou appelle ton enseignant. Ne pushe jamais un projet qui ne s'ouvre plus.

---

## 7. Revenir en arrière

| Situation | Que faire dans GitHub Desktop |
|---|---|
| J'ai cassé un fichier et je n'ai **pas encore commité** | Onglet **Changes**, clic droit sur le fichier, puis **Discard changes**. Il revient à la version du dernier commit. Les modifs annulées vont dans la corbeille de Windows. |
| Je veux tout annuler depuis le dernier commit | Clic droit sur la liste des fichiers, puis **Discard all changes** |
| Je viens de commiter, **pas encore pushé**, et je me suis trompé | Clique sur **Undo**, sous la zone de commit. Le commit est défait et tes fichiers restent modifiés. |
| Un commit déjà pushé a cassé quelque chose | Onglet **History**, clic droit sur le commit, puis **Revert changes in commit**. Git crée un nouveau commit qui annule l'ancien. Pushe-le. |
| Je veux juste voir ce qui a changé | Onglet **History**, puis clique sur un commit pour voir ses fichiers |

> Fais toujours **Discard** avec Unity fermé ou sur des fichiers enregistrés. Sinon Unity peut réenregistrer l'ancienne version par-dessus.

---

## 8. Les branches (optionnel, pour aller plus loin)

Une branche permet de tester une grosse idée sans gêner l'équipe sur `main`.

1. **Current branch → New branch**, puis donne-lui un nom, par exemple `test-double-saut`.
2. Travaille, commite et pushe normalement.
   - **Attention** : changer de branche change les fichiers du projet. Enregistre et commite d'abord.
3. Si l'idée est bonne : **Branch → Create pull request**. Sur GitHub, clique sur **Merge**.
4. Sinon, reviens sur `main` et abandonne la branche.

Si vous débutez, **restez sur `main`** et appliquez les règles de la section 5. C'est suffisant.

---

## 9. Problèmes fréquents

| Problème | Solution |
|---|---|
| « Push rejected » ou « newer commits on remote » | **Pull origin**, puis **Push origin** |
| GitHub Desktop ne montre pas mes changements | Tu n'as pas enregistré dans Unity (Ctrl+S, File → Save Project) |
| Après un pull, Unity affiche des erreurs | Attends la fin de l'import. Si les erreurs restent, quelqu'un a pushé un projet cassé : prévenez-vous et revenez au commit précédent (section 7) |
| « Missing » partout après un pull | Quelqu'un a oublié des fichiers `.meta`, ou a déplacé des fichiers hors de Unity. Il doit commiter les `.meta` manquants |
| Fichier trop gros refusé | Retire-le du projet (section 4), puis **Undo** le commit et recommence sans lui |
| Le projet ne s'ouvre plus dans Unity | Vérifie la version de Unity (6000.6.11f1). Sinon, reviens au dernier commit qui marchait |

---

## Pour l'enseignant : publier le template

1. Dans GitHub Desktop, avec le projet ouvert : **Publish repository**. Décoche **Keep this code private** si les étudiants doivent y accéder sans invitation. Sinon, ajoute-les comme collaborateurs ou passe par une organisation GitHub.
2. Sur la page GitHub du dépôt : **Settings → General**, puis coche **Template repository**.
3. Donne le lien du dépôt aux étudiants : ils suivent la section 2.
