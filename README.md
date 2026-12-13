# Vodka Session Launcher

Application Windows native WPF / .NET 8 pour organiser une session temporaire entre
utilisateurs de Vodka.

Cette application n’est pas une connexion officielle. Elle crée un réseau Ethernet virtuel
OpenVPN TAP temporaire, organise les joueurs avec un code, puis lance Vodka et le lanceur
existent. Elle ne modifie aucun fichier du jeu, ne contourne aucune protection et ne récupère
aucun compte Steam/Rockstar.

## Compatibilité

Le fonctionnement dépend de la version du jeu, de Vodka, des mods installés et du lanceur
existant. Les chemins sont sélectionnés localement. Aucun chemin personnel n’est contenu dans
le dépôt.

## Structure

```text
VodkaSessionLauncher/       Application WPF native
VodkaSessionLauncher.Core/  Configuration, réseau, journal et lancement
VodkaSessionRelay/          Relais WebSocket + émission des certificats OpenVPN
VodkaSessionLauncher.Tests/ Tests xUnit
scripts/                    Publication, installation et désinstallation
```

## Prérequis

- Windows 10/11 x64
- SDK .NET 8
- OpenVPN 2.7 avec pilote TAP Windows

## Installation des dépendances

```powershell
cd <chemin-du-projet>
dotnet restore VodkaSessionLauncher.sln
```

## Développement

```powershell
dotnet run --project VodkaSessionLauncher\VodkaSessionLauncher.csproj
```

## Tests

```powershell
dotnet test VodkaSessionLauncher.sln
```

## Publication native

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1
```

Les fichiers publiés sont placés dans `publish\win-x64`.

## Installation sans droits administrateur

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
```

Le script publie l’application, copie les fichiers dans `%LOCALAPPDATA%\Programs`, crée un
raccourci bureau et un raccourci dans le menu Démarrer.

## Désinstallation

Depuis les paramètres de l’application, cliquez sur **Désinstaller**, ou lancez :

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

## Relais

L’application utilise un relais WebSocket. Pour un usage local :

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\start-relay.ps1
```

Le relais écoute sur `ws://localhost:8787` par défaut. Pour plusieurs appareils, déployez le
projet `VodkaSessionRelay` derrière un serveur HTTPS/WSS que vous contrôlez.

Dans les paramètres de l’application, renseignez l’URL WebSocket complète. Aucun mot de passe
ou secret n’est contenu dans le dépôt.

## Réseau LAN virtuel OpenVPN TAP

Le réseau virtuel utilise OpenVPN TAP pour fournir une diffusion Ethernet locale entre les
joueurs. Cela ressemble à Radmin VPN : les machines apparaissent sur le même réseau virtuel
pour les jeux qui utilisent la découverte LAN.

Installez OpenVPN sur Windows :

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install-openvpn-client.ps1
```

Le script utilise le paquet officiel OpenVPN de Winget et demande une élévation pour installer
le pilote TAP Windows.

Configurez ensuite `openvpn.exe` dans les paramètres de l’application.

### Serveur Linux

Sur un serveur Linux accessible depuis Internet, définissez le nom DNS ou l’adresse publique
du serveur, puis lancez :

```bash
sudo OPENVPN_REMOTE=votre-domaine.example bash scripts/setup-openvpn-server.sh /chemin/du/depot
```

Le script installe OpenVPN, Easy-RSA, le relais ASP.NET et configure :

- OpenVPN TAP sur le port UDP 1194 ;
- réseau virtuel `10.8.0.0/24` ;
- diffusion entre clients ;
- émission temporaire de certificats ;
- répertoire `ccd` pour attribuer une adresse virtuelle ;
- relais WebSocket HTTP/WSS sur le port 8787.

Vous devez ouvrir les ports 1194/udp et 8787/tcp sur le pare-feu du serveur.

## Utilisation

1. Ouvrez les paramètres.
2. Sélectionnez `Vodka.exe`.
3. Sélectionnez le dossier du jeu.
4. Sélectionnez le dossier contenant `play.cmd`, `bin\launch.ps1` et `game-dir.txt`.
5. Renseignez votre nom.
6. Configurez l’URL du relais.
7. Sélectionnez `openvpn.exe`.
8. Créez une session ou saisissez un code.
9. Attendez que le réseau virtuel soit connecté.
10. Lancez Vodka puis le jeu depuis la session.

Si aucun chemin de jeu n’est renseigné, l’application lit la première ligne de `game-dir.txt`.

## Mise à jour

Renseignez l’URL GitHub API d’une release dans les paramètres, par exemple :

```text
https://api.github.com/repos/<organisation>/<depot>/releases/latest
```

Remplacez `<organisation>/<depot>` après la publication du dépôt. Aucun dépôt n’est deviné.

## Journal

Le journal est enregistré dans le dossier utilisateur de l’application. Les adresses IP, mots de
passe, tokens et secrets sont masqués. Utilisez les boutons Exporter et Effacer.

## Limites techniques

- Le relais doit être disponible pour organiser la session.
- OpenVPN TAP nécessite une élévation administrateur pour installer le pilote et démarrer le tunnel.
- Le serveur OpenVPN doit être déployé et accessible depuis Internet.
- La découverte LAN dépend du jeu, de la façon dont il choisit son interface réseau et des mods.
- Un jeu qui utilise uniquement un serveur officiel ou une connexion Steam/Rockstar ne sera pas
  rendu multijoueur par ce réseau virtuel.
- Le NAT, le pare-feu et la disponibilité du relais peuvent affecter la connexion.
- Une session temporaire n’est pas une authentification.
- Le relais expire les sessions après 30 minutes.
- Le jeu, Vodka et les mods doivent être compatibles entre eux.
- L’application ne vérifie pas la compatibilité interne des mods.
- L’application ne peut pas garantir le démarrage si Vodka ou le lanceur existant échoue.
- L’application utilise `play.cmd` sans modifier les fichiers du jeu.
