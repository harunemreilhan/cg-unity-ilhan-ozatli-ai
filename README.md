# Apex GT — Interactive 3D Car Showroom (AI Edition)

**Course:** Computer Graphics · Winter Semester 2026/27 · International Balkan University  
**Lecturer:** Asst. Amra Abazi  
**Team Members:**
- **Harun Emre Ilhan** (Student ID: `1008182`)
- **Muhammet Cagri Ozatli** (Student ID: `1006792`)

> **Experiment Note (AI Comparison Project):** Alongside our manually built course project (`cg-unity-ilhan-ozatli`), this repository (`cg-unity-ilhan-ozatli-ai`) was produced autonomously end-to-end by an AI agent (Antigravity / Gemini) from the exact same M1 proposal and course rubric so we can demonstrate and compare human-built vs. AI-built computer graphics workflows during our presentation.

---

## Live Links & Deliverables

- **Live Playable WebGL Version (GitHub Pages):** [https://harunemreilhan.github.io/cg-unity-ilhan-ozatli-ai/](https://harunemreilhan.github.io/cg-unity-ilhan-ozatli-ai/)
- **GitHub Release (`v1.0` Desktop Build):** [https://github.com/harunemreilhan/cg-unity-ilhan-ozatli-ai/releases/tag/v1.0](https://github.com/harunemreilhan/cg-unity-ilhan-ozatli-ai/releases/tag/v1.0)
- **Presentation Slides (10 Slides):** [docs/Presentation_Slides.md](docs/Presentation_Slides.md)
- **Demo Video:** Recorded & linked via course presentation / unlisted link (see `docs/Media/showroom_demo.gif` preview below)

---

## Project Description

**Apex GT — Interactive 3D Car Showroom (AI Edition)** is a real-time interactive 3D automotive gallery built in **Unity 6 LTS (`6000.6.6f1`)** with the **Universal Render Pipeline (URP)** and deployed to **WebGL** via GitHub Pages. At the center of the luxury dark-marble showroom sits a custom-modeled, UV-unwrapped sports car (`ApexGT_SportsCar`) displayed on a rotating illuminated turntable inside a multi-level transform hierarchy (`TurntableRoot → CarRoot → WheelHub → Wheel`).

Visitors can explore the gallery in Free Walk mode using Unity's New Input System, switch to a smooth **De Casteljau Bézier** cinematic camera rail tour (supporting both `Quaternion.LookRotation` and a manual dot/cross-product Look-At basis), or toggle an **Orthographic technical blueprint view**. Using camera `Physics.Raycast` interaction, visitors can click directly on the car doors to swing them open with `Quaternion.Slerp`, toggle emissive headlights and real-time spotlights, cycle paint finishes on a hand-written HLSL **Lambert + Blinn-Phong + Fresnel** car paint shader (with live **Per-Pixel / Gouraud / Flat** shading mode comparison), or activate a custom HLSL **Hologram & 3D Noise Dissolve** visualization mode. The showroom is brought to life with a rigged showroom guide character driven by an Animator `Idle → Walk → Run` Blend Tree, automatic sliding glass entrance doors with non-linear keyframe animations and physics trigger zones, interactive Rigidbody physics orbs with collision audio and spark particles, a live Render Texture security camera monitor, GPU vertex-displaced silk banners, and ambient showroom audio.

---

## Screenshots & Animated Preview

### Live Turntable & Showroom Preview (GIF)
![Showroom Animated Preview](docs/Media/showroom_demo.gif)

### 1. Hero 3/4 Perspective Showcase (Custom HLSL Lambert + Blinn-Phong + Fresnel Paint & PBR Marble Floor)
![Hero Showcase](docs/Media/screenshot_1_hero.png)

### 2. Custom HLSL Hologram + 3D Noise Dissolve Shader & Open Supercar Doors
![Hologram and Open Doors](docs/Media/screenshot_2_hologram_doors.png)

### 3. Runtime Orthographic Technical Blueprint View (Sapphire Blue Finish)
![Orthographic Blueprint View](docs/Media/screenshot_3_ortho_blueprint.png)

### 4. Wide Architectural Gallery (Procedural Bézier Ceiling Halo, Animated Digital Wall, Vertex-Wave Banners, Rigged Guide & Physics Zone)
![Wide Architectural Gallery](docs/Media/screenshot_4_gallery_wide.png)

---

## Controls

| Input | Action |
|---|---|
| `W` `A` `S` `D` / Arrow Keys | Walk around the showroom |
| `Left Shift` | Sprint |
| `Left-Click Drag` / `Right-Click Drag` | Look around freely (Mac trackpad & WebGL friendly) |
| `Q` / `E` or `Left` / `Right` Arrows | Smooth keyboard camera yaw turning |
| `V` | Toggle Pointer Lock (FPS mouse look without holding button) |
| `Short Left Click` or `Space` | Raycast interact with Doors, Headlights, Paint, Hologram Pedestal, Platform Lift, Turntable, Physics Orbs |
| `1` / `2` / `3` | Switch Camera Mode: Free Walk / Bézier Cinematic Rail / Orthographic Blueprint |
| `O` | Toggle **Perspective ↔ Orthographic** projection at runtime |
| `L` | Toggle **Manual Dot/Cross Look-At** vs `Quaternion.LookRotation` |
| `C` | Cycle custom HLSL Car Paint finish (5 colors) |
| `H` | Toggle custom HLSL **Hologram / Dissolve** mode |
| `G` | Cycle Shading Model (**Per-Pixel Blinn-Phong / Gouraud Per-Vertex / Flat ddx-ddy**) |
| `F` | Toggle emissive headlights & real-time headlight spotlights |
| `R` | Cycle Turntable rotation speed / pause |
| `F1` | Toggle In-App **Graphics Debug Panel** (FPS, Shadows, Post-Processing, Shading, Look-At) |
| `M` | Mute / unmute ambient showroom audio |
| `ESC` / `Tab` | Open / close Start & Pause Menu (Controls, Restart, Quit) |

---

## Topic Mapping Table (All `[M]` Mandatory & `[B]` Bonus Requirements)

### 3.1 Transformations (Lecture 01)
| Type | Requirement | Implementation (Scene / GameObject / Script / Shader) | Explanation |
|---|---|---|---|
| `[M]` | Transform hierarchy (`parent → child → grandchild`) | `CarShowroom.unity` → `TurntableRoot` → `ApexGT_SportsCar/CarRoot` → `WheelHub_FL/FR/RL/RR` → `Wheel_FL/FR/RL/RR` (`TurntableController.cs`) | Turntable rotates in world/parent Y, front `WheelHub`s steer in local Z via `Quaternion.Slerp`, and grandchild `Wheel`s spin around local X while brake calipers remain stationary on the hub. |
| `[M]` | Scripted move, rotate, and scale with `Time.deltaTime` | `TurntableRoot` & `FloatingSpecEmblem` (`Assets/Scripts/Transformations/TurntableController.cs`) | Turntable rotates every frame; `FloatingSpecEmblem` translates vertically (sine hover), rotates continuously, and pulses scale smoothly using `Time.deltaTime`. |
| `[M]` | Quaternion rotations & gimbal-lock explanation | `TurntableController.cs`, `CarShowcaseController.cs`, `ShowroomCameraController.cs`, `ShowroomGuideController.cs` | Uses `Quaternion.Slerp` and `Quaternion.LookRotation` for doors, steering, camera rails, and character turns (see theory section below). |
| `[M]` | Runtime Perspective ↔ Orthographic switch / FOV | `Main Camera` (`Assets/Scripts/Camera/ShowroomCameraController.cs`) | Press `O` or `3` to toggle Perspective ↔ Orthographic projection live; Mouse Scroll adjusts FOV/Ortho size. |
| `[M]` | Model → View → Projection chain explanation | `README.md` (Section *Graphics Pipeline Theory* below) | Detailed walkthrough of object-to-clip-space matrix transformations in our showroom. |
| `[B]` | Custom GPU vertex-displacement shader | `VertexWaveBanner_Left/Right` (`Assets/Shaders/VertexWaveBanner.shader`) | Displaces subdivided banner mesh vertices in the vertex shader on the GPU using pinned wind waves. |
| `[B]` | Manual Look-At camera via vectors (dot/cross) | `ShowroomCameraController.ComputeManualLookAtQuaternion()` (`ShowroomCameraController.cs`) | Builds an orthonormal `(right, up, forward)` basis matrix via `Vector3.Cross` and extracts a rotation without `Quaternion.LookRotation` (toggle with `L` or Debug Panel). |

### 3.2 Modeling (Lecture 02)
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Custom 3D model in Blender (`.blend` + `.fbx`) | `Assets/Models/Car/ApexGT_SportsCar.blend` & `.fbx` | Multi-part lofted GT sports car with subdivision surfacing, interior cabin, aero kit, openable doors, and 4 wheel hubs with clean normals & UV unwrapping. |
| `[M]` | Procedural mesh via Unity Mesh API | `Procedural_BezierCeilingLEDHalo` (`Assets/Scripts/Modeling/ProceduralCeilingTube.cs`) | Generates vertices, smooth normals, UVs, and triangle indices in C# to sweep a curved architectural LED tube along the ceiling Bézier path. |
| `[M]` | Own Bézier / spline implementation (De Casteljau) | `BezierCameraRail` & `Procedural_BezierCeilingLEDHalo` (`Assets/Scripts/Modeling/BezierCurve.cs`) | Pure recursive De Casteljau evaluation (`EvaluateDeCasteljau`) powering both the cinematic camera rail and the procedural ceiling tube. |

### 3.3 Texture Mapping (Lecture 03)
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Clean UV-unwrapped custom Blender model | `ApexGT_SportsCar.blend` / `.fbx` | Smart UV projected with island margins and consistent outward normals across all visible body, glass, aero, and wheel parts. |
| `[M]` | Multi-map PBR materials | `Mat_MarbleFloor.mat`, `Mat_CarbonAero.mat`, `Mat_WallPanel.mat` (`Assets/Textures/PBR_*`) | Each uses Albedo, tangent-space Normal, packed Metallic/Smoothness, and Ambient Occlusion maps in URP/Lit. |
| `[M]` | Deliberate tiling/offset & animated UV effect | `MarbleFloor` (6×6 tiling) & `DigitalWallDisplay` (`Assets/Scripts/Textures/AnimatedUVScroll.cs`) | Floor tiles deliberately scaled 6×6; digital telemetry wall scrolls `_BaseMap` and `_EmissionMap` UVs continuously with `Time.deltaTime`. |
| `[M]` | Procedural texture from code | `ProceduralPerlinPanel` (`Assets/Scripts/Textures/ProceduralTextureGenerator.cs`) | Generates a 256×256 multi-octave `Mathf.PerlinNoise` + geometric tile `Texture2D` at runtime with Trilinear + Anisotropic filtering. |
| `[M]` | Panoramic Skybox + filtering/mipmap notes | `Mat_Skybox.mat` (`Assets/Textures/Skybox_ShowroomPanorama.png`) & README notes below | 2:1 equirectangular twilight studio panorama providing environment lighting & specular reflections. |
| `[B]` | Render Texture live monitor | `SecurityCamera_RT` → `ShowroomSecurityRT.renderTexture` → `MonitorScreen_RenderTexture` | Overhead security camera renders a live feed of the showroom onto the reception desk widescreen monitor. |

### 3.4 Shading (Lecture 04)
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Two custom HLSL shaders | `Assets/Shaders/CarPaint_LambertBlinnPhongFresnel.shader` & `Assets/Shaders/HologramDissolve.shader` | Hand-written URP HLSL shaders for automotive paint and sci-fi hologram/dissolve visualization (plus 3rd bonus `VertexWaveBanner.shader`). |
| `[M]` | Custom lighting model implementation | `EvaluateCarPaintLighting()` in `CarPaint_LambertBlinnPhongFresnel.shader` | Explicitly computes Lambert diffuse (`dot(N, L)`), Blinn-Phong specular (`pow(dot(N, H), shininess)`), and Schlick-style Fresnel clearcoat (`pow(1 - dot(N, V), power)`). |
| `[M]` | Normal mapping | `CarPaint_Normal.png`, `MarbleFloor_Normal.png`, `Carbon_Normal.png`, `WallPanel_Normal.png` | Tangent-space normal maps decoded via TBN matrix in HLSL (`UnpackNormalScale`) and URP/Lit PBR surfaces. |
| `[M]` | Transparent & emissive materials | `Mat_Glass.mat` (car canopy & automatic sliding doors), `Mat_HeadlightOn.mat`, `Mat_Taillight.mat`, `Mat_LED_Cyan/Warm/Crimson.mat` | Transparent tinted automotive/architectural glass and HDR emissive LEDs feeding URP Bloom. |
| `[B]` | In-game Flat / Gouraud / Per-Pixel shading toggle | `_ShadingMode` in `CarPaint_LambertBlinnPhongFresnel.shader` + `G` key / Debug Panel | Live toggle comparing Per-Pixel normal-mapped Blinn-Phong (`0`), Gouraud per-vertex interpolated lighting (`1`), and Flat face normals via `ddx`/`ddy` (`2`). |

### 3.5 Rendering (Lecture 05)
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Three light types + real-time shadows with tuned bias | `DirectionalLight_Key`, `ShowroomSpot_1..4` + `HeadlightSpot_L/R`, `ShowroomPoint_1..4` | Directional, Spot, and Point lights with soft shadows tuned (`shadowBias = 0.04`, `shadowNormalBias = 0.35`) to prevent shadow acne and Peter Panning. |
| `[M]` | Mixed lighting, Light Probes & Reflection Probe | `ShowroomLightProbes` (3D grid) + `ShowroomReflectionProbe` over the car | Mixed point lights + 50-probe `LightProbeGroup` + `ReflectionProbe` capturing showroom reflections on the car and marble floor. |
| `[M]` | Linear color space + Post-Processing (AA, Tonemapping, Bloom, Vignette) | `ProjectSettings`, `ShowroomPostProcessProfile.asset`, `Main Camera` (`UniversalAdditionalCameraData`) | Linear color space, FXAA anti-aliasing, ACES Tonemapping, Bloom, Vignette, and Color Adjustments. |
| `[M]` | Ray casting interaction (`Physics.Raycast`) | `Main Camera` (`Assets/Scripts/Interaction/RaycastInteractor.cs`) | Casts rays from camera/cursor to detect `CarShowroomInteractable` components and trigger doors, headlights, paint, hologram, turntable, lift, and physics impulses. |
| `[M]` | Performance & culling (≥ 30 FPS WebGL) | Occlusion/Frustum culling enabled, static occluder flags, Gzip WebGL build (~15 MB total) | Smooth WebGL performance verified with live FPS counter in Debug Panel. |
| `[B]` | In-app Debug Menu (FPS + Shadows/Post-FX toggles) | `ShowroomUIManager.cs` (`F1` key) | Live FPS/frametime readout + one-click toggles for Real-Time Shadows, Post-Processing Volume, Shading Mode, and Manual Look-At. |

### 3.6 Animation & Simulation (Lecture 06)
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Keyframe animations with non-linear easing curves | `Assets/Animations/GlassDoor_Open.anim`, `GlassDoor_Close.anim`, `RisingPlatform_Lift.anim` | Authored with smooth `EaseInOut` / zero-tangent non-linear curves for automatic sliding glass doors and the rising turntable showcase lift. |
| `[M]` | Rigged character + Animator Blend Tree (`Idle → Walk → Run`) | `ShowroomGuide_Character` (`ShowroomGuide.blend`/`.fbx`, `ShowroomGuide_Controller.controller`, `ShowroomGuideController.cs`) | Custom-rigged humanoid showroom host with 1D Blend Tree on `Speed` smoothly blending Idle, Walk, and Run while patrolling the gallery. |
| `[M]` | Physics simulation (Rigidbodies, Colliders, Trigger/Collision events) | `AutomaticGlassDoors` (`OnTriggerEnter`/`Exit`), `PhysicsProp_Orb_1..4` (`InteractivePhysicsProp.cs` `OnCollisionEnter`) | Walking near entrance triggers glass doors; clicking orbs applies `Rigidbody.AddForce` impulses with gravity, collision audio, glow flash, and spark bursts. |
| `[M]` | Particle Systems | `StageAtmosphericParticles` & `PhysicsImpactSparks` | Continuous drifting illuminated dust motes around the turntable + burst impact sparks on physics collisions. |

### 3.7 Interaction & Application
| Type | Requirement | Implementation | Explanation |
|---|---|---|---|
| `[M]` | Unity New Input System | `ShowroomCameraController.cs`, `RaycastInteractor.cs`, `ShowroomUIManager.cs` | Uses `UnityEngine.InputSystem` (`Keyboard.current`, `Mouse.current`, `InputSystemUIInputModule`). |
| `[M]` | Start/Pause Menu with Controls, Restart & Quit | `ShowroomUIManager.cs` | Full overlay Start/Pause menu (`ESC`/`Tab`) with complete Controls Guide, Enter/Resume, Restart Scene, and Quit buttons. |
| `[M]` | Audio (Ambient music + interaction SFX) | `Assets/Audio/Showroom_AmbientLounge.wav` + 4 SFX `.wav` clips | Looping ambient showroom synth lounge track + door whoosh, UI click, headlight chime, and physics impact SFX. |

---

## Graphics Pipeline Theory (Required README Notes)

### Model → View → Projection (MVP) Chain
Every vertex in our showroom starts in **Object (Model) Space** (e.g., a vertex on `Wheel_FL` relative to its own hub). Multiplying by the **Model Matrix ($M$)** transforms it through the scene hierarchy (`Turntable → CarRoot → WheelHub → Wheel`) into **World Space**, where lighting vectors ($N, L, V$) are evaluated in `CarPaint_LambertBlinnPhongFresnel.shader`. Next, the **View Matrix ($V$)** — constructed from the camera's world transform (or our manual cross-product orthonormal basis in `ComputeManualLookAtQuaternion`) — moves all world vertices into **Camera (Eye) Space**. Finally, the **Projection Matrix ($P$)** maps Camera Space into **Clip Space**: in Perspective mode it applies a perspective frustum divide (`w = -z_eye`) for realistic foreshortening, whereas toggling Orthographic mode (`O` key) swaps $P$ to a parallel orthographic projection matrix so proportions stay exact without perspective distortion.

### Why Quaternions Avoid Gimbal Lock
Representing 3D orientation with Euler angles (`X, Y, Z` sequential rotations) suffers from **gimbal lock**: when the middle axis rotates to $\pm 90^\circ$, the inner and outer axes align, collapsing one degree of freedom and causing erratic snapping during interpolation. **Unit Quaternions** ($q = w + xi + yj + zk$, $\|q\| = 1$) represent orientations as points on the 4D unit hypersphere $S^3$ with no singularities. Using `Quaternion.Slerp` (Spherical Linear Interpolation) on our dihedral car doors, front steering hubs, cinematic Bézier camera, and patrolling showroom guide guarantees shortest-arc, constant-angular-velocity rotation without gimbal lock.

### Texture Filtering & Mipmap Settings
- **PBR Surface Maps** (Marble Floor, Carbon Fiber, Architectural Walls, Procedural Perlin Texture): **Mipmaps Enabled**, **Trilinear Filtering**, and **Anisotropic Filtering Level 8** — essential for preventing shimmering/aliasing on the glossy marble floor when viewed at grazing angles.
- **Normal Maps** (`*_Normal.png`): Imported with `TextureImporterType.NormalMap` (linear, non-sRGB) so tangent-space $(X, Y, Z)$ vectors are never gamma-corrupted in our Linear color space project.
- **Panoramic Skybox** (`Skybox_ShowroomPanorama.png`): **Mipmaps Disabled**, **Bilinear Filtering**, **Clamp Wrap Mode** to prevent seam artifacts at the horizon and poles.

---

## How to Run & Build

- **Unity Version:** Unity 6 LTS (`6000.6.6f1`)
- **Render Pipeline:** Universal Render Pipeline (`URP 17.6.0`)
- **Main Scene:** `Assets/Scenes/CarShowroom.unity`
- **To Run in Editor:** Open the project in Unity `6000.6.6f1`, open `Assets/Scenes/CarShowroom.unity`, and press **Play**.
- **Automated Rebuild & Export Menu:** Use `Showroom → 1. Build Complete Showroom Scene`, `2. Build WebGL (GitHub Pages docs/)`, or `3. Build macOS Desktop App`.

---

## Team Contribution & AI-Tool Disclosure

- **Harun Emre Ilhan (`1008182`) & Muhammet Cagri Ozatli (`1006792`):** Designed the M1 proposal, project requirements, and comparison methodology; supervised the autonomous AI build experiment and verified final deliverables.
- **AI-Tool Disclosure:** This comparison repository (`cg-unity-ilhan-ozatli-ai`) was generated autonomously by **Google Antigravity (Gemini)** — including the Blender Python (`bpy`) procedural modeling/rigging scripts for `ApexGT_SportsCar.blend` and `ShowroomGuide.blend`, procedural NumPy PBR texture & WAV audio generation, hand-written HLSL shaders, C# gameplay/graphics scripts, Unity Editor scene assembly script, WebGL/macOS builds, and documentation. All code, shaders, and assets are original to this project with no external copyrighted third-party assets.

## Credits & Licenses
- **Custom Car Model, Rigged Guide, Shaders, C# Scripts, and Audio:** Original assets created for this project under MIT License.
- **Secondary Photorealistic Showroom Assets (CC0 / MIT):**
  - Ferrari 458 Italia Showcase Model: [`ferrari.glb`](https://github.com/mrdoob/three.js/blob/dev/examples/models/gltf/ferrari.glb) (Three.js Examples, MIT License)
  - Studio HDRI Environment: [`studio_small_09`](https://polyhaven.com/a/studio_small_09) (Poly Haven, CC0)
  - Architectural Marble Floor PBR: [`marble_01`](https://polyhaven.com/a/marble_01) (CC0)
  - Architectural Concrete Wall PBR: [`concrete_wall_008`](https://polyhaven.com/a/concrete_wall_008) (CC0)
  - VIP Lounge Armchair Model: [`modern_arm_chair_01`](https://polyhaven.com/a/modern_arm_chair_01) (CC0)
  - Architectural Potted Plant Model: [`potted_plant_01`](https://polyhaven.com/a/potted_plant_01) (CC0)
- **Engine & Packages:** Unity 6 LTS, Universal Render Pipeline (URP), Unity Input System, Unity uGUI.
