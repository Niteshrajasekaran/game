# Multiverse Unity Game — Development Guide

## Project baseline

- Unity Editor: **6000.7.1f1**
- Render pipeline: Universal Render Pipeline
- Networking package: Netcode for GameObjects
- Main gameplay controller: `Assets/MultiverseAllInOneGame.cs`
- Main scene: `Assets/Scenes/SampleScene.unity`

## What is currently implemented in the prototype

- Character selection state, opening dialogue, snake-awakening flow and power selection.
- Third-person movement, jumping, camera orbit and zoom, and flight.
- Eighteen power types, charged attacks, a ten-slot attack bar, weapons, instruments, XP, levels and stat points.
- Modular runtime enemy/boss combatants with health, pursuit behaviour, damage and defeat rewards; alien NPCs remain non-hostile until combat is initiated.
- Versioned local offline campaign saves for level, XP, stats, currency, powers, weapons, attacks, universe and checkpoint progress. Saves periodically and when the app pauses or quits.
- Universe index and skybox switching hooks.
- Basic chat log and voice-callout audio-clip hook.
- Runtime stand-ins for the player, awakening snake, charge aura and projectiles when scene references are not assigned.
- Mobile touch controls for forward, backward, left, right, jump, attack, flight, talk and warp.

## Important limitations to finish

This repository is a playable prototype foundation, not a finished production game.

1. **Character art and animation:** runtime capsule characters are placeholders. Import rigged boy/girl models, create an Animator Controller, and assign idle, walk, run, jump, fly, attack and hit animations.
2. **World art:** the sample scene still needs a designed terrain, environment props, buildings, lighting, skyboxes and collision/navigation setup. The current skybox array is a hook, not fifty authored worlds.
3. **Multiplayer:** the scene currently has no NetworkManager. Host/Join now reports this instead of silently pretending to connect. A NetworkManager, Unity Transport, registered player prefab and connection configuration are required. The current room code is only displayed in chat; it is not a matchmaking or Relay join code.
4. **Voice:** the current voice feature plays an assigned AudioClip and writes a chat-log line. It is not live microphone voice chat.
5. **Combat:** runtime combatants now have health and simple pursuit behaviour, but still need authored animation/hit reactions, ranged attacks, boss phases, navigation/obstacle avoidance, tuning and server-authoritative network replication.
6. **Persistence:** offline progress uses a versioned local `PlayerPrefs` JSON save. Production needs cloud/profile storage, account binding, backup/restore, encryption where appropriate, and tested schema migrations.
7. **Build validation:** Windows, Android and Web builds must be compiled and tested in Unity Editor on a machine with the corresponding modules installed. No build has been run from this repository automation. No build has been run from this repository automation.

## First setup in Unity

1. Open the repository folder in Unity Hub using Unity **6000.7.1f1**.
2. Wait for package import and script compilation to finish.
3. Open `Assets/Scenes/SampleScene.unity`.
4. In the top menu, choose **Tools → Multiverse → Validate Current Scene**.
5. Check the Console. The validator is read-only; it does not alter scene content.
6. Press Play and test the offline opening flow: choose a character, continue the dialogue, walk to the generated snake, and select a power.
7. Test movement and combat before attempting a build.

## Input compatibility

The existing controller uses the legacy `UnityEngine.Input` API. The project input setting has been changed to **Both** so these controls continue to work while the Input System package remains installed.

## Multiplayer deployment note

For a local LAN test, configure Unity Transport with the host computer's LAN address and a shared port. For internet play across different networks, integrate Unity Gaming Services Authentication and Relay (or another hosted networking service), then replace the placeholder room-code flow with real allocation/join-code handling. Never put service secrets in this repository.

## Build targets

Use File → Build Profiles in Unity Editor. Configure and test Windows first, then Android (including SDK/NDK/JDK modules), and finally Web where supported by the selected package versions and project features. A successful script edit or GitHub commit is not proof that a player build compiles.
