# IncrementalPlatformer — consignes pour Claude

Les consignes communes à toutes les IA sont dans AGENTS.md (étudiants en Game Art, solutions sans code d'abord, sécurité du projet, où se règle quoi) :

@AGENTS.md

## En plus, pour Claude Code

- L'étudiant garde en général **Unity ouvert**. Ne lance pas Unity en ligne de commande : le projet est verrouillé tant que l'éditeur est ouvert (`Temp/UnityLockfile`).
  Demande-lui plutôt de faire lui-même les actions dans l'éditeur (Play, Test Runner, menus), étape par étape.
- Après une modification de script, demande-lui de revenir sur Unity pour qu'il recompile, puis vérifie les erreurs dans `Logs/Editor.log`.
- Ne fais ni commit ni push sans qu'il le demande. Quand c'est utile, rappelle-lui de committer dans GitHub Desktop.
