using UnityEngine;

namespace Showroom.Textures
{
    /// <summary>
    /// Procedural Texture Generator in C# (Lecture 03 - Texture Mapping).
    /// Generates a Perlin noise + architectural geometric tile Texture2D at runtime with
    /// explicit Trilinear filtering, mipmaps, and Anisotropic filtering enabled.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class ProceduralTextureGenerator : MonoBehaviour
    {
        public int resolution = 256;
        public float noiseScale = 6.5f;
        public Color colorA = new Color(0.10f, 0.14f, 0.22f);
        public Color colorB = new Color(0.18f, 0.65f, 0.85f);
        public Color accentLine = new Color(0.95f, 0.22f, 0.24f);

        private void Start()
        {
            ApplyProceduralTexture();
        }

        public void ApplyProceduralTexture()
        {
            Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true);
            tex.name = "Procedural_PerlinShowroomPanel";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;

            Color[] pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (float)resolution;
                    float v = y / (float)resolution;

                    // Multi-octave Perlin noise
                    float n = Mathf.PerlinNoise(u * noiseScale, v * noiseScale) * 0.65f
                            + Mathf.PerlinNoise(u * noiseScale * 2.5f + 13.7f, v * noiseScale * 2.5f + 7.2f) * 0.35f;

                    // Subtle geometric checkerboard + diagonal accent line
                    int cx = Mathf.FloorToInt(u * 8f);
                    int cy = Mathf.FloorToInt(v * 8f);
                    float checker = ((cx + cy) % 2 == 0) ? 0.10f : 0.0f;

                    float diag = Mathf.Abs(((u + v) * 4f) % 1f - 0.5f);
                    float line = diag < 0.03f ? 1f : 0f;

                    Color c = Color.Lerp(colorA, colorB, Mathf.Clamp01(n * 0.85f + checker));
                    c = Color.Lerp(c, accentLine, line * 0.65f);
                    pixels[y * resolution + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);

            Renderer rend = GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                if (rend.material.HasProperty("_BaseMap"))
                {
                    rend.material.SetTexture("_BaseMap", tex);
                }
                else
                {
                    rend.material.mainTexture = tex;
                }
            }
        }
    }
}
