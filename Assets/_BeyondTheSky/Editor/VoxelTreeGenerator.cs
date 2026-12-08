using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeyondTheSky.EditorTools
{
    public static class VoxelTreeGenerator
    {
        private const string BaseDir   = "Assets/_BeyondTheSky";
        private const string TexDir    = BaseDir + "/Textures/PixelTerrain";
        private const string MatDir    = BaseDir + "/Materials";
        private const string MeshDir   = BaseDir + "/Meshes/VoxelTrees";
        private const string PrefabDir = BaseDir + "/Prefabs/Environment";

        // Paleta oficial de 6 tonos de follaje inspirada en "ÁRBOL GIGANTE - HOJA DE GIRO"
        private static readonly Color[] OakLeafTiers =
        {
            new Color(0.15f, 0.25f, 0.14f), // Tier 0: Sombra profunda interior (bóveda bajo la copa)
            new Color(0.23f, 0.36f, 0.18f), // Tier 1: Faldón inferior musgo oscuro
            new Color(0.32f, 0.47f, 0.21f), // Tier 2: Verde pradera medio
            new Color(0.44f, 0.58f, 0.24f), // Tier 3: Verde oliva iluminado
            new Color(0.57f, 0.69f, 0.28f), // Tier 4: Corona dorada-verde al sol
            new Color(0.68f, 0.77f, 0.34f)  // Tier 5: Puntas soleadas superiores
        };

        private static readonly Color[] PineLeafTiers =
        {
            new Color(0.12f, 0.22f, 0.15f), // Tier 0: Interior cerrado bajo el pino
            new Color(0.18f, 0.30f, 0.19f), // Tier 1: Agujas inferiores pino oscuro
            new Color(0.25f, 0.39f, 0.22f), // Tier 2: Verde bosque conífera
            new Color(0.35f, 0.50f, 0.25f), // Tier 3: Verde pino soleado
            new Color(0.47f, 0.61f, 0.28f)  // Tier 4: Puntas superiores cálidas
        };

        private static readonly Color[] BarkPalette =
        {
            new Color(0.25f, 0.17f, 0.12f), // Fisura profunda de corteza
            new Color(0.35f, 0.24f, 0.16f), // Corteza sombra
            new Color(0.45f, 0.31f, 0.21f), // Corteza roble medio
            new Color(0.55f, 0.39f, 0.26f), // Placa cálida de corteza
            new Color(0.64f, 0.46f, 0.31f)  // Cresta iluminada
        };

        private static readonly Color[] RuinStonePalette =
        {
            new Color(0.36f, 0.37f, 0.35f),
            new Color(0.46f, 0.47f, 0.44f),
            new Color(0.55f, 0.55f, 0.51f),
            new Color(0.32f, 0.44f, 0.22f)
        };

        [MenuItem("Beyond the Sky/2. Generar y Reemplazar Árboles Voxel 3D (Árbol Gigante, Mediano y Pino)")]
        public static string GenerateAndReplaceTrees()
        {
            EnsureFolders();

            Material treeMat = VoxelGrid.GetOrCreateVoxelLitMaterial();

            var mediumTreePrefab = CreateMediumOakTreePrefab(treeMat);
            var pineTreePrefab   = CreateVoxelPineTreePrefab(treeMat);
            var giantTreePrefab  = CreateGiantLandmarkTreePrefab(treeMat);
            var voxelShrubPrefab = CreateVoxelShrubPrefab(treeMat);

            ReplaceTerrainAndSceneTrees(mediumTreePrefab, pineTreePrefab, giantTreePrefab, voxelShrubPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            return "Árboles Voxel 3D con bóveda de ramas visible, follaje cerrado por debajo y AO por vértice aplicados.";
        }

        private static void EnsureFolders()
        {
            string[] dirs = { BaseDir, BaseDir + "/Textures", TexDir, MatDir, BaseDir + "/Meshes", MeshDir, BaseDir + "/Prefabs", PrefabDir };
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

        // ======================== 1. ÁRBOL MEDIANO DE PRADERA (BÓVEDA DE RAMAS + COPA CERRADA) ========================

        private static GameObject CreateMediumOakTreePrefab(Material mat)
        {
            var meshLod0 = SaveMeshAsset(BuildOakTreeVoxelMesh(0.17f, 101), "Mesh_BTS_OakTree_LOD0.asset");
            var meshLod1 = SaveMeshAsset(BuildOakTreeVoxelMesh(0.28f, 101), "Mesh_BTS_OakTree_LOD1.asset");
            var meshLod2 = SaveMeshAsset(BuildOakTreeVoxelMesh(0.46f, 101), "Mesh_BTS_OakTree_LOD2.asset");

            return SaveLODTreePrefab("BTS_ArbolMediano_Voxel", meshLod0, meshLod1, meshLod2, mat, new Vector3(0f, 3.8f, 0f), new Vector3(1.1f, 7.6f, 1.1f));
        }

        private static Mesh BuildOakTreeVoxelMesh(float voxelSize, int seed)
        {
            // Mundo: 13.4m ancho x 12.2m alto
            int gx = Mathf.CeilToInt(13.6f / voxelSize);
            int gy = Mathf.CeilToInt(12.4f / voxelSize);
            int gz = Mathf.CeilToInt(13.6f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.55f);

            // A. 6 Raíces contrafuerte profundas en la base (y = -0.50m .. 1.05m)
            for (int r = 0; r < 6; r++)
            {
                float ang = (r * 60f + 18f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                grid.AddCurvedBranch(
                    new Vector3(dir.x * 0.24f, 1.05f, dir.z * 0.24f),
                    new Vector3(dir.x * 0.88f, 0.25f, dir.z * 0.88f),
                    new Vector3(dir.x * 1.65f, -0.45f, dir.z * 1.65f),
                    0.38f, 0.20f, BarkPalette, seed + r * 7, false);
            }

            // B. Tronco principal esbelto y orgánico hasta la horquilla principal (y = 4.50m)
            grid.AddCurvedBranch(
                new Vector3(0f, -0.50f, 0f),
                new Vector3(0.10f, 2.15f, -0.06f),
                new Vector3(-0.04f, 4.50f, 0.04f),
                0.60f, 0.42f, BarkPalette, seed + 10, false);

            // Eje central ascendente que sube hasta el techo de la bóveda (y = 4.3m .. 6.8m)
            grid.AddCurvedBranch(
                new Vector3(-0.04f, 4.30f, 0.04f),
                new Vector3(0.05f, 5.55f, -0.04f),
                new Vector3(0.0f, 6.85f, 0.0f),
                0.38f, 0.22f, BarkPalette, seed + 15, false);

            // C1. 5 Ramas bajas/medias que nacen desde la mitad inferior del tronco (y = 2.05m .. 3.45m)
            // Se arquean hacia afuera y hacia arriba conectándose directamente con la bóveda de la copa (y = 5.2m)
            // para que todo el tronco tenga ramas visibles y nunca se sienta vacío!
            float[] lowBranchHeights = { 2.05f, 2.40f, 2.75f, 3.10f, 3.45f };
            float[] lowBranchAngles  = { 25f, 98f, 172f, 245f, 318f };
            for (int s = 0; s < 5; s++)
            {
                float rad = lowBranchAngles[s] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

                Vector3 sStart = new Vector3(dir.x * 0.22f, lowBranchHeights[s], dir.z * 0.22f);
                Vector3 sCtrl  = sStart + dir * 1.85f + perp * 0.22f + new Vector3(0f, 1.15f, 0f);
                Vector3 sEnd   = sStart + dir * 3.55f + new Vector3(0f, 3.25f - s * 0.22f, 0f);
                grid.AddCurvedBranch(sStart, sCtrl, sEnd, 0.28f, 0.16f, BarkPalette, seed + 20 + s, false);

                // Sub-rama secundaria que sale a mitad de camino y también sube hacia la copa exterior
                Vector3 twigStart = Vector3.Lerp(sStart, sCtrl, 0.70f);
                Vector3 twigEnd   = twigStart + (dir + perp * 0.48f).normalized * 2.10f + new Vector3(0f, 2.15f, 0f);
                grid.AddCurvedBranch(twigStart, (twigStart + twigEnd) * 0.5f + new Vector3(0f, 0.35f, 0f), twigEnd, 0.21f, 0.14f, BarkPalette, seed + 25 + s, false);

                // Domo de follaje en la llegada superior de esta rama (y = 5.6m)
                grid.AddFoliageCluster(sEnd + new Vector3(0f, 0.45f, 0f),
                    new Vector3(1.75f, 1.25f, 1.75f), OakLeafTiers, 1, seed + 28 + s, true);
                grid.AddFoliageCluster(twigEnd + new Vector3(0f, 0.45f, 0f),
                    new Vector3(1.55f, 1.15f, 1.55f), OakLeafTiers, 1, seed + 40 + s, true);
            }

            // D. 8 Grandes Ramas Primarias de la Horquilla (y = 3.85m .. 4.45m) + 16 Sub-ramas Secundarias + 8 Ramas de Bóveda
            for (int i = 0; i < 8; i++)
            {
                float baseDeg = i * 45f + ((i % 2 == 0) ? 5f : -5f);
                float rad = baseDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

                float startY = 3.85f + (i % 3) * 0.22f;
                Vector3 pStart = new Vector3(dir.x * 0.18f, startY, dir.z * 0.18f);
                Vector3 pCtrl  = pStart + dir * 2.05f + perp * ((i % 2 == 0) ? 0.28f : -0.28f) + new Vector3(0f, 1.15f, 0f);
                Vector3 pEnd   = pStart + dir * 4.05f + new Vector3(0f, 2.35f + (i % 2) * 0.20f, 0f);

                grid.AddCurvedBranch(pStart, pCtrl, pEnd, 0.36f, 0.18f, BarkPalette, seed + 100 + i, false);

                Vector3 forkPt = Vector3.Lerp(pStart, pCtrl, 0.68f);
                Vector3 subLeftEnd  = forkPt + (dir + perp * 0.48f).normalized * 2.45f + new Vector3(0f, 1.75f, 0f);
                Vector3 subRightEnd = pCtrl  + (dir - perp * 0.42f).normalized * 2.15f + new Vector3(0f, 1.75f, 0f);

                grid.AddCurvedBranch(forkPt, (forkPt + subLeftEnd) * 0.5f + new Vector3(0f, 0.25f, 0f), subLeftEnd, 0.25f, 0.15f, BarkPalette, seed + 120 + i, false);
                grid.AddCurvedBranch(pCtrl,  (pCtrl + subRightEnd) * 0.5f + new Vector3(0f, 0.30f, 0f), subRightEnd, 0.24f, 0.15f, BarkPalette, seed + 140 + i, false);

                Vector3 vaultBranchEnd = forkPt + dir * 0.65f + new Vector3(0f, 2.25f, 0f);
                grid.AddCurvedBranch(forkPt, (forkPt + vaultBranchEnd) * 0.5f, vaultBranchEnd, 0.23f, 0.15f, BarkPalette, seed + 160 + i, false);

                grid.AddFoliageCluster(pEnd + new Vector3(0f, 0.35f, 0f), new Vector3(1.95f, 1.35f, 1.95f), OakLeafTiers, 2, seed + 220 + i, true);
                grid.AddFoliageCluster(subLeftEnd + new Vector3(0f, 0.35f, 0f), new Vector3(1.75f, 1.25f, 1.75f), OakLeafTiers, 1, seed + 240 + i, true);
                grid.AddFoliageCluster(subRightEnd + new Vector3(0f, 0.35f, 0f), new Vector3(1.85f, 1.30f, 1.85f), OakLeafTiers, 3, seed + 260 + i, true);
                grid.AddFoliageCluster(vaultBranchEnd + new Vector3(0f, 0.45f, 0f), new Vector3(2.05f, 1.35f, 2.05f), OakLeafTiers, 1, seed + 280 + i, true);
            }

            // E. Techo de la Bóveda Central + Corona Superior Soleada
            grid.AddFoliageCluster(new Vector3(0f, 6.85f, 0f), new Vector3(3.25f, 1.55f, 3.25f), OakLeafTiers, 0, seed + 301, true);

            for (int k = 0; k < 6; k++)
            {
                float rad = (k * 60f + 25f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 2.35f, 7.65f + (k % 2) * 0.25f, Mathf.Sin(rad) * 2.35f);
                grid.AddFoliageCluster(pos, new Vector3(2.30f, 1.45f, 2.30f), OakLeafTiers, 3, seed + 320 + k, true);
            }

            grid.AddFoliageCluster(new Vector3(0f, 8.55f, 0f), new Vector3(2.85f, 1.55f, 2.85f), OakLeafTiers, 4, seed + 350, false);
            grid.AddFoliageCluster(new Vector3(0.85f, 9.15f, 0.55f), new Vector3(1.95f, 1.25f, 1.95f), OakLeafTiers, 5, seed + 351, false);
            grid.AddFoliageCluster(new Vector3(-0.90f, 9.05f, -0.60f), new Vector3(1.85f, 1.20f, 1.85f), OakLeafTiers, 5, seed + 352, false);

            // F. Esculpir el piso escalonado de la bóveda inferior (y ~ 4.85m..5.35m con ondas orgánicas)
            // Deja el 100% de las ramas bajas, medias y primarias (de y = 2.0m a y = 5.1m) completamente visibles
            // en 360 grados, mientras todas las puntas de las ramas se incrustan en la base cerrada del follaje!
            for (int y = 0; y < gy; y++)
            {
                for (int z = 0; z < gz; z++)
                {
                    for (int x = 0; x < gx; x++)
                    {
                        if (grid.GetType(x, y, z) != VoxelGrid.LEAF) continue;
                        Vector3 lp = grid.GridToLocal(x + 0.5f, y + 0.5f, z + 0.5f);
                        float hDist = Mathf.Sqrt(lp.x * lp.x + lp.z * lp.z);
                        float ang = Mathf.Atan2(lp.z, lp.x);
                        float wave = Mathf.Sin(ang * 5f + seed) * 0.22f + (VoxelGrid.Hash3(x >> 1, 0, z >> 1, seed) - 0.5f) * 0.28f;
                        // Bóveda arqueada: más alta cerca del tronco (5.25m) y bajando suavemente en el borde exterior (4.65m)
                        float vaultFloorY = 5.25f - Mathf.Clamp01(hDist / 4.8f) * 0.60f + wave;
                        if (lp.y < vaultFloorY)
                        {
                            grid.Clear(x, y, z);
                        }
                    }
                }
            }

            return grid.BuildMesh("BTS_OakTree_Voxel");
        }

        // ======================== 2. PINO / CONÍFERA VOXEL 3D (CON RAMAS RADIALES INFERIORES) ========================

        private static GameObject CreateVoxelPineTreePrefab(Material mat)
        {
            var meshLod0 = SaveMeshAsset(BuildPineTreeVoxelMesh(0.18f, 202), "Mesh_BTS_PineTree_LOD0.asset");
            var meshLod1 = SaveMeshAsset(BuildPineTreeVoxelMesh(0.30f, 202), "Mesh_BTS_PineTree_LOD1.asset");
            var meshLod2 = SaveMeshAsset(BuildPineTreeVoxelMesh(0.48f, 202), "Mesh_BTS_PineTree_LOD2.asset");

            return SaveLODTreePrefab("BTS_PinoConifera_Voxel", meshLod0, meshLod1, meshLod2, mat, new Vector3(0f, 5.0f, 0f), new Vector3(1.0f, 10.0f, 1.0f));
        }

        private static Mesh BuildPineTreeVoxelMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(9.2f / voxelSize);
            int gy = Mathf.CeilToInt(13.8f / voxelSize);
            int gz = Mathf.CeilToInt(9.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.35f);

            for (int r = 0; r < 5; r++)
            {
                float ang = (r * 72f + 10f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                grid.AddCurvedBranch(
                    new Vector3(dir.x * 0.20f, 0.95f, dir.z * 0.20f),
                    new Vector3(dir.x * 0.70f, 0.25f, dir.z * 0.70f),
                    new Vector3(dir.x * 1.30f, -0.25f, dir.z * 1.30f),
                    0.35f, 0.18f, BarkPalette, seed + r * 5, false);
            }

            grid.AddCurvedBranch(
                new Vector3(0f, -0.30f, 0f),
                new Vector3(0.05f, 5.20f, -0.04f),
                new Vector3(0f, 10.80f, 0f),
                0.56f, 0.20f, BarkPalette, seed + 11, false);

            float[] tierY     = { 2.65f, 4.35f, 6.00f, 7.60f, 9.15f };
            float[] tierReach = { 3.35f, 2.85f, 2.35f, 1.80f, 1.25f };
            int[]   tierBranches = { 7, 7, 6, 6, 5 };

            for (int t = 0; t < 5; t++)
            {
                float y0 = tierY[t];
                float reach = tierReach[t];
                int count = tierBranches[t];
                int baseLeafTier = Mathf.Clamp(t, 0, PineLeafTiers.Length - 2);

                // Domo interior elevado para dejar visibles las ramas radiales junto al tronco al mirar desde abajo
                grid.AddFoliageCluster(
                    new Vector3(0f, y0 + 0.70f, 0f),
                    new Vector3(reach * 0.72f, 0.95f, reach * 0.72f),
                    PineLeafTiers, Mathf.Max(0, baseLeafTier - 1), seed + 100 + t * 20, true);

                for (int b = 0; b < count; b++)
                {
                    float ang = (b * (360f / count) + t * 23f) * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));

                    Vector3 brStart = new Vector3(0f, y0, 0f);
                    Vector3 brCtrl  = new Vector3(dir.x * reach * 0.45f, y0 - 0.08f, dir.z * reach * 0.45f);
                    Vector3 brEnd   = new Vector3(dir.x * reach * 0.80f, y0 + 0.20f, dir.z * reach * 0.80f);
                    grid.AddCurvedBranch(brStart, brCtrl, brEnd, 0.24f - t * 0.02f, 0.13f, BarkPalette, seed + 200 + t * 10 + b, false);

                    Vector3 leafCenter = new Vector3(dir.x * reach * 0.75f, y0 + 0.30f, dir.z * reach * 0.75f);
                    Vector3 leafRadii  = new Vector3(reach * 0.55f, 0.98f, reach * 0.55f);
                    grid.AddFoliageCluster(leafCenter, leafRadii, PineLeafTiers, baseLeafTier, seed + 300 + t * 10 + b, true);
                }
            }

            grid.AddFoliageCluster(new Vector3(0f, 10.55f, 0f), new Vector3(1.35f, 1.55f, 1.35f), PineLeafTiers, 3, seed + 500, true);
            grid.AddFoliageCluster(new Vector3(0f, 11.65f, 0f), new Vector3(0.85f, 1.25f, 0.85f), PineLeafTiers, 4, seed + 501, false);

            return grid.BuildMesh("BTS_PineTree_Voxel");
        }

        // ======================== 3. ÁRBOL GIGANTE LANDMARK ("HOJA DE GIRO") ========================

        private static GameObject CreateGiantLandmarkTreePrefab(Material mat)
        {
            var meshLod0 = SaveMeshAsset(BuildGiantTreeVoxelMesh(0.28f, 777), "Mesh_BTS_GiantTree_LOD0.asset");
            var meshLod1 = SaveMeshAsset(BuildGiantTreeVoxelMesh(0.44f, 777), "Mesh_BTS_GiantTree_LOD1.asset");
            var meshLod2 = SaveMeshAsset(BuildGiantTreeVoxelMesh(0.68f, 777), "Mesh_BTS_GiantTree_LOD2.asset");

            return SaveLODTreePrefab("BTS_ArbolGigante_Landmark", meshLod0, meshLod1, meshLod2, mat, new Vector3(0f, 6.5f, 0f), new Vector3(2.4f, 13.0f, 2.4f));
        }

        private static Mesh BuildGiantTreeVoxelMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(22.0f / voxelSize);
            int gy = Mathf.CeilToInt(20.0f / voxelSize);
            int gz = Mathf.CeilToInt(22.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.60f);

            for (int r = 0; r < 8; r++)
            {
                float ang = (r * 45f + 12f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                grid.AddCurvedBranch(
                    new Vector3(dir.x * 0.65f, 2.10f, dir.z * 0.65f),
                    new Vector3(dir.x * 2.00f, 0.65f, dir.z * 2.00f),
                    new Vector3(dir.x * 3.50f, -0.45f, dir.z * 3.50f),
                    0.72f, 0.34f, BarkPalette, seed + r * 9, false);

                if (r % 2 == 0)
                {
                    Vector3 stPos = new Vector3(dir.x * 2.60f, 0.15f, dir.z * 2.60f);
                    grid.AddBox(stPos - new Vector3(0.65f, 0.55f, 0.65f), stPos + new Vector3(0.65f, 0.55f, 0.65f),
                        VoxelGrid.STONE, RuinStonePalette, seed + 50 + r, 0.25f, false);
                }
            }

            grid.AddCurvedBranch(
                new Vector3(0f, -0.50f, 0f),
                new Vector3(0.24f, 4.20f, -0.16f),
                new Vector3(-0.10f, 8.60f, 0.10f),
                1.38f, 0.88f, BarkPalette, seed + 20, false);

            grid.AddCurvedBranch(
                new Vector3(-0.10f, 8.20f, 0.10f),
                new Vector3(0.08f, 10.50f, -0.08f),
                new Vector3(0f, 12.80f, 0f),
                0.82f, 0.38f, BarkPalette, seed + 21, false);

            for (int m = 0; m < 4; m++)
            {
                float ang = (m * 90f + 25f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                float h0 = 4.00f + m * 0.75f;

                Vector3 bStart = new Vector3(dir.x * 0.50f, h0, dir.z * 0.50f);
                Vector3 bCtrl  = bStart + dir * 2.30f + perp * 0.40f + new Vector3(0f, 0.50f, 0f);
                Vector3 bEnd   = bStart + dir * 4.50f + new Vector3(0f, 1.20f, 0f);

                grid.AddCurvedBranch(bStart, bCtrl, bEnd, 0.46f, 0.24f, BarkPalette, seed + 60 + m, false);
                grid.AddFoliageCluster(bEnd, new Vector3(2.60f, 1.85f, 2.60f), OakLeafTiers, 1, seed + 70 + m, true);
            }

            for (int i = 0; i < 9; i++)
            {
                float ang = (i * 40f + (i % 2) * 7f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

                float startY = 7.00f + (i % 3) * 0.45f;
                Vector3 pStart = new Vector3(dir.x * 0.45f, startY, dir.z * 0.45f);
                Vector3 pCtrl  = pStart + dir * 3.40f + perp * ((i % 2 == 0) ? 0.50f : -0.50f) + new Vector3(0f, 1.25f, 0f);
                Vector3 pEnd   = pStart + dir * 6.50f + new Vector3(0f, 2.65f + (i % 2) * 0.45f, 0f);

                grid.AddCurvedBranch(pStart, pCtrl, pEnd, 0.62f, 0.30f, BarkPalette, seed + 100 + i, false);

                Vector3 forkPt = Vector3.Lerp(pStart, pCtrl, 0.72f);
                Vector3 subLow = forkPt + (dir + perp * 0.45f).normalized * 3.40f + new Vector3(0f, 1.10f, 0f);
                grid.AddCurvedBranch(forkPt, (forkPt + subLow) * 0.5f, subLow, 0.40f, 0.22f, BarkPalette, seed + 120 + i, false);

                Vector3 subHigh = pCtrl + (dir - perp * 0.38f).normalized * 2.95f + new Vector3(0f, 2.25f, 0f);
                grid.AddCurvedBranch(pCtrl, (pCtrl + subHigh) * 0.5f, subHigh, 0.38f, 0.20f, BarkPalette, seed + 140 + i, false);

                Vector3 vaultBranch = forkPt + dir * 1.20f + new Vector3(0f, 2.85f, 0f);
                grid.AddCurvedBranch(forkPt, (forkPt + vaultBranch) * 0.5f, vaultBranch, 0.34f, 0.20f, BarkPalette, seed + 160 + i, false);

                grid.AddFoliageCluster(pEnd, new Vector3(3.60f, 2.45f, 3.60f), OakLeafTiers, 2, seed + 220 + i, true);
                grid.AddFoliageCluster(subLow, new Vector3(3.10f, 2.15f, 3.10f), OakLeafTiers, 1, seed + 240 + i, true);
                grid.AddFoliageCluster(subHigh, new Vector3(3.35f, 2.30f, 3.35f), OakLeafTiers, 3, seed + 260 + i, true);
                grid.AddFoliageCluster(vaultBranch + new Vector3(0f, 0.45f, 0f), new Vector3(3.40f, 2.20f, 3.40f), OakLeafTiers, 1, seed + 280 + i, true);
            }

            grid.AddFoliageCluster(new Vector3(0f, 11.20f, 0f), new Vector3(5.20f, 2.65f, 5.20f), OakLeafTiers, 0, seed + 300, true);
            for (int k = 0; k < 7; k++)
            {
                float rad = (k * (360f / 7f) + 18f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 3.95f, 12.30f + (k % 2) * 0.55f, Mathf.Sin(rad) * 3.95f);
                grid.AddFoliageCluster(pos, new Vector3(3.85f, 2.55f, 3.85f), OakLeafTiers, 3, seed + 320 + k, true);
            }
            grid.AddFoliageCluster(new Vector3(0f, 13.90f, 0f), new Vector3(4.95f, 2.80f, 4.95f), OakLeafTiers, 4, seed + 350, false);
            grid.AddFoliageCluster(new Vector3(1.50f, 15.00f, 0.90f), new Vector3(3.35f, 2.25f, 3.35f), OakLeafTiers, 5, seed + 351, false);
            grid.AddFoliageCluster(new Vector3(-1.60f, 14.80f, -1.10f), new Vector3(3.25f, 2.15f, 3.25f), OakLeafTiers, 5, seed + 352, false);

            return grid.BuildMesh("BTS_GiantTree_Voxel");
        }

        // ======================== 4. ARBUSTO FLORIDO VOXEL 3D ========================

        private static GameObject CreateVoxelShrubPrefab(Material mat)
        {
            var meshLod0 = SaveMeshAsset(BuildShrubVoxelMesh(0.14f, 404), "Mesh_BTS_VoxelShrub_LOD0.asset");
            var meshLod1 = SaveMeshAsset(BuildShrubVoxelMesh(0.24f, 404), "Mesh_BTS_VoxelShrub_LOD1.asset");

            string path = PrefabDir + "/BTS_Arbusto_Voxel.prefab";
            var root = new GameObject("BTS_Arbusto_Voxel");

            var lod0 = CreateLODChild(root.transform, "LOD0", meshLod0, mat);
            var lod1 = CreateLODChild(root.transform, "LOD1", meshLod1, mat);

            var lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.18f, new Renderer[] { lod0 }),
                new LOD(0.01f, new Renderer[] { lod1 })
            });
            lodGroup.RecalculateBounds();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Mesh BuildShrubVoxelMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(3.4f / voxelSize);
            int gy = Mathf.CeilToInt(2.4f / voxelSize);
            int gz = Mathf.CeilToInt(3.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            for (int b = 0; b < 4; b++)
            {
                float ang = (b * 90f + 25f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                grid.AddCurvedBranch(
                    new Vector3(0f, -0.10f, 0f),
                    new Vector3(dir.x * 0.30f, 0.22f, dir.z * 0.30f),
                    new Vector3(dir.x * 0.58f, 0.55f, dir.z * 0.58f),
                    0.15f, 0.09f, BarkPalette, seed + b, false);
            }

            grid.AddFoliageCluster(new Vector3(0f, 0.72f, 0f), new Vector3(1.15f, 0.82f, 1.15f), OakLeafTiers, 2, seed + 10, true);
            grid.AddFoliageCluster(new Vector3(0.58f, 0.58f, 0.38f), new Vector3(0.85f, 0.65f, 0.85f), OakLeafTiers, 3, seed + 11, true);
            grid.AddFoliageCluster(new Vector3(-0.55f, 0.62f, -0.35f), new Vector3(0.88f, 0.68f, 0.88f), OakLeafTiers, 2, seed + 12, true);
            grid.AddFoliageCluster(new Vector3(-0.35f, 0.55f, 0.58f), new Vector3(0.78f, 0.60f, 0.78f), OakLeafTiers, 4, seed + 13, true);

            Color[] flowerCols =
            {
                new Color(0.96f, 0.94f, 0.84f),
                new Color(0.95f, 0.76f, 0.22f),
                new Color(0.55f, 0.76f, 0.96f)
            };

            for (int y = 3; y < gy - 1; y++)
            {
                for (int z = 1; z < gz - 1; z++)
                {
                    for (int x = 1; x < gx - 1; x++)
                    {
                        if (grid.GetType(x, y, z) == VoxelGrid.LEAF && grid.GetType(x, y + 1, z) == VoxelGrid.EMPTY)
                        {
                            float h = VoxelGrid.Hash3(x, y, z, seed + 99);
                            if (h > 0.86f)
                            {
                                Color fc = flowerCols[(x + z) % flowerCols.Length];
                                grid.Set(x, y, z, VoxelGrid.GLOW, fc, true);
                            }
                        }
                    }
                }
            }

            return grid.BuildMesh("BTS_VoxelShrub");
        }

        // ======================== REEMPLAZO EN TERRENO Y ESCENA ========================

        private static void ReplaceTerrainAndSceneTrees(
            GameObject mediumTreePrefab,
            GameObject pineTreePrefab,
            GameObject giantTreePrefab,
            GameObject shrubPrefab)
        {
            var terrainObj = GameObject.Find("Nivel1");
            Vector3 playerPos = new Vector3(694.0283f, 71.87f, 220.30f);
            Vector2 playerXZ  = new Vector2(playerPos.x, playerPos.z);

            if (terrainObj != null)
            {
                var terrain = terrainObj.GetComponent<Terrain>();
                if (terrain != null && terrain.terrainData != null)
                {
                    var td = terrain.terrainData;

                    var prototypes = td.treePrototypes;
                    if (prototypes == null || prototypes.Length < 2)
                    {
                        prototypes = new TreePrototype[2];
                        prototypes[0] = new TreePrototype();
                        prototypes[1] = new TreePrototype();
                    }

                    prototypes[0].prefab = mediumTreePrefab;
                    prototypes[0].bendFactor = 0.05f;
                    prototypes[1].prefab = pineTreePrefab;
                    prototypes[1].bendFactor = 0.05f;
                    td.treePrototypes = prototypes;

                    Vector3 tPos = terrain.transform.position;
                    Vector3 tSize = td.size;
                    var instances = td.treeInstances;
                    var updated = new List<TreeInstance>(instances.Length);

                    for (int i = 0; i < instances.Length; i++)
                    {
                        var inst = instances[i];
                        float wx = tPos.x + inst.position.x * tSize.x;
                        float wz = tPos.z + inst.position.z * tSize.z;
                        Vector2 treeXZ = new Vector2(wx, wz);

                        float distToPlayer = Vector2.Distance(treeXZ, playerXZ);
                        float distToRoad   = DistanceToPraderasPath(treeXZ, playerXZ);

                        if (distToPlayer < 19.0f || distToRoad < 23.0f)
                            continue;

                        float uniformScale = (inst.prototypeIndex == 0)
                            ? Mathf.Clamp(inst.heightScale, 0.90f, 1.30f)
                            : Mathf.Clamp(inst.heightScale, 0.88f, 1.25f);

                        inst.heightScale   = uniformScale;
                        inst.widthScale    = uniformScale;
                        inst.color         = Color.white;
                        inst.lightmapColor = Color.white;
                        updated.Add(inst);
                    }

                    td.SetTreeInstances(updated.ToArray(), true);
                    terrain.treeDistance = 220f;
                    terrain.treeBillboardDistance = 110f;
                    terrain.treeCrossFadeLength   = 25f;
                    terrain.treeMaximumFullLODCount = 35;
                    terrain.Flush();
                    EditorUtility.SetDirty(td);
                    EditorUtility.SetDirty(terrain);
                }
            }

            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null)
                envRoot = new GameObject("PraderasDelOrigen_Entorno");

            var oldTreesRoot = envRoot.transform.Find("Arboles_Voxel_Heroicos");
            if (oldTreesRoot != null)
                Object.DestroyImmediate(oldTreesRoot.gameObject);

            var treesRoot = new GameObject("Arboles_Voxel_Heroicos");
            treesRoot.transform.SetParent(envRoot.transform, false);

            Terrain activeTerrain = terrainObj != null ? terrainObj.GetComponent<Terrain>() : null;

            SpawnTreeOnTerrain(activeTerrain, treesRoot.transform, giantTreePrefab, "ArbolGigante_Landmark_01",
                playerPos + new Vector3(-24f, 0f, -42f), 25f, new Vector3(1.12f, 1.12f, 1.12f));

            SpawnTreeOnTerrain(activeTerrain, treesRoot.transform, giantTreePrefab, "ArbolGigante_Landmark_02",
                playerPos + new Vector3(32f, 0f, -64f), 140f, new Vector3(1.22f, 1.22f, 1.22f));

            Vector3[] mediumOffsets =
            {
                new Vector3( 12.8f, 0f, -12.5f),
                new Vector3(-13.8f, 0f, -16.0f),
                new Vector3( 15.5f, 0f, -29.0f),
                new Vector3(-15.0f, 0f, -31.5f),
                new Vector3(-14.0f, 0f,   9.5f),
                new Vector3( 14.5f, 0f,   9.0f)
            };
            for (int i = 0; i < mediumOffsets.Length; i++)
            {
                float s = 0.96f + (i % 3) * 0.10f;
                SpawnTreeOnTerrain(activeTerrain, treesRoot.transform, mediumTreePrefab, $"ArbolMediano_Voxel_{i + 1:00}",
                    playerPos + mediumOffsets[i], i * 57f + 15f, new Vector3(s, s, s));
            }

            Vector3[] pineOffsets =
            {
                new Vector3( 20.5f, 0f, -20.0f),
                new Vector3(-21.0f, 0f, -24.0f),
                new Vector3( 22.0f, 0f, -44.0f),
                new Vector3(-19.5f, 0f, -52.0f)
            };
            for (int i = 0; i < pineOffsets.Length; i++)
            {
                float s = 0.95f + (i % 2) * 0.14f;
                SpawnTreeOnTerrain(activeTerrain, treesRoot.transform, pineTreePrefab, $"PinoConifera_Voxel_{i + 1:00}",
                    playerPos + pineOffsets[i], i * 83f, new Vector3(s, s, s));
            }

            Vector3[] shrubOffsets =
            {
                new Vector3(-5.8f, 0f,  -9.5f),
                new Vector3( 6.2f, 0f, -11.0f),
                new Vector3(-7.5f, 0f, -19.5f),
                new Vector3( 7.2f, 0f, -21.5f),
                new Vector3(-5.8f, 0f, -29.0f),
                new Vector3( 6.2f, 0f, -30.5f),
                new Vector3(10.5f, 0f, -11.5f),
                new Vector3(-11.2f, 0f, -14.5f)
            };
            for (int i = 0; i < shrubOffsets.Length; i++)
            {
                float s = 0.82f + (i % 3) * 0.14f;
                SpawnTreeOnTerrain(activeTerrain, treesRoot.transform, shrubPrefab, $"Arbusto_Voxel_{i + 1:00}",
                    playerPos + shrubOffsets[i], i * 47f, new Vector3(s, s, s));
            }
        }

        private static float DistanceToPraderasPath(Vector2 pt, Vector2 startXZ)
        {
            Vector2 rel = pt - startXZ;
            if (rel.y < -75f || rel.y > 25f)
                return Vector2.Distance(pt, startXZ);

            float curveX = Mathf.Sin(rel.y * 0.075f) * 3.8f;
            return Mathf.Abs(rel.x - curveX);
        }

        private static void SpawnTreeOnTerrain(
            Terrain terrain, Transform parent, GameObject prefab, string name, Vector3 worldPos, float rotY, Vector3 scale)
        {
            if (prefab == null) return;
            if (terrain != null)
                worldPos.y = terrain.SampleHeight(worldPos) + terrain.transform.position.y - 0.12f;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            inst.transform.localScale = scale;
        }

        private static GameObject SaveLODTreePrefab(
            string prefabName, Mesh lod0Mesh, Mesh lod1Mesh, Mesh lod2Mesh, Material mat, Vector3 colliderCenter, Vector3 colliderSize)
        {
            string path = $"{PrefabDir}/{prefabName}.prefab";
            var root = new GameObject(prefabName);

            var r0 = CreateLODChild(root.transform, "LOD0", lod0Mesh, mat);
            var r1 = CreateLODChild(root.transform, "LOD1", lod1Mesh, mat);
            var r2 = CreateLODChild(root.transform, "LOD2", lod2Mesh, mat);

            var lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.22f, new Renderer[] { r0 }),
                new LOD(0.08f, new Renderer[] { r1 }),
                new LOD(0.01f, new Renderer[] { r2 })
            });
            lodGroup.RecalculateBounds();

            var box = root.AddComponent<BoxCollider>();
            box.center = colliderCenter;
            box.size = colliderSize;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static MeshRenderer CreateLODChild(Transform parent, string name, Mesh mesh, Material mat)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var mf = child.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = child.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return mr;
        }

        private static Mesh SaveMeshAsset(Mesh mesh, string fileName)
        {
            string path = $"{MeshDir}/{fileName}";
            string cleanName = Path.GetFileNameWithoutExtension(fileName);
            mesh.name = cleanName;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.name = cleanName;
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
    }
}
