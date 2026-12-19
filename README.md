# JUNGLE QUEST — 3D Jungle Adventure (Unity URP Android)

Complete Unity URP Android project featuring **Aarav**, a custom articulated 3D jungle explorer across **four playable zones** (*Jungle Entrance*, *Deep Forest*, *River Crossing*, *Ancient Temple*), mobile multi-touch controls, 8-state character animations, original procedural 3D meshes/textures/UI icons/audio, object pooling, save/load persistence, and one-click Android build automation.

## Quick Start (First Open in Unity)

1. Install **Unity Hub** and **Unity 2022.3 LTS** (`2022.3.50f1` recommended) with the **Android Build Support** module (Android SDK, NDK, and OpenJDK).
2. In Unity Hub, click **Add -> Add project from disk** and select `d:\jungle`.
3. Wait for Unity to import packages (`URP 14.0.11`, `uGUI`), textures, `.obj` meshes, and audio (the included `AndroidTextureOptimizer` automatically configures ASTC compression, normal maps, UI sprites, mesh compression, and audio compression on import).
4. In the Unity top menu bar, click:
   **`Jungle Quest -> Build Complete Game (All Assets & 5 Scenes)`**
5. Press **Play** on `MainMenu.unity`!
   - **Desktop Editor Testing:** `WASD` / Arrow keys to move, **Right-Mouse Drag** to rotate camera, `Space` to Jump, `Shift` to Run, `C` to Crouch, `E` to Interact/Climb.
   - **Android Touch Testing:** Left virtual joystick to move, drag right side of screen to rotate camera, tap `JUMP`, `RUN`, `DUCK`, and context-sensitive `ACT`/`CLIMB` buttons.

See [Docs/UNITY_SETUP_GUIDE.md](Docs/UNITY_SETUP_GUIDE.md) for Inspector configuration details, Occlusion Culling & Lightmap baking, and Android APK/AAB build instructions.

## Project Structure

- `Packages/manifest.json` — Unity Registry dependencies (`com.unity.render-pipelines.universal`, `com.unity.ugui`, etc.)
- `ProjectSettings/` — Engine version, custom tags & layers (`TagManager.asset`), time & build settings
- `Assets/Scripts/Core/` — `GameConstants`, `GameEvents`, `ZoneData`, `SaveSystem`, `LevelManager`, `AudioManager`, `PerformanceManager`
- `Assets/Scripts/Player/` — `PlayerController`, `AnimationController`, `HealthManager`
- `Assets/Scripts/Camera/` — `CameraController`, `MainMenuCameraOrbit`
- `Assets/Scripts/Input/` — `MobileInputController`, `VirtualJoystick`, `TouchLookArea`, `HoldButton`
- `Assets/Scripts/Gameplay/` — `TreasureManager`, `MissionManager`, `Collectible`, `Interactable`, `Checkpoint`, `ClimbableSurface`, `Hazard`, `MovingPlatform`, `ZoneExitGate`
- `Assets/Scripts/Environment/` — `WaterAnimator`, `TorchFlicker`, `AmbientParticleRig`
- `Assets/Scripts/Optimization/` — `ObjectPool`, `PoolManager`, `DistanceCuller`
- `Assets/Scripts/UI/` — `UIManager`, `LevelSelectCard`
- `Assets/Scripts/Editor/` — `AndroidTextureOptimizer`, `JungleQuestAssetGenerator`, `JungleQuestSceneBuilder`, `JungleQuestAndroidBuilder`
- `Assets/Characters/Parts/` — 13 pivot-centered articulated `.obj` meshes for **Aarav** + `Aarav_RigManifest.txt`
- `Assets/Environment/` — LOD0/1/2 tropical trees, foliage, boulders, logs, rope bridge, driftwood raft, ancient temple kit, props
- `Assets/Textures/` — 41 seamless PBR Albedo/Normal maps & 4 zone sky gradients
- `Assets/UI/Icons/` — 26 anti-aliased RGBA UI & touch control icons
- `Assets/Audio/` — 3 looping ambient tracks & 18 gameplay/UI SFX `.wav` files
- `Assets/Shaders/` — `JungleWater.shader` & `JungleFoliageWind.shader` (URP HLSL, SRP Batcher & GPU Instancing ready)
