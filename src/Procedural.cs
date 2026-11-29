using System;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Ronin.Rain
{
    internal static class Procedural
    {
        internal static Texture2D RainStreak(int w = 16, int h = 128)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(w * h);
            for (int y = 0; y < h; y++)
            {
                float ty = (float)y / (h - 1);
                float band = Mathf.Pow(Mathf.Sin(ty * Mathf.PI), 0.55f);
                float core = Mathf.Exp(-Mathf.Pow((ty - 0.5f) * 5.5f, 2f));
                for (int x = 0; x < w; x++)
                {
                    float tx = (float)x / (w - 1);
                    float edge = Mathf.Exp(-Mathf.Pow((tx - 0.5f) * 4f, 2f));
                    float a = Mathf.Clamp01((band * 0.5f + core * 0.45f) * edge);
                    px[y * w + x] = new Color(0.80f, 0.87f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        internal static Texture2D Ripple(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((float)x / (size - 1)) * 2f - 1f;
                    float dy = ((float)y / (size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.74f) * 16f, 2f));
                    float inner = Mathf.Exp(-Mathf.Pow((r - 0.34f) * 18f, 2f)) * 0.22f;
                    float a = Mathf.Clamp01((ring + inner) * (1f - Mathf.Clamp01((r - 0.9f) * 6f)));
                    px[y * size + x] = new Color(0.86f, 0.88f, 0.92f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Texture2D Clouds(int w = 512, int h = 256)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(w * h);
            var rnd = new System.Random(1337);
            float[] noise = new float[w * h];
            AddOctave(noise, w, h, 6, 0.55f, rnd);
            AddOctave(noise, w, h, 12, 0.28f, rnd);
            AddOctave(noise, w, h, 24, 0.14f, rnd);
            AddOctave(noise, w, h, 48, 0.07f, rnd);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                float pole = Mathf.Sin(v * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float n = noise[y * w + x];
                    float a = Mathf.Clamp01((n - 0.26f) * 1.7f);
                    a = a * a * (3f - 2f * a);
                    a *= 0.94f * Mathf.Lerp(0.55f, 1f, pole);
                    float shade = Mathf.Lerp(0.10f, 0.26f, n);
                    px[y * w + x] = new Color(shade, shade * 1.06f, shade * 1.22f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            return tex;
        }

        private static void AddOctave(float[] dst, int w, int h, int cells, float amp, System.Random rnd)
        {
            var grid = new float[cells * cells];
            for (int i = 0; i < grid.Length; i++) grid[i] = (float)rnd.NextDouble();
            for (int y = 0; y < h; y++)
            {
                float fy = (float)y / h * cells;
                int y0 = (int)fy;
                float ty = fy - y0;
                int y1 = (y0 + 1) % cells;
                for (int x = 0; x < w; x++)
                {
                    float fx = (float)x / w * cells;
                    int x0 = (int)fx;
                    float tx = fx - x0;
                    int x1 = (x0 + 1) % cells;
                    float v00 = grid[y0 * cells + x0];
                    float v10 = grid[y0 * cells + x1];
                    float v01 = grid[y1 * cells + x0];
                    float v11 = grid[y1 * cells + x1];
                    float sx = tx * tx * (3f - 2f * tx);
                    float sy = ty * ty * (3f - 2f * ty);
                    float a = Mathf.Lerp(v00, v10, sx);
                    float b = Mathf.Lerp(v01, v11, sx);
                    dst[y * w + x] += Mathf.Lerp(a, b, sy) * amp;
                }
            }
        }

        internal static Texture2D RainLine(int w = 32, int h = 128)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(w * h);
            for (int y = 0; y < h; y++)
            {
                float ty = (float)y / (h - 1);
                float vFade = Mathf.Pow(Mathf.Sin(ty * Mathf.PI), 0.35f);
                for (int x = 0; x < w; x++)
                {
                    float tx = (float)x / (w - 1);
                    float line = Mathf.Exp(-Mathf.Pow((tx - 0.5f) * 11f, 2f));
                    float a = Mathf.Clamp01(line * vFade * 0.9f);
                    px[y * w + x] = new Color(0.85f, 0.9f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Texture2D Mist(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            var rnd = new System.Random(7);
            float[] noise = new float[size * size];
            AddOctave(noise, size, size, 4, 0.50f, rnd);
            AddOctave(noise, size, size, 8, 0.30f, rnd);
            AddOctave(noise, size, size, 16, 0.20f, rnd);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((float)x / (size - 1)) * 2f - 1f;
                    float dy = ((float)y / (size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float radial = 1f - Mathf.SmoothStep(0.45f, 1f, r);
                    float a = Mathf.Clamp01((noise[y * size + x] - 0.32f) * 2.1f) * radial;
                    a = a * a * (3f - 2f * a) * 0.55f;
                    px[y * size + x] = new Color(0.56f, 0.62f, 0.72f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Mesh CloudDome(int seg, int rings, float radius)
        {
            var mesh = new Mesh();
            mesh.name = "RoninRainCloudDome";
            var verts = new Vector3[(seg + 1) * (rings + 1)];
            var uvs = new Vector2[(seg + 1) * (rings + 1)];
            var tris = new int[seg * rings * 6];
            int vi = 0;
            for (int y = 0; y <= rings; y++)
            {
                float v = (float)y / rings;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= seg; x++)
                {
                    float u = (float)x / seg;
                    float theta = u * Mathf.PI * 2f;
                    verts[vi] = new Vector3(
                        -Mathf.Sin(phi) * Mathf.Cos(theta) * radius,
                        Mathf.Cos(phi) * radius,
                        -Mathf.Sin(phi) * Mathf.Sin(theta) * radius);
                    uvs[vi] = new Vector2(u * 6f, v);
                    vi++;
                }
            }
            int ti = 0;
            for (int y = 0; y < rings; y++)
            {
                for (int x = 0; x < seg; x++)
                {
                    int a = y * (seg + 1) + x;
                    int b = a + 1;
                    int c = a + seg + 1;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Texture2D Shatter(int size = 96)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);
            float c = (size - 1) * 0.5f;
            var rnd = new System.Random(9091);

            for (int seg = 0; seg < 7; seg++)
            {
                float a0 = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float len = 0.25f + (float)rnd.NextDouble() * 0.55f;
                float radius = 0.55f + (float)rnd.NextDouble() * 0.30f;
                int steps = 22;
                for (int s = 0; s < steps; s++)
                {
                    float a = a0 + len * (s / (float)steps);
                    float wob = 1f + Mathf.Sin(s * 0.9f + seg) * 0.06f;
                    int cx = (int)(c + Mathf.Cos(a) * radius * wob * c);
                    int cy = (int)(c + Mathf.Sin(a) * radius * wob * c);
                    for (int y = cy - 1; y <= cy + 1; y++)
                    {
                        if (y < 0 || y >= size) continue;
                        for (int x = cx - 1; x <= cx + 1; x++)
                        {
                            if (x < 0 || x >= size) continue;
                            float dd = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                            float av = Mathf.Clamp01(1f - dd * 0.9f) * 0.55f;
                            int idx = y * size + x;
                            if (av > px[idx].a) px[idx] = new Color(0.74f, 0.78f, 0.86f, av);
                        }
                    }
                }
            }

            for (int d = 0; d < 46; d++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float rad = 0.10f + (float)rnd.NextDouble() * 0.85f;
                int cx = (int)(c + Mathf.Cos(ang) * rad * c);
                int cy = (int)(c + Mathf.Sin(ang) * rad * c);
                float rr = 1.0f + (float)rnd.NextDouble() * 3.2f;
                for (int y = (int)(cy - rr - 1); y <= (int)(cy + rr + 1); y++)
                {
                    if (y < 0 || y >= size) continue;
                    for (int x = (int)(cx - rr - 1); x <= (int)(cx + rr + 1); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        float dx = x - cx;
                        float dy = y - cy;
                        float dd = Mathf.Sqrt(dx * dx + dy * dy) / rr;
                        if (dd > 1f) continue;
                        float a = Mathf.Clamp01((1f - dd) * 0.85f);
                        int idx = y * size + x;
                        if (a > px[idx].a) px[idx] = new Color(0.80f, 0.84f, 0.90f, a);
                    }
                }
            }

            for (int d = 0; d < 10; d++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float rad = (float)rnd.NextDouble() * 0.35f;
                int cx = (int)(c + Mathf.Cos(ang) * rad * c);
                int cy = (int)(c + Mathf.Sin(ang) * rad * c);
                float rr = 1.5f + (float)rnd.NextDouble() * 2.5f;
                for (int y = (int)(cy - rr); y <= (int)(cy + rr); y++)
                {
                    if (y < 0 || y >= size) continue;
                    for (int x = (int)(cx - rr); x <= (int)(cx + rr); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        float dx = x - cx;
                        float dy = y - cy;
                        float dd = Mathf.Sqrt(dx * dx + dy * dy) / rr;
                        if (dd > 1f) continue;
                        float a = Mathf.Clamp01((1f - dd) * 0.5f);
                        int idx = y * size + x;
                        if (a > px[idx].a) px[idx] = new Color(0.90f, 0.93f, 0.98f, a);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Texture2D CarRipple(int size = 96)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            float c = (size - 1) * 0.5f;
            var rnd = new System.Random(5150);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.05f) continue;
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.62f) * 5.0f, 2f));
                    float core = Mathf.Exp(-r * r * 9f) * 0.55f;
                    float a = Mathf.Clamp01(ring * 0.85f + core);
                    if (r > 0.98f) a *= Mathf.Clamp01((1.05f - r) / 0.07f);
                    float shade = 0.72f + ring * 0.22f;
                    px[y * size + x] = new Color(shade, shade + 0.02f, shade + 0.05f, a);
                }
            }

            for (int d = 0; d < 26; d++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float rad = (float)rnd.NextDouble() * 0.55f;
                int cx = (int)(c + Mathf.Cos(ang) * rad * c);
                int cy = (int)(c + Mathf.Sin(ang) * rad * c);
                float rr = 1f + (float)rnd.NextDouble() * 2.0f;
                for (int y = (int)(cy - rr - 1); y <= (int)(cy + rr + 1); y++)
                {
                    if (y < 0 || y >= size) continue;
                    for (int x = (int)(cx - rr - 1); x <= (int)(cx + rr + 1); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        float dx = x - cx;
                        float dy = y - cy;
                        float dd = Mathf.Sqrt(dx * dx + dy * dy) / rr;
                        if (dd > 1f) continue;
                        float a = Mathf.Clamp01((1f - dd) * 0.9f);
                        px[y * size + x] = new Color(0.82f, 0.85f, 0.90f, a);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Texture2D DropSprite(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float yy = dy + 0.15f;
                    float wdt = 0.62f * Mathf.Sqrt(Mathf.Clamp01(1f - yy * yy));
                    if (yy > 0f) wdt *= Mathf.Clamp01(1f - 0.55f * yy);
                    float edge = Mathf.Abs(dx) / Mathf.Max(0.001f, wdt);
                    float inside = Mathf.Clamp01(1f - edge);
                    if (inside <= 0f) { px[y * size + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    float soft = Mathf.Pow(inside, 1.35f);
                    float rim = Mathf.Exp(-Mathf.Pow((edge - 0.90f) * 3.0f, 2f)) * 0.18f;
                    float hi = Mathf.Exp(-(Mathf.Pow((dx + 0.18f) * 4.2f, 2f) + Mathf.Pow((dy - 0.28f) * 4.2f, 2f))) * 0.16f;
                    float a = Mathf.Clamp01(soft * 0.46f + rim + hi);
                    if (yy > 0.80f) a *= Mathf.Clamp01((1.00f - yy) / 0.2f);
                    float shade = 0.52f + soft * 0.10f + rim * 0.55f + hi * 0.45f;
                    px[y * size + x] = new Color(shade, shade + 0.03f, shade + 0.07f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        internal static Texture2D LensDrops(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            var rnd = new System.Random(77);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);

            int count = 180;
            for (int d = 0; d < count; d++)
            {
                float cx = (float)rnd.NextDouble() * size;
                float cy = (float)rnd.NextDouble() * size;
                float r = 1.2f + (float)rnd.NextDouble() * 2.4f;
                for (int y = (int)(cy - r - 2); y <= (int)(cy + r + 2); y++)
                {
                    if (y < 0 || y >= size) continue;
                    for (int x = (int)(cx - r - 2); x <= (int)(cx + r + 2); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        float dx = x - cx;
                        float dy = y - cy;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (dist > 1.25f) continue;
                        float blob = Mathf.Exp(-dist * dist * 2.4f);
                        float rim = Mathf.Exp(-Mathf.Pow((dist - 0.85f) * 3.2f, 2f));
                        float a = Mathf.Clamp01(blob * 0.55f + rim * 0.45f);
                        int idx = y * size + x;
                        var c = px[idx];
                        float na = Mathf.Max(c.a, a);
                        px[idx] = new Color(0.85f + rim * 0.15f, 0.88f, 0.95f, na);
                    }
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        /// <summary>
        /// Tileable tangent-space normal map of water running down a surface.
        /// Vertical streaks + a few droplets. Encoded as R=A=X, G=B=Y so it
        /// decodes correctly both on DXT5nm platforms (A,G) and RGB platforms (R,G).
        /// </summary>
        internal static Texture2D StreakNormal(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Il2CppStructArray<Color>(size * size);
            var rnd = new System.Random(20261129);
            var h = new float[size * size];
            for (int i = 0; i < h.Length; i++) h[i] = 0.5f;

            int streaks = 54;
            for (int s = 0; s < streaks; s++)
            {
                float x0 = (float)rnd.NextDouble() * size;
                float len = (0.08f + (float)rnd.NextDouble() * 0.46f) * size;
                float y0 = (float)rnd.NextDouble() * size;
                float wid = 0.6f + (float)rnd.NextDouble() * 1.6f;
                float amp = 0.18f + (float)rnd.NextDouble() * 0.42f;
                int n = Mathf.Max(2, (int)len);
                for (int k = 0; k < n; k++)
                {
                    float t = (float)k / (n - 1);
                    float taper = Mathf.Sin(t * Mathf.PI);
                    float wobble = Mathf.Sin(t * 6f + s) * 0.6f;
                    int yy = (int)Mathf.Repeat(y0 + k, size);
                    float cx = x0 + wobble;
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int xx = (int)Mathf.Repeat(cx + dx, size);
                        float fall = Mathf.Exp(-Mathf.Pow(dx / wid, 2f));
                        h[yy * size + xx] += amp * taper * fall * 0.30f;
                    }
                }
            }

            for (int d = 0; d < 70; d++)
            {
                float cx = (float)rnd.NextDouble() * size;
                float cy = (float)rnd.NextDouble() * size;
                float r = 1.1f + (float)rnd.NextDouble() * 2.0f;
                float amp = 0.10f + (float)rnd.NextDouble() * 0.16f;
                int ri = (int)(r + 2f);
                for (int dy = -ri; dy <= ri; dy++)
                {
                    for (int dx = -ri; dx <= ri; dx++)
                    {
                        int xx = (int)Mathf.Repeat(cx + dx, size);
                        int yy = (int)Mathf.Repeat(cy + dy, size);
                        float q = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (q > 1.2f) continue;
                        h[yy * size + xx] += amp * Mathf.Exp(-q * q * 2.2f);
                    }
                }
            }

            float sharp = 3.0f;
            for (int y = 0; y < size; y++)
            {
                int yd = (y - 1 + size) % size;
                int yu = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xl = (x - 1 + size) % size;
                    int xr = (x + 1) % size;
                    float dhx = (h[y * size + xr] - h[y * size + xl]) * sharp;
                    float dhy = (h[yu * size + x] - h[yd * size + x]) * sharp;
                    float nx = -dhx, ny = -dhy;
                    float inv = 1f / Mathf.Sqrt(nx * nx + ny * ny + 1f);
                    nx *= inv; ny *= inv;
                    float ex = nx * 0.5f + 0.5f;
                    float ey = ny * 0.5f + 0.5f;
                    px[y * size + x] = new Color(ex, ey, ey, ex);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            return tex;
        }

        internal static Mesh FullscreenQuad()
        {
            var mesh = new Mesh();
            mesh.name = "RoninFullscreenQuad";
            var verts = new Vector3[4];
            verts[0] = new Vector3(-0.5f, -0.5f, 0f);
            verts[1] = new Vector3(-0.5f, 0.5f, 0f);
            verts[2] = new Vector3(0.5f, 0.5f, 0f);
            verts[3] = new Vector3(0.5f, -0.5f, 0f);
            var uvs = new Vector2[4];
            uvs[0] = new Vector2(0f, 0f);
            uvs[1] = new Vector2(0f, 1f);
            uvs[2] = new Vector2(1f, 1f);
            uvs[3] = new Vector2(1f, 0f);
            var tris = new int[6] { 0, 1, 2, 0, 2, 3 };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 2f));
            return mesh;
        }

        internal static Mesh CloudPlane(float size)
        {
            var mesh = new Mesh();
            mesh.name = "RoninRainCloudPlane";
            float s = size * 0.5f;
            var verts = new Vector3[4];
            verts[0] = new Vector3(-s, 0f, -s);
            verts[1] = new Vector3(-s, 0f, s);
            verts[2] = new Vector3(s, 0f, s);
            verts[3] = new Vector3(s, 0f, -s);
            var uvs = new Vector2[4];
            uvs[0] = new Vector2(0f, 0f);
            uvs[1] = new Vector2(0f, 1f);
            uvs[2] = new Vector2(1f, 1f);
            uvs[3] = new Vector2(1f, 0f);
            var tris = new int[6] { 0, 1, 2, 0, 2, 3 };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 1f, size));
            return mesh;
        }
        internal static AudioClip RainLoop(float seconds, int rate = 44100)
        {
            int perChannel = (int)(seconds * rate);
            int fade = rate / 2;
            int total = perChannel + fade;
            var clip = AudioClip.Create("RoninRainLoop", perChannel, 2, rate, false);
            var data = new Il2CppStructArray<float>(total * 2);
            var rnd = new System.Random(4242);

            float lpL = 0f, lpR = 0f, hpL = 0f, hpR = 0f, envL = 0f, envR = 0f;
            int nextDrop = 0;
            for (int i = 0; i < total; i++)
            {
                float nL = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float nR = (float)(rnd.NextDouble() * 2.0 - 1.0);
                lpL += (nL - lpL) * 0.28f;
                lpR += (nR - lpR) * 0.28f;
                hpL = nL - lpL;
                hpR = nR - lpR;

                if (i >= nextDrop)
                {
                    envL = 0.6f + (float)rnd.NextDouble() * 0.4f;
                    envR = 0.6f + (float)rnd.NextDouble() * 0.4f;
                    nextDrop = i + rate / 38 + rnd.Next(0, rate / 40);
                }
                envL *= 0.9992f;
                envR *= 0.9992f;

                float body = 0.30f;
                float sL = lpL * body + hpL * 0.055f + envL * nL * 0.05f;
                float sR = lpR * body + hpR * 0.055f + envR * nR * 0.05f;

                float t = i < fade ? (float)i / fade : 1f;
                if (i >= perChannel)
                {
                    int head = i - perChannel;
                    float f = (float)head / fade;
                    float aL = data[head * 2];
                    float aR = data[head * 2 + 1];
                    data[head * 2] = aL * (1f - f) + sL * f;
                    data[head * 2 + 1] = aR * (1f - f) + sR * f;
                }
                else
                {
                    data[i * 2] = sL;
                    data[i * 2 + 1] = sR;
                }
                if (t < 0f) t = 0f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        internal static AudioClip ThunderClip(float seconds, int rate = 44100)
        {
            int total = (int)(seconds * rate);
            var clip = AudioClip.Create("RoninThunder", total, 1, rate, false);
            var data = new Il2CppStructArray<float>(total);
            var rnd = new System.Random(99);
            float brown = 0f, lp = 0f;
            for (int i = 0; i < total; i++)
            {
                float n = (float)(rnd.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.995f + n * 0.02f, -1f, 1f);
                lp += (brown - lp) * 0.02f;
                float t = (float)i / rate;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 1.1f);
                float crack = t < 0.08f ? n * 0.35f * (1f - t / 0.08f) : 0f;
                data[i] = Mathf.Clamp((lp * 3.2f + crack) * env, -1f, 1f);
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
