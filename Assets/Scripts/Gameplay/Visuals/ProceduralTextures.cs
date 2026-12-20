using System.Collections.Generic;
using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Generated textures, cached per key in this instance (design 15.1, 16).</summary>
    public sealed class ProceduralTextures
    {
        readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>(16);
        readonly List<Texture2D> generated = new List<Texture2D>(16);
        Sprite roundedSprite, circleSprite, whiteSprite;

        Texture2D NewTex(int w, int h, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            generated.Add(t);
            return t;
        }

        /// <summary>White RGB, alpha 1 at the centre falling to 0 at the edge.</summary>
        public Texture2D Radial()
        {
            if (cache.TryGetValue("radial", out var t)) return t;
            const int n = 64;
            t = NewTex(n, n, "Radial");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * d * d * (3 - 2 * d)));
                }
            t.SetPixels32(px); t.Apply(false, true);
            cache["radial"] = t;
            return t;
        }

        public Texture2D SoftDot()
        {
            if (cache.TryGetValue("dot", out var t)) return t;
            const int n = 32;
            t = NewTex(n, n, "SoftDot");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(d, 1.5f)));
                }
            t.SetPixels32(px); t.Apply(false, true);
            cache["dot"] = t;
            return t;
        }

        /// <summary>64×64 rounded rect (radius 16) as a 9-sliced sprite with border 20.</summary>
        public Sprite RoundedRect()
        {
            if (roundedSprite != null) return roundedSprite;
            const int n = 64; const float r = 16f;
            var t = NewTex(n, n, "RoundedRect");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            t.SetPixels32(px); t.Apply(false, true);
            roundedSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
            return roundedSprite;
        }

        public Sprite Circle()
        {
            if (circleSprite != null) return circleSprite;
            const int n = 128;
            var t = NewTex(n, n, "Circle");
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(r - d)));
                }
            t.SetPixels32(px); t.Apply(false, true);
            circleSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return circleSprite;
        }

        public Sprite White()
        {
            if (whiteSprite != null) return whiteSprite;
            var t = NewTex(4, 4, "White");
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(false, true);
            whiteSprite = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            return whiteSprite;
        }

        public Texture2D VerticalGradient(string key, Color32 top, Color32 bottom)
        {
            if (cache.TryGetValue("grad:" + key, out var t)) return t;
            const int h = 128;
            t = NewTex(4, h, "Gradient_" + key);
            var px = new Color32[4 * h];
            for (int y = 0; y < h; y++)
            {
                var c = Color32.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            t.SetPixels32(px); t.Apply(false, true);
            cache["grad:" + key] = t;
            return t;
        }

        /// <summary>Left-to-right gradient (for HUD banners).</summary>
        public Texture2D HorizontalGradient(string key, Color32 left, Color32 right)
        {
            if (cache.TryGetValue("hgrad:" + key, out var t)) return t;
            const int w = 128;
            t = NewTex(w, 4, "HGradient_" + key);
            var px = new Color32[w * 4];
            for (int x = 0; x < w; x++)
            {
                var c = Color32.Lerp(left, right, x / (float)(w - 1));
                for (int y = 0; y < 4; y++) px[y * w + x] = c;
            }
            t.SetPixels32(px); t.Apply(false, true);
            cache["hgrad:" + key] = t;
            return t;
        }

        /// <summary>
        /// Tileable grey-scale sand detail (wind ripples plus grain), multiplied with vertex colours.
        /// Values stay around 0.8–1.05 so colours keep their palette.
        /// </summary>
        public Texture2D Sand()
        {
            if (cache.TryGetValue("sand", out var t)) return t;
            const int n = 256;
            t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "SandDetail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            generated.Add(t);
            var px = new Color32[n * n];
            var rng = new System.Random(1234);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    // ripples: tileable sines across v with a gentle tileable wobble
                    float wob = 0.06f * Mathf.Sin(u * Mathf.PI * 2f * 2f) + 0.03f * Mathf.Sin(u * Mathf.PI * 2f * 5f + 1.3f);
                    float r1 = Mathf.Sin((v + wob) * Mathf.PI * 2f * 9f);
                    float r2 = Mathf.Sin((v * 1.0f - u * 1.0f + wob * 0.5f) * Mathf.PI * 2f * 4f);
                    float ripple = 0.5f + 0.5f * (0.7f * r1 + 0.3f * r2);
                    ripple = ripple * ripple;
                    float grain = (float)rng.NextDouble();
                    float val = 0.82f + 0.16f * ripple + 0.07f * (grain - 0.5f);
                    byte b = (byte)Mathf.Clamp(val * 255f, 0f, 255f);
                    px[y * n + x] = new Color32(b, b, (byte)Mathf.Clamp(val * 250f, 0f, 255f), 255);
                }
            t.SetPixels32(px); t.Apply(true, true);
            cache["sand"] = t;
            return t;
        }

        /// <summary>Tileable stone block texture with mortar lines and speckle.</summary>
        public Texture2D Stone()
        {
            if (cache.TryGetValue("stone", out var t)) return t;
            const int n = 128;
            t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "StoneDetail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            generated.Add(t);
            var px = new Color32[n * n];
            var rng = new System.Random(99);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int row = y / 32;
                    int xo = (x + (row % 2) * 32) % n;
                    bool mortar = (y % 32) < 2 || (xo % 64) < 2;
                    float s = (float)rng.NextDouble();
                    float val = mortar ? 0.62f : 0.9f + 0.1f * (s - 0.5f) + 0.05f * Mathf.Sin(x * 0.3f) * Mathf.Sin(y * 0.21f);
                    byte b = (byte)Mathf.Clamp(val * 255f, 0f, 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px); t.Apply(true, true);
            cache["stone"] = t;
            return t;
        }

        /// <summary>User image from Resources/WorldPreviews if present, else a themed gradient.</summary>
        public Texture2D WorldPreview(WorldDefinition def)
        {
            string key = "world:" + def.previewKey;
            if (cache.TryGetValue(key, out var t)) return t;
            var user = Resources.Load<Texture2D>("WorldPreviews/" + def.previewKey);
            if (user != null && user.width > 0 && user.height > 0) { cache[key] = user; return user; }

            if (def.id == "neon")
            {
                const int w = 64, h = 128;
                t = NewTex(w, h, "Preview_neon");
                var px = new Color32[w * h];
                var cyan = DesertPalette.Hex(0x00F0FF); var mag = DesertPalette.Hex(0xFF2BD6);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = Color32.Lerp(def.bottom, def.top, y / (float)(h - 1));
                        if (y % 16 < 2) c = cyan;
                        else if (x % 16 < 2) c = mag;
                        px[y * w + x] = c;
                    }
                t.SetPixels32(px); t.Apply(false, true);
            }
            else t = VerticalGradient(def.id, def.top, def.bottom);
            cache[key] = t;
            return t;
        }

        public void Dispose()
        {
            for (int i = 0; i < generated.Count; i++) if (generated[i] != null) Object.Destroy(generated[i]);
            generated.Clear(); cache.Clear();
            if (roundedSprite != null) Object.Destroy(roundedSprite);
            if (circleSprite != null) Object.Destroy(circleSprite);
            if (whiteSprite != null) Object.Destroy(whiteSprite);
        }
    }
}
