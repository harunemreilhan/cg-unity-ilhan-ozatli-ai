using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Showroom.Transformations;
using Showroom.Modeling;
using Showroom.Textures;
using Showroom.CameraSystem;
using Showroom.Interaction;
using Showroom.AnimationSystem;
using Showroom.PhysicsSim;
using Showroom.UI;

namespace Showroom.EditorTools
{
    public static class ShowroomSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/CarShowroom.unity";

        [MenuItem("Showroom/1. Build Complete Showroom Scene")]
        public static void BuildCompleteScene()
        {
            Debug.Log("[ShowroomBuilder] Starting full scene & asset setup...");
            EnsureFolders();
            ConfigureProjectAndURP();
            ConfigureTextureAndModelImporters();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var mats = CreateMaterials();
            var anims = CreateKeyframeAnimations();
            var guideController = CreateGuideAnimatorController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skybox & Ambient Lighting
            RenderSettings.skybox = mats["Skybox"];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.28f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.16f, 0.21f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.07f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.11f);
            RenderSettings.fogDensity = 0.012f;

            // Audio Clips
            AudioClip ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Showroom_AmbientLounge.wav");
            AudioClip doorClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_DoorWhoosh.wav");
            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_ClickUI.wav");
            AudioClip switchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_HeadlightSwitch.wav");
            AudioClip impactClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_PhysicsImpact.wav");

            // Root Audio Manager
            GameObject audioRoot = new GameObject("ShowroomAudio");
            AudioSource ambientSrc = audioRoot.AddComponent<AudioSource>();
            ambientSrc.clip = ambientClip;
            ambientSrc.loop = true;
            ambientSrc.volume = 0.32f;
            ambientSrc.playOnAwake = true;
            ambientSrc.spatialBlend = 0f;

            GameObject sfxObj = new GameObject("SFXSource");
            sfxObj.transform.SetParent(audioRoot.transform);
            AudioSource sfxSrc = sfxObj.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            sfxSrc.spatialBlend = 0f;

            // 1. Showroom Architecture (Marble floor, ribbed walls, columns, glass storefront, digital LED wall, silk banners)
            BuildArchitecture(mats, anims, sfxSrc, doorClip);

            // 2. Procedural Curved LED Ceiling Halo Tube along De Casteljau BezierCurve
            BuildProceduralCeilingHalo(mats);

            // 3. Central Turntable + Custom Blender Apex GT Sports Car + Interactive Car Controller
            var carResult = BuildTurntableAndCar(mats, anims, sfxSrc, doorClip, switchClip, clickClip);

            // 4. Rigged Showroom Guide Character + Animator Blend Tree (Idle -> Walk -> Run)
            BuildShowroomGuide(guideController);

            // 5. Reception Desk + Bonus [B] Render Texture Security Camera Monitor + Poly Haven VIP Lounge Props
            BuildReceptionAndSecurityCam(mats);
            BuildPolyHavenShowroomLounge(mats);

            // 6. Interactive Physics Zone (Rigidbodies + OnCollisionEnter + Impact Sparks) + Stage Fog Particles
            BuildPhysicsAndParticles(mats, sfxSrc, impactClip);

            // 7. Lighting (Directional + Point + Spot), Light Probes, Reflection Probe, Post-Processing Volume
            var lightResult = BuildLightingAndPostProcessing();

            // 8. Bezier Cinematic Camera Rail + Main Camera + RaycastInteractor + UI Manager
            BuildCameraAndUI(carResult.carRoot, carResult.showcaseCtrl, lightResult.dirLight, lightResult.postVol, ambientSrc);

