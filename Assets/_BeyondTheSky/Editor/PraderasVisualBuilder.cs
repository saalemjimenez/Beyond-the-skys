using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BeyondTheSky.Visuals;

namespace BeyondTheSky.EditorTools
{
    public static class PraderasVisualBuilder
    {
        private const string BaseDir   = "Assets/_BeyondTheSky";
        private const string TexDir    = BaseDir + "/Textures/PixelTerrain";
        private const string MatDir    = BaseDir + "/Materials";
        private const string LayerDir  = BaseDir + "/TerrainLayers";
        private const string MeshDir   = BaseDir + "/Meshes/VoxelStructures";
        private const string PrefabDir = BaseDir + "/Prefabs/Environment";

        private static readonly Color[] StonePalette =
        {
            new Color(0.34f, 0.35f, 0.34f), // Piedra sombra profunda / junta
            new Color(0.44f, 0.45f, 0.43f), // Gris ceniza medio
            new Color(0.53f, 0.53f, 0.50f), // Sillares de piedra clara
            new Color(0.61f, 0.60f, 0.56f)  // Borde iluminado cálido
        };

        private static readonly Color[] MossPalette =
        {
            new Color(0.18f, 0.29f, 0.15f), // Musgo profundo
            new Color(0.27f, 0.41f, 0.19f), // Musgo pradera
            new Color(0.38f, 0.53f, 0.22f), // Musgo oliva
            new Color(0.50f, 0.64f, 0.26f)  // Brote soleado
        };

        private static readonly Color[] WoodPalette =
        {
            new Color(0.32f, 0.21f, 0.13f),
            new Color(0.46f, 0.31f, 0.19f),
            new Color(0.58f, 0.40f, 0.25f),
            new Color(0.68f, 0.49f, 0.31f)
        };

        [MenuItem("Beyond the Sky/1. Aplicar Estilo Visual Pixel 3D (Praderas del Origen)")]
        public static string BuildPraderasVisuals()
        {
            EnsureFolders();

            // 1. Generar las 5 Texturas Pixel-Art 128x128 de Suelo + Mapas de Normales con relieve nítido
            var layerMeadow     = CreatePixelTerrainLayer("Layer_01_Pradera",      GenerateMeadowTexture(out var nMeadow),         nMeadow,     new Vector2(4.2f, 4.2f));
            var layerDirtGrass  = CreatePixelTerrainLayer("Layer_02_TierraPasto",  GenerateDirtGrassTexture(out var nDirtGrass),   nDirtGrass,  new Vector2(4.2f, 4.2f));
            var layerDirt       = CreatePixelTerrainLayer("Layer_03_Tierra",       GenerateDirtTexture(out var nDirt),             nDirt,       new Vector2(4.2f, 4.2f));
            var layerStoneGrass = CreatePixelTerrainLayer("Layer_04_PiedraPasto",  GenerateStoneGrassTexture(out var nStoneGrass), nStoneGrass, new Vector2(4.2f, 4.2f));
            var layerCobble     = CreatePixelTerrainLayer("Layer_05_CaminoPiedra", GenerateCobbleTexture(out var nCobble),         nCobble,     new Vector2(3.8f, 3.8f));

            // 2. Generar Sprites Pixel-Art de Pasto y Flores Silvestres para el Terreno (64x64 Point-filtered)
            var grassTex  = SavePixelTexture(GeneratePixelGrassBillboard(),  "BTS_Detail_PixelGrass.png",   true);
            var flowerTex = SavePixelTexture(GeneratePixelFlowerBillboard(), "BTS_Detail_PixelFlowers.png", true);

            // 3. Configurar texturas Polytope secundarias en Point filter
            ConfigurePolytopeForPixelArt();

            // 4. Localizar Terreno y ancla fija del camino original para no desfasar faroles ni casas
            var terrainObj = GameObject.Find("Nivel1");
            var playerObj  = GameObject.Find("PlayerArmature");
            Vector3 roadAnchorPos = new Vector3(694.0283f, 71.87f, 220.30f);

            if (terrainObj != null)
            {
                var terrain = terrainObj.GetComponent<Terrain>();
                if (terrain != null && terrain.terrainData != null)
                {
                    ApplyTerrainVisuals(terrain, roadAnchorPos,
                        new[] { layerMeadow, layerDirtGrass, layerDirt, layerStoneGrass, layerCobble },
                        grassTex, flowerTex);
                }
            }

            // 5. No sobrescribir el material de Ragged Sentinel ni destruir objetos ya colocados en PraderasDelOrigen_Entorno
            if (GameObject.Find("PraderasDelOrigen_Entorno") == null)
            {
                BuildPraderasSceneEnvironment(terrainObj != null ? terrainObj.GetComponent<Terrain>() : null, roadAnchorPos);
            }

            // 7. Configurar Iluminación Dorada, Niebla Atmosférica y Distancia de Sombras URP
            ConfigureAtmosphericLighting();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            return "Praderas del Origen actualizadas con Ruinas Voxel 3D, Clusters 3D de Pasto/Flores y Suelo Pixel-Art 128x128.";
        }

