# Travailler avec une IA (Claude, ChatGPT, Copilot…)

Une IA peut t'aider à comprendre Unity, régler ton jeu, débloquer une erreur ou écrire un petit bout de code.
Elle peut aussi se tromper avec beaucoup d'assurance. Ce guide t'aide à t'en servir sans casser ton projet.

> Le projet contient un fichier **`AGENTS.md`**, lu automatiquement par la plupart des IA de code (Claude Code, Cursor, Copilot…).
> Il leur explique le projet, et leur demande de te répondre simplement et de proposer d'abord des solutions sans code.
> Si tu utilises une IA dans le navigateur (ChatGPT, Claude.ai…), elle ne voit pas tes fichiers :
> donne-lui le contexte toi-même (voir plus bas).

---

## 1. Les 4 règles d'or

1. **Fais un commit avant de laisser une IA modifier quelque chose.** GitHub Desktop → Commit, comme dans [GUIDE_GIT.md](GUIDE_GIT.md).
   Si ça casse, tu reviens en arrière en un clic (section 7 du guide git).
2. **Teste juste après** : reviens sur Unity, regarde la **Console** (pas d'erreur rouge), puis lance **Play**.
3. **Une demande à la fois.** « Rends le saut plus nerveux », puis on teste. Pas « refais tout le mouvement et ajoute trois niveaux ».
4. **Si ta scène est cassée, reviens à un ancien commit** dans GitHub Desktop. Ne laisse pas une IA « reconstruire le niveau » par code :
   elle effacerait tout ton level design.

---

## 2. Bien poser sa question

Une IA répond mieux si tu lui donnes :
- **ce que tu veux** : « je veux que mon personnage saute moins haut » ;
- **ce que tu as fait** : « j'ai changé Jump Height dans PlayerMovement » ;
- **ce qui se passe** : le **message d'erreur exact** de la Console (clic dessus, puis copier), ou une **capture d'écran** ;
- **le contexte**, si l'IA ne voit pas tes fichiers : « Projet Unity 6, template de plateformer incrémental 2,5D pour mobile,
  je débute, explique-moi les étapes dans l'éditeur ».

Exemples de bonnes demandes :
- « Comment je remplace le personnage par mes sprites animés ? Explique les étapes dans Unity. »
- « Mon niveau 2 est trop dur au doigt, quels réglages je peux changer sans code ? »
- « J'ai cette erreur dans la Console : *(colle le message)*. Je venais d'ajouter une boîte de boutique. »
- « Je veux un upgrade "+20 % de vitesse des clones". Est-ce qu'un upgrade existant le permet déjà ? »

> 💡 Demande-lui d'**expliquer** ce qu'elle propose. Tu apprends plus vite, et tu repères ses erreurs.

---

## 3. Ce que l'IA fait bien, et moins bien

| Elle t'aide bien pour… | Méfie-toi pour… |
|---|---|
| Expliquer un menu, un réglage, une erreur | Les **noms de menus** : Unity change d'une version à l'autre, vérifie dans ton éditeur |
| Proposer des valeurs de game feel à essayer | Les **gros changements de code** qu'elle ne peut pas tester elle-même |
| Écrire un petit script simple, en l'expliquant | Ce qu'elle « sait » de ton projet si elle ne voit pas tes fichiers |
| Relire ton équilibrage (prix, paliers) | Les affirmations très sûres d'elle : si ça ne marche pas, dis-le-lui |

Si l'IA tourne en rond après deux ou trois essais : reviens au dernier commit qui marchait, et demande à ton enseignant.

---

## 4. Visuels, sons et textes générés par IA

- Respecte **les règles de ton école** sur l'usage de l'IA pour les visuels, les sons et les textes : ce qui est autorisé, et ce qu'il faut signaler.
- Ton jeu doit rester **original** : pas de personnages, logos, musiques ou niveaux copiés d'un jeu existant, même « générés par IA ».
- Pour importer une image générée, mêmes réglages que pour tes propres sprites (section 4 de [GUIDE_ETUDIANTS.md](GUIDE_ETUDIANTS.md)).
