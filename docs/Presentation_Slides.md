# Apex GT — Interactive 3D Car Showroom (AI Edition)
### Computer Graphics · Winter Semester 2026/27 · International Balkan University
**Team:** Harun Emre Ilhan (`1008182`) & Muhammet Cagri Ozatli (`1006792`)  
**Lecturer:** Asst. Amra Abazi

---

## Slide 1 — Project Overview & AI Comparison Goal
- **Concept:** Modern interactive 3D automotive gallery in **Unity 6 LTS (`6000.6.6f1`) + URP + WebGL**.
- **Comparison Experiment:** Built autonomously by AI from our exact M1 proposal to compare architecture, visual polish, and workflow speed against our manually crafted project (`cg-unity-ilhan-ozatli`).
- **Live WebGL:** `https://harunemreilhan.github.io/cg-unity-ilhan-ozatli-ai/`

---

## Slide 2 — Architecture & Interactive Experience
- **Navigable Showroom:** 24m × 24m luxury gallery with veined marble floor, ribbed architectural walls, glass storefront, reception desk, and physics zone.
- **3 Camera Modes:** Free Walk (`WASD` + Mouse), De Casteljau Bézier Cinematic Tour, and Orthographic Technical Blueprint.
- **Direct Raycast Interaction:** Click car doors, headlights, paint finishes, hologram pedestal, rising platform, turntable, and physics props.

---

## Slide 3 — Topic 3.1: Transformations (Lecture 01)
- **4-Level Hierarchy:** `TurntableRoot → CarRoot → WheelHub → Wheel` showing local vs. world space (steering hubs + spinning wheels + static calipers).
- **Scripted `Time.deltaTime` Motion:** Continuous turntable rotation + hovering/rotating/scaling `FloatingSpecEmblem`.
- **Quaternions (`Slerp` / `LookRotation`):** Gimbal-lock-free dihedral doors, steering, and camera tracking.
- **Projection & Bonus:** Live Perspective ↔ Orthographic switch (`O`) + GPU Vertex-Displacement Banners (`VertexWaveBanner.shader`) + Manual Dot/Cross Look-At (`L`).

---

## Slide 4 — Topic 3.2: Modeling (Lecture 02)
- **Custom Blender Model:** `ApexGT_SportsCar.blend`/`.fbx` — lofted subdivision GT body, interior cabin, carbon aero kit, openable doors, 10-spoke rims, clean UVs & normals.
- **Procedural Mesh API:** `ProceduralCeilingTube.cs` generates vertices, smooth normals, UVs, and triangles in C# to sweep a curved architectural LED halo.
- **De Casteljau Bézier Spline:** Pure recursive `BezierCurve.EvaluateDeCasteljau()` powering both the ceiling LED halo and the cinematic camera rail.

---

## Slide 5 — Topic 3.3: Texture Mapping (Lecture 03)
- **Multi-Map PBR:** Albedo, Normal, packed Metallic/Smoothness, and AO maps for dark veined marble (6×6 tiled), carbon fiber weave, and ribbed walls.
- **Animated UV Scroll:** Scrolling cyber-automotive telemetry LED wall (`AnimatedUVScroll.cs`).
- **Procedural Texture:** Runtime `Mathf.PerlinNoise` + geometric panel (`ProceduralTextureGenerator.cs`) with Trilinear + Anisotropic 8× filtering.
- **Environment & Bonus:** 2:1 Panoramic Twilight Skybox + Live **Render Texture** overhead security camera monitor on the reception desk.

---

## Slide 6 — Topic 3.4: Shading (Lecture 04)
- **Custom HLSL Shader #1 (`CarPaint_LambertBlinnPhongFresnel.shader`):**
  - Explicit Lambert diffuse `dot(N, L)` + Blinn-Phong specular `pow(dot(N, H), shininess)` + Fresnel clearcoat rim + TBN micro-flake normal mapping.
  - **Bonus:** Live toggle (`G`) between **Per-Pixel**, **Gouraud (Per-Vertex)**, and **Flat (`ddx`/`ddy`)** shading!
- **Custom HLSL Shader #2 (`HologramDissolve.shader`):**
  - Transparent scanline Fresnel hologram with procedural 3D value-noise dissolve and glowing fiery edge.

---

## Slide 7 — Topic 3.5: Rendering (Lecture 05)
- **Three Light Types:** Warm twilight Directional Key Light (tuned `shadowBias = 0.04`, `shadowNormalBias = 0.35`), 4 Showroom + 2 Car Headlight Spot Lights, and 4 Mixed Point Lights.
- **Global Illumination & Reflections:** 50-probe `LightProbeGroup` + `ReflectionProbe` directly above the Apex GT.
- **Post-Processing & Linear Color Space:** FXAA Anti-Aliasing, ACES Tonemapping, HDR Bloom, Vignette, and Color Adjustments.
- **Interaction & Debug Bonus:** `Physics.Raycast` picking + `F1` Graphics Debug Panel (live FPS, Shadows toggle, Post-FX toggle).

---

## Slide 8 — Topic 3.6: Animation & Simulation (Lecture 06)
- **Non-Linear Keyframe Animations:** `EaseInOut` sliding glass entrance doors (`GlassDoor_Open`/`Close`) and rising turntable lift (`RisingPlatform_Lift`).
- **Rigged Skeletal Character:** Custom Blender armature + skin weights (`ShowroomGuide.blend`/`.fbx`) driven by a 1D Animator **Blend Tree (`Idle → Walk → Run`)**.
- **Physics & Particles:** `OnTriggerEnter` automatic doors, clickable `Rigidbody` display orbs with `OnCollisionEnter` audio + impact sparks, plus atmospheric stage dust particles.

---

## Slide 9 — Topic 3.7: Interaction, UI & Deployment
- **New Input System:** Full keyboard + mouse navigation and `InputSystemUIInputModule` HUD.
- **Start / Pause Menu:** Controls guide, Enter/Resume, Restart Scene, Quit, plus bottom Quick Showcase Toolbar.
- **Audio:** Procedural looping ambient showroom lounge track + 4 crisp interaction `.wav` SFX.
- **WebGL Deployment:** Gzip + Decompression Fallback (~15 MB total) running smoothly on GitHub Pages + macOS `v1.0` Release.

---

## Slide 10 — Human vs. AI Workflow Takeaways
- **Strengths of AI-Assisted Pipeline:** Rapid end-to-end prototyping, automated Blender `bpy` & Unity Editor scene assembly, clean HLSL math, and reproducible builds.
- **Value of Human Graphics Mastery:** Artistic direction, visual debugging (catching FBX axis orientation, prefab serialization, and camera framing), and deep Q&A understanding of every matrix and shader line.
- **Questions & Live Demo!**