        private static void EnsureFolders()
        {
            string[] dirs = { BaseDir, BaseDir + "/Textures", TexDir, MatDir, LayerDir, BaseDir + "/Meshes", MeshDir, BaseDir + "/Prefabs", PrefabDir };
            foreach (var d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    var parent = Path.GetDirectoryName(d).Replace("\\", "/");
                    var name = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        // ======================== 1. GENERADORES DE SUELO PIXEL-ART 128x128 ========================

        private static Texture2D GenerateMeadowTexture(out Texture2D normalMap)
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var heights = new float[size, size];
            var rng = new System.Random(101);

            Color[] grassPalette =
            {
                new Color(0.20f, 0.32f, 0.16f), // Sombra profunda entre briznas
                new Color(0.26f, 0.39f, 0.19f), // Verde pradera base
                new Color(0.32f, 0.46f, 0.22f), // Verde hoja media
                new Color(0.39f, 0.53f, 0.25f), // Verde oliva cálido
                new Color(0.46f, 0.59f, 0.28f)  // Punta soleada
            };

            // Bloques base de 2x2 con variación orgánica
            for (int y = 0; y < size; y += 2)
            {
                for (int x = 0; x < size; x += 2)
                {
                    float n = Mathf.PerlinNoise(x * 0.07f + 1.3f, y * 0.07f + 2.7f);
                    int idx = Mathf.Clamp(Mathf.FloorToInt(n * 3.5f), 0, 3);
                    Color c = grassPalette[idx];
                    c.a = 0.03f;
                    float h = 0.35f + idx * 0.12f;

                    for (int dy = 0; dy < 2; dy++)
                    {
                        for (int dx = 0; dx < 2; dx++)
                        {
                            tex.SetPixel(x + dx, y + dy, c);
                            heights[x + dx, y + dy] = h;
                        }
                    }
                }
            }

            // Estampar 240 manojos de briznas de pasto pixel-art en V y tréboles
            for (int i = 0; i < 240; i++)
            {
                int bx = rng.Next(0, size);
                int by = rng.Next(0, size);
                Color shadowCol = grassPalette[0];
                Color midCol    = grassPalette[3];
                Color tipCol    = grassPalette[4];

                // Sombra bajo el manojo
                SetPixelWrap(tex, heights, bx, by, shadowCol, 0.20f);
                SetPixelWrap(tex, heights, bx + 1, by, shadowCol, 0.20f);

                // Briznas ascendentes (3-4 píxeles de alto)
                for (int h = 1; h <= 3; h++)
                {
                    Color bc = (h == 3) ? tipCol : midCol;
                    float bh = 0.55f + h * 0.14f;
                    SetPixelWrap(tex, heights, bx - (h / 2), by + h, bc, bh);
                    SetPixelWrap(tex, heights, bx + 1 + (h / 2), by + h, bc, bh);
                    if (h <= 2)
                        SetPixelWrap(tex, heights, bx, by + h, midCol, bh);
                }
            }

            // Pequeñas florecitas silvestres (manzanilla blanca/dorada) esparcidas con moderación
            for (int f = 0; f < 18; f++)
            {
                int fx = rng.Next(0, size);
                int fy = rng.Next(0, size);
                Color petal = new Color(0.92f, 0.90f, 0.80f);
                Color core  = new Color(0.92f, 0.72f, 0.22f);
                SetPixelWrap(tex, heights, fx, fy, core, 0.90f);
                SetPixelWrap(tex, heights, fx - 1, fy, petal, 0.85f);
                SetPixelWrap(tex, heights, fx + 1, fy, petal, 0.85f);
                SetPixelWrap(tex, heights, fx, fy - 1, petal, 0.85f);
                SetPixelWrap(tex, heights, fx, fy + 1, petal, 0.85f);
            }

            tex.Apply();
            normalMap = HeightToNormalMap(heights, 2.4f);
            return tex;
        }

        private static Texture2D GenerateDirtGrassTexture(out Texture2D normalMap)
        {
            int size = 128;
            var dirtTex = GenerateDirtTexture(out _);
            var meadowTex = GenerateMeadowTexture(out _);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int bx = (x / 2) * 2;
                    int by = (y / 2) * 2;
                    float mask = Mathf.PerlinNoise(bx * 0.08f + 5.1f, by * 0.08f + 3.4f);
                    bool isGrass = mask > 0.44f;

                    if (isGrass)
                    {
                        Color gc = meadowTex.GetPixel(x, y);
                        // Borde oscuro donde el pasto proyecta sombra sobre la tierra
                        float neighborMask = Mathf.PerlinNoise(bx * 0.08f + 5.1f, (by - 2) * 0.08f + 3.4f);
                        if (neighborMask <= 0.44f)
                            gc *= 0.78f;
                        gc.a = 0.08f;
                        tex.SetPixel(x, y, gc);
                        heights[x, y] = 0.72f;
                    }
                    else
                    {
                        Color dc = dirtTex.GetPixel(x, y);
                        dc.a = 0.05f;
                        tex.SetPixel(x, y, dc);
                        heights[x, y] = 0.30f;
                    }
                }
            }

            Object.DestroyImmediate(dirtTex);
            Object.DestroyImmediate(meadowTex);
            tex.Apply();
            normalMap = HeightToNormalMap(heights, 2.8f);
            return tex;
        }

        private static Texture2D GenerateDirtTexture(out Texture2D normalMap)
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var heights = new float[size, size];
            var rng = new System.Random(202);

            Color[] soilPalette =
            {
                new Color(0.28f, 0.21f, 0.15f),
                new Color(0.36f, 0.27f, 0.19f),
                new Color(0.43f, 0.33f, 0.23f),
                new Color(0.50f, 0.39f, 0.28f)
            };

            for (int y = 0; y < size; y += 2)
            {
                for (int x = 0; x < size; x += 2)
                {
                    float n = Mathf.PerlinNoise(x * 0.09f + 9.2f, y * 0.09f + 4.8f);
                    int idx = Mathf.Clamp(Mathf.FloorToInt(n * soilPalette.Length), 0, soilPalette.Length - 1);
                    Color c = soilPalette[idx];
                    c.a = 0.05f;
                    float h = 0.30f + idx * 0.12f;

                    for (int dy = 0; dy < 2; dy++)
                    {
                        for (int dx = 0; dx < 2; dx++)
                        {
                            tex.SetPixel(x + dx, y + dy, c);
                            heights[x + dx, y + dy] = h;
                        }
                    }
                }
            }

            // Guijarros de piedra y terrones pixelados
            for (int p = 0; p < 85; p++)
            {
                int px = rng.Next(0, size);
                int py = rng.Next(0, size);
                int pw = rng.Next(2, 5);
                int ph = rng.Next(2, 4);
                Color pebbleCol = (p % 2 == 0)
                    ? new Color(0.52f, 0.49f, 0.44f, 0.10f)
                    : new Color(0.23f, 0.17f, 0.12f, 0.05f);
                float hVal = (p % 2 == 0) ? 0.82f : 0.18f;

                for (int dy = 0; dy < ph; dy++)
                    for (int dx = 0; dx < pw; dx++)
                        SetPixelWrap(tex, heights, px + dx, py + dy, pebbleCol, hVal);
            }

