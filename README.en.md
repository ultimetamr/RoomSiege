# RoomSiege — Defend Your Room

**简体中文：** [README.md](README.md)

RoomSiege is a mixed-reality tower-defense game for PICO headsets, built with Unity and PICO OpenXR. Turn a real room—or the included virtual living-room sandbox—into a battlefield, deploy holographic defenses, and protect the core through ten enemy waves.

![RoomSiege concept poster, not an in-game screenshot](Docs/Media/RoomSiege-Poster.png)

This branch is the **English-only edition**. The game starts in English and has no in-app language switch.

## Features

- **Your room is the battlefield:** scan room surfaces and place defenses on a 0.4 m grid. Use the virtual sandbox when room scanning is unavailable.
- **Build a four-weapon loadout:** choose four weapons from a roster of 18. The Machine Gun, Frost Wall, Laser, and Trap are the starter weapons; unlock the rest through progression.
- **Tactical tower defense:** place, upgrade, and sell towers; focus targets; combine slows, shield-breaking, area damage, and support effects.
- **Ten-wave campaign:** face five enemy types—Grunt, Runner, Tank, Shielded, and Boss—across Casual, Standard, and Hard difficulties.
- **Local progression:** earn rewards, unlock weapons and 54 skins, use 12 types of consumable supplies, browse the codex, and review local records.
- **Spatial interaction:** pinch with hand tracking or use controller Grip to grab 3D weapons and supplies. Point to a blue grid cell and release to place; reposition or rotate towers during preparation.
- **Comfort features:** an introductory tutorial, wave and entrance cues, spatial audio, music controls, and in-game feedback. No account or network login is required; progress is stored locally.

## Current build

- App version: `0.1.1` (Android version code `2`), MR preview.
- Android application ID: `com.roomsiege.mr`.
- Unity: `6000.6.11f1`.
- PICO Unity Integration SDK: `6.1.1`; OpenXR: `1.18.0`.
- Android target: ARM64, IL2CPP, OpenGLES3; minimum API level 29.

The preview still needs hands-on headset review for hand-tracking accuracy, comfort, and performance. Editor and emulator checks do not replace testing in a real room.

## Requirements

- Windows and Unity `6000.6.11f1`, with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
- PICO Unity Integration SDK `6.1.1`, obtained from PICO's official developer channel. Review and accept its license before use.

The repository does not include the PICO SDK package or its restricted binaries. Install the SDK locally before opening the project in Unity.

## Set up the project

1. Clone this branch:

   ```powershell
   git clone --branch english-only https://github.com/ultimetamr/RoomSiege.git
   cd RoomSiege
   ```

2. Install PICO Unity Integration SDK `6.1.1` and note the path to its `XR` directory.
3. Before the first Unity import, run the dependency setup script. Replace the paths with your local SDK and Unity locations:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Tools\Setup-Dependencies.ps1 `
     -SdkPath "D:\PICO-Unity-SDK-6.1.1\XR" `
     -UnityEditorPath "D:\Unity\6000.6.11f1\Editor"
   ```

   The script does not download the SDK. It copies the SDK into the ignored local package folder, applies the project's compatibility adjustments to that copy, restores the spatial-audio library alias, and copies the Composition Layers package from the installed Unity editor.

4. Add the repository root in Unity Hub and open it with Unity `6000.6.11f1`.
5. Open `Assets/Scenes/RoomSiege_Start.unity` and wait for package import to finish before entering Play Mode or building.
6. On a headset, grant spatial permissions and complete system room scanning when prompted. Those system prompts require user confirmation.

For more setup and troubleshooting notes, see the [build guide](Docs/BUILDING.md) (currently in Chinese).

## Build an APK

In Unity, run **RoomSiege → Build Spatial Polish APK**. The release build is written to:

```text
Builds/RoomSiege-0.1.1.apk
```

The build entry checks the release configuration, disables development debugging, and applies the project icon. Build outputs, logs, save data, and signing materials are local files and are not committed.

## Project layout

```text
Assets/
  Data/          Balance configuration, weapon definitions, difficulty rules
  Scan/          Room capture, grid generation, entrances, sandbox
  Towers/        Tower interaction, placement, upgrades, combat, visuals
  Enemies/       Enemy behavior, shields, movement, bosses
  Waves/         Wave scheduling and campaign flow
  UI/            World-space panels, tutorial, input feedback
  Audio/         Music, sound effects, spatial audio integration
  Meta/          Shop, skins, supplies, codex, local persistence
  Visuals/       Visual style, branding, English localization
  Diagnostics/   Device reports and diagnostics
  Editor/        Project setup and Android build entry points
Tools/           Asset tools and local dependency setup
Docs/            Build notes, release notes, submission material
```

EditMode tests are located under each module's `Tests/EditMode` folder and `Assets/UI/Tests/EditMode`. Run them with Unity's **Window → General → Test Runner → EditMode**.

## Dependencies and project materials

The repository contains RoomSiege source, scenes, configuration, project-owned models and images, tests, and tools. Unity caches, APKs, logs, save data, signing materials, and PICO SDK source or binaries restricted from redistribution are excluded. Obtain PICO SDK and Unity packages from their respective official channels; see [third-party notices](THIRD_PARTY_NOTICES.md).

Public availability does not change the license terms of third-party packages or project assets. This repository currently has no blanket open-source license. Contact the maintainer before reusing or redistributing code, branding, or assets. RoomSiege is not an official PICO product and is not endorsed by PICO.

## More information

- [Release notes](CHANGELOG.md)
- [Unity 6 compatibility notes](Docs/Unity6Compatibility-2026-11-06.md) (Chinese)
- [Project icon](Docs/Media/RoomSiege-Icon-1024.png)
- [Concept poster](Docs/Media/RoomSiege-Poster.png)
