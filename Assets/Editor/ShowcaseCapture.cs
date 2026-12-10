using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Showroom.Interaction;

namespace Showroom.EditorTools
{
    public static class ShowcaseCapture
    {
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/CarShowroom.unity", OpenSceneMode.Single);

            string mediaDir = Path.GetFullPath("Docs/Media");
            string framesDir = "/tmp/showroom_gif_frames";
            Directory.CreateDirectory(mediaDir);
            if (Directory.Exists(framesDir)) Directory.Delete(framesDir, true);
            Directory.CreateDirectory(framesDir);

            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ShowcaseCapture] Main Camera not found!");
                return;
            }

            // Ensure ReflectionProbe updates once before capture + warm-up render pass
            var probe = Object.FindFirstObjectByType<ReflectionProbe>();
            if (probe != null) probe.RenderProbe();
            cam.Render();

            // 1. Hero 3/4 Perspective Showcase View
            cam.orthographic = false;
            cam.fieldOfView = 50f;
            cam.transform.position = new Vector3(-4.5f, 1.55f, 4.8f);
            cam.transform.LookAt(new Vector3(0f, 0.72f, 0f));
            RenderCameraToPNG(cam, Path.Combine(mediaDir, "screenshot_1_hero.png"), 1280, 720);

            // 2. Hologram/Dissolve Shader + Open Supercar Doors View
            var carCtrl = Object.FindFirstObjectByType<CarShowcaseController>();
            if (carCtrl != null)
            {
                if (carCtrl.leftDoorPivot != null) carCtrl.leftDoorPivot.localRotation = Quaternion.Euler(0f, -18f, -55f);
                if (carCtrl.rightDoorPivot != null) carCtrl.rightDoorPivot.localRotation = Quaternion.Euler(0f, 18f, 55f);
                if (carCtrl.hologramMaterial != null) carCtrl.hologramMaterial.SetFloat("_DissolveAmount", 0.24f);
                if (carCtrl.paintRenderers != null && carCtrl.hologramMaterial != null)
                {
                    foreach (var r in carCtrl.paintRenderers)
                        if (r != null) r.sharedMaterial = carCtrl.hologramMaterial;
                }
            }
            cam.transform.position = new Vector3(4.2f, 1.55f, 4.4f);
            cam.transform.LookAt(new Vector3(0f, 0.82f, 0f));
            RenderCameraToPNG(cam, Path.Combine(mediaDir, "screenshot_2_hologram_doors.png"), 1280, 720);

            // Restore Car Paint + Close Doors
            if (carCtrl != null)
            {
                if (carCtrl.leftDoorPivot != null) carCtrl.leftDoorPivot.localRotation = Quaternion.identity;
                if (carCtrl.rightDoorPivot != null) carCtrl.rightDoorPivot.localRotation = Quaternion.identity;
                if (carCtrl.paintRenderers != null && carCtrl.carPaintMaterial != null)
                {
                    carCtrl.carPaintMaterial.SetColor("_BaseColor", new Color(0.05f, 0.24f, 0.72f)); // Sapphire Blue for blueprint view
                    foreach (var r in carCtrl.paintRenderers)
                        if (r != null) r.sharedMaterial = carCtrl.carPaintMaterial;
                }
            }

            // 3. Orthographic Technical Blueprint View (unobstructed inside 6.8m gallery)
            cam.orthographic = true;
            cam.orthographicSize = 3.5f;
            cam.transform.position = new Vector3(4.8f, 3.6f, 4.8f);
            cam.transform.LookAt(new Vector3(0f, 0.65f, 0f));
            RenderCameraToPNG(cam, Path.Combine(mediaDir, "screenshot_3_ortho_blueprint.png"), 1280, 720);

            // Restore Crimson Red & Perspective for Gallery Wide Shot + Turntable GIF frames
            if (carCtrl != null && carCtrl.carPaintMaterial != null)
            {
                carCtrl.carPaintMaterial.SetColor("_BaseColor", new Color(0.78f, 0.06f, 0.10f));
            }
            cam.orthographic = false;
            cam.fieldOfView = 58f;

            // 4. Wide Architectural Gallery View (Digital Wall + Reception RenderTexture Monitor + Showroom Guide + Ceiling Halo)
            cam.transform.position = new Vector3(-7.6f, 2.35f, 8.2f);
            cam.transform.LookAt(new Vector3(0.8f, 1.35f, -3.5f));
            RenderCameraToPNG(cam, Path.Combine(mediaDir, "screenshot_4_gallery_wide.png"), 1280, 720);

            // 5. Capture 20 smooth turntable orbit frames for animated README GIF (640x360)
            var tt = GameObject.Find("TurntableRoot");
            cam.fieldOfView = 50f;
            for (int i = 0; i < 20; i++)
            {
                float ang = (i / 20f) * Mathf.PI * 2f;
                cam.transform.position = new Vector3(Mathf.Sin(ang) * 5.8f, 1.75f + Mathf.Sin(ang * 2f) * 0.25f, Mathf.Cos(ang) * 5.8f);
                cam.transform.LookAt(new Vector3(0f, 0.85f, 0f));
                if (tt != null) tt.transform.rotation = Quaternion.Euler(0f, i * 18f, 0f);
                RenderCameraToPNG(cam, Path.Combine(framesDir, $"frame_{i:D2}.png"), 640, 360);
            }

            Debug.Log("[ShowcaseCapture] Captured 4 screenshots and 20 GIF frames!");
        }

        private static void RenderCameraToPNG(Camera cam, string path, int width, int height)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