            tex.Apply();
            normalMap = HeightToNormalMap(heights, 2.5f);
            return tex;
        }

        private static Texture2D GenerateStoneGrassTexture(out Texture2D normalMap)
        {
            int size = 128;
            var cobbleTex = GenerateCobbleTexture(out _);
            var meadowTex = GenerateMeadowTexture(out _);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int bx = (x / 2) * 2;
                    int by = (y / 2) * 2;
                    float m = Mathf.PerlinNoise(bx * 0.075f + 12.4f, by * 0.075f + 7.9f);
                    if (m > 0.48f)
                    {
                        Color sc = cobbleTex.GetPixel(x, y);
                        tex.SetPixel(x, y, sc);
                        heights[x, y] = 0.75f;
                    }
                    else
                    {
                        Color gc = meadowTex.GetPixel(x, y);
                        tex.SetPixel(x, y, gc);
                        heights[x, y] = 0.40f;
                    }
                }
            }

            Object.DestroyImmediate(cobbleTex);
            Object.DestroyImmediate(meadowTex);
            tex.Apply();
            normalMap = HeightToNormalMap(heights, 2.8f);
            return tex;
        }

        private static Texture2D GenerateCobbleTexture(out Texture2D normalMap)
        {
            // Adoquines medievales cincelados en bloques pixel-art con musgo entre las juntas
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var heights = new float[size, size];
            var rng = new System.Random(505);

            Color mortarMoss = new Color(0.24f, 0.34f, 0.18f, 0.05f);
            Color mortarDark = new Color(0.22f, 0.21f, 0.19f, 0.05f);

            // Rellenar fondo con junta de mortero y musgo
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float mn = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    tex.SetPixel(x, y, mn > 0.45f ? mortarMoss : mortarDark);
                    heights[x, y] = 0.15f;
                }
            }

            // Hiladas de losas de piedra (8 filas de 16px de alto)
            int rowH = 16;
            for (int row = 0; row < size / rowH; row++)
            {
                int y0 = row * rowH;
                int xCursor = (row % 2) * 8;
                while (xCursor < size + (row % 2) * 8)
                {
                    int stoneW = (rng.Next(0, 2) == 0) ? 16 : 24;
                    if (xCursor + stoneW > size + (row % 2) * 8)
                        stoneW = (size + (row % 2) * 8) - xCursor;

                    Color baseStone = StonePalette[rng.Next(1, StonePalette.Length)];
                    float stoneHeight = 0.68f + (float)rng.NextDouble() * 0.22f;

                    for (int dy = 2; dy < rowH - 1; dy++)
                    {
                        for (int dx = 2; dx < stoneW - 1; dx++)
                        {
                            int px = (xCursor + dx) % size;
                            int py = (y0 + dy) % size;

                            Color c = baseStone;
                            float h = stoneHeight;

                            // Bisel iluminado superior/izquierdo y bisel en sombra inferior/derecho
                            if (dy == rowH - 2 || dx == 2)
                            {
                                c = Color.Lerp(c, new Color(0.72f, 0.70f, 0.65f), 0.38f);
                                h += 0.08f;
                            }
                            else if (dy == 2 || dx == stoneW - 2)
                            {
                                c = Color.Lerp(c, new Color(0.22f, 0.22f, 0.20f), 0.42f);
                                h -= 0.10f;
                            }
                            else if (((dx / 2 + dy / 2 + row) % 5) == 0)
                            {
                                c *= 0.94f;
                            }

                            c.a = 0.12f;
                            tex.SetPixel(px, py, c);
                            heights[px, py] = h;
                        }
                    }

                    xCursor += stoneW;
                }
            }

            tex.Apply();
            normalMap = HeightToNormalMap(heights, 3.2f);
            return tex;
        }

        private static void SetPixelWrap(Texture2D tex, float[,] heights, int x, int y, Color c, float h)
        {
            int size = tex.width;
            int wx = ((x % size) + size) % size;
            int wy = ((y % size) + size) % size;
            c.a = 0.08f;
            tex.SetPixel(wx, wy, c);
            heights[wx, wy] = h;
        }

        private static Texture2D HeightToNormalMap(float[,] heights, float strength)
        {
            int w = heights.GetLength(0);
            int h = heights.GetLength(1);
            var norm = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                int yUp = (y + 1) % h;
                int yDn = (y - 1 + h) % h;
                for (int x = 0; x < w; x++)
                {
                    int xRt = (x + 1) % w;
                    int xLt = (x - 1 + w) % w;

                    float dx = (heights[xRt, y] - heights[xLt, y]) * strength;
                    float dy = (heights[x, yUp] - heights[x, yDn]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1.0f).normalized;
                    norm.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            norm.Apply();
            return norm;
        }

        // ======================== 2. SPRITES PIXEL-ART DE PASTO Y FLORES ========================

        private static Texture2D GeneratePixelGrassBillboard()
        {
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            Color baseDark = new Color(0.16f, 0.27f, 0.13f, 1f);
            Color midGreen = new Color(0.29f, 0.45f, 0.20f, 1f);
            Color highOlive = new Color(0.45f, 0.60f, 0.25f, 1f);
            Color sunTip = new Color(0.58f, 0.72f, 0.30f, 1f);

            int[] bladeX = { 6, 11, 16, 21, 26, 31, 36, 41, 46, 51, 56 };
            int[] bladeH = { 34, 46, 54, 42, 58, 50, 60, 44, 52, 46, 36 };
            int[] bladeLean = { -6, -4, -2, 3, -3, 2, 4, -2, 5, 3, 6 };

            for (int i = 0; i < bladeX.Length; i++)
            {
                int x0 = bladeX[i];
                int maxH = bladeH[i];
                int lean = bladeLean[i];

                for (int y = 0; y < maxH; y += 2)
                {
                    float t = y / (float)maxH;
                    int cx = x0 + Mathf.RoundToInt(t * t * lean);
                    int width = (t < 0.45f) ? 4 : (t < 0.80f ? 3 : 2);

                    Color c = (t < 0.28f) ? baseDark : (t < 0.62f ? midGreen : (t < 0.86f ? highOlive : sunTip));
                    for (int dy = 0; dy < 2 && (y + dy) < size; dy++)
                    {
                        for (int dx = 0; dx < width; dx++)
                        {
                            int px = Mathf.Clamp(cx + dx, 0, size - 1);
                            tex.SetPixel(px, y + dy, c);
                        }
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GeneratePixelFlowerBillboard()
        {
            var tex = GeneratePixelGrassBillboard();
            int size = tex.width;

            // Añadir racimos de flores silvestres pixeladas (blancas con centro dorado, amarillas y celestes)
            Vector2Int[] centers =
            {
                new Vector2Int(14, 44),
                new Vector2Int(26, 52),
                new Vector2Int(38, 48),
                new Vector2Int(50, 42),
                new Vector2Int(20, 32),
                new Vector2Int(44, 34)
            };

            for (int i = 0; i < centers.Length; i++)
            {
                var c = centers[i];
                Color petal = (i % 3 == 0)
                    ? new Color(0.96f, 0.94f, 0.86f, 1f) // Manzanilla blanca
                    : (i % 3 == 1)
                        ? new Color(0.96f, 0.78f, 0.22f, 1f) // Botón de oro
                        : new Color(0.56f, 0.78f, 0.96f, 1f); // Flor celeste del alba

                Color core = (i % 3 == 1)
                    ? new Color(0.78f, 0.42f, 0.12f, 1f)
                    : new Color(0.95f, 0.76f, 0.20f, 1f);

                // Pétalos en bloques de 2x2
                DrawBlock2x2(tex, c.x - 2, c.y, petal);
                DrawBlock2x2(tex, c.x + 2, c.y, petal);
                DrawBlock2x2(tex, c.x, c.y - 2, petal);
                DrawBlock2x2(tex, c.x, c.y + 2, petal);
                DrawBlock2x2(tex, c.x, c.y, core);
            }

            tex.Apply();
            return tex;
        }

        private static void DrawBlock2x2(Texture2D tex, int x, int y, Color col)
        {
            for (int dy = 0; dy < 2; dy++)
            {
                for (int dx = 0; dx < 2; dx++)
                {
                    int px = Mathf.Clamp(x + dx, 0, tex.width - 1);
                    int py = Mathf.Clamp(y + dy, 0, tex.height - 1);
                    tex.SetPixel(px, py, col);
                }
            }
        }

        private static Texture2D SavePixelTexture(Texture2D tex, string fileName, bool isAlphaClip)
        {
            string path = TexDir + "/" + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.alphaIsTransparency = isAlphaClip;
                imp.wrapMode = isAlphaClip ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.mipmapEnabled = !isAlphaClip;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static TerrainLayer CreatePixelTerrainLayer(string name, Texture2D diffuse, Texture2D normal, Vector2 tileSize)
        {
            var diffAsset = SavePixelTexture(diffuse, name + "_Albedo.png", false);
            string normPath = TexDir + "/" + name + "_Normal.png";
            File.WriteAllBytes(normPath, normal.EncodeToPNG());
            Object.DestroyImmediate(normal);
            AssetDatabase.ImportAsset(normPath, ImportAssetOptions.ForceUpdate);

            var normImp = AssetImporter.GetAtPath(normPath) as TextureImporter;
            if (normImp != null)
            {
                normImp.textureType = TextureImporterType.NormalMap;
                normImp.filterMode = FilterMode.Point;
                normImp.textureCompression = TextureImporterCompression.Uncompressed;
                normImp.wrapMode = TextureWrapMode.Repeat;
                normImp.SaveAndReimport();
            }
            var normAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);

            string layerPath = LayerDir + "/" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, layerPath);
            }

            layer.diffuseTexture = diffAsset;
            layer.normalMapTexture = normAsset;
            layer.normalScale = 1.15f;
            layer.tileSize = tileSize;
            layer.smoothness = 0.02f;
            layer.metallic = 0.0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        // ======================== 3. TERRENO: PINTADO DEL SENDERO (-Z) Y DETALLES ========================

        private static void ApplyTerrainVisuals(Terrain terrain, Vector3 playerPos, TerrainLayer[] layers, Texture2D grassTex, Texture2D flowerTex)
        {
            var td = terrain.terrainData;
            td.terrainLayers = layers;

            int aw = td.alphamapWidth;
            int ah = td.alphamapHeight;
            int numLayers = layers.Length;
            float[,,] maps = new float[ah, aw, numLayers];

            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            Vector2 playerXZ = new Vector2(playerPos.x, playerPos.z);

            for (int y = 0; y < ah; y++)
            {
                float normZ = (float)y / (ah - 1);
                float worldZ = tPos.z + normZ * tSize.z;

                for (int x = 0; x < aw; x++)
                {
                    float normX = (float)x / (aw - 1);
                    float worldX = tPos.x + normX * tSize.x;

                    float steepness = td.GetSteepness(normX, normZ);
                    Vector2 worldXZ = new Vector2(worldX, worldZ);

                    float distToRoad = DistanceToPraderasPath(worldXZ, playerXZ);

                    float wMeadow = 0f, wDirtGrass = 0f, wDirt = 0f, wStoneGrass = 0f, wCobble = 0f;

                    if (distToRoad < 2.3f)
                    {
                        wCobble = 0.86f;
                        wStoneGrass = 0.14f;
                    }
                    else if (distToRoad < 4.4f)
                    {
                        wStoneGrass = 0.45f;
                        wDirtGrass = 0.40f;
                        wDirt = 0.15f;
                    }
                    else if (steepness > 23f)
                    {
                        wStoneGrass = 0.75f;
                        wDirt = 0.25f;
                    }
                    else if (steepness > 11f)
                    {
                        wDirtGrass = 0.52f;
                        wMeadow = 0.48f;
                    }
                    else
                    {
                        float patch = Mathf.PerlinNoise(worldX * 0.065f, worldZ * 0.065f);
                        if (patch > 0.66f)
                        {
                            wDirtGrass = 0.38f;
                            wMeadow = 0.62f;
                        }
                        else if (patch < 0.24f)
                        {
                            wStoneGrass = 0.25f;
                            wMeadow = 0.75f;
                        }
                        else
                        {
                            wMeadow = 0.92f;
                            wDirtGrass = 0.08f;
                        }
                    }

                    float sum = wMeadow + wDirtGrass + wDirt + wStoneGrass + wCobble;
                    maps[y, x, 0] = wMeadow / sum;
                    maps[y, x, 1] = wDirtGrass / sum;
                    maps[y, x, 2] = wDirt / sum;
                    maps[y, x, 3] = wStoneGrass / sum;
                    maps[y, x, 4] = wCobble / sum;
                }
            }

            td.SetAlphamaps(0, 0, maps);

            // Actualizar los DetailPrototypes de pasto y flores silvestres
            var dProtos = td.detailPrototypes;
            if (dProtos != null && dProtos.Length >= 2)
            {
                dProtos[0].prototypeTexture = grassTex;
                dProtos[0].minHeight = 0.50f;
                dProtos[0].maxHeight = 0.95f;
                dProtos[0].minWidth  = 0.65f;
                dProtos[0].maxWidth  = 1.05f;
                dProtos[0].healthyColor = new Color(0.84f, 0.90f, 0.68f, 1f);
                dProtos[0].dryColor     = new Color(0.70f, 0.76f, 0.52f, 1f);

                dProtos[1].prototypeTexture = flowerTex;
                dProtos[1].minHeight = 0.55f;
                dProtos[1].maxHeight = 1.00f;
                dProtos[1].minWidth  = 0.70f;
                dProtos[1].maxWidth  = 1.05f;
                dProtos[1].healthyColor = Color.white;
                dProtos[1].dryColor     = new Color(0.94f, 0.92f, 0.84f, 1f);
                td.detailPrototypes = dProtos;

                int dw = td.detailWidth;
                int dh = td.detailHeight;
                for (int layer = 0; layer < dProtos.Length; layer++)
                {
                    int[,] dMap = td.GetDetailLayer(0, 0, dw, dh, layer);
                    for (int dy = 0; dy < dh; dy++)
                    {
                        float wz = tPos.z + ((float)dy / dh) * tSize.z;
                        for (int dx = 0; dx < dw; dx++)
                        {
                            float wx = tPos.x + ((float)dx / dw) * tSize.x;
                            float distRoad = DistanceToPraderasPath(new Vector2(wx, wz), playerXZ);
                            float distPlayer = Vector2.Distance(new Vector2(wx, wz), playerXZ);

                            if (distRoad < 2.2f)
                            {
                                // Camino de piedra limpio en el centro
                                dMap[dy, dx] = 0;
                            }
                            else if (distPlayer < 45f && distRoad < 18f)
                            {
                                // Enriquecer la pradera cercana alrededor del camino
                                int boost = (layer == 0) ? 10 : 5;
                                dMap[dy, dx] = Mathf.Max(dMap[dy, dx], boost);
                            }
                        }
                    }
                    td.SetDetailLayer(0, 0, layer, dMap);
                }
            }

            terrain.detailObjectDistance = 75f;
            terrain.detailObjectDensity = 0.75f;
            terrain.treeDistance = 220f;
            terrain.treeBillboardDistance = 110f;
            terrain.treeMaximumFullLODCount = 35;
            terrain.Flush();
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(terrain);
        }

        /// <summary>
        /// Camino principal de piedra que corre tanto hacia -Z (hacia donde mira la cámara/jugador) como hacia +Z.
        /// </summary>
        private static float DistanceToPraderasPath(Vector2 pt, Vector2 startXZ)
        {
            Vector2 rel = pt - startXZ;
            if (rel.y < -75f || rel.y > 25f)
                return Vector2.Distance(pt, startXZ);

            float curveX = Mathf.Sin(rel.y * 0.075f) * 3.8f;
            return Mathf.Abs(rel.x - curveX);
        }

        private static float GetRoadCenterX(Vector3 playerPos, float zOffset)
        {
            return playerPos.x + Mathf.Sin(zOffset * 0.075f) * 3.8f;
        }

        // ======================== 4. RUINAS DE PIEDRA VOXEL 3D + PASTO/FLORES 3D ========================

        private static void BuildPraderasSceneEnvironment(Terrain terrain, Vector3 playerPos)
        {
            Material voxelMat = VoxelGrid.GetOrCreateVoxelLitMaterial();

            // Construir y guardar las mallas Voxel 3D con AO por vértice para las estructuras y la vegetación 3D
            Mesh wallMesh       = SaveStructureMesh(BuildVoxelRuinWallMesh(0.14f, 501),       "Mesh_BTS_RuinWall_Voxel.asset");
            Mesh pillarMesh     = SaveStructureMesh(BuildVoxelRuinPillarMesh(0.14f, 502),     "Mesh_BTS_RuinPillar_Voxel.asset");
            Mesh archwayMesh    = SaveStructureMesh(BuildVoxelRuinArchwayMesh(0.16f, 503),    "Mesh_BTS_RuinArchway_Voxel.asset");
            Mesh swordAltarMesh = SaveStructureMesh(BuildVoxelSwordShrineMesh(0.07f, 504),    "Mesh_BTS_SwordShrine_Voxel.asset");
            Mesh checkpointMesh = SaveStructureMesh(BuildVoxelCheckpointAltarMesh(0.11f, 505),"Mesh_BTS_CheckpointAltar_Voxel.asset");

            Mesh grassTuftMesh  = SaveStructureMesh(BuildVoxelGrassClusterMesh(0.065f, 601, false), "Mesh_BTS_GrassCluster3D.asset");
            Mesh flowerTuftMesh = SaveStructureMesh(BuildVoxelGrassClusterMesh(0.065f, 602, true),  "Mesh_BTS_FlowerCluster3D.asset");

            // Preservar los árboles si ya existen bajo PraderasDelOrigen_Entorno
            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null)
            {
                envRoot = new GameObject("PraderasDelOrigen_Entorno");
                envRoot.transform.position = Vector3.zero;
            }

            // Eliminar hijos anteriores excepto Arboles_Voxel_Heroicos (que gestiona VoxelTreeGenerator)
            var toDelete = new List<GameObject>();
            for (int i = 0; i < envRoot.transform.childCount; i++)
            {
                var ch = envRoot.transform.GetChild(i).gameObject;
                if (ch.name != "Arboles_Voxel_Heroicos")
                    toDelete.Add(ch);
            }
            foreach (var go in toDelete)
                Object.DestroyImmediate(go);

            System.Func<float, float, float> getGroundY = (wx, wz) =>
            {
                if (terrain != null)
                    return terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                return playerPos.y;
            };

            // 1. Asegurar que PlayerArmature mira hacia el camino principal (-Z, rotY = 180)
            var playerObj = GameObject.Find("PlayerArmature");
            if (playerObj != null)
            {
                float py = getGroundY(playerPos.x, playerPos.z);
                playerObj.transform.position = new Vector3(playerPos.x, py + 0.04f, playerPos.z);
                playerObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            var structuresRoot = new GameObject("Ruinas_Y_Altares_Voxel3D");
            structuresRoot.transform.SetParent(envRoot.transform, false);

            // 2. Altar con la Espada de Madera Inicial ("Espada de Madera" - 5.2m delante del jugador)
            float swZ = -5.2f;
            float swX = GetRoadCenterX(playerPos, swZ) + 2.1f;
            var swordShrine = SpawnVoxelStructure(structuresRoot.transform, "EspadaDeMadera_Altar_Voxel",
                swordAltarMesh, voxelMat, PlaceOnTerrain(swX, playerPos.z + swZ, getGroundY, -0.05f), -25f, Vector3.one, true);
            AddWarmPointLight(swordShrine.transform, new Vector3(0f, 1.35f, 0f), new Color(1.0f, 0.84f, 0.45f), 2.2f, 5.5f);

            // 3. Módulos de Ruinas de Piedra Musgosa flanqueando el camino (Concept Art #1 "RUINAS DE PIEDRA (MÓDULOS)")
            float r1Z = -8.5f;
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_PilarMusgoso_Izq",
                pillarMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r1Z) - 4.3f, playerPos.z + r1Z, getGroundY, -0.12f), 18f, Vector3.one, true);

            float r2Z = -11.5f;
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_MuroEscalonado_Izq",
                wallMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r2Z) - 5.4f, playerPos.z + r2Z, getGroundY, -0.15f), 14f, Vector3.one, true);

            float r3Z = -10.0f;
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_PilarMusgoso_Der",
                pillarMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r3Z) + 4.5f, playerPos.z + r3Z, getGroundY, -0.12f), -22f, Vector3.one, true);

            float r4Z = -14.2f;
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_MuroEscalonado_Der",
                wallMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r4Z) + 5.6f, playerPos.z + r4Z, getGroundY, -0.15f), -162f, Vector3.one, true);

            // 4. Primer Checkpoint Altar Voxel ("Primer Checkpoint - Pradera Inicial" a -17.5m)
            float cpZ = -17.5f;
            float cpX = GetRoadCenterX(playerPos, cpZ) - 3.6f;
            var checkpoint = SpawnVoxelStructure(structuresRoot.transform, "Checkpoint_PraderaInicial_Voxel",
                checkpointMesh, voxelMat, PlaceOnTerrain(cpX, playerPos.z + cpZ, getGroundY, -0.10f), 30f, Vector3.one, true);
            AddWarmPointLight(checkpoint.transform, new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.78f, 0.36f), 4.0f, 10.5f);

            // 5. Gran Arco Antiguo de Piedra Voxel sobre el camino (a -24.5m)
            float archZ = -24.5f;
            float archX = GetRoadCenterX(playerPos, archZ);
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_ArcoAntiguo_Voxel",
                archwayMesh, voxelMat, PlaceOnTerrain(archX, playerPos.z + archZ, getGroundY, -0.18f), 6f, Vector3.one, true);

            // Ruinas adicionales más adelante enmarcando el valle
            float r5Z = -33.0f;
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_MuroLejano_Izq",
                wallMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r5Z) - 6.2f, playerPos.z + r5Z, getGroundY, -0.15f), 42f, Vector3.one * 1.15f, true);
            SpawnVoxelStructure(structuresRoot.transform, "Ruina_PilarLejano_Der",
                pillarMesh, voxelMat, PlaceOnTerrain(GetRoadCenterX(playerPos, r5Z) + 5.8f, playerPos.z + r5Z, getGroundY, -0.12f), -35f, Vector3.one * 1.10f, true);

            // 6. Sembrar 160 Clusters 3D Voxel de Pasto y Flores Silvestres a los lados del camino, junto a las ruinas y bajo los árboles
            var floraRoot = new GameObject("Pasto_Y_Flores_Clusters3D");
            floraRoot.transform.SetParent(envRoot.transform, false);
            Scatter3DVoxelMeadowFlora(floraRoot.transform, playerPos, getGroundY, grassTuftMesh, flowerTuftMesh, voxelMat);
        }

        // ======================== CONSTRUCTORES DE MALLAS VOXEL PARA ESTRUCTURAS ========================

        private static Mesh BuildVoxelRuinWallMesh(float voxelSize, int seed)
        {
            // Muro en L escalonado con sillares individuales, juntas, almenas rotas, escombros y musgo 3D colgante
            int gx = Mathf.CeilToInt(4.8f / voxelSize);
            int gy = Mathf.CeilToInt(3.6f / voxelSize);
            int gz = Mathf.CeilToInt(2.8f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Zócalo inferior de piedra pesada
            grid.AddBox(new Vector3(-2.10f, -0.10f, -0.55f), new Vector3(2.10f, 0.45f, 0.55f), VoxelGrid.STONE, StonePalette, seed + 1, 0.15f);
            // Ala corta en L
            grid.AddBox(new Vector3(-2.10f, -0.10f, -0.55f), new Vector3(-1.15f, 0.45f, 1.15f), VoxelGrid.STONE, StonePalette, seed + 2, 0.15f);

            // 5 Hiladas de sillares individuales con rotura escalonada hacia la derecha
            float[] courseMaxX = { 1.95f, 1.65f, 1.15f, 0.45f, -0.35f };
            for (int c = 0; c < courseMaxX.Length; c++)
            {
                float y0 = 0.45f + c * 0.48f;
                float y1 = y0 + 0.44f;
                float maxX = courseMaxX[c];
                float xCursor = -2.00f + (c % 2) * 0.22f;

                while (xCursor < maxX)
                {
                    float bw = Mathf.Min(0.76f, maxX - xCursor);
                    if (bw < 0.25f) break;
                    grid.AddBox(
                        new Vector3(xCursor, y0, -0.44f),
                        new Vector3(xCursor + bw - 0.05f, y1, 0.44f),
                        VoxelGrid.STONE, StonePalette, seed + 20 + c * 10 + Mathf.RoundToInt(xCursor * 10f), 0.25f);
                    xCursor += bw;
                }
            }

            // Sillar de esquina alto en el ala en L
            grid.AddBox(new Vector3(-2.00f, 0.45f, 0.35f), new Vector3(-1.25f, 1.85f, 1.05f), VoxelGrid.STONE, StonePalette, seed + 90, 0.25f);

            // Escombros caídos al pie del muro
            grid.AddBox(new Vector3(1.35f, -0.10f, 0.35f), new Vector3(1.95f, 0.38f, 0.90f), VoxelGrid.STONE, StonePalette, seed + 95, 0.30f);
            grid.AddBox(new Vector3(0.55f, -0.10f, -0.95f), new Vector3(1.10f, 0.32f, -0.45f), VoxelGrid.STONE, StonePalette, seed + 96, 0.30f);

            // Manto de musgo 3D colgando sobre la cresta rota del muro y en la base
            grid.AddFoliageCluster(new Vector3(-1.35f, 2.55f, 0.0f), new Vector3(0.85f, 0.42f, 0.62f), MossPalette, 2, seed + 110, true);
            grid.AddFoliageCluster(new Vector3(-0.15f, 1.95f, 0.05f), new Vector3(0.75f, 0.38f, 0.58f), MossPalette, 2, seed + 111, true);
            grid.AddFoliageCluster(new Vector3(1.15f, 1.05f, 0.0f), new Vector3(0.68f, 0.35f, 0.55f), MossPalette, 1, seed + 112, true);
            grid.AddFoliageCluster(new Vector3(-1.60f, 0.22f, 0.75f), new Vector3(0.70f, 0.32f, 0.65f), MossPalette, 1, seed + 113, false);

            return grid.BuildMesh("BTS_RuinWall_Voxel");
        }

        private static Mesh BuildVoxelRuinPillarMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.8f / voxelSize);
            int gy = Mathf.CeilToInt(4.4f / voxelSize);
            int gz = Mathf.CeilToInt(2.8f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Basamento escalonado
            grid.AddBox(new Vector3(-0.92f, -0.10f, -0.92f), new Vector3(0.92f, 0.36f, 0.92f), VoxelGrid.STONE, StonePalette, seed + 1, 0.20f);
            grid.AddBox(new Vector3(-0.72f, 0.36f, -0.72f), new Vector3(0.72f, 0.72f, 0.72f), VoxelGrid.STONE, StonePalette, seed + 2, 0.20f);

            // 5 Tambores de columna cincelados
            for (int d = 0; d < 5; d++)
            {
                float y0 = 0.72f + d * 0.52f;
                float shiftX = (d == 3) ? 0.05f : 0f;
                grid.AddBox(new Vector3(-0.48f + shiftX, y0, -0.48f), new Vector3(0.48f + shiftX, y0 + 0.48f, 0.48f),
                    VoxelGrid.STONE, StonePalette, seed + 10 + d, 0.35f);
            }

            // Capitel roto e inclinado
            grid.AddBox(new Vector3(-0.68f, 3.28f, -0.65f), new Vector3(0.52f, 3.68f, 0.65f), VoxelGrid.STONE, StonePalette, seed + 30, 0.25f);

            // Tambor caído en el suelo junto al pilar
            grid.AddBox(new Vector3(0.55f, -0.10f, 0.25f), new Vector3(1.18f, 0.42f, 0.88f), VoxelGrid.STONE, StonePalette, seed + 40, 0.30f);

            // Musgo 3D coronando el capitel y abrazando el zócalo
            grid.AddFoliageCluster(new Vector3(-0.10f, 3.72f, 0.0f), new Vector3(0.68f, 0.35f, 0.65f), MossPalette, 2, seed + 50, true);
            grid.AddFoliageCluster(new Vector3(0.68f, 0.38f, 0.52f), new Vector3(0.58f, 0.30f, 0.58f), MossPalette, 1, seed + 51, false);

            return grid.BuildMesh("BTS_RuinPillar_Voxel");
        }

        private static Mesh BuildVoxelRuinArchwayMesh(float voxelSize, int seed)
        {
            // Gran Arco Antiguo sobre el camino: 8.2m ancho, 6.2m alto
            int gx = Mathf.CeilToInt(8.6f / voxelSize);
            int gy = Mathf.CeilToInt(6.4f / voxelSize);
            int gz = Mathf.CeilToInt(2.8f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.18f);

            float[] pierSides = { -2.85f, 2.85f };
            for (int s = 0; s < 2; s++)
            {
                float cx = pierSides[s];
                // Zócalo de cada pilar del arco
                grid.AddBox(new Vector3(cx - 0.95f, -0.15f, -0.95f), new Vector3(cx + 0.95f, 0.50f, 0.95f), VoxelGrid.STONE, StonePalette, seed + s * 10, 0.20f);
                grid.AddBox(new Vector3(cx - 0.78f, 0.50f, -0.78f), new Vector3(cx + 0.78f, 1.05f, 0.78f), VoxelGrid.STONE, StonePalette, seed + s * 10 + 1, 0.20f);

                // Fuste del pilar hasta la imposta (y = 3.65m)
                for (int c = 0; c < 5; c++)
                {
                    float y0 = 1.05f + c * 0.52f;
                    grid.AddBox(new Vector3(cx - 0.62f, y0, -0.62f), new Vector3(cx + 0.62f, y0 + 0.49f, 0.62f),
                        VoxelGrid.STONE, StonePalette, seed + 20 + s * 10 + c, 0.25f);
                }

                // Cornisa de imposta
                grid.AddBox(new Vector3(cx - 0.78f, 3.65f, -0.75f), new Vector3(cx + 0.78f, 4.00f, 0.75f), VoxelGrid.STONE, StonePalette, seed + 40 + s, 0.20f);
            }

            // Arco abovedado de dovelas escalonadas + muro timpánico roto
            int archSteps = 18;
            for (int i = 0; i <= archSteps; i++)
            {
                float t = i / (float)archSteps;
                float ang = t * Mathf.PI;
                float ax = -Mathf.Cos(ang) * 2.75f;
                float ay = 3.70f + Mathf.Sin(ang) * 1.45f;

                grid.AddBox(new Vector3(ax - 0.42f, ay - 0.28f, -0.60f), new Vector3(ax + 0.42f, ay + 0.42f, 0.60f),
                    VoxelGrid.STONE, StonePalette, seed + 60 + i, 0.20f);

                // Remate superior de mampostería sobre el arco
                float topY = 5.45f - Mathf.Abs(t - 0.5f) * 0.55f;
                grid.AddBox(new Vector3(ax - 0.38f, ay + 0.35f, -0.50f), new Vector3(ax + 0.38f, topY, 0.50f),
                    VoxelGrid.STONE, StonePalette, seed + 90 + i, 0.25f);
            }

            // Manto exuberante de musgo y enredaderas voxel sobre el dintel del arco
            grid.AddFoliageCluster(new Vector3(-1.45f, 5.35f, 0f), new Vector3(1.15f, 0.50f, 0.78f), MossPalette, 2, seed + 120, true);
            grid.AddFoliageCluster(new Vector3( 0.20f, 5.55f, 0f), new Vector3(1.25f, 0.52f, 0.80f), MossPalette, 3, seed + 121, true);
            grid.AddFoliageCluster(new Vector3( 1.75f, 5.25f, 0f), new Vector3(1.05f, 0.48f, 0.75f), MossPalette, 2, seed + 122, true);
            grid.AddFoliageCluster(new Vector3(-2.85f, 0.45f, 0.75f), new Vector3(0.75f, 0.40f, 0.65f), MossPalette, 1, seed + 123, false);
            grid.AddFoliageCluster(new Vector3( 2.85f, 0.45f, -0.75f), new Vector3(0.75f, 0.40f, 0.65f), MossPalette, 1, seed + 124, false);

            return grid.BuildMesh("BTS_RuinArchway_Voxel");
        }

        private static Mesh BuildVoxelSwordShrineMesh(float voxelSize, int seed)
        {
            // Altar de piedra musgosa con la Espada de Madera Inicial esculpida en voxels finos (voxelSize = 0.07m)
            int gx = Mathf.CeilToInt(2.2f / voxelSize);
            int gy = Mathf.CeilToInt(2.2f / voxelSize);
            int gz = Mathf.CeilToInt(2.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.05f);

            // Base escalonada del altar de piedra
            grid.AddBox(new Vector3(-0.78f, -0.05f, -0.68f), new Vector3(0.78f, 0.24f, 0.68f), VoxelGrid.STONE, StonePalette, seed + 1, 0.20f);
            grid.AddBox(new Vector3(-0.56f,  0.24f, -0.48f), new Vector3(0.56f, 0.54f, 0.48f), VoxelGrid.STONE, StonePalette, seed + 2, 0.25f);
            grid.AddBox(new Vector3(-0.36f,  0.54f, -0.32f), new Vector3(0.36f, 0.78f, 0.32f), VoxelGrid.STONE, StonePalette, seed + 3, 0.25f);

            // Musgo y flores rodeando el pedestal de la espada
            grid.AddFoliageCluster(new Vector3(-0.48f, 0.28f, 0.35f), new Vector3(0.38f, 0.22f, 0.38f), MossPalette, 2, seed + 10, false);
            grid.AddFoliageCluster(new Vector3( 0.45f, 0.52f, -0.25f), new Vector3(0.34f, 0.20f, 0.34f), MossPalette, 3, seed + 11, false);

            // Espada de Madera Inicial clavada en el altar (Hoja, Guarda cruzada, Empuñadura y Pomo)
            // Hoja de madera (de y = 0.68m a y = 1.48m)
            grid.AddBox(new Vector3(-0.07f, 0.68f, -0.04f), new Vector3(0.07f, 1.48f, 0.04f), VoxelGrid.BARK, WoodPalette, seed + 20, 0f);
            // Guarda cruzada
            grid.AddBox(new Vector3(-0.26f, 1.44f, -0.06f), new Vector3(0.26f, 1.54f, 0.06f), VoxelGrid.BARK, WoodPalette, seed + 21, 0f);
            // Empuñadura envuelta en cuero oscuro
            Color[] gripCols = { new Color(0.22f, 0.16f, 0.12f), new Color(0.28f, 0.20f, 0.15f) };
            grid.AddBox(new Vector3(-0.05f, 1.54f, -0.05f), new Vector3(0.05f, 1.80f, 0.05f), VoxelGrid.BARK, gripCols, seed + 22, 0f);
            // Pomo de madera dorada
            grid.AddBox(new Vector3(-0.09f, 1.80f, -0.08f), new Vector3(0.09f, 1.92f, 0.08f), VoxelGrid.BARK, WoodPalette, seed + 23, 0f);

            return grid.BuildMesh("BTS_SwordShrine_Voxel");
        }

        private static Mesh BuildVoxelCheckpointAltarMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(3.2f / voxelSize);
            int gy = Mathf.CeilToInt(3.0f / voxelSize);
            int gz = Mathf.CeilToInt(3.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.08f);

            // Plataforma escalonada de santuario Soulslike
            grid.AddBox(new Vector3(-1.25f, -0.08f, -1.25f), new Vector3(1.25f, 0.24f, 1.25f), VoxelGrid.STONE, StonePalette, seed + 1, 0.20f);
            grid.AddBox(new Vector3(-0.92f,  0.24f, -0.92f), new Vector3(0.92f, 0.52f, 0.92f), VoxelGrid.STONE, StonePalette, seed + 2, 0.20f);

            // Obelisco central labrado
            grid.AddBox(new Vector3(-0.42f, 0.52f, -0.42f), new Vector3(0.42f, 1.55f, 0.42f), VoxelGrid.STONE, StonePalette, seed + 3, 0.20f);
            grid.AddBox(new Vector3(-0.52f, 1.55f, -0.52f), new Vector3(0.52f, 1.78f, 0.52f), VoxelGrid.STONE, StonePalette, seed + 4, 0.20f);

            // Núcleo de farol / cristal dorado-ámbar en la cima del altar
            Color[] amberGlow =
            {
                new Color(0.98f, 0.78f, 0.28f),
                new Color(1.00f, 0.88f, 0.45f)
            };
            grid.AddBox(new Vector3(-0.22f, 1.78f, -0.22f), new Vector3(0.22f, 2.25f, 0.22f), VoxelGrid.GLOW, amberGlow, seed + 5, 0f);

            // Sombrerete de piedra sobre el farol
            grid.AddBox(new Vector3(-0.36f, 2.25f, -0.36f), new Vector3(0.36f, 2.48f, 0.36f), VoxelGrid.STONE, StonePalette, seed + 6, 0.25f);

            // Musgo en las esquinas de la plataforma
            grid.AddFoliageCluster(new Vector3(-0.85f, 0.30f, 0.85f), new Vector3(0.45f, 0.25f, 0.45f), MossPalette, 2, seed + 10, false);
            grid.AddFoliageCluster(new Vector3( 0.85f, 0.30f, -0.85f), new Vector3(0.45f, 0.25f, 0.45f), MossPalette, 2, seed + 11, false);

            return grid.BuildMesh("BTS_CheckpointAltar_Voxel");
        }

        private static Mesh BuildVoxelGrassClusterMesh(float voxelSize, int seed, bool withFlowers)
        {
            // Cluster 3D de briznas de pasto escalonadas ("PASTO (CLUSTERS Y PLANOS)" y "FLORES Y HIERBAS (PRADERA)")
            int gx = Mathf.CeilToInt(1.35f / voxelSize);
            int gy = Mathf.CeilToInt(0.95f / voxelSize);
            int gz = Mathf.CeilToInt(1.35f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.04f);

            var rng = new System.Random(seed);
            Color[] flowerPalette =
            {
                new Color(0.96f, 0.94f, 0.84f), // Blanco manzanilla
                new Color(0.96f, 0.78f, 0.22f), // Amarillo dorado
                new Color(0.55f, 0.78f, 0.96f)  // Azul celeste
            };

            int bladeCount = 14;
            for (int b = 0; b < bladeCount; b++)
            {
                float ang = (b * (360f / bladeCount) + rng.Next(-10, 10)) * Mathf.Deg2Rad;
                float dist = 0.08f + (b % 3) * 0.14f;
                float sx = Mathf.Cos(ang) * dist;
                float sz = Mathf.Sin(ang) * dist;

                int heightVoxels = rng.Next(5, 11);
                float leanX = Mathf.Cos(ang) * 0.18f;
                float leanZ = Mathf.Sin(ang) * 0.18f;

                Vector3 gStart = grid.LocalToGrid(new Vector3(sx, 0f, sz));
                for (int h = 0; h < heightVoxels; h++)
                {
                    float t = h / (float)Mathf.Max(1, heightVoxels - 1);
                    int vx = Mathf.RoundToInt(gStart.x + (leanX * t * t) / voxelSize);
                    int vy = h;
                    int vz = Mathf.RoundToInt(gStart.z + (leanZ * t * t) / voxelSize);

                    int tierIdx = Mathf.Clamp(Mathf.FloorToInt(t * MossPalette.Length), 0, MossPalette.Length - 1);
                    grid.Set(vx, vy, vz, VoxelGrid.LEAF, MossPalette[tierIdx], true);
                    if (h < heightVoxels / 2)
                        grid.Set(vx + 1, vy, vz, VoxelGrid.LEAF, MossPalette[Mathf.Max(0, tierIdx - 1)], false);
                }

                // Si incluye flores silvestres, coronar algunas briznas con capullos 3D
                if (withFlowers && (b % 3 == 0))
                {
                    int fx = Mathf.RoundToInt(gStart.x + leanX / voxelSize);
                    int fy = Mathf.Min(gy - 2, heightVoxels);
                    int fz = Mathf.RoundToInt(gStart.z + leanZ / voxelSize);
                    Color fc = flowerPalette[b % flowerPalette.Length];
                    grid.Set(fx, fy, fz, VoxelGrid.GLOW, fc, true);
                    grid.Set(fx + 1, fy, fz, VoxelGrid.GLOW, fc, true);
                }
            }

            return grid.BuildMesh(withFlowers ? "BTS_FlowerCluster3D" : "BTS_GrassCluster3D");
        }

        private static void Scatter3DVoxelMeadowFlora(
            Transform parent, Vector3 playerPos, System.Func<float, float, float> getGroundY,
            Mesh grassMesh, Mesh flowerMesh, Material mat)
        {
            var rng = new System.Random(909);

            // Sembrar 160 manojos 3D a ambos lados del camino, al pie de las ruinas y alrededor de los árboles
            for (int i = 0; i < 160; i++)
            {
                float zOff = -68f + (i / 160f) * 82f; // De z = -68m a z = +14m
                float roadX = GetRoadCenterX(playerPos, zOff);

                float side = (i % 2 == 0) ? -1f : 1f;
                float distFromRoad = 2.5f + (float)rng.NextDouble() * 14.5f;
                // Concentrar más manojos cerca del borde del camino y de las ruinas
                if (i % 3 == 0)
                    distFromRoad = 2.3f + (float)rng.NextDouble() * 3.2f;

                float wx = roadX + side * distFromRoad + ((float)rng.NextDouble() - 0.5f) * 1.5f;
                float wz = playerPos.z + zOff + ((float)rng.NextDouble() - 0.5f) * 1.5f;

                // No colocar encima del jugador
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(playerPos.x, playerPos.z)) < 2.2f)
                    continue;

                bool isFlower = (i % 3 == 0);
                float scale = 0.85f + (float)rng.NextDouble() * 0.45f;
                float rotY = (float)rng.NextDouble() * 360f;

                SpawnVoxelStructure(
                    parent,
                    isFlower ? $"Flores3D_{i:000}" : $"Pasto3D_{i:000}",
                    isFlower ? flowerMesh : grassMesh,
                    mat,
                    PlaceOnTerrain(wx, wz, getGroundY, -0.02f),
                    rotY,
                    new Vector3(scale, scale, scale),
                    false);
            }
        }

        private static GameObject SpawnVoxelStructure(
            Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, float rotY, Vector3 scale, bool addCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = scale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            if (addCollider && mesh != null)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
            }

            return go;
        }

        private static void AddWarmPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var lightGo = new GameObject("Luz_Calida");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = localPos;
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Vector3 PlaceOnTerrain(float x, float z, System.Func<float, float, float> getY, float yOffset = 0f)
        {
            return new Vector3(x, getY(x, z) + yOffset, z);
        }

        private static Mesh SaveStructureMesh(Mesh mesh, string fileName)
        {
            string path = $"{MeshDir}/{fileName}";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetUVs(0, mesh.uv);
                existing.SetColors(mesh.colors32);
                existing.SetTriangles(mesh.triangles, 0);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ======================== 5. PROTAGONISTA Y POLYTOPE ========================

        private static void SetupProtagonistVisuals(GameObject playerObj)
        {
            var shader = Shader.Find("BeyondTheSky/ProgressivePixelLit");
            if (shader == null) return;

            string matPath = MatDir + "/M_Protagonist_PixelLit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            var bodyTex = GenerateProtagonistPaletteTexture();
            var bodyTexAsset = SavePixelTexture(bodyTex, "BTS_Protagonist_Surface.png", false);

            mat.SetTexture("_BaseMap", bodyTexAsset);
            mat.SetColor("_BaseColor", new Color(0.88f, 0.85f, 0.82f, 1f));
            mat.SetFloat("_Smoothness", 0.22f);
            mat.SetInt("_PixelStage", 0);
            EditorUtility.SetDirty(mat);

            foreach (var r in playerObj.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;

            var ctrl = playerObj.GetComponent<ProgressivePixelationController>();
            if (ctrl == null)
                ctrl = playerObj.AddComponent<ProgressivePixelationController>();

            ctrl.playerLevel = 1;
            ctrl.AutoCollectRenderers();
            ctrl.ApplyPixelationStage();
            EditorUtility.SetDirty(playerObj);
        }

        private static Texture2D GenerateProtagonistPaletteTexture()
        {
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    Color c = (v > 0.62f)
                        ? new Color(0.84f, 0.81f, 0.76f, 1f)
                        : new Color(0.22f, 0.24f, 0.27f, 1f);

                    if (((x / 4 + y / 4) % 2) == 0)
                        c *= 0.94f;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static void ConfigurePolytopeForPixelArt()
        {
            var ptTexGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Polytope Studio" });
            foreach (var guid in ptTexGuids)
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null && imp.filterMode != FilterMode.Point)
                {
                    bool isSky = p.Contains("Skybox");
                    imp.filterMode = FilterMode.Point;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.maxTextureSize = isSky ? 512 : 64;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ConfigureAtmosphericLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0014f;
            RenderSettings.fogColor = new Color(0.58f, 0.69f, 0.80f, 1.0f);

            var dirLightObj = GameObject.Find("Directional Light");
            if (dirLightObj != null)
            {
                dirLightObj.transform.rotation = Quaternion.Euler(46f, 152f, 0f);
                var light = dirLightObj.GetComponent<Light>();
                if (light != null)
                {
                    light.color = new Color(1.0f, 0.94f, 0.82f, 1.0f);
                    light.intensity = 1.55f;
                    light.shadows = LightShadows.Soft;
                }
            }

            // Aumentar la distancia de sombras en URP para que los árboles y ruinas proyecten sombras nítidas a lo lejos
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = 65f;
                urp.shadowCascadeCount = 2;
                EditorUtility.SetDirty(urp);
            }
        }
    }
}
