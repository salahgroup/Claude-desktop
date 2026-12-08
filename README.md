# Claude Instances

J'avais plusieurs comptes Claude, un perso et un pour le boulot, et j'en avais marre de me déconnecter et de me reconnecter toute la journée. Au début j'ai fait Claude 2, une deuxième application Claude sur le même PC. Puis il m'en a fallu une troisième, alors j'en ai fait un petit gestionnaire : tu crées autant d'instances que tu veux (Claude 2, 3, 4…), chacune avec son compte, sa couleur et son icône.

![Gestionnaire](docs/1-gestionnaire.png)

> Projet perso, sans aucun lien avec Anthropic. Il ne contient rien de l'application Claude : il lance celle que tu as déjà installée.

## Ce que ça fait

- **Autant de comptes que tu veux.** Chaque instance est une vraie application Claude à part, connectée à son propre compte.
- **Une couleur et une icône par instance.** Choisis une des dix couleurs, la tienne, ou une image perso (PNG, JPG ou ICO). Le logo est teinté automatiquement.
- **Installée comme une vraie appli.** Chaque instance a son raccourci dans le menu Démarrer (et sur le Bureau si tu veux), et son entrée dans **Paramètres > Applications**.
- **Rien ne se mélange.** Conversations, cache et réglages sont rangés à part, dans `%APPDATA%\Claude-Compte2`, `Claude-Compte3`, etc.
- **Des boutons séparés dans la barre des tâches.** Chaque instance a le sien, avec sa couleur, et tu peux l'épingler. Si tu changes la couleur pendant qu'elle est ouverte, l'icône change tout de suite.
- **Toujours à jour.** Les instances utilisent ton application Claude, donc elles profitent de ses mises à jour sans que tu aies rien à faire.

| Nouvelle instance | Prête |
|---|---|
| ![](docs/2-nouvelle-instance.png) | ![](docs/3-instance-prete.png) |

## L'installer

1. Récupère `Claude2-Setup.exe` dans les [Releases](https://github.com/salahgroup/Claude-desktop/releases), ou compile le projet (voir plus bas).
2. Lance-le. Pas besoin des droits administrateur. Il crée tout de suite une première instance, **Claude 2**, en rouge.
3. Ouvre **Claude Instances** depuis le menu Démarrer pour en créer d'autres.

![Installateur](docs/6-installateur.png)

Si tu avais déjà Claude 2, la mise à jour le garde tel quel, avec son compte. Même l'icône épinglée dans la barre des tâches continue de marcher.

Il te faut Windows 10 ou 11 et l'application Claude, installée depuis [claude.ai](https://claude.ai/download) ou le Microsoft Store. Les deux fonctionnent.

## Gérer les instances

- **Ouvrir** : clique sur une carte. Si l'instance est déjà ouverte, sa fenêtre revient devant.
- **Personnaliser** : l'engrenage sur la carte. Nom, couleur, icône, raccourci sur le Bureau. L'aperçu à gauche montre le résultat, jusque dans la barre des tâches.
- **Supprimer** : depuis la page Personnaliser, ou depuis **Paramètres > Applications**. Les données sont gardées, sauf si tu demandes à les effacer. Si tu recrées plus tard une instance avec le même numéro, tu retrouves ton compte.

| Personnaliser | Supprimer |
|---|---|
| ![](docs/4-personnaliser.png) | ![](docs/5-suppression.png) |

Pour tout enlever : **Paramètres > Applications > Claude Instances > Désinstaller**.

## Si ça ne se lance pas

- **« Windows a protégé votre ordinateur »** : l'installateur n'est pas signé numériquement (un certificat coûte cher pour un projet perso), donc SmartScreen se méfie. Clique sur **Informations complémentaires**, puis sur **Exécuter quand même**.
- **Ton antivirus bloque `Claude2.exe`** : ajoute une exception pour `%LOCALAPPDATA%\Programs\Claude2\`.
- **Rien ne s'ouvre ou une erreur s'affiche** : ouvre le journal `%TEMP%\Claude2.log` et colle son contenu dans une issue. Il indique quelle version de Claude a été trouvée et comment elle a été lancée.

## Le compiler

Tu n'as rien à installer : le compilateur C# fourni avec Windows suffit.

```powershell
.\build.ps1
```

Les deux exécutables arrivent dans `dist\` : `Claude2-Setup.exe` (l'installateur) et `Claude2.exe` (le gestionnaire et le lanceur, déjà inclus dans l'installateur).

`.\build.ps1 -Icon` refait aussi le logo rouge à partir de celui de ton application Claude.

## Comment ça marche

L'application Claude est construite avec Electron, qui accepte l'option `--user-data-dir` pour ranger ses données ailleurs. Chaque instance lance donc le même `Claude.exe` avec son propre dossier, et tu as autant de sessions indépendantes que d'instances.

Il restait la barre des tâches. Windows regroupe les fenêtres d'une même application sous un seul bouton, donc sans rien faire toutes les instances se retrouvaient empilées au même endroit. Pour les séparer, `Claude2.exe` reste discrètement en arrière-plan tant qu'une instance est ouverte. Il donne à ses fenêtres un identifiant d'application à elle (`Claude.Compte3` par exemple), son icône et son nom. Le raccourci du menu Démarrer porte le même identifiant, et Windows les traite enfin comme des applications différentes. Ce gardien s'arrête tout seul quand tu fermes l'instance.

Les icônes sont fabriquées sur place : le logo est recoloré pixel par pixel dans la teinte choisie, puis enregistré en `.ico` multi-tailles dans le dossier de l'instance.

## Organisation du code

```
src/
  Common.cs      réglages, instances, recherche de Claude, raccourcis, identifiant des fenêtres
  Icons.cs       teinte du logo, import d'images et fabrication des .ico
  Ui.cs          l'interface, entièrement dessinée à la main (GDI+) avec ses animations
  Manager.cs     le gestionnaire : liste, création, personnalisation, suppression
  Launcher.cs    Claude2.exe : lance une instance et garde son bouton séparé
  Installer.cs   Claude2-Setup.exe : l'installateur
  app.manifest   sans droits admin, net sur les écrans haute résolution
assets/          le logo rouge (.ico et .png)
tools/           le petit outil qui recolore le logo de Claude en rouge
docs/            les captures d'écran de ce README
build.ps1        le script de compilation
```

Options de `Claude2.exe` : sans rien, il ouvre le gestionnaire. `--instance 3` ouvre l'instance 3, `--watch 3` garde séparée une instance 3 déjà ouverte, `--remove 3` propose de la supprimer, et `--uninstall` désinstalle tout.
