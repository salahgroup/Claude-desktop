# Claude 2

J'avais deux comptes Claude, un perso et un pour le boulot, et j'en avais marre de me déconnecter et de me reconnecter toute la journée. Claude 2, c'est la solution que j'ai trouvée : une deuxième application Claude sur le même PC, avec son compte, ses conversations et son icône rouge à elle dans la barre des tâches.

![Installateur](docs/1-accueil.png)

> Projet perso, sans aucun lien avec Anthropic. Claude 2 ne contient rien de l'application Claude : il lance celle que tu as déjà installée depuis le Microsoft Store.

## Ce que ça fait

- **Deux comptes en même temps.** Claude dans une fenêtre, Claude 2 dans l'autre, chacun connecté à son compte.
- **Rien ne se mélange.** Conversations, cache et réglages de Claude 2 sont rangés à part, dans `%APPDATA%\Claude-Compte2`.
- **Deux icônes séparées.** Claude 2 a son propre bouton rouge dans la barre des tâches, et tu peux l'épingler.
- **Toujours à jour.** Comme Claude 2 utilise ton application Claude, il profite de ses mises à jour sans que tu aies rien à faire.

## L'installer

1. Compile le projet (voir plus bas), ou récupère `Claude2-Setup.exe` dans les [Releases](https://github.com/salahgroup/Claude-desktop/releases).
2. Lance-le. Pas besoin des droits administrateur.
3. Ouvre **Claude 2** depuis le menu Démarrer et connecte-toi avec ton deuxième compte.

| Installation | Terminé |
|---|---|
| ![](docs/2-installation.png) | ![](docs/3-termine.png) |

Pour le désinstaller : **Paramètres > Applications > Claude 2 > Désinstaller**. Tes données sont gardées, sauf si tu demandes à les supprimer.

![Désinstallation](docs/4-desinstallation.png)

Il te faut Windows 10 ou 11 et l'application Claude, installée depuis [claude.ai](https://claude.ai/download) ou le Microsoft Store. Les deux fonctionnent.

## Si ça ne se lance pas

- **« Windows a protégé votre ordinateur »** : l'installateur n'est pas signé numériquement (un certificat de signature coûte cher pour un projet perso), donc SmartScreen se méfie. Clique sur **Informations complémentaires**, puis sur **Exécuter quand même**.
- **Ton antivirus bloque `Claude2.exe`** : ajoute une exception pour `%LOCALAPPDATA%\Programs\Claude2\`.
- **Rien ne s'ouvre ou une erreur s'affiche** : ouvre le journal `%TEMP%\Claude2.log` et colle son contenu dans une issue. Le journal indique quelle version de Claude a été trouvée et comment elle a été lancée.

## Le compiler

Tu n'as rien à installer : le compilateur C# fourni avec Windows suffit.

```powershell
.\build.ps1
```

Les deux exécutables sont créés dans `dist\` : `Claude2-Setup.exe` (l'installateur) et `Claude2.exe` (le lanceur, déjà inclus dans l'installateur).

`.\build.ps1 -Icon` refait aussi le logo rouge à partir de celui de ton application Claude.

## Comment ça marche

L'idée est simple. L'application Claude est construite avec Electron, qui accepte l'option `--user-data-dir` pour ranger ses données ailleurs. Claude 2 lance donc le même `Claude.exe` avec un autre dossier, et tu as une deuxième session complètement indépendante.

Il restait la barre des tâches. Windows regroupe les fenêtres d'une même application sous un seul bouton : sans rien faire, les deux Claude se retrouvaient empilés au même endroit. Pour les séparer, `Claude2.exe` reste discrètement en arrière-plan tant que Claude 2 est ouvert. Il donne à ses fenêtres un autre identifiant d'application (AppUserModelID), plus l'icône rouge et le nom « Claude 2 ». Le raccourci du menu Démarrer porte le même identifiant, et Windows les traite enfin comme deux applications différentes. Le gardien s'arrête tout seul quand tu fermes Claude 2.

## Organisation du code

```
src/
  Common.cs      réglages, recherche de Claude, raccourcis, identifiant des fenêtres
  Ui.cs          l'interface, entièrement dessinée à la main (GDI+) avec ses animations
  Launcher.cs    Claude2.exe : lance Claude 2, garde son icône séparée, gère la désinstallation
  Installer.cs   Claude2-Setup.exe : l'installateur
  app.manifest   sans droits admin, net sur les écrans haute résolution
assets/          le logo rouge (.ico et .png)
tools/           le petit outil qui recolore le logo de Claude en rouge
docs/            les captures d'écran de ce README
build.ps1        le script de compilation
```

`Claude2.exe` accepte aussi deux options : `--watch` garde séparée une fenêtre Claude 2 déjà ouverte, sans en ouvrir de nouvelle, et `--uninstall` désinstalle Claude 2.
