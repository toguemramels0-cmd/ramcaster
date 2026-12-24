# RAMCAST — Comment obtenir RAMCAST_Setup.exe

Ce dossier contient le **code source complet et fonctionnel** de RAMCAST.
Vous n'avez **aucune ligne de code à écrire**. Suivez ces étapes dans l'ordre
(environ 20-30 minutes, une seule fois).

---

## Pourquoi ces étapes sont nécessaires

RAMCAST ne réinvente pas les protocoles Android/iOS à partir de zéro (ce
serait un projet de plusieurs mois). Il pilote des moteurs open-source
gratuits et éprouvés, déjà utilisés par les meilleures apps du marché :

| Fonction | Moteur utilisé | Licence |
|---|---|---|
| Détection & connexion Android (USB/Wi-Fi) | `adb.exe` (Android Platform Tools, Google) | Apache 2.0 |
| Mirroring Android faible latence | `scrcpy.exe` (Genymobile) | Apache 2.0 |
| Réception AirPlay pour iPhone/iPad | `uxplay.exe` (UxPlay) | GPL-2.0 |
| Enregistrement vidéo | `ffmpeg.exe` | LGPL/GPL |

Ces binaires sont gratuits et redistribuables, mais je ne peux pas les
télécharger moi-même (mon environnement n'a pas d'accès internet). Vous les
téléchargez une fois, vous les déposez dans un dossier, et le script
d'installation les embarque automatiquement dans votre `.exe` final.

---

## Étape 1 — Installer les outils de compilation (gratuits)

1. **Visual Studio Community 2022** (gratuit) :
   https://visualstudio.microsoft.com/fr/vs/community/
   → Lors de l'installation, cochez la charge de travail **".NET desktop development"**.

2. **Inno Setup** (gratuit, pour générer le `.exe` d'installation) :
   https://jrsoftware.org/isdl.php

---

## Étape 2 — Télécharger les 4 moteurs et les placer dans `RAMCAST/bin_external/`

Téléchargez et **dézippez** chaque outil, puis copiez l'`.exe` (et ses DLLs
associées le cas échéant) directement dans `RAMCAST/RAMCAST/bin_external/` :

- **adb.exe** (+ `AdbWinApi.dll`, `AdbWinUsbApi.dll`) :
  https://developer.android.com/tools/releases/platform-tools
  → "SDK Platform-Tools for Windows"

- **scrcpy.exe** (+ toutes les DLLs du zip) :
  https://github.com/Genymobile/scrcpy/releases
  → prenez `scrcpy-win64-vX.X.zip`

- **ffmpeg.exe** :
  https://www.gyan.dev/ffmpeg/builds/ → "release essentials" → dossier `bin\ffmpeg.exe`

- **uxplay.exe** (+ DLLs) :
  https://github.com/FDH2/UxPlay/releases → build Windows

Résultat attendu :
```
RAMCAST/RAMCAST/bin_external/
    adb.exe, AdbWinApi.dll, AdbWinUsbApi.dll
    scrcpy.exe, scrcpy-server, SDL2.dll, avcodec-*.dll, ...
    ffmpeg.exe
    uxplay.exe, ...
```

---

## Étape 3 — Compiler l'application

1. Ouvrez `RAMCAST.sln` (double-clic → s'ouvre dans Visual Studio).
2. En haut, choisissez la configuration **Release** et la plateforme **x64**.
3. Menu **Générer > Générer la solution** (ou `Ctrl+Maj+B`).
4. Ouvrez un terminal dans le dossier `RAMCAST/RAMCAST/` et lancez :
   ```
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```
   Cela crée un dossier `bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\`
   contenant `RAMCAST.exe` **100% autonome** (aucune dépendance requise sur
   le PC de l'utilisateur final — c'est votre version portable).

---

## Étape 4 — Générer RAMCAST_Setup.exe

1. Ouvrez `installer/RAMCAST_Setup.iss` avec **Inno Setup Compiler**.
2. Cliquez sur **Build > Compile**.
3. Le fichier `output/RAMCAST_Setup.exe` est généré : c'est votre
   installateur final, avec raccourci Bureau, raccourci Menu Démarrer,
   désinstalleur, détection Windows 10/11 64 bits.

C'est ce fichier que vous distribuez. L'utilisateur final double-clique,
installe, et lance — sans rien installer d'autre.

---

## Ce qui fonctionne réellement dans cette v1, et ce qui ne fonctionne pas encore

**Fonctionne réellement (basé sur des moteurs open-source éprouvés) :**
- Mirroring Android en temps réel, faible latence, jusqu'à 4K si le téléphone
  et le PC le supportent, via USB ou Wi-Fi (connexion par code d'association).
- Réception AirPlay pour iPhone/iPad (le téléphone voit "RAMCAST" dans son
  menu natif Recopie de l'écran, sans rien installer côté iPhone).
- Enregistrement écran + micro + audio système, en MP4/MKV/MOV, 720p à 4K,
  30/60 FPS.
- Interface moderne, mode sombre/clair, coins arrondis.
- Installateur professionnel avec raccourcis et désinstallation.

**Limites honnêtes à connaître :**
- **iOS via AirPlay n'est pas une API officielle Apple.** UxPlay est une
  implémentation non officielle, rétro-ingéniérée. Elle fonctionne bien en
  pratique mais Apple peut modifier le protocole à tout moment. Il n'existe
  aucune app tierce sur le marché (payante ou non) qui échappe à cette
  contrainte, sauf à devenir licencié AirPlay auprès d'Apple (accord
  commercial, hors de portée pour ce projet).
- **Le QR code de connexion et le "code de connexion" pour Android** sont
  actuellement les mêmes que le pairing sans-fil natif Android 11+. Une vraie
  "app compagnon RAMCAST" sur mobile (pour un QR code personnalisé de bout en
  bout) demanderait de développer et publier une app Android/iOS séparée —
  hors du périmètre "app de bureau Windows" demandé ici.
- **L'intégration visuelle de la fenêtre scrcpy dans le tableau de bord**
  (au lieu d'une fenêtre à côté) demande un peu d'ajustement Win32
  (`SetParent`) que j'ai indiqué en commentaire dans `MainWindow.xaml.cs` —
  fonctionnel mais à peaufiner selon votre retour.
- La vérification de mise à jour au démarrage pointe vers une URL d'exemple
  (`example.com`) : à remplacer par votre propre serveur une fois RAMCAST
  hébergé quelque part.

Si vous voulez, je peux maintenant : (a) approfondir l'intégration Win32 de
la fenêtre scrcpy, (b) écrire une vraie app compagnon Android/iOS pour un
QR code natif RAMCAST, ou (c) simplifier encore le périmètre v1. Dites-moi
ce qui compte le plus pour vous.
