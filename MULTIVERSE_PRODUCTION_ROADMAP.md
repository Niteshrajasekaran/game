# Multiverse — Production Roadmap

This roadmap separates the current prototype foundation from the work required for a shippable, professional-quality game. Do not treat a completed checklist item as verified until it has been tested in Unity and on target devices.

## Current engineering foundation

- [x] Keep the original prototype and its existing feature work in Git history.
- [x] Add a scene validator under **Tools → Multiverse → Validate Current Scene**.
- [x] Add modular runtime combatants with health and simple melee pursuit.
- [x] Add versioned local offline save data with periodic, pause and quit saves.
- [x] Keep missing networking configuration visible instead of pretending Host/Join succeeded.
- [ ] Run the scene validator and resolve every error in Unity Editor.
- [ ] Run a clean Unity compilation and Play Mode regression pass.

## Production milestones

### 1. Core gameplay architecture
- Split the all-in-one controller into focused player, input, camera, progression, inventory, dialogue, combat and UI systems.
- Add ScriptableObject definitions for powers, weapons, attacks, enemies, loot and universe settings.
- Add event-driven damage, status effects, cooldowns, hit reactions and combat feedback.
- Add automated Edit Mode and Play Mode tests for progression, damage, save/load and unlock rules.

### 2. Art, animation and presentation
- Replace generated capsule stand-ins with licensed rigged character assets.
- Create animator state machines for locomotion, jump, flight, melee, ranged attacks, hit and defeat.
- Create a coherent URP lighting, post-processing, material and VFX style guide.
- Build a polished title screen, character creator, HUD, inventory, map, pause and settings menus.
- Add original sound design, music, spatial audio and accessibility options.

### 3. World and content
- Build one complete, optimised Earth-region vertical slice before expanding to the other universes.
- Add authored terrain, landmarks, interiors, quests, NPC schedules, enemy encounters and boss arenas.
- Add navigation data, streaming boundaries, LODs, occlusion and performance budgets.
- Make universe travel, progression and quest completion data-driven rather than hard-coded.

### 4. Multiplayer and services
- Configure NetworkManager, player prefabs, Unity Transport and ownership correctly.
- Use server-authoritative damage, inventory, rewards, progression and spawn rules.
- Add authentication, Relay/matchmaking, reconnect handling, moderation and abuse protection.
- Replace the placeholder room-code and voice-callout UI with real service integrations.
- Test latency, disconnects, host migration expectations and concurrent clients.

### 5. Save, release and quality
- Add account-backed cloud saves, backup/restore and save migration tests.
- Add analytics and crash reporting with privacy-conscious configuration.
- Establish Windows, Android and Web performance budgets and input/accessibility checks.
- Run automated tests, device tests, security review, content review and release-candidate sign-off.
- Create store assets, install flows, patching and a rollback plan.

## Release gates

A milestone is not production-ready until:
1. Unity compiles with zero errors and no unexplained warnings.
2. Automated tests pass and manual regression steps are recorded.
3. Target-platform builds install, launch, save and resume successfully.
4. Performance is measured on minimum-spec target hardware.
5. All third-party assets, packages, fonts, audio and code have documented licences.

## Current limitations

The new combatants are intentionally lightweight prototype actors; they are not full navigation, animation or boss-AI systems. Local saves are not cloud saves. Multiplayer remains unconfigured until a NetworkManager, transport, player prefab and service setup are added. No Unity build or device test has been run by this automation.
