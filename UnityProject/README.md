# MX Bikes Mobile — Unity Android foundation

This folder is the beginning of the **native Unity project**. It replaces the earlier browser-only direction; it is not yet a complete game or APK.

## Create/open the Unity project
1. Install Unity Hub and a current Unity LTS editor with **Android Build Support**, Android SDK & NDK Tools, and OpenJDK.
2. Create a 3D (URP) project. Copy this `UnityProject/Assets` folder into the project root.
3. Install **Input System** from Package Manager (the current touch script uses Unity touch input directly and is compatible with EnhancedTouch migration).
4. Create a motorcycle root with a Rigidbody and collider; add front/rear wheel mount transforms and assign them to `MotorcyclePhysicsController`.
5. Add a Canvas in Landscape orientation and wire throttle, independent front/rear brake, clutch and floating stick RectTransforms to `ErgonomicTouchInput`.
6. In a driver component, pass input values to `MotorcyclePhysicsController.SetInput(gas, frontBrake, rearBrake, steer, lean, pitch, clutch)`.

## Android Player Settings
- Platform: Android; Architecture: ARM64.
- Scripting Backend: IL2CPP.
- Orientation: Landscape Left (or Auto Rotation restricted to both landscape orientations).
- Graphics APIs: try Vulkan first with OpenGLES3 fallback; test both on target devices.
- Texture compression: ASTC where supported; provide ETC2 fallback textures if device coverage requires it.
- URP: start with 1 main directional light, baked lighting where practical, shadows tuned for mid-range devices, render scale and MSAA configurable.
- Set target API to the installed SDK supported by the Unity editor and Google Play requirements.
- Use Unity's Android frame pacing / optimized frame pacing option where available. Do not promise 120 FPS; device refresh rate, thermal limits and GPU load determine achievable frame rate.

## Included scripts
- `MotorcyclePhysicsController.cs`: raycast spring/damper wheel contact, dirt/asphalt grip selection by PhysicMaterial name, rear drive, independent front/rear braking, steering/lean and rider weight transfer.
- `ErgonomicTouchInput.cs`: simultaneous touch zones, vertical analog controls, floating stick, haptic feedback, gyro steering option and local JSON HUD layout persistence.\n- `RaceProgressionManager.cs`: ordered checkpoint gates, lap counting, countdown, timer, finish state and HUD text binding. Add one `RaceGate` to each track checkpoint and set its ordered index.\n- `GarageProfile.cs`: versioned local save data for selected bike, per-bike setup, paint/graphics selections and credits.

## Important prototype limitations
These are **starter systems**, not validated production physics. Suspension, tire-force curves, braking distribution, center-of-mass shifts, crash ragdoll, IK, terrain deformation, multiplayer and audio require iterative tuning and tests with real models and devices. The controller expects a suitable bike rig and wheel mount transforms. A visually convincing bike/rider/track requires authored or properly licensed 3D assets; code alone cannot create AAA art.

## Build APK
In Unity: File → Build Profiles (or Build Settings in older versions) → Android → Switch Platform → Build. Select ARM64 / IL2CPP and produce an APK for sideload testing. This repository update does not itself compile an APK; a Unity editor/build machine is required.
