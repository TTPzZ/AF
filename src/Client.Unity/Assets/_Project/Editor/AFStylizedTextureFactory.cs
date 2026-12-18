using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AF.Client.Editor
{
    public static class AFStylizedTextureFactory
    {
        public const string TexturesDir = "Assets/_Project/Textures";

        public static Dictionary<string, Texture2D> EnsureAllStylizedTextures()
        {
            if (!AssetDatabase.IsValidFolder(TexturesDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Textures");
            }

            var result = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            result["Tex_StylizedGrass"] = WriteAndImport("Tex_StylizedGrass", BuildStylizedGrassTexture(512), TextureWrapMode.Repeat, isSprite: false);
            result["Tex_StylizedStoneRoad"] = WriteAndImport("Tex_StylizedStoneRoad", BuildStylizedStoneRoadTexture(512), TextureWrapMode.Repeat, isSprite: false);
            result["Tex_StylizedArenaFloor"] = WriteAndImport("Tex_StylizedArenaFloor", BuildStylizedArenaFloorTexture(1024), TextureWrapMode.Clamp, isSprite: false);
            result["Tex_StylizedSoil"] = WriteAndImport("Tex_StylizedSoil", BuildStylizedSoilTexture(256), TextureWrapMode.Repeat, isSprite: false);
            result["Tex_SoftBlobShadow"] = WriteAndImport("Tex_SoftBlobShadow", BuildSoftBlobShadowTexture(128), TextureWrapMode.Clamp, isSprite: false);
            result["Tex_SlashEnergy"] = WriteAndImport("Tex_SlashEnergy", BuildSlashEnergyTexture(256), TextureWrapMode.Repeat, isSprite: false);
            result["Tex_CircleFill"] = WriteAndImport("Tex_CircleFill", BuildCircleFillTexture(128), TextureWrapMode.Clamp, isSprite: true);
            result["Tex_CircleRing"] = WriteAndImport("Tex_CircleRing", BuildCircleRingTexture(128), TextureWrapMode.Clamp, isSprite: true);

            AssetDatabase.SaveAssets();
            return result;
        }

        private static Texture2D WriteAndImport(string name, Texture2D tex, TextureWrapMode wrapMode, bool isSprite)
        {
            string assetPath = $"{TexturesDir}/{name}.png";
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = isSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = wrapMode;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = !isSprite;
                importer.maxTextureSize = 1024;
                if (isSprite)
                {
                    importer.spritePixelsPerUnit = 100f;
                    importer.alphaIsTransparency = true;
                }
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D BuildStylizedGrassTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            Color baseLight = new Color(0.28f, 0.56f, 0.29f, 1f);
            Color baseMid = new Color(0.22f, 0.48f, 0.25f, 1f);
            Color baseCool = new Color(0.18f, 0.40f, 0.26f, 1f);
            Color bladeTip = new Color(0.42f, 0.68f, 0.34f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float n1 = TileableNoise(nx * 6f, ny * 6f, 6f, 11.3f);
                    float n2 = TileableNoise(nx * 14f, ny * 14f, 14f, 37.9f);
                    float brush = Mathf.Sin((nx * 12f + n1 * 1.4f) * Mathf.PI) * 0.5f + 0.5f;

                    Color c = Color.Lerp(baseCool, baseMid, n1);
                    c = Color.Lerp(c, baseLight, n2 * 0.65f + brush * 0.25f);
                    pixels[y * size + x] = c;
                }
            }

            var rng = new System.Random(1101);
            for (int b = 0; b < 420; b++)
            {
                int cx = rng.Next(0, size);
                int cy = rng.Next(0, size);
                int len = rng.Next(8, 17);
                for (int step = 0; step < len; step++)
                {
                    int px = (cx + step / 3) % size;
                    int py = (cy + step) % size;
                    float t = (float)step / len;
                    Color stroke = Color.Lerp(baseCool, bladeTip, t);
                    pixels[py * size + px] = Color.Lerp(pixels[py * size + px], stroke, 0.55f);
                    pixels[py * size + ((px + 1) % size)] = Color.Lerp(pixels[py * size + ((px + 1) % size)], stroke, 0.35f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStylizedStoneRoadTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            int rows = 8;
            int cols = 4;
            float rowH = (float)size / rows;
            float colW = (float)size / cols;
            Color mortar = new Color(0.28f, 0.29f, 0.37f, 1f);
            Color stoneDark = new Color(0.47f, 0.45f, 0.49f, 1f);
            Color stoneLight = new Color(0.65f, 0.61f, 0.62f, 1f);
            Color highlight = new Color(0.76f, 0.72f, 0.69f, 1f);

            for (int y = 0; y < size; y++)
            {
                int row = Mathf.FloorToInt(y / rowH);
                float ry = (y - row * rowH) / rowH;
                float xShift = (row % 2 == 1) ? colW * 0.5f : 0f;

                for (int x = 0; x < size; x++)
                {
                    float sx = (x + xShift) % size;
                    int col = Mathf.FloorToInt(sx / colW);
                    float rx = (sx - col * colW) / colW;

                    int brickSeed = row * 31 + col * 17;
                    float tone = Hash01(brickSeed);
                    float grain = TileableNoise((float)x / size * 18f, (float)y / size * 18f, 18f, 4.7f);

                    float edgeDist = Mathf.Min(Mathf.Min(rx, 1f - rx) * (colW / rowH), Mathf.Min(ry, 1f - ry));
                    float mask = Mathf.SmoothStep(0.06f, 0.14f, edgeDist);
                    float bevelTop = Mathf.SmoothStep(0.72f, 0.90f, ry) * mask;

                    Color brickCol = Color.Lerp(stoneDark, stoneLight, tone * 0.75f + grain * 0.25f);
                    brickCol = Color.Lerp(brickCol, highlight, bevelTop * 0.45f);
                    pixels[y * size + x] = Color.Lerp(mortar, brickCol, mask);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStylizedArenaFloorTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            Color mortar = new Color(0.25f, 0.26f, 0.34f, 1f);
            Color outerStone = new Color(0.49f, 0.47f, 0.51f, 1f);
            Color laneStone = new Color(0.62f, 0.57f, 0.54f, 1f);
            Color laneBorder = new Color(0.39f, 0.36f, 0.42f, 1f);
            Color swordEmblem = new Color(0.76f, 0.70f, 0.62f, 1f);

            int grid = 16;
            float cell = (float)size / grid;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                int row = Mathf.FloorToInt(y / cell);
                float ry = (y - row * cell) / cell;
                float xShift = (row % 2 == 1) ? cell * 0.5f : 0f;

                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float sx = (x + xShift) % size;
                    int col = Mathf.FloorToInt(sx / cell);
                    float rx = (sx - col * cell) / cell;

                    float n = Mathf.PerlinNoise(nx * 14f + 2.1f, ny * 14f + 5.7f);
                    float tileTone = Hash01(row * 43 + col * 19);
                    float edgeDist = Mathf.Min(Mathf.Min(rx, 1f - rx), Mathf.Min(ry, 1f - ry));
                    float mask = Mathf.SmoothStep(0.05f, 0.13f, edgeDist);

                    // Central battle lane + dark stone trims
                    float distFromCenterX = Mathf.Abs(nx - 0.5f);
                    bool inCenterLane = distFromCenterX < 0.155f;
                    bool onLaneTrim = distFromCenterX >= 0.155f && distFromCenterX < 0.180f;

                    Color c;
                    if (onLaneTrim)
                    {
                        c = Color.Lerp(mortar, laneBorder, 0.85f + n * 0.15f);
                    }
                    else if (inCenterLane)
                    {
                        c = Color.Lerp(laneStone * 0.92f, laneStone * 1.06f, n);
                        // Giant engraved sword crest emblem along center lane
                        float dx = distFromCenterX;
                        bool inBlade = dx < 0.042f * (1f - Mathf.Max(0f, (ny - 0.58f) * 2.4f)) && ny >= 0.34f && ny <= 0.86f;
                        bool inCrossguard = ny >= 0.28f && ny <= 0.34f && dx < 0.105f;
                        bool inHilt = dx < 0.018f && ny >= 0.14f && ny < 0.28f;
                        bool inPommel = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.12f)) < 0.032f;
                        if (inBlade || inCrossguard || inHilt || inPommel)
                        {
                            c = Color.Lerp(c, swordEmblem, 0.72f);
                        }
                    }
                    else
                    {
                        Color tileCol = Color.Lerp(outerStone * 0.88f, outerStone * 1.12f, tileTone * 0.65f + n * 0.35f);
                        c = Color.Lerp(mortar, tileCol, mask);
                    }

                    // Soft circular battle ring etched around center (arena center)
                    float centerDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.56f));
                    if (Mathf.Abs(centerDist - 0.24f) < 0.008f)
                    {
                        c = Color.Lerp(c, swordEmblem, 0.55f);
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStylizedSoilTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            Color dark = new Color(0.28f, 0.18f, 0.11f, 1f);
            Color warm = new Color(0.42f, 0.28f, 0.17f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float n = TileableNoise(nx * 10f, ny * 10f, 10f, 7.2f);
                    float furrow = Mathf.Sin(ny * 8f * Mathf.PI) * 0.5f + 0.5f;
                    pixels[y * size + x] = Color.Lerp(dark, warm, n * 0.65f + furrow * 0.35f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSoftBlobShadowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f) * 0.68f;
                    pixels[y * size + x] = new Color(0.08f, 0.08f, 0.18f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSlashEnergyTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float streak1 = TileableNoise(nx * 4f, ny * 16f, 16f, 21.1f);
                    float streak2 = TileableNoise(nx * 8f, ny * 32f, 32f, 54.3f);
                    float core = Mathf.Sin(ny * Mathf.PI);
                    float val = Mathf.Clamp01(core * (0.45f + 0.55f * (streak1 * 0.65f + streak2 * 0.35f)));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, val);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCircleFillTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float feather = 2.5f / size;
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = 1f - Mathf.SmoothStep(0.94f - feather, 0.94f + feather, r);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCircleRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float feather = 2.5f / size;
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float outer = 1f - Mathf.SmoothStep(0.95f - feather, 0.95f + feather, r);
                    float inner = Mathf.SmoothStep(0.80f - feather, 0.80f + feather, r);
                    float alpha = Mathf.Clamp01(outer * inner);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static float TileableNoise(float x, float y, float period, float seedOffset)
        {
            float u = Mathf.Repeat(x, period);
            float v = Mathf.Repeat(y, period);
            float n00 = Mathf.PerlinNoise(u + seedOffset, v + seedOffset);
            float n10 = Mathf.PerlinNoise(u - period + seedOffset, v + seedOffset);
            float n01 = Mathf.PerlinNoise(u + seedOffset, v - period + seedOffset);
            float n11 = Mathf.PerlinNoise(u - period + seedOffset, v - period + seedOffset);
            float tx = u / period;
            float ty = v / period;
            float nx0 = Mathf.Lerp(n00, n10, tx);
            float nx1 = Mathf.Lerp(n01, n11, tx);
            return Mathf.Lerp(nx0, nx1, ty);
        }

        private static float Hash01(int seed)
        {
            uint x = (uint)seed;
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;
            return (x & 0xFFFF) / 65535f;
        }
    }
}