            // Save Scene & Register in EditorBuildSettings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // Bake Reflection Probe & Lightmaps quickly if supported, or save cleanly
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ShowroomBuilder] Scene saved successfully to " + ScenePath);
        }

        [MenuItem("Showroom/2. Build WebGL (GitHub Pages docs/)")]
        public static void BuildWebGL()
        {
            string outDir = Path.GetFullPath("docs");
            Directory.CreateDirectory(outDir);
            string buildSub = Path.Combine(outDir, "Build");
            if (Directory.Exists(buildSub)) Directory.Delete(buildSub, true);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.nameFilesAsHashes = true;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("WebGL build failed: " + report.summary.result);
            }
            Debug.Log($"[ShowroomBuilder] WebGL build succeeded in {report.summary.totalTime.TotalSeconds:F1}s -> {outDir}");
        }

        [MenuItem("Showroom/3. Build macOS Desktop App")]
        public static void BuildMacOS()
        {
            string outDir = Path.GetFullPath("Builds/macOS");
            Directory.CreateDirectory(outDir);
            string appPath = Path.Combine(outDir, "ApexGT_Showroom_AI.app");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = appPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("macOS build failed: " + report.summary.result);
            }
            Debug.Log($"[ShowroomBuilder] macOS build succeeded in {report.summary.totalTime.TotalSeconds:F1}s -> {appPath}");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Scenes",
                "Assets/Materials",
                "Assets/Settings",
                "Assets/Animations",
                "Assets/Textures",
                "Assets/Models/Car",
                "Assets/Models/Character"
            };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static void ConfigureProjectAndURP()
        {
            PlayerSettings.productName = "Apex GT Interactive 3D Car Showroom (AI)";
            PlayerSettings.companyName = "IBU Computer Graphics";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorSettings.serializationMode = SerializationMode.ForceText;

            // Create URP Asset + Renderer Data
            string urpPath = "Assets/Settings/ShowroomURPAsset.asset";
            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (urpAsset == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, "Assets/Settings/ShowroomURPRenderer.asset");

                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.shadowDistance = 36f;
                urpAsset.shadowCascadeCount = 2;
                urpAsset.msaaSampleCount = 4;
                urpAsset.supportsHDR = true;
                AssetDatabase.CreateAsset(urpAsset, urpPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureTextureAndModelImporters()
        {
            // Configure Normal Maps and PBR filtering/mipmaps across both Assets/Textures and Assets/External/PolyHaven
            string[] allGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures", "Assets/External/PolyHaven" });
            foreach (string guid in allGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool changed = false;
                if (path.Contains("_Normal") || path.Contains("_nor_gl"))
                {
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (path.Contains("Skybox_ShowroomPanorama") || path.Contains("studio_small_09"))
                {
                    ti.mipmapEnabled = false;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = 1024;
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    changed = true;
                }
                else
                {
                    ti.mipmapEnabled = true;
                    ti.filterMode = FilterMode.Trilinear;
                    ti.anisoLevel = 8;
                    if (path.Contains("External/PolyHaven"))
                    {
                        ti.maxTextureSize = 512;
                        ti.textureCompression = TextureImporterCompression.Compressed;
                    }
                    changed = true;
                }

                if (changed) ti.SaveAndReimport();
            }

            // Configure ShowroomGuide.fbx animation clips to loop cleanly
            ModelImporter guideImp = AssetImporter.GetAtPath("Assets/Models/Character/ShowroomGuide.fbx") as ModelImporter;
            if (guideImp != null)
            {
                guideImp.animationType = ModelImporterAnimationType.Generic;
                guideImp.importAnimation = true;
                ModelImporterClipAnimation[] clips = guideImp.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        clips[i].loopTime = true;
                        clips[i].loopPose = true;
                    }
                    guideImp.clipAnimations = clips;
                }
                guideImp.SaveAndReimport();
            }

            // Configure Car FBX normals & tangents
            ModelImporter carImp = AssetImporter.GetAtPath("Assets/Models/Car/ApexGT_SportsCar.fbx") as ModelImporter;
            if (carImp != null)
            {
                carImp.importNormals = ModelImporterNormals.Import;
                carImp.importTangents = ModelImporterTangents.CalculateMikk;
                carImp.generateSecondaryUV = true;
                carImp.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            var dict = new Dictionary<string, Material>();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");

            Material SaveMat(string key, Material m)
            {
                string path = $"Assets/Materials/Mat_{key}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(m, existing);
                    dict[key] = existing;
                    return existing;
                }
                AssetDatabase.CreateAsset(m, path);
                dict[key] = m;
                return m;
            }

            // 1. Custom HLSL Car Paint Shader
            Shader carShader = Shader.Find("Showroom/CarPaint_LambertBlinnPhongFresnel");
            Material carPaint = new Material(carShader != null ? carShader : urpLit);
            carPaint.SetColor("_BaseColor", new Color(0.78f, 0.06f, 0.10f));
            carPaint.SetColor("_SpecColor", new Color(1f, 0.98f, 0.96f));
            carPaint.SetColor("_FresnelColor", new Color(1f, 0.55f, 0.48f));
            carPaint.SetFloat("_Shininess", 112f);
            carPaint.SetFloat("_SpecStrength", 1.45f);
            carPaint.SetFloat("_FresnelPower", 3.0f);
            carPaint.SetFloat("_FresnelStrength", 0.85f);
            carPaint.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/CarPaint_Normal.png"));
            carPaint.SetFloat("_BumpScale", 0.30f);
            SaveMat("CarPaint", carPaint);

            // 2. Custom HLSL Hologram/Dissolve Shader
            Shader holoShader = Shader.Find("Showroom/HologramDissolve");
            Material holoMat = new Material(holoShader != null ? holoShader : urpUnlit);
            holoMat.SetColor("_HoloColor", new Color(0.06f, 0.86f, 1f, 1f));
            holoMat.SetColor("_EdgeColor", new Color(1f, 0.38f, 0.08f, 1f));
            holoMat.SetFloat("_DissolveAmount", 0f);
            SaveMat("Hologram", holoMat);

            // 3. Bonus Custom GPU Vertex-Displacement Silk Banner Shader
            Shader bannerShader = Shader.Find("Showroom/VertexWaveBanner");
            Material bannerMat = new Material(bannerShader != null ? bannerShader : urpLit);
            SaveMat("VertexBanner", bannerMat);

            // 4. Photorealistic PBR Marble Floor (Poly Haven CC0 Italian Marble + Glossy Clearcoat Tiling)
            Material marble = new Material(urpLit);
            Texture2D phMarbleDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/marble_01_diff_1k.jpg");
            Texture2D phMarbleNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/marble_01_nor_gl_1k.jpg");
            marble.SetTexture("_BaseMap", phMarbleDiff != null ? phMarbleDiff : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Marble/MarbleFloor_Albedo.png"));
            marble.SetTexture("_BumpMap", phMarbleNorm != null ? phMarbleNorm : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Marble/MarbleFloor_Normal.png"));
            marble.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Marble/MarbleFloor_MetallicSmoothness.png"));
            marble.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Marble/MarbleFloor_AO.png"));
            marble.EnableKeyword("_NORMALMAP");
            marble.EnableKeyword("_METALLICSPECGLOSSMAP");
            marble.SetColor("_BaseColor", new Color(0.32f, 0.34f, 0.38f)); // Rich luxury smoked travertine-marble tone
            marble.SetFloat("_Smoothness", 0.90f);
            marble.SetFloat("_BumpScale", 0.45f);
            marble.SetTextureScale("_BaseMap", new Vector2(6f, 6f));
            SaveMat("MarbleFloor", marble);

            // 5. PBR Carbon Fiber Aero
            Material carbon = new Material(urpLit);
            carbon.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Carbon/Carbon_Albedo.png"));
            carbon.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Carbon/Carbon_Normal.png"));
            carbon.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Carbon/Carbon_MetallicSmoothness.png"));
            carbon.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Carbon/Carbon_AO.png"));
            carbon.EnableKeyword("_NORMALMAP");
            carbon.EnableKeyword("_METALLICSPECGLOSSMAP");
            carbon.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
            SaveMat("CarbonAero", carbon);

            // 6. Photorealistic PBR Architectural Concrete Wall Panels (Poly Haven CC0)
            Material wall = new Material(urpLit);
            Texture2D phWallDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/concrete_wall_008_diff_1k.jpg");
            Texture2D phWallNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/concrete_wall_008_nor_gl_1k.jpg");
            Texture2D phWallAO = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/concrete_wall_008_ao_1k.jpg");
            wall.SetTexture("_BaseMap", phWallDiff != null ? phWallDiff : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Wall/WallPanel_Albedo.png"));
            wall.SetTexture("_BumpMap", phWallNorm != null ? phWallNorm : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Wall/WallPanel_Normal.png"));
            wall.SetTexture("_OcclusionMap", phWallAO != null ? phWallAO : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR_Wall/WallPanel_AO.png"));
            wall.EnableKeyword("_NORMALMAP");
            wall.SetColor("_BaseColor", new Color(0.45f, 0.46f, 0.48f));
            wall.SetFloat("_Smoothness", 0.32f);
            wall.SetTextureScale("_BaseMap", new Vector2(4f, 1.8f));
            SaveMat("WallPanel", wall);

            // 7. Dark Architectural Metal / Ceiling / Trim
            Material darkMetal = new Material(urpLit);
            darkMetal.SetColor("_BaseColor", new Color(0.09f, 0.10f, 0.13f));
            darkMetal.SetFloat("_Metallic", 0.78f);
            darkMetal.SetFloat("_Smoothness", 0.62f);
            SaveMat("DarkMetal", darkMetal);

            // 8. Brushed Alloy Rim / Chrome
            Material alloy = new Material(urpLit);
            alloy.SetColor("_BaseColor", new Color(0.80f, 0.83f, 0.88f));
            alloy.SetFloat("_Metallic", 0.95f);
            alloy.SetFloat("_Smoothness", 0.85f);
            SaveMat("AlloyRim", alloy);

            // 9. Tire Rubber & Interior Leather
            Material tire = new Material(urpLit);
            tire.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.065f));
            tire.SetFloat("_Metallic", 0.0f);
            tire.SetFloat("_Smoothness", 0.18f);
            SaveMat("TireRubber", tire);

            // 10. Transparent Tinted Glass (Car Windows & Automatic Glass Doors)
            Material glass = new Material(urpLit);
            glass.SetFloat("_Surface", 1f); // Transparent
            glass.SetFloat("_Blend", 0f);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            glass.SetColor("_BaseColor", new Color(0.08f, 0.16f, 0.24f, 0.36f));
            glass.SetFloat("_Metallic", 0.15f);
            glass.SetFloat("_Smoothness", 0.95f);
            SaveMat("Glass", glass);

            // 11. Emissive Materials (Headlights, Taillights, LED Cyan, LED Warm)
            Material MakeEmissive(string key, Color baseCol, Color emitCol, float intensity)
            {
                Material m = new Material(urpLit);
                m.SetColor("_BaseColor", baseCol);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emitCol * intensity);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                return SaveMat(key, m);
            }
            MakeEmissive("HeadlightOn", Color.white, new Color(0.92f, 0.97f, 1f), 4.2f);
            Material hlOff = new Material(urpLit);
            hlOff.SetColor("_BaseColor", new Color(0.22f, 0.24f, 0.28f));
            hlOff.SetFloat("_Smoothness", 0.85f);
            SaveMat("HeadlightOff", hlOff);

            MakeEmissive("Taillight", new Color(0.9f, 0.05f, 0.06f), new Color(1f, 0.08f, 0.08f), 3.6f);
            MakeEmissive("LED_Cyan", new Color(0.1f, 0.85f, 1f), new Color(0.1f, 0.85f, 1f), 2.8f);
            MakeEmissive("LED_Warm", new Color(1f, 0.92f, 0.78f), new Color(1f, 0.92f, 0.80f), 2.4f);
            MakeEmissive("LED_Crimson", new Color(0.95f, 0.12f, 0.18f), new Color(1f, 0.14f, 0.20f), 2.6f);

            Material ferrariYellow = new Material(urpLit);
            ferrariYellow.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.05f));
            ferrariYellow.SetFloat("_Metallic", 0.45f);
            ferrariYellow.SetFloat("_Smoothness", 0.88f);
            SaveMat("FerrariYellow", ferrariYellow);

            // 12. Animated Digital Wall Material
            Material digi = new Material(urpLit);
            Texture2D digiTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/DigitalWall_Display.png");
            digi.SetTexture("_BaseMap", digiTex);
            digi.EnableKeyword("_EMISSION");
            digi.SetTexture("_EmissionMap", digiTex);
            digi.SetColor("_EmissionColor", Color.white * 1.35f);
            SaveMat("DigitalWall", digi);

            // 13. Procedural Panel Material
            Material procMat = new Material(urpLit);
            procMat.SetFloat("_Smoothness", 0.65f);
            SaveMat("ProceduralPanel", procMat);

            // 14. Photorealistic Poly Haven Studio Panorama Skybox (WebGL-safe LDR PNG!)
            Shader skyShader = Shader.Find("Skybox/Panoramic");
            Material skyMat = new Material(skyShader != null ? skyShader : urpUnlit);
            Texture2D phHdr = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/External/PolyHaven/studio_small_09_1k.png");
            skyMat.SetTexture("_MainTex", phHdr != null ? phHdr : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Skybox_ShowroomPanorama.png"));
            skyMat.SetFloat("_Exposure", 1.15f);
            SaveMat("Skybox", skyMat);

            // 15. Render Texture Security Monitor Material
            RenderTexture rt = new RenderTexture(512, 256, 16, RenderTextureFormat.ARGB32);
            rt.name = "ShowroomSecurityRT";
            AssetDatabase.CreateAsset(rt, "Assets/Textures/ShowroomSecurityRT.renderTexture");
            Material rtMat = new Material(urpUnlit);
            rtMat.SetTexture("_BaseMap", rt);
            SaveMat("SecurityMonitor", rtMat);

            return dict;
        }

        private static Dictionary<string, AnimationClip> CreateKeyframeAnimations()
        {
            var clips = new Dictionary<string, AnimationClip>();

            // 1. Automatic Sliding Glass Door Open (Non-linear ease-in-out curve!)
            AnimationClip MakeDoorClip(string name, float fromX, float toX)
            {
                AnimationClip clip = new AnimationClip { name = name, legacy = true };
                AnimationCurve leftCurve = AnimationCurve.EaseInOut(0f, -fromX, 1.1f, -toX);
                AnimationCurve rightCurve = AnimationCurve.EaseInOut(0f, fromX, 1.1f, toX);
                clip.SetCurve("DoorLeaf_Left", typeof(Transform), "localPosition.x", leftCurve);
                clip.SetCurve("DoorLeaf_Right", typeof(Transform), "localPosition.x", rightCurve);
                AssetDatabase.CreateAsset(clip, $"Assets/Animations/{name}.anim");
                clips[name] = clip;
                return clip;
            }
            MakeDoorClip("GlassDoor_Open", 1.15f, 2.75f);
            MakeDoorClip("GlassDoor_Close", 2.75f, 1.15f);

            // 2. Rising Showcase Platform (Non-linear smooth ease-in-out bounce-back cycle)
            AnimationClip lift = new AnimationClip { name = "RisingPlatform_Lift", legacy = true };
            AnimationCurve yCurve = new AnimationCurve(
                new Keyframe(0.0f, 0.0f, 0f, 0f),
                new Keyframe(1.4f, 0.55f, 0f, 0f),
                new Keyframe(2.6f, 0.55f, 0f, 0f),
                new Keyframe(4.0f, 0.0f, 0f, 0f)
            );
            lift.SetCurve("", typeof(Transform), "localPosition.y", yCurve);
            AssetDatabase.CreateAsset(lift, "Assets/Animations/RisingPlatform_Lift.anim");
            clips["RisingPlatform_Lift"] = lift;

            return clips;
        }

        private static AnimatorController CreateGuideAnimatorController()
        {
            string path = "Assets/Animations/ShowroomGuide_Controller.controller";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var rootSM = ctrl.layers[0].stateMachine;
            BlendTree tree;
            AnimatorState blendState = ctrl.CreateBlendTreeInController("Locomotion_BlendTree", out tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;

            // Load embedded clips from ShowroomGuide.fbx
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Character/ShowroomGuide.fbx");
            AnimationClip idleClip = null, walkClip = null, runClip = null;
            foreach (var obj in subAssets)
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    if (ac.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0) idleClip = ac;
                    else if (ac.name.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0) walkClip = ac;
                    else if (ac.name.IndexOf("Run", StringComparison.OrdinalIgnoreCase) >= 0) runClip = ac;
                }
            }

            if (idleClip != null) tree.AddChild(idleClip, 0.0f);
            if (walkClip != null) tree.AddChild(walkClip, 0.5f);
            if (runClip != null) tree.AddChild(runClip, 1.0f);

            rootSM.defaultState = blendState;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool isStatic = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return obj;
        }

        private static void BuildArchitecture(Dictionary<string, Material> mats, Dictionary<string, AnimationClip> anims, AudioSource sfxSrc, AudioClip doorClip)
        {
            GameObject arch = new GameObject("ShowroomArchitecture");

            // 34x28 Grand Luxury Veined Italian Marble Floor
            CreateBox("MarbleFloor", arch.transform, new Vector3(0, -0.1f, 0), new Vector3(34f, 0.2f, 28f), mats["MarbleFloor"]);

            // Dark Coffered Ceiling (Grand 7.6m gallery height)
            CreateBox("Ceiling", arch.transform, new Vector3(0, 7.6f, 0), new Vector3(34f, 0.25f, 28f), mats["DarkMetal"]);

            // Back Feature Wall (-Z = -14)
            CreateBox("Wall_Back", arch.transform, new Vector3(0, 3.8f, -14f), new Vector3(34f, 7.6f, 0.35f), mats["WallPanel"]);
            // Left & Right Architectural Walls (-X = -17, +X = +17)
            CreateBox("Wall_Left", arch.transform, new Vector3(-17f, 3.8f, 0), new Vector3(0.35f, 7.6f, 28f), mats["WallPanel"]);
            CreateBox("Wall_Right", arch.transform, new Vector3(17f, 3.8f, 0), new Vector3(0.35f, 7.6f, 28f), mats["WallPanel"]);

            // Front Storefront Glass Facade (+Z = +14) with 5.0m central entrance opening
            CreateBox("FrontWall_Left", arch.transform, new Vector3(-9.75f, 3.8f, 14f), new Vector3(14.5f, 7.6f, 0.16f), mats["Glass"]);
            CreateBox("FrontWall_Right", arch.transform, new Vector3(9.75f, 3.8f, 14f), new Vector3(14.5f, 7.6f, 0.16f), mats["Glass"]);
            CreateBox("FrontHeader", arch.transform, new Vector3(0f, 5.8f, 14f), new Vector3(34f, 3.6f, 0.30f), mats["DarkMetal"]);

            // Automatic Sliding Glass Entrance Doors + Non-linear Keyframe Animation + Trigger Zone
            GameObject doorSystem = new GameObject("AutomaticGlassDoors");
            doorSystem.transform.SetParent(arch.transform, false);
            doorSystem.transform.position = new Vector3(0f, 0f, 13.8f);

            GameObject leftLeaf = CreateBox("DoorLeaf_Left", doorSystem.transform, new Vector3(-1.15f, 1.9f, 0f), new Vector3(2.25f, 3.8f, 0.08f), mats["Glass"], false);
            GameObject rightLeaf = CreateBox("DoorLeaf_Right", doorSystem.transform, new Vector3(1.15f, 1.9f, 0f), new Vector3(2.25f, 3.8f, 0.08f), mats["Glass"], false);
            CreateBox("DoorFrame_L", leftLeaf.transform, new Vector3(0.48f, 0f, 0f), new Vector3(0.04f, 1f, 1.3f), mats["DarkMetal"], false);
            CreateBox("DoorFrame_R", rightLeaf.transform, new Vector3(-0.48f, 0f, 0f), new Vector3(0.04f, 1f, 1.3f), mats["DarkMetal"], false);

            Animation doorAnim = doorSystem.AddComponent<Animation>();
            doorAnim.playAutomatically = false;
            doorAnim.AddClip(anims["GlassDoor_Open"], "GlassDoor_Open");
            doorAnim.AddClip(anims["GlassDoor_Close"], "GlassDoor_Close");

            BoxCollider triggerCol = doorSystem.AddComponent<BoxCollider>();
            triggerCol.isTrigger = true;
            triggerCol.center = new Vector3(0f, 1.5f, -0.5f);
            triggerCol.size = new Vector3(5.2f, 3.2f, 4.2f);

            AutomaticDoorTrigger trigger = doorSystem.AddComponent<AutomaticDoorTrigger>();
            trigger.doorAnimation = doorAnim;
            trigger.audioSource = sfxSrc;
            trigger.doorWhoosh = doorClip;

            // Giant Animated Digital Telemetry LED Wall on Back Wall
            CreateBox("DigitalWallFrame", arch.transform, new Vector3(0f, 3.1f, -13.72f), new Vector3(12.6f, 3.85f, 0.14f), mats["DarkMetal"]);
            GameObject digiScreen = CreateBox("DigitalWallDisplay", arch.transform, new Vector3(0f, 3.1f, -13.62f), new Vector3(12.2f, 3.5f, 0.06f), mats["DigitalWall"], false);
            digiScreen.AddComponent<AnimatedUVScroll>();

            // 8 Grand Architectural Columns with Warm LED Accent Strips
            Vector3[] colPositions =
            {
                new Vector3(-14.2f, 3.8f, -9.5f), new Vector3(14.2f, 3.8f, -9.5f),
                new Vector3(-14.2f, 3.8f, -3.0f), new Vector3(14.2f, 3.8f, -3.0f),
                new Vector3(-14.2f, 3.8f,  3.5f), new Vector3(14.2f, 3.8f,  3.5f),
                new Vector3(-14.2f, 3.8f, 10.0f), new Vector3(14.2f, 3.8f, 10.0f)
            };
            for (int i = 0; i < colPositions.Length; i++)
            {
                GameObject col = CreateBox($"Column_{i + 1}", arch.transform, colPositions[i], new Vector3(0.72f, 7.6f, 0.72f), mats["DarkMetal"]);
                CreateBox("LED_Accent", col.transform, new Vector3(colPositions[i].x < 0 ? 0.52f : -0.52f, 0f, 0f), new Vector3(0.08f, 0.96f, 0.14f), mats["LED_Warm"]);
            }

            // Procedural Perlin Texture Showcase Wall Art Panel (Left Wall)
            CreateBox("ProceduralArtFrame", arch.transform, new Vector3(-16.72f, 2.8f, 0f), new Vector3(0.14f, 2.8f, 4.6f), mats["DarkMetal"]);
            GameObject procPanel = CreateBox("ProceduralPerlinPanel", arch.transform, new Vector3(-16.62f, 2.8f, 0f), new Vector3(0.06f, 2.55f, 4.3f), mats["ProceduralPanel"], false);
            procPanel.AddComponent<ProceduralTextureGenerator>();

            // Bonus [B] 3.1: Two GPU Vertex-Displacement Silk Banners flanking the Digital Wall
            CreateSubdividedBanner("VertexWaveBanner_Left", arch.transform, new Vector3(-8.8f, 3.6f, -13.4f), 1.8f, 3.8f, mats["VertexBanner"]);
            CreateSubdividedBanner("VertexWaveBanner_Right", arch.transform, new Vector3(8.8f, 3.6f, -13.4f), 1.8f, 3.8f, mats["VertexBanner"]);
        }

        private static void CreateSubdividedBanner(string name, Transform parent, Vector3 pos, float width, float height, Material mat)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            int segX = 12, segY = 24;
            Mesh mesh = new Mesh { name = name + "_Mesh" };
            Vector3[] verts = new Vector3[(segX + 1) * (segY + 1)];
            Vector3[] norms = new Vector3[verts.Length];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[segX * segY * 6];

            int vi = 0;
            for (int y = 0; y <= segY; y++)
            {
                float v = y / (float)segY;
                for (int x = 0; x <= segX; x++)
                {
                    float u = x / (float)segX;
                    verts[vi] = new Vector3((u - 0.5f) * width, (v - 0.5f) * height, 0f);
                    norms[vi] = Vector3.forward;
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }
            int ti = 0;
            for (int y = 0; y < segY; y++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int a = y * (segX + 1) + x;
                    int b = a + 1;
                    int c = a + segX + 1;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }

        private static void BuildProceduralCeilingHalo(Dictionary<string, Material> mats)
        {
            GameObject haloObj = new GameObject("Procedural_BezierCeilingLEDHalo");
            haloObj.transform.position = new Vector3(0f, 5.45f, 0f);

            BezierCurve curve = haloObj.AddComponent<BezierCurve>();
            curve.closedLoop = true;
            // Smooth 4-segment closed cubic Bezier ellipse (rX = 6.2m, rZ = 4.6m)
            float rx = 6.2f, rz = 4.6f, k = 0.55228f;
            curve.controlPoints = new List<Vector3>
            {
                new Vector3( rx, 0, 0),
                new Vector3( rx, 0.25f,  rz * k),
                new Vector3( rx * k, 0.25f,  rz),
                new Vector3( 0, 0,  rz),

                new Vector3(-rx * k, -0.25f,  rz),
                new Vector3(-rx, -0.25f,  rz * k),
                new Vector3(-rx, 0, 0),

                new Vector3(-rx, 0.25f, -rz * k),
                new Vector3(-rx * k, 0.25f, -rz),
                new Vector3( 0, 0, -rz),

                new Vector3( rx * k, -0.25f, -rz),
                new Vector3( rx, -0.25f, -rz * k),
                new Vector3( rx, 0, 0),
            };

            ProceduralCeilingTube tube = haloObj.AddComponent<ProceduralCeilingTube>();
            tube.pathCurve = curve;
            tube.lengthSegments = 96;
            tube.radialSegments = 12;
            tube.tubeRadius = 0.085f;
            haloObj.GetComponent<MeshRenderer>().sharedMaterial = mats["LED_Cyan"];
            Mesh generated = tube.GenerateTubeMesh();
            AssetDatabase.CreateAsset(generated, "Assets/Models/Procedural_BezierCeilingHalo.asset");
        }

        private static (Transform carRoot, CarShowcaseController showcaseCtrl) BuildTurntableAndCar(
            Dictionary<string, Material> mats,
            Dictionary<string, AnimationClip> anims,
            AudioSource sfxSrc, AudioClip doorClip, AudioClip switchClip, AudioClip clickClip)
        {
            // Rising Showcase Platform Wrapper (for Keyframe non-linear lift animation)
            GameObject platformLift = new GameObject("RisingShowcasePlatform");
            platformLift.transform.position = Vector3.zero;
            Animation liftAnim = platformLift.AddComponent<Animation>();
            liftAnim.playAutomatically = false;
            liftAnim.AddClip(anims["RisingPlatform_Lift"], "RisingPlatform_Lift");

            // Parent Turntable Node (Level 1 of hierarchy: Turntable -> CarRoot -> WheelHub -> Wheel)
            GameObject turntableObj = new GameObject("TurntableRoot");
            turntableObj.transform.SetParent(platformLift.transform, false);
            TurntableController ttCtrl = turntableObj.AddComponent<TurntableController>();

            // Sleek circular metallic turntable deck + glowing cyan underglow ring
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            deck.name = "TurntableDeck";
            deck.transform.SetParent(turntableObj.transform, false);
            deck.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            deck.transform.localScale = new Vector3(5.6f, 0.09f, 5.6f);
            deck.GetComponent<Renderer>().sharedMaterial = mats["DarkMetal"];

            GameObject glowRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glowRing.name = "TurntableUnderglowRing";
            glowRing.transform.SetParent(turntableObj.transform, false);
            glowRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            glowRing.transform.localScale = new Vector3(5.78f, 0.025f, 5.78f);
            glowRing.GetComponent<Renderer>().sharedMaterial = mats["LED_Cyan"];

            // Sleek Hovering Chrome Turntable Accent Ring (Time.deltaTime translation + rotation + scale)
            GameObject floatRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floatRing.name = "FloatingSpecEmblem";
            floatRing.transform.SetParent(turntableObj.transform, false);
            floatRing.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            floatRing.transform.localScale = new Vector3(5.35f, 0.015f, 5.35f);
            floatRing.GetComponent<Renderer>().sharedMaterial = mats["AlloyRim"];
            UnityEngine.Object.DestroyImmediate(floatRing.GetComponent<Collider>());
            ttCtrl.floatingRing = floatRing.transform;

            // Instantiate Photorealistic Ferrari 458 Italia Centerpiece on the Turntable
            GameObject ferrariPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/External/Ferrari458/Ferrari458.fbx");
            GameObject carInstance = (GameObject)PrefabUtility.InstantiatePrefab(ferrariPrefab);
            PrefabUtility.UnpackPrefabInstance(carInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            carInstance.name = "Ferrari458_Centerpiece";
            carInstance.transform.SetParent(turntableObj.transform, false);
            carInstance.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            carInstance.transform.localRotation = Quaternion.Euler(-90f, 145f, 0f);
            carInstance.transform.localScale = Vector3.one;

            CarShowcaseController showcase = carInstance.AddComponent<CarShowcaseController>();
            showcase.carPaintMaterial = mats["CarPaint"];
            showcase.hologramMaterial = mats["Hologram"];
            showcase.headlightOnMat = mats["HeadlightOn"];
            showcase.headlightOffMat = mats["HeadlightOff"];
            showcase.turntable = ttCtrl;
            showcase.risingPlatformAnim = liftAnim;
            showcase.sfxSource = sfxSrc;
            showcase.doorWhooshClip = doorClip;
            showcase.switchChimeClip = switchClip;
            showcase.clickClip = clickClip;

            var paintRenderers = new List<Renderer>();
            var headlightRenderers = new List<Renderer>();
            var frontHubs = new List<Transform>();
            var allWheels = new List<Transform>();

            ttCtrl.carRoot = carInstance.transform;

            foreach (Transform t in carInstance.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLower();
                if (n == "wheel_fl" || n == "wheel_fr" || n == "wheel_rl" || n == "wheel_rr")
                {
                    // Wrap each wheel in a WheelHub parent for explicit Turntable -> CarRoot -> WheelHub -> Wheel hierarchy!
                    GameObject hubObj = new GameObject("WheelHub_" + t.name.Substring(6).ToUpper());
                    hubObj.transform.SetParent(t.parent, false);
                    hubObj.transform.localPosition = t.localPosition;
                    hubObj.transform.localRotation = t.localRotation;
                    t.SetParent(hubObj.transform, false);
                    t.localPosition = Vector3.zero;
                    t.localRotation = Quaternion.identity;
                    if (n == "wheel_fl" || n == "wheel_fr") frontHubs.Add(hubObj.transform);
                    allWheels.Add(t);
                    continue;
                }

                Renderer r = t.GetComponent<Renderer>();
                if (r == null) continue;

                if (n == "body")
                {
                    r.sharedMaterial = mats["CarPaint"];
                    paintRenderers.Add(r);
                    t.gameObject.AddComponent<BoxCollider>();
                    var interact = t.gameObject.AddComponent<CarShowroomInteractable>();
                    interact.controller = showcase;
                    interact.action = CarInteractAction.CyclePaintColor;
                    interact.promptLabel = "Cycle Custom HLSL Ferrari Paint Finish";
                }
                else if (n == "glass")
                {
                    r.sharedMaterial = mats["Glass"];
                }
                else if (n == "lights" || n == "leds")
                {
                    r.sharedMaterial = mats["HeadlightOn"];
                    headlightRenderers.Add(r);
                    t.gameObject.AddComponent<BoxCollider>();
                    var interact = t.gameObject.AddComponent<CarShowroomInteractable>();
                    interact.controller = showcase;
                    interact.action = CarInteractAction.ToggleHeadlights;
                    interact.promptLabel = "Toggle Ferrari LED Headlights";
                }
                else if (n == "lights_red" || n == "brakes" || n == "steering_red_lights")
                {
                    r.sharedMaterial = mats["Taillight"];
                }
                else if (n.Contains("carbon"))
                {
                    r.sharedMaterial = mats["CarbonAero"];
                }
                else if (n.Contains("yellow") || n.Contains("centre"))
                {
                    r.sharedMaterial = mats["FerrariYellow"];
                }
                else if (n.Contains("rim") || n.Contains("chrome") || n.Contains("metal") || n.StartsWith("brake") || n.StartsWith("wheel"))
                {
                    r.sharedMaterial = mats["AlloyRim"];
                }
                else if (n.Contains("tire") || n.Contains("grill") || n.Contains("wiper") || n.Contains("carpet") || n.Contains("plastic"))
                {
                    r.sharedMaterial = mats["TireRubber"];
                }
                else
                {
                    r.sharedMaterial = mats["DarkMetal"];
                }
            }

            // =========================================================================
            // SECONDARY FULL-SIZE EXHIBITION STANDS AROUND THE GRAND SHOWROOM GALLERY
            // =========================================================================
            GameObject baysRoot = new GameObject("ExhibitionCarStands");

            GameObject CreateExhibitionStand(string standName, Vector3 pos, float rotY, Material accentLED)
            {
                GameObject stand = new GameObject(standName);
                stand.transform.SetParent(baysRoot.transform, false);
                stand.transform.position = pos;
                stand.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                CreateBox("StandBase", stand.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.85f, 0.16f, 5.25f), mats["DarkMetal"]);
                CreateBox("StandLED", stand.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.96f, 0.04f, 5.36f), accentLED);
                return stand;
            }

            // STAND #2 (Left Heritage Bay): CLASSIC LADA VAZ-2107 (Custom Blender Model — Full 1:1 Scale!)
            GameObject ladaStand = CreateExhibitionStand("Stand_LadaVAZ2107", new Vector3(-9.2f, 0f, -0.5f), 28f, mats["LED_Warm"]);
            GameObject ladaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Car/Lada_VAZ2107.fbx");
            if (ladaPrefab != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                Material ladaCherry = new Material(urpLit);
                ladaCherry.SetColor("_BaseColor", new Color(0.50f, 0.05f, 0.08f));
                ladaCherry.SetFloat("_Metallic", 0.42f);
                ladaCherry.SetFloat("_Smoothness", 0.82f);
                AssetDatabase.CreateAsset(ladaCherry, "Assets/Materials/Mat_LadaCherry.mat");

                Material ladaAmber = new Material(urpLit);
                ladaAmber.SetColor("_BaseColor", new Color(0.95f, 0.48f, 0.04f));
                ladaAmber.EnableKeyword("_EMISSION");
                ladaAmber.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.04f) * 2.2f);
                AssetDatabase.CreateAsset(ladaAmber, "Assets/Materials/Mat_LadaAmber.mat");

                GameObject lada = (GameObject)PrefabUtility.InstantiatePrefab(ladaPrefab);
                PrefabUtility.UnpackPrefabInstance(lada, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                lada.name = "Lada_VAZ2107_Classic";
                lada.transform.SetParent(ladaStand.transform, false);
                lada.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                lada.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                foreach (Transform lt in lada.GetComponentsInChildren<Transform>(true))
                {
                    Renderer lr = lt.GetComponent<Renderer>();
                    if (lr == null) continue;
                    string ln = lt.name.ToLower();
                    if (ln.Contains("body")) lr.sharedMaterial = ladaCherry;
                    else if (ln.Contains("chrome") || ln.Contains("hubcap") || ln.Contains("rim")) lr.sharedMaterial = mats["AlloyRim"];
                    else if (ln.Contains("glass")) lr.sharedMaterial = mats["Glass"];
                    else if (ln.Contains("headlight")) lr.sharedMaterial = mats["HeadlightOn"];
                    else if (ln.Contains("amber")) lr.sharedMaterial = ladaAmber;
                    else if (ln.Contains("taillight")) lr.sharedMaterial = mats["Taillight"];
                    else lr.sharedMaterial = mats["TireRubber"];
                }
            }

            // STAND #3 (Right Track Edition Bay): FERRARI 458 SPIDER — MONACO SAPPHIRE STATIC EDITION
            GameObject ferrariBlueStand = CreateExhibitionStand("Stand_Ferrari458_Sapphire", new Vector3(9.2f, 0f, -0.5f), -28f, mats["LED_Cyan"]);
            if (ferrariPrefab != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                Material sapphirePaint = new Material(urpLit);
                sapphirePaint.SetColor("_BaseColor", new Color(0.05f, 0.22f, 0.68f));
                sapphirePaint.SetFloat("_Metallic", 0.78f);
                sapphirePaint.SetFloat("_Smoothness", 0.92f);
                AssetDatabase.CreateAsset(sapphirePaint, "Assets/Materials/Mat_FerrariSapphire.mat");

                GameObject f2 = (GameObject)PrefabUtility.InstantiatePrefab(ferrariPrefab);
                PrefabUtility.UnpackPrefabInstance(f2, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                f2.name = "Ferrari458_SapphireEdition";
                f2.transform.SetParent(ferrariBlueStand.transform, false);
                f2.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                f2.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
                foreach (Transform ft in f2.GetComponentsInChildren<Transform>(true))
                {
                    Renderer fr = ft.GetComponent<Renderer>();
                    if (fr == null) continue;
                    string fn = ft.name.ToLower();
                    if (fn == "body") fr.sharedMaterial = sapphirePaint;
                    else if (fn == "glass") fr.sharedMaterial = mats["Glass"];
                    else if (fn == "lights" || fn == "leds") fr.sharedMaterial = mats["HeadlightOn"];
                    else if (fn == "lights_red" || fn == "brakes") fr.sharedMaterial = mats["Taillight"];
                    else if (fn.Contains("carbon")) fr.sharedMaterial = mats["CarbonAero"];
                    else if (fn.Contains("yellow") || fn.Contains("centre")) fr.sharedMaterial = mats["FerrariYellow"];
                    else if (fn.Contains("rim") || fn.Contains("chrome") || fn.Contains("metal") || fn.StartsWith("brake") || fn.StartsWith("wheel")) fr.sharedMaterial = mats["AlloyRim"];
                    else fr.sharedMaterial = mats["TireRubber"];
                }
            }

            // STAND #4 (Front-Left Concept Bay): APEX GT CUSTOM BLENDER CONCEPT (Full-Size Silver Edition)
            GameObject conceptStand = CreateExhibitionStand("Stand_ApexGT_Concept", new Vector3(-9.2f, 0f, 7.6f), 42f, mats["LED_Crimson"]);
            GameObject customCarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Car/ApexGT_SportsCar.fbx");
            if (customCarPrefab != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                Material silverPaint = new Material(urpLit);
                silverPaint.SetColor("_BaseColor", new Color(0.72f, 0.76f, 0.82f));
                silverPaint.SetFloat("_Metallic", 0.85f);
                silverPaint.SetFloat("_Smoothness", 0.90f);
                AssetDatabase.CreateAsset(silverPaint, "Assets/Materials/Mat_ApexSilver.mat");

                GameObject concept = (GameObject)PrefabUtility.InstantiatePrefab(customCarPrefab);
                PrefabUtility.UnpackPrefabInstance(concept, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                concept.name = "ApexGT_CustomBlenderConcept";
                concept.transform.SetParent(conceptStand.transform, false);
                concept.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                concept.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                foreach (Transform mt in concept.GetComponentsInChildren<Transform>(true))
                {
                    Renderer mr = mt.GetComponent<Renderer>();
                    if (mr == null) continue;
                    if (mt.name == "Body_Chassis" || mt.name.EndsWith("_Body")) mr.sharedMaterial = silverPaint;
                    else if (mt.name.Contains("Glass")) mr.sharedMaterial = mats["Glass"];
                    else if (mt.name.Contains("Headlight")) mr.sharedMaterial = mats["HeadlightOn"];
                    else if (mt.name.Contains("Taillight")) mr.sharedMaterial = mats["Taillight"];
                    else if (mt.name.Contains("Rim") || mt.name.Contains("Exhaust")) mr.sharedMaterial = mats["AlloyRim"];
                    else if (mt.name.Contains("Carbon")) mr.sharedMaterial = mats["CarbonAero"];
                    else mr.sharedMaterial = mats["TireRubber"];
                }
            }

            // Add 2 Real-Time Headlight SpotLights attached to Ferrari 458
            var spotList = new List<Light>();
            foreach (float sx in new[] { -0.68f, 0.68f })
            {
                GameObject hl = new GameObject(sx < 0 ? "HeadlightSpot_L" : "HeadlightSpot_R");
                hl.transform.SetParent(carInstance.transform, false);
                hl.transform.localPosition = new Vector3(sx, 0.62f, -2.10f);
                hl.transform.localRotation = Quaternion.Euler(10f, 180f, 0f);
                Light l = hl.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(0.92f, 0.97f, 1f);
                l.intensity = 22f;
                l.range = 15f;
                l.spotAngle = 54f;
                l.shadows = LightShadows.None;
                spotList.Add(l);
            }

            showcase.paintRenderers = paintRenderers.ToArray();
            showcase.headlightRenderers = headlightRenderers.ToArray();
            showcase.headlightSpots = spotList.ToArray();
            ttCtrl.frontWheelHubs = frontHubs.ToArray();
            ttCtrl.allWheels = allWheels.ToArray();

            // Clickable Turntable Rim
            var deckInteract = deck.AddComponent<CarShowroomInteractable>();
            deckInteract.controller = showcase;
            deckInteract.action = CarInteractAction.ToggleTurntable;
            deckInteract.promptLabel = "Cycle Turntable Rotation Speed";

            // 2 Sleek Interactive Info Pedestals flanking the Turntable (Hologram Mode + Rising Platform)
            CreateInteractivePedestal("Pedestal_Hologram", new Vector3(-3.8f, 0f, 2.2f), mats["DarkMetal"], mats["LED_Cyan"],
                showcase, CarInteractAction.ToggleHologramMode, "Toggle Hologram / Dissolve Shader Mode");
            CreateInteractivePedestal("Pedestal_PlatformLift", new Vector3(3.8f, 0f, 2.2f), mats["DarkMetal"], mats["LED_Crimson"],
                showcase, CarInteractAction.TriggerPlatform, "Trigger Non-Linear Platform Lift Animation");

            return (carInstance.transform, showcase);
        }

        private static void CreateInteractivePedestal(string name, Vector3 pos, Material bodyMat, Material topMat,
            CarShowcaseController ctrl, CarInteractAction action, string prompt)
        {
            GameObject ped = new GameObject(name);
            ped.transform.position = pos;
            // Sleek architectural stainless-steel & glass kiosk stand
            CreateBox("BaseFoot", ped.transform, new Vector3(0, 0.03f, 0), new Vector3(0.55f, 0.06f, 0.45f), bodyMat, false);
            CreateBox("SlimColumn", ped.transform, new Vector3(0, 0.54f, 0), new Vector3(0.10f, 0.98f, 0.08f), bodyMat, false);
            GameObject bezel = CreateBox("TabletBezel", ped.transform, new Vector3(0, 1.04f, 0), new Vector3(0.46f, 0.04f, 0.34f), bodyMat, false);
            bezel.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            GameObject btnTop = CreateBox("TouchScreen", bezel.transform, new Vector3(0, 0.6f, 0), new Vector3(0.90f, 0.35f, 0.88f), topMat, false);
            var inter = btnTop.AddComponent<CarShowroomInteractable>();
            inter.controller = ctrl;
            inter.action = action;
            inter.promptLabel = prompt;
        }

        private static void BuildShowroomGuide(AnimatorController guideController)
        {
            GameObject guidePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Character/ShowroomGuide.fbx");
            if (guidePrefab == null) return;

            GameObject guide = (GameObject)PrefabUtility.InstantiatePrefab(guidePrefab);
            guide.name = "ShowroomGuide_Character";
            guide.transform.position = new Vector3(-5.5f, 0f, -5.5f);

            Animator anim = guide.GetComponent<Animator>();
            if (anim == null) anim = guide.AddComponent<Animator>();
            anim.runtimeAnimatorController = guideController;
            anim.applyRootMotion = false;

            guide.AddComponent<ShowroomGuideController>();
        }

        private static void BuildReceptionAndSecurityCam(Dictionary<string, Material> mats)
        {
            GameObject deskRoot = new GameObject("ReceptionAndSecurityMonitor");
            deskRoot.transform.position = new Vector3(11.2f, 0f, -9.8f);
            deskRoot.transform.rotation = Quaternion.Euler(0f, -32f, 0f);

            // Modern Architectural Reception Counter
            CreateBox("CounterBody", deskRoot.transform, new Vector3(0, 0.55f, 0), new Vector3(3.2f, 1.1f, 0.9f), mats["DarkMetal"]);
            CreateBox("CounterTop", deskRoot.transform, new Vector3(0, 1.12f, 0), new Vector3(3.35f, 0.08f, 1.02f), mats["MarbleFloor"]);
            CreateBox("CounterLED", deskRoot.transform, new Vector3(0, 0.96f, 0.47f), new Vector3(3.0f, 0.06f, 0.04f), mats["LED_Cyan"]);

            // Bonus [B] 3.3: Live Render Texture Security Monitor Screen on Desk
            CreateBox("MonitorStand", deskRoot.transform, new Vector3(0, 1.45f, -0.1f), new Vector3(0.14f, 0.65f, 0.12f), mats["DarkMetal"]);
            CreateBox("MonitorBezel", deskRoot.transform, new Vector3(0, 1.88f, -0.05f), new Vector3(1.95f, 1.05f, 0.08f), mats["DarkMetal"]);
            GameObject screen = CreateBox("MonitorScreen_RenderTexture", deskRoot.transform, new Vector3(0, 1.88f, 0.0f), new Vector3(1.82f, 0.92f, 0.02f), mats["SecurityMonitor"], false);
            screen.transform.localScale = new Vector3(-1.82f, 0.92f, 0.02f);

            // Overhead Security Camera rendering live to ShowroomSecurityRT
            GameObject secCamObj = new GameObject("SecurityCamera_RT");
            secCamObj.transform.position = new Vector3(-8.2f, 4.3f, 7.8f);
            secCamObj.transform.LookAt(new Vector3(0f, 0.8f, 0f));
            Camera secCam = secCamObj.AddComponent<Camera>();
            secCam.fieldOfView = 48f;
            secCam.targetTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/Textures/ShowroomSecurityRT.renderTexture");
            secCam.depth = -5;
        }

        private static void BuildPolyHavenShowroomLounge(Dictionary<string, Material> mats)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            GameObject loungeRoot = new GameObject("VIPShowroomLounge_PolyHaven");

            // Create URP/Lit materials for Poly Haven Armchair (pillow + legs) and Potted Plant (pot + leaves)
            Material MakePHMat(string name, string diffPath, string normPath, float smooth = 0.45f)
            {
                string matPath = $"Assets/Materials/Mat_PH_{name}.mat";
                Material m = new Material(urpLit);
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                var norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (diff != null) m.SetTexture("_BaseMap", diff);
                if (norm != null) { m.SetTexture("_BumpMap", norm); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", smooth);
                AssetDatabase.CreateAsset(m, matPath);
                return m;
            }

            Material chairPillowMat = MakePHMat("ChairPillow",
                "Assets/External/PolyHaven/modern_arm_chair_01/textures/modern_arm_chair_01_pillow_diff_1k.png",
                "Assets/External/PolyHaven/modern_arm_chair_01/textures/modern_arm_chair_01_pillow_nor_gl_1k.png", 0.30f);
            Material chairLegsMat = MakePHMat("ChairLegs",
                "Assets/External/PolyHaven/modern_arm_chair_01/textures/modern_arm_chair_01_legs_diff_1k.png",
                "Assets/External/PolyHaven/modern_arm_chair_01/textures/modern_arm_chair_01_legs_nor_gl_1k.png", 0.55f);

            Material plantPotMat = MakePHMat("PlantPot",
                "Assets/External/PolyHaven/potted_plant_01/textures/potted_plant_01_pot_diff_1k.png",
                "Assets/External/PolyHaven/potted_plant_01/textures/potted_plant_01_pot_nor_gl_1k.png", 0.40f);
            Material plantLeafMat = MakePHMat("PlantLeaves",
                "Assets/External/PolyHaven/potted_plant_01/textures/potted_plant_01_leaves_diff_1k.png",
                "Assets/External/PolyHaven/potted_plant_01/textures/potted_plant_01_leaves_nor_gl_1k.png", 0.35f);

            // Place 2 Designer Armchairs + Dark Glass Coffee Table in VIP Lounge (-7.6, 0, -6.2)
            GameObject chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/External/PolyHaven/modern_arm_chair_01/modern_arm_chair_01.fbx");
            if (chairPrefab != null)
            {
                (Vector3 pos, float rotY)[] chairSpots =
                {
                    (new Vector3(-7.8f, 0f, -6.8f),  38f),
                    (new Vector3(-6.0f, 0f, -8.2f),  12f),
                    (new Vector3(-8.4f, 0f,  5.8f), 135f),
                };
                for (int i = 0; i < chairSpots.Length; i++)
                {
                    GameObject ch = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
                    PrefabUtility.UnpackPrefabInstance(ch, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    ch.name = $"VIP_Armchair_{i + 1}";
                    ch.transform.SetParent(loungeRoot.transform, false);
                    ch.transform.position = chairSpots[i].pos;
                    ch.transform.rotation = Quaternion.Euler(0f, chairSpots[i].rotY, 0f);
                    ch.transform.localScale = Vector3.one * 1.15f;
                    foreach (var r in ch.GetComponentsInChildren<Renderer>(true))
                    {
                        var matsArr = r.sharedMaterials;
                        for (int m = 0; m < matsArr.Length; m++)
                        {
                            string mn = matsArr[m] != null ? matsArr[m].name.ToLower() : r.name.ToLower();
                            matsArr[m] = mn.Contains("leg") || mn.Contains("wood") ? chairLegsMat : chairPillowMat;
                        }
                        r.sharedMaterials = matsArr;
                    }
                }
            }

            // Place Poly Haven VIP Luxury Sofa + Coffee Table + Studio Flood Lights + Planter Boxes!
            void PlacePHModel(string fbxPath, string matName, string diffPath, float smooth, (Vector3 pos, float rotY, float scale)[] placements)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (prefab == null) return;
                Material m = MakePHMat(matName, diffPath, "", smooth);
                for (int i = 0; i < placements.Length; i++)
                {
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    inst.name = $"{matName}_{i + 1}";
                    inst.transform.SetParent(loungeRoot.transform, false);
                    inst.transform.position = placements[i].pos;
                    inst.transform.rotation = Quaternion.Euler(0f, placements[i].rotY, 0f);
                    inst.transform.localScale = Vector3.one * placements[i].scale;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        var arr = new Material[r.sharedMaterials.Length];
                        for (int k = 0; k < arr.Length; k++) arr[k] = m;
                        r.sharedMaterials = arr;
                    }
                }
            }

            // Luxury VIP Sofa + Coffee Table in Back-Left Lounge of Grand Pavilion
            PlacePHModel("Assets/External/PolyHaven/sofa_03/sofa_03.fbx", "VIP_Sofa",
                "Assets/External/PolyHaven/sofa_03/textures/sofa_03_diff_1k.jpg", 0.25f,
                new[] { (new Vector3(-11.2f, 0f, -9.8f), 32f, 1.35f) });

            PlacePHModel("Assets/External/PolyHaven/CoffeeTable_01/CoffeeTable_01.fbx", "VIP_CoffeeTable",
                "Assets/External/PolyHaven/CoffeeTable_01/textures/CoffeeTable_01_diff_1k.jpg", 0.55f,
                new[] { (new Vector3(-9.6f, 0f, -8.4f), 32f, 1.25f) });

            // Automotive Photography Studio Flood Lights aimed at the Ferrari 458 Spider!
            PlacePHModel("Assets/External/PolyHaven/flood_lights/flood_lights.fbx", "Studio_FloodLight",
                "Assets/External/PolyHaven/flood_lights/textures/flood_lights_diff_1k.jpg", 0.65f,
                new[]
                {
                    (new Vector3(-4.8f, 0f, -4.4f),  48f, 1.15f),
                    (new Vector3( 4.8f, 0f, -4.4f), -48f, 1.15f),
                });

            // Architectural Planter Boxes flanking the entrance & gallery
            PlacePHModel("Assets/External/PolyHaven/planter_box_01/planter_box_01.fbx", "Showroom_PlanterBox",
                "Assets/External/PolyHaven/planter_box_01/textures/planter_box_01_diff_1k.jpg", 0.35f,
                new[]
                {
                    (new Vector3(-5.8f, 0f, 12.2f), 0f, 1.25f),
                    (new Vector3( 5.8f, 0f, 12.2f), 0f, 1.25f),
                });

            // Place 4 Lush Architectural Potted Plants framing the gallery
            GameObject plantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/External/PolyHaven/potted_plant_01/potted_plant_01.fbx");
            if (plantPrefab != null)
            {
                Vector3[] plantSpots =
                {
                    new Vector3(-14.6f, 0f, -11.6f),
                    new Vector3( 14.6f, 0f, -11.6f),
                    new Vector3( -4.4f, 0f,  12.4f),
                    new Vector3(  4.4f, 0f,  12.4f),
                };
                for (int i = 0; i < plantSpots.Length; i++)
                {
                    GameObject pl = (GameObject)PrefabUtility.InstantiatePrefab(plantPrefab);
                    PrefabUtility.UnpackPrefabInstance(pl, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    pl.name = $"ShowroomPlant_{i + 1}";
                    pl.transform.SetParent(loungeRoot.transform, false);
                    pl.transform.position = plantSpots[i];
                    pl.transform.rotation = Quaternion.Euler(0f, i * 75f, 0f);
                    pl.transform.localScale = Vector3.one * 2.2f;
                    foreach (var r in pl.GetComponentsInChildren<Renderer>(true))
                    {
                        var matsArr = r.sharedMaterials;
                        for (int m = 0; m < matsArr.Length; m++)
                        {
                            string mn = matsArr[m] != null ? matsArr[m].name.ToLower() : r.name.ToLower();
                            matsArr[m] = mn.Contains("pot") || mn.Contains("soil") ? plantPotMat : plantLeafMat;
                        }
                        r.sharedMaterials = matsArr;
                    }
                }
            }
        }

        private static void BuildPhysicsAndParticles(Dictionary<string, Material> mats, AudioSource sfxSrc, AudioClip impactClip)
        {
            // Impact Sparks ParticleSystem shared by physics props
            GameObject sparksObj = new GameObject("PhysicsImpactSparks");
            ParticleSystem sparksPS = sparksObj.AddComponent<ParticleSystem>();
            var sm = sparksPS.main;
            sm.playOnAwake = false;
            sm.startLifetime = 0.45f;
            sm.startSpeed = 3.5f;
            sm.startSize = 0.09f;
            sm.startColor = new Color(0.2f, 0.9f, 1f, 1f);
            sm.gravityModifier = 0.8f;
            var sem = sparksPS.emission;
            sem.enabled = false;
            var ssh = sparksPS.shape;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = 0.08f;
            sparksObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["LED_Cyan"];

            // Interactive Physics Showcase Zone (Front-Right of Grand Showroom)
            GameObject physRoot = new GameObject("InteractivePhysicsZone");
            physRoot.transform.position = new Vector3(9.5f, 0f, 7.8f);
            CreateBox("PhysicsMat", physRoot.transform, new Vector3(0, 0.02f, 0), new Vector3(3.4f, 0.04f, 3.4f), mats["CarbonAero"]);

            // Grounded realistic metallic & carbon fiber display spheres on the showroom physics tray
            Vector3[] ballOffsets =
            {
                new Vector3(-0.75f, 0.24f, -0.55f),
                new Vector3( 0.65f, 0.24f, -0.45f),
                new Vector3(-0.30f, 0.24f,  0.65f),
                new Vector3( 0.72f, 0.24f,  0.55f)
            };
            for (int i = 0; i < ballOffsets.Length; i++)
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = $"PhysicsProp_Orb_{i + 1}";
                orb.transform.SetParent(physRoot.transform, false);
                orb.transform.localPosition = ballOffsets[i];
                orb.transform.localScale = Vector3.one * 0.38f;
                orb.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? mats["AlloyRim"] : mats["CarbonAero"];

                Rigidbody rb = orb.AddComponent<Rigidbody>();
                rb.mass = 1.4f;
                rb.linearDamping = 0.35f;
                rb.angularDamping = 0.4f;

                var prop = orb.AddComponent<InteractivePhysicsProp>();
                prop.sfxSource = sfxSrc;
                prop.impactClip = impactClip;
                prop.impactSparks = sparksPS;
                prop.glowRenderer = orb.GetComponent<Renderer>();

                var inter = orb.AddComponent<CarShowroomInteractable>();
                inter.action = CarInteractAction.KickPhysicsProp;
                inter.promptLabel = "Launch Physics Orb (Rigidbody Impulse)";
            }

            // Stage Atmospheric Dust / Light-Mote Particle System around the Central Car
            GameObject fogObj = new GameObject("StageAtmosphericParticles");
            fogObj.transform.position = new Vector3(0f, 1.2f, 0f);
            ParticleSystem fogPS = fogObj.AddComponent<ParticleSystem>();
            var fm = fogPS.main;
            fm.loop = true;
            fm.startLifetime = 6.5f;
            fm.startSpeed = 0.16f;
            fm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
            fm.startColor = new Color(0.75f, 0.92f, 1f, 0.45f);
            fm.maxParticles = 160;
            var fem = fogPS.emission;
            fem.rateOverTime = 22f;
            var fsh = fogPS.shape;
            fsh.shapeType = ParticleSystemShapeType.ConeVolume;
            fsh.radius = 4.2f;
            fsh.length = 2.4f;
            fogObj.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["LED_Cyan"];
        }

        private static (Light dirLight, Volume postVol) BuildLightingAndPostProcessing()
        {
            GameObject lightRoot = new GameObject("ShowroomLighting");

            // 1. Directional Light (Warm Twilight Key Light with tuned real-time shadow bias)
            GameObject dirObj = new GameObject("DirectionalLight_Key");
            dirObj.transform.SetParent(lightRoot.transform);
            dirObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            Light dir = dirObj.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.color = new Color(1.0f, 0.95f, 0.88f);
            dir.intensity = 1.45f;
            dir.shadows = LightShadows.Soft;
            dir.shadowStrength = 0.82f;
            dir.shadowBias = 0.04f;
            dir.shadowNormalBias = 0.35f;

            // 2. Overhead Showroom Spot Lights focused on the Ferrari 458 + Exhibition Bay Cars (Lada VAZ-2107 & Sapphire Ferrari)
            (Vector3 pos, Vector3 target)[] spotConfigs =
            {
                (new Vector3( 3.8f, 6.2f,  3.8f), new Vector3( 0.0f, 0.6f,  0.0f)),
                (new Vector3(-3.8f, 6.2f,  3.8f), new Vector3( 0.0f, 0.6f,  0.0f)),
                (new Vector3( 3.8f, 6.2f, -3.8f), new Vector3( 0.0f, 0.6f,  0.0f)),
                (new Vector3(-3.8f, 6.2f, -3.8f), new Vector3( 0.0f, 0.6f,  0.0f)),
                (new Vector3(-9.2f, 6.4f,  0.5f), new Vector3(-9.2f, 0.7f, -0.5f)), // Lada VAZ-2107 spotlight
                (new Vector3( 9.2f, 6.4f,  0.5f), new Vector3( 9.2f, 0.7f, -0.5f)), // Sapphire Ferrari spotlight
            };
            for (int i = 0; i < spotConfigs.Length; i++)
            {
                GameObject sp = new GameObject($"ShowroomSpot_{i + 1}");
                sp.transform.SetParent(lightRoot.transform);
                sp.transform.position = spotConfigs[i].pos;
                sp.transform.LookAt(spotConfigs[i].target);
                Light l = sp.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = (i % 2 == 0) ? new Color(1f, 0.96f, 0.90f) : new Color(0.88f, 0.95f, 1f);
                l.intensity = 34f;
                l.range = 16f;
                l.spotAngle = 60f;
                l.shadows = (i == 0) ? LightShadows.Soft : LightShadows.None;
                l.shadowBias = 0.04f;
            }

            // 3. Point Lights (Turntable Cyan Underglow + Architectural Gallery Wall Fill)
            (Vector3 pos, Color col, float inten, float range)[] ptConfigs =
            {
                (new Vector3( 0.0f, 0.65f,  0.0f), new Color(0.15f, 0.82f, 1.0f), 4.5f, 7.5f),
                (new Vector3(-7.5f, 3.2f, -6.5f), new Color(1.0f, 0.86f, 0.72f), 8.0f, 12f),
                (new Vector3( 7.5f, 3.2f, -6.5f), new Color(1.0f, 0.86f, 0.72f), 8.0f, 12f),
                (new Vector3( 7.2f, 3.2f,  3.5f), new Color(0.70f, 0.88f, 1.0f), 7.5f, 11f)
            };
            for (int i = 0; i < ptConfigs.Length; i++)
            {
                GameObject po = new GameObject($"ShowroomPoint_{i + 1}");
                po.transform.SetParent(lightRoot.transform);
                po.transform.position = ptConfigs[i].pos;
                Light l = po.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = ptConfigs[i].col;
                l.intensity = ptConfigs[i].inten;
                l.range = ptConfigs[i].range;
                l.lightmapBakeType = LightmapBakeType.Mixed;
            }

            // 4. Light Probe Group (3D Grid for Mixed Lighting on Dynamic Car & Guide)
            GameObject lpObj = new GameObject("ShowroomLightProbes");
            lpObj.transform.SetParent(lightRoot.transform);
            LightProbeGroup lpg = lpObj.AddComponent<LightProbeGroup>();
            var probes = new List<Vector3>();
            for (int x = -8; x <= 8; x += 4)
            {
                for (int z = -8; z <= 8; z += 4)
                {
                    probes.Add(new Vector3(x, 0.8f, z));
                    probes.Add(new Vector3(x, 3.2f, z));
                }
            }
            lpg.probePositions = probes.ToArray();

            // 5. Reflection Probe directly over the Sports Car
            GameObject rpObj = new GameObject("ShowroomReflectionProbe");
            rpObj.transform.SetParent(lightRoot.transform);
            rpObj.transform.position = new Vector3(0f, 1.45f, 0f);
            ReflectionProbe rp = rpObj.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.size = new Vector3(24f, 6f, 24f);
            rp.resolution = 256;
            rp.intensity = 1.15f;

            // 6. Global Post-Processing Volume (ACES Tonemapping + Bloom + Vignette + Color Adjustments)
            GameObject volObj = new GameObject("GlobalPostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.68f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.42f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.18f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(8f);

            AssetDatabase.CreateAsset(profile, "Assets/Settings/ShowroomPostProcessProfile.asset");
            vol.sharedProfile = profile;

            return (dir, vol);
        }

        private static void BuildCameraAndUI(Transform carRoot, CarShowcaseController showcase, Light dirLight, Volume postVol, AudioSource ambientSrc)
        {
            // De Casteljau Bezier Cinematic Camera Rail
            GameObject railObj = new GameObject("BezierCameraRail");
            BezierCurve rail = railObj.AddComponent<BezierCurve>();
            rail.closedLoop = true;
            rail.controlPoints = new List<Vector3>
            {
                new Vector3( 5.8f, 1.65f,  5.2f),
                new Vector3( 7.0f, 2.65f,  0.5f),
                new Vector3( 5.8f, 3.10f, -4.8f),
                new Vector3( 0.0f, 2.40f, -6.2f),

                new Vector3(-5.8f, 1.85f, -5.0f),
                new Vector3(-7.0f, 1.35f,  0.0f),
                new Vector3(-5.5f, 1.55f,  5.2f),

                new Vector3(-2.5f, 2.25f,  6.8f),
                new Vector3( 2.8f, 1.50f,  6.8f),
                new Vector3( 5.8f, 1.65f,  5.2f),
            };

            // Main Camera with URP Post-Processing + FXAA + AudioListener + Player Trigger Collider
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(-5.4f, 1.72f, 6.4f);
            camObj.transform.LookAt(new Vector3(0f, 0.85f, 0f));

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.useOcclusionCulling = true;

            var urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            camObj.AddComponent<AudioListener>();

            // Small kinematic Rigidbody + SphereCollider so walking near AutomaticGlassDoors fires OnTriggerEnter!
            SphereCollider playerCol = camObj.AddComponent<SphereCollider>();
            playerCol.radius = 0.45f;
            Rigidbody playerRb = camObj.AddComponent<Rigidbody>();
            playerRb.isKinematic = true;
            playerRb.useGravity = false;

            ShowroomCameraController camCtrl = camObj.AddComponent<ShowroomCameraController>();
            camCtrl.cameraRail = rail;
            camCtrl.carFocusTarget = carRoot;

            RaycastInteractor interactor = camObj.AddComponent<RaycastInteractor>();
            interactor.targetCamera = cam;

            // UI & Debug Manager
            GameObject uiObj = new GameObject("ShowroomUIManager");
            ShowroomUIManager uiMgr = uiObj.AddComponent<ShowroomUIManager>();
            uiMgr.cameraController = camCtrl;
            uiMgr.raycastInteractor = interactor;
            uiMgr.carController = showcase;
            uiMgr.mainDirectionalLight = dirLight;
            uiMgr.postProcessVolume = postVol;
            uiMgr.ambientAudio = ambientSrc;
        }
    }
}
