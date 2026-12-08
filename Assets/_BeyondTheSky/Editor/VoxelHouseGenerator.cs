using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeyondTheSky.EditorTools
{
    /// <summary>
    /// Generador de 3 tipos de Casas Voxel 3D coherentes con los Árboles, Arbustos y Enemigos del proyecto.
    /// Incluye:
    /// 1. Prefabs listos para arrastrar y soltar (Assets) con LODGroup (LOD0, LOD1, LOD2) y BoxCollider.
    /// 2. Registro automático en los prototipos del Terrain (Paint Trees) para pintar con pincel nativo.
    /// 3. Herramienta de Pincel Interactivo en Scene View (Beyond the Sky -> Pincel de Casas Voxel).
    /// </summary>
    public static class VoxelHouseGenerator
    {
        private const string BaseDir   = "Assets/_BeyondTheSky";
        private const string MeshDir   = BaseDir + "/Meshes/VoxelHouses";
        private const string PrefabDir = BaseDir + "/Prefabs/Environment";

        // Paletas compartidas con VoxelTreeGenerator, PraderasVisualBuilder y Enemigos
        private static readonly Color[] OakLeafTiers =
        {
            new Color(0.15f, 0.25f, 0.14f),
            new Color(0.23f, 0.36f, 0.18f),
            new Color(0.32f, 0.47f, 0.21f),
            new Color(0.44f, 0.58f, 0.24f),
            new Color(0.57f, 0.69f, 0.28f),
            new Color(0.68f, 0.77f, 0.34f)
        };

        private static readonly Color[] TimberPalette =
        {
            new Color(0.23f, 0.15f, 0.10f),
            new Color(0.33f, 0.22f, 0.15f),
            new Color(0.43f, 0.29f, 0.19f),
            new Color(0.53f, 0.37f, 0.24f),
            new Color(0.61f, 0.44f, 0.29f)
        };

        private static readonly Color[] DarkWoodDoorPalette =
        {
            new Color(0.18f, 0.11f, 0.07f),
            new Color(0.25f, 0.16f, 0.10f),
            new Color(0.31f, 0.20f, 0.13f)
        };

        private static readonly Color[] PlasterPalette =
        {
            new Color(0.72f, 0.67f, 0.57f),
            new Color(0.79f, 0.74f, 0.64f),
            new Color(0.85f, 0.80f, 0.70f),
            new Color(0.66f, 0.61f, 0.52f)
        };

        private static readonly Color[] FoundationStonePalette =
        {
            new Color(0.34f, 0.35f, 0.33f),
            new Color(0.43f, 0.44f, 0.41f),
            new Color(0.52f, 0.52f, 0.48f),
            new Color(0.28f, 0.30f, 0.28f)
        };

        private static readonly Color[] DarkIronPalette =
        {
            new Color(0.16f, 0.17f, 0.21f),
            new Color(0.23f, 0.25f, 0.30f),
            new Color(0.32f, 0.35f, 0.40f),
            new Color(0.42f, 0.45f, 0.50f)
        };

        private static readonly Color[] CottageRoofPalette =
        {
            new Color(0.38f, 0.21f, 0.14f),
            new Color(0.48f, 0.27f, 0.18f),
            new Color(0.57f, 0.33f, 0.21f),
            new Color(0.64f, 0.39f, 0.25f)
        };

        private static readonly Color[] ForgeRoofPalette =
        {
            new Color(0.22f, 0.18f, 0.20f),
            new Color(0.30f, 0.23f, 0.25f),
            new Color(0.38f, 0.28f, 0.30f),
            new Color(0.46f, 0.33f, 0.34f)
        };

        private static readonly Color[] TowerRoofPalette =
        {
            new Color(0.18f, 0.26f, 0.29f),
            new Color(0.24f, 0.34f, 0.37f),
            new Color(0.31f, 0.42f, 0.45f),
            new Color(0.38f, 0.50f, 0.52f)
        };

        private static readonly Color[] WarmWindowGlow =
        {
            new Color(1.00f, 0.84f, 0.40f),
            new Color(0.98f, 0.70f, 0.26f)
        };

        private static readonly Color[] ForgeFireGlow =
        {
            new Color(1.00f, 0.36f, 0.15f),
            new Color(1.00f, 0.65f, 0.20f),
            new Color(1.00f, 0.85f, 0.32f)
        };

        private static readonly Color[] CyanRuneGlow =
        {
            new Color(0.25f, 0.90f, 1.00f),
            new Color(0.58f, 0.96f, 1.00f)
        };

        private static readonly Color[] FlowerPalette =
        {
            new Color(0.96f, 0.94f, 0.84f),
            new Color(0.95f, 0.76f, 0.22f),
            new Color(0.55f, 0.76f, 0.96f)
        };

        [MenuItem("Beyond the Sky/3. Generar 3 Casas Voxel 3D (Assets + Pincel de Terreno)")]
        public static string GenerateAllVoxelHouses()
        {
            EnsureFolders();

            Material voxelMat = VoxelGrid.GetOrCreateVoxelLitMaterial();

            var house1 = CreateCottageHousePrefab(voxelMat);
            var house2 = CreateBlacksmithForgePrefab(voxelMat);
            var house3 = CreateWatchtowerHousePrefab(voxelMat);

            var lamp1  = CreateVillageLanternPostPrefab(voxelMat);
            var lamp2  = CreateDoubleStreetLampPrefab(voxelMat);
            var lamp3  = CreateRunicBeaconPillarPrefab(voxelMat);

            var ruin1  = CreateAncientRuinArchPrefab(voxelMat);
            var ruin2  = CreateRuinCornerWallPrefab(voxelMat);
            var ruin3  = CreateRuinedSanctuaryPrefab(voxelMat);

            var prop1  = CreateVillageWellPrefab(voxelMat);
            var prop2  = CreateMarketStallPrefab(voxelMat);
            var prop3  = CreateWoodenCartPrefab(voxelMat);
            var prop4  = CreateVillageFenceAndBarrelsPrefab(voxelMat);

            RegisterHousesInTerrainPrototypes(
                house1, house2, house3,
                lamp1, lamp2, lamp3,
                ruin1, ruin2, ruin3,
                prop1, prop2, prop3, prop4);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.objects = new Object[]
            {
                house1, house2, house3,
                lamp1, lamp2, lamp3,
                ruin1, ruin2, ruin3,
                prop1, prop2, prop3, prop4
            };
            EditorGUIUtility.PingObject(lamp1);

            return "13 estructuras Voxel 3D (3 Casas, 3 Faroles iluminados, 3 Ruinas y 4 Decoraciones de Aldea) generadas y añadidas al Pincel.";
        }

        [MenuItem("Beyond the Sky/4. Abrir Pincel de Casas y Props Voxel (Colocar con Clic)")]
        public static void OpenHouseBrushWindow()
        {
            VoxelHouseBrushWindow.ShowWindow();
        }

        [MenuItem("Beyond the Sky/4B. Abrir Pincel de Árboles Voxel (Plantar y Borrar con Clic)")]
        public static void OpenTreeBrushWindow()
        {
            VoxelHouseBrushWindow.ShowTreeWindow();
        }

        private static void EnsureFolders()
        {
            string[] dirs = { BaseDir, BaseDir + "/Meshes", MeshDir, BaseDir + "/Prefabs", PrefabDir };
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

        // =================================================================================================
        // CASA 1: CABAÑA RÚSTICA DE ALDEANO (BTS_Casa01_CabanaAldeano_Voxel)
        // Entramado de madera de roble, base de piedra musgosa, porche con farol, chimenea y tejado florido
        // =================================================================================================

        public static GameObject CreateCottageHousePrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildCottageHouseMesh(0.14f, 701), "Mesh_BTS_Casa01_CabanaAldeano_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildCottageHouseMesh(0.24f, 701), "Mesh_BTS_Casa01_CabanaAldeano_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildCottageHouseMesh(0.42f, 701), "Mesh_BTS_Casa01_CabanaAldeano_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Casa01_CabanaAldeano_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.75f, 0f),
                new Vector3(5.4f, 5.5f, 6.2f),
                new PointLightSpec(new Vector3(0.98f, 1.95f, 3.65f), new Color(1.0f, 0.78f, 0.36f), 2.4f, 8.0f));
        }

        private static Mesh BuildCottageHouseMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(7.6f / voxelSize);
            int gy = Mathf.CeilToInt(6.8f / voxelSize);
            int gz = Mathf.CeilToInt(8.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            // 1. Cimiento y Zócalo de Piedra Cincelada (con margen subterráneo -0.20m para terrenos inclinados)
            grid.AddBox(new Vector3(-2.60f, -0.20f, -2.80f), new Vector3(2.60f, 0.72f, 2.50f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.08f);

            // Escalones de piedra del porche frontal (+Z)
            grid.AddBox(new Vector3(-1.15f, -0.20f, 2.50f), new Vector3(1.15f, 0.48f, 3.25f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.10f);
            grid.AddBox(new Vector3(-0.95f, -0.20f, 3.25f), new Vector3(0.95f, 0.24f, 3.70f), VoxelGrid.STONE, FoundationStonePalette, seed + 3, 0.12f);

            // Sillares esquineros de piedra (Quoins)
            for (int q = 0; q < 4; q++)
            {
                float y0 = 0.72f + q * 0.56f;
                float y1 = y0 + 0.30f;
                grid.AddBox(new Vector3(-2.64f, y0, -2.84f), new Vector3(-2.15f, y1, -2.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 10 + q);
                grid.AddBox(new Vector3( 2.15f, y0, -2.84f), new Vector3( 2.64f, y1, -2.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 14 + q);
                grid.AddBox(new Vector3(-2.64f, y0,  2.05f), new Vector3(-2.15f, y1,  2.54f), VoxelGrid.STONE, FoundationStonePalette, seed + 18 + q);
                grid.AddBox(new Vector3( 2.15f, y0,  2.05f), new Vector3( 2.64f, y1,  2.54f), VoxelGrid.STONE, FoundationStonePalette, seed + 22 + q);
            }

            // 2. Cuerpo Principal de Estuco Cálido (Planta Baja)
            grid.AddBox(new Vector3(-2.45f, 0.72f, -2.65f), new Vector3(2.45f, 3.15f, 2.35f), VoxelGrid.STONE, PlasterPalette, seed + 30);

            // 3. Entramado de Vigas de Roble (Sobresalen del estuco para generar relieve y AO)
            // Pilares esquineros de madera
            grid.AddBox(new Vector3(-2.58f, 0.70f, -2.78f), new Vector3(-2.22f, 3.22f, -2.42f), VoxelGrid.BARK, TimberPalette, seed + 31);
            grid.AddBox(new Vector3( 2.22f, 0.70f, -2.78f), new Vector3( 2.58f, 3.22f, -2.42f), VoxelGrid.BARK, TimberPalette, seed + 32);
            grid.AddBox(new Vector3(-2.58f, 0.70f,  2.12f), new Vector3(-2.22f, 3.22f,  2.48f), VoxelGrid.BARK, TimberPalette, seed + 33);
            grid.AddBox(new Vector3( 2.22f, 0.70f,  2.12f), new Vector3( 2.58f, 3.22f,  2.48f), VoxelGrid.BARK, TimberPalette, seed + 34);

            // Cinturón de vigas horizontales inferior, medio y superior
            grid.AddBox(new Vector3(-2.58f, 0.68f, -2.78f), new Vector3(2.58f, 0.90f,  2.48f), VoxelGrid.BARK, TimberPalette, seed + 35);
            grid.AddBox(new Vector3(-2.56f, 1.85f, -2.76f), new Vector3(2.56f, 2.04f,  2.46f), VoxelGrid.BARK, TimberPalette, seed + 36);
            grid.AddBox(new Vector3(-2.62f, 3.02f, -2.82f), new Vector3(2.62f, 3.26f,  2.52f), VoxelGrid.BARK, TimberPalette, seed + 37);

            // Rellenar de nuevo el núcleo interior de estuco entre vigas
            grid.AddBox(new Vector3(-2.44f, 0.90f, -2.64f), new Vector3(2.44f, 1.85f, 2.34f), VoxelGrid.STONE, PlasterPalette, seed + 38);
            grid.AddBox(new Vector3(-2.44f, 2.04f, -2.64f), new Vector3(2.44f, 3.02f, 2.34f), VoxelGrid.STONE, PlasterPalette, seed + 39);

            // Montantes verticales intermedios en paredes laterales y trasera
            float[] sideZ = { -0.95f, 0.65f };
            foreach (float sz in sideZ)
            {
                grid.AddBox(new Vector3(-2.56f, 0.85f, sz - 0.12f), new Vector3(-2.36f, 3.08f, sz + 0.12f), VoxelGrid.BARK, TimberPalette, seed + 40);
                grid.AddBox(new Vector3( 2.36f, 0.85f, sz - 0.12f), new Vector3( 2.56f, 3.08f, sz + 0.12f), VoxelGrid.BARK, TimberPalette, seed + 41);
            }
            grid.AddBox(new Vector3(-0.95f, 0.85f, -2.76f), new Vector3(-0.70f, 3.08f, -2.54f), VoxelGrid.BARK, TimberPalette, seed + 42);
            grid.AddBox(new Vector3( 0.70f, 0.85f, -2.76f), new Vector3( 0.95f, 3.08f, -2.54f), VoxelGrid.BARK, TimberPalette, seed + 43);

            // 4. Porche Frontal con Columnas de Roble y Alero (+Z)
            grid.AddBox(new Vector3(-1.12f, 0.48f, 2.95f), new Vector3(-0.84f, 2.65f, 3.22f), VoxelGrid.BARK, TimberPalette, seed + 45);
            grid.AddBox(new Vector3( 0.84f, 0.48f, 2.95f), new Vector3( 1.12f, 2.65f, 3.22f), VoxelGrid.BARK, TimberPalette, seed + 46);
            grid.AddBox(new Vector3(-1.25f, 2.50f, 2.35f), new Vector3( 1.25f, 2.75f, 3.32f), VoxelGrid.BARK, TimberPalette, seed + 47);
            // Tejadillo inclinado del porche
            for (int s = 0; s < 5; s++)
            {
                float py = 2.70f + s * 0.14f;
                float pzMax = 3.42f - s * 0.20f;
                grid.AddBox(new Vector3(-1.35f, py, 2.30f), new Vector3(1.35f, py + 0.18f, pzMax), VoxelGrid.BARK, CottageRoofPalette, seed + 50 + s);
            }

            // Puerta Principal de Roble Oscuro con Marco y Herrajes (+Z)
            grid.AddBox(new Vector3(-0.68f, 0.48f, 2.25f), new Vector3(0.68f, 2.38f, 2.52f), VoxelGrid.BARK, TimberPalette, seed + 56);
            grid.AddBox(new Vector3(-0.48f, 0.52f, 2.18f), new Vector3(0.48f, 2.18f, 2.40f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 57);
            // Herrajes y pomo de hierro
            grid.AddBox(new Vector3(-0.46f, 1.75f, 2.36f), new Vector3(-0.12f, 1.86f, 2.45f), VoxelGrid.STONE, DarkIronPalette, seed + 58);
            grid.AddBox(new Vector3(-0.46f, 0.95f, 2.36f), new Vector3(-0.12f, 1.06f, 2.45f), VoxelGrid.STONE, DarkIronPalette, seed + 59);
            grid.AddBox(new Vector3( 0.24f, 1.28f, 2.36f), new Vector3( 0.38f, 1.42f, 2.48f), VoxelGrid.GLOW, WarmWindowGlow, seed + 60);

            // Farol colgante encendido en el porche
            grid.AddBox(new Vector3(0.92f, 2.15f, 3.20f), new Vector3(1.04f, 2.30f, 3.48f), VoxelGrid.STONE, DarkIronPalette, seed + 61);
            grid.AddBox(new Vector3(0.86f, 1.82f, 3.30f), new Vector3(1.10f, 2.15f, 3.54f), VoxelGrid.GLOW, WarmWindowGlow, seed + 62);

            // 5. Ventanas Iluminadas con Marco, Alféizar y Jardineras
            // Ventana frontal izquierda
            AddWindowZ(grid, -1.62f, 1.55f, 2.35f, true, seed + 70);
            // Ventana frontal derecha
            AddWindowZ(grid,  1.62f, 1.55f, 2.35f, true, seed + 75);
            // Ventana lateral izquierda (-X)
            AddWindowX(grid, -2.45f, 1.58f, -0.15f, false, seed + 80);
            // Ventana trasera (-Z)
            AddWindowZ(grid,  0.00f, 1.58f, -2.65f, false, seed + 85);

            // 6. Tejado a Dos Aguas Escalonado con Aleros Amplios y Buhardilla
            BuildGableRoofAlongZ(
                grid,
                minZ: -3.25f, maxZ: 2.95f,
                baseY: 3.12f, halfWidthX: 3.05f, roofHeight: 2.35f,
                CottageRoofPalette, VoxelGrid.BARK, seed + 100);

            // Ventana redonda / tragaluz en el hastial frontal superior
            grid.AddBox(new Vector3(-0.46f, 3.65f, 2.32f), new Vector3(0.46f, 4.48f, 2.58f), VoxelGrid.BARK, TimberPalette, seed + 120);
            grid.AddBox(new Vector3(-0.30f, 3.80f, 2.28f), new Vector3(0.30f, 4.32f, 2.50f), VoxelGrid.GLOW, WarmWindowGlow, seed + 121);

            // 7. Chimenea Rústica de Piedra en el Costado Derecho (+X)
            grid.AddBox(new Vector3(2.25f, -0.20f, -1.85f), new Vector3(3.15f, 3.40f, -0.75f), VoxelGrid.STONE, FoundationStonePalette, seed + 130, 0.12f);
            grid.AddBox(new Vector3(2.35f,  3.40f, -1.70f), new Vector3(3.02f, 5.75f, -0.90f), VoxelGrid.STONE, FoundationStonePalette, seed + 131, 0.12f);
            // Corona de la chimenea
            grid.AddBox(new Vector3(2.26f,  5.65f, -1.80f), new Vector3(3.12f, 5.95f, -0.80f), VoxelGrid.STONE, DarkIronPalette, seed + 132);
            grid.AddBox(new Vector3(2.48f,  5.85f, -1.55f), new Vector3(2.88f, 6.10f, -1.05f), VoxelGrid.GLOW, ForgeFireGlow, seed + 133);

            // 8. Vegetación Integrada: Musgo en el Tejado, Arbustos y Flores (Conexión visual con Árboles y Arbustos)
            grid.AddFoliageCluster(new Vector3(-1.55f, 4.35f, -0.80f), new Vector3(1.15f, 0.45f, 1.45f), OakLeafTiers, 3, seed + 140, true);
            grid.AddFoliageCluster(new Vector3( 1.25f, 4.55f,  0.75f), new Vector3(0.95f, 0.42f, 1.20f), OakLeafTiers, 4, seed + 141, true);
            grid.AddFoliageCluster(new Vector3(-2.35f, 0.45f,  2.35f), new Vector3(0.85f, 0.62f, 0.85f), OakLeafTiers, 2, seed + 142, true);
            grid.AddFoliageCluster(new Vector3( 2.65f, 0.42f, -2.15f), new Vector3(0.80f, 0.58f, 0.80f), OakLeafTiers, 2, seed + 143, true);

            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 160);

            return grid.BuildMesh("BTS_Casa01_CabanaAldeano_Voxel");
        }

        // =================================================================================================
        // CASA 2: FORJA Y HERRERÍA MEDIEVAL (BTS_Casa02_ForjaHerreria_Voxel)
        // Mampostería pesada inspirada en los enemigos, gran horno con brasas incandescentes, cobertizo y yunque
        // =================================================================================================

        public static GameObject CreateBlacksmithForgePrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildBlacksmithForgeMesh(0.15f, 802), "Mesh_BTS_Casa02_ForjaHerreria_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildBlacksmithForgeMesh(0.26f, 802), "Mesh_BTS_Casa02_ForjaHerreria_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildBlacksmithForgeMesh(0.45f, 802), "Mesh_BTS_Casa02_ForjaHerreria_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Casa02_ForjaHerreria_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.95f, 0f),
                new Vector3(7.6f, 5.9f, 6.4f),
                new PointLightSpec(new Vector3(2.35f, 1.45f, -0.35f), new Color(1.0f, 0.48f, 0.18f), 3.2f, 9.0f));
        }

        private static Mesh BuildBlacksmithForgeMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(9.2f / voxelSize);
            int gy = Mathf.CeilToInt(7.2f / voxelSize);
            int gz = Mathf.CeilToInt(8.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            // 1. Plataforma Completa de Losa de Piedra y Hierro Oscuro (Estilo fortaleza/enemigos)
            grid.AddBox(new Vector3(-3.90f, -0.20f, -2.90f), new Vector3(3.90f, 0.62f, 2.70f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.08f);
            // Escalón ancho de acceso frontal
            grid.AddBox(new Vector3(-2.60f, -0.20f, 2.70f), new Vector3(2.80f, 0.32f, 3.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.10f);

            // 2. Ala Izquierda: Cuerpo Cerrado del Taller (-3.75 a +0.65 en X)
            grid.AddBox(new Vector3(-3.75f, 0.62f, -2.75f), new Vector3(0.65f, 1.95f, 2.50f), VoxelGrid.STONE, FoundationStonePalette, seed + 10, 0.06f);
            grid.AddBox(new Vector3(-3.68f, 1.95f, -2.68f), new Vector3(0.58f, 3.45f, 2.42f), VoxelGrid.STONE, PlasterPalette, seed + 11);

            // Vigas pesadas de roble y refuerzos de hierro oscuro en el taller
            grid.AddBox(new Vector3(-3.82f, 0.60f, -2.82f), new Vector3(-3.42f, 3.55f, -2.42f), VoxelGrid.BARK, TimberPalette, seed + 12);
            grid.AddBox(new Vector3( 0.30f, 0.60f, -2.82f), new Vector3( 0.72f, 3.55f, -2.42f), VoxelGrid.BARK, TimberPalette, seed + 13);
            grid.AddBox(new Vector3(-3.82f, 0.60f,  2.15f), new Vector3(-3.42f, 3.55f,  2.58f), VoxelGrid.BARK, TimberPalette, seed + 14);
            grid.AddBox(new Vector3( 0.30f, 0.60f,  2.15f), new Vector3( 0.72f, 3.55f,  2.58f), VoxelGrid.BARK, TimberPalette, seed + 15);
            grid.AddBox(new Vector3(-3.82f, 1.85f, -2.82f), new Vector3( 0.72f, 2.10f,  2.58f), VoxelGrid.BARK, TimberPalette, seed + 16);
            grid.AddBox(new Vector3(-3.84f, 3.32f, -2.84f), new Vector3( 0.74f, 3.58f,  2.60f), VoxelGrid.BARK, TimberPalette, seed + 17);

            // Restaurar relleno interior para que las vigas queden enmarcando
            grid.AddBox(new Vector3(-3.65f, 2.10f, -2.65f), new Vector3(0.55f, 3.32f, 2.40f), VoxelGrid.STONE, PlasterPalette, seed + 18);

            // Puerta doble reforzada del taller en el frente (+Z)
            grid.AddBox(new Vector3(-2.35f, 0.62f, 2.32f), new Vector3(-0.75f, 2.65f, 2.62f), VoxelGrid.STONE, DarkIronPalette, seed + 20);
            grid.AddBox(new Vector3(-2.12f, 0.65f, 2.25f), new Vector3(-0.98f, 2.45f, 2.50f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 21);
            grid.AddBox(new Vector3(-2.10f, 1.55f, 2.46f), new Vector3(-1.00f, 1.72f, 2.56f), VoxelGrid.STONE, DarkIronPalette, seed + 22);

            // Ventanas del taller
            AddWindowX(grid, -3.68f, 2.25f,  0.00f, false, seed + 25);
            AddWindowZ(grid, -1.55f, 2.25f, -2.68f, false, seed + 28);

            // Tejado principal del taller
            BuildGableRoofAlongZ(
                grid,
                minZ: -3.25f, maxZ: 2.95f,
                baseY: 3.45f, halfWidthX: 2.65f, roofHeight: 2.25f,
                ForgeRoofPalette, VoxelGrid.STONE, seed + 40, centerOffsetX: -1.55f);

            // 3. Ala Derecha: Cobertizo de Forja Abierto + Gran Horno de Fundición (+0.65 a +3.85 en X)
            // Muro trasero de piedra oscura y horno monumental
            grid.AddBox(new Vector3(0.65f, 0.62f, -2.75f), new Vector3(3.75f, 3.10f, -1.65f), VoxelGrid.STONE, DarkIronPalette, seed + 50, 0.08f);
            // Torreón de la Gran Chimenea de Fragua
            grid.AddBox(new Vector3(1.35f, 0.62f, -2.85f), new Vector3(3.35f, 4.65f, -0.85f), VoxelGrid.STONE, DarkIronPalette, seed + 51, 0.08f);
            grid.AddBox(new Vector3(1.65f, 4.65f, -2.55f), new Vector3(3.05f, 6.25f, -1.15f), VoxelGrid.STONE, DarkIronPalette, seed + 52, 0.10f);
            grid.AddBox(new Vector3(1.52f, 6.10f, -2.68f), new Vector3(3.18f, 6.45f, -1.02f), VoxelGrid.STONE, FoundationStonePalette, seed + 53);

            // Boca incandescente del horno (mirando hacia el cobertizo en +Z)
            grid.AddBox(new Vector3(1.65f, 0.85f, -1.25f), new Vector3(3.05f, 2.15f, -0.78f), VoxelGrid.STONE, FoundationStonePalette, seed + 54);
            grid.AddBox(new Vector3(1.85f, 0.95f, -1.10f), new Vector3(2.85f, 1.88f, -0.72f), VoxelGrid.GLOW, ForgeFireGlow, seed + 55);
            // Brasero superior de la chimenea
            grid.AddBox(new Vector3(1.90f, 6.25f, -2.30f), new Vector3(2.80f, 6.58f, -1.40f), VoxelGrid.GLOW, ForgeFireGlow, seed + 56);

            // Pilares de roble y hierro que sostienen el cobertizo frontal derecho
            grid.AddBox(new Vector3(3.35f, 0.62f,  2.05f), new Vector3(3.75f, 2.95f,  2.45f), VoxelGrid.BARK, TimberPalette, seed + 60);
            grid.AddBox(new Vector3(3.35f, 0.62f, -0.35f), new Vector3(3.75f, 2.95f,  0.05f), VoxelGrid.BARK, TimberPalette, seed + 61);
            grid.AddBox(new Vector3(0.65f, 2.72f, -2.75f), new Vector3(3.82f, 3.02f,  2.55f), VoxelGrid.BARK, TimberPalette, seed + 62);

            // Tejado inclinado lateral (Lean-to roof) sobre el cobertizo de forja
            for (int s = 0; s < 10; s++)
            {
                float t = s / 9f;
                float x0 = Mathf.Lerp(0.45f, 3.65f, t);
                float x1 = x0 + 0.52f;
                float y0 = Mathf.Lerp(3.95f, 2.82f, t);
                grid.AddBox(new Vector3(x0, y0, -2.95f), new Vector3(x1, y0 + 0.28f, 2.75f), VoxelGrid.STONE, ForgeRoofPalette, seed + 70 + s);
            }

            // 4. Props de Herrería bajo el Cobertizo: Yunque Voxel, Tocón, Barril y Cajas
            // Tocón de madera y Yunque de Hierro Oscuro
            grid.AddBox(new Vector3(1.85f, 0.62f, 0.55f), new Vector3(2.55f, 1.15f, 1.25f), VoxelGrid.BARK, TimberPalette, seed + 85);
            grid.AddBox(new Vector3(1.75f, 1.15f, 0.68f), new Vector3(2.68f, 1.52f, 1.12f), VoxelGrid.STONE, DarkIronPalette, seed + 86);
            grid.AddBox(new Vector3(1.55f, 1.32f, 0.76f), new Vector3(2.88f, 1.62f, 1.04f), VoxelGrid.STONE, DarkIronPalette, seed + 87);

            // Tina/Barril de templado con agua brillante cian
            grid.AddBox(new Vector3(0.85f, 0.62f, 0.95f), new Vector3(1.48f, 1.38f, 1.58f), VoxelGrid.BARK, TimberPalette, seed + 88);
            grid.AddBox(new Vector3(0.95f, 1.28f, 1.05f), new Vector3(1.38f, 1.44f, 1.48f), VoxelGrid.GLOW, CyanRuneGlow, seed + 89);

            // Musgo y arbustos laterales
            grid.AddFoliageCluster(new Vector3(-2.65f, 4.65f, -0.50f), new Vector3(1.10f, 0.42f, 1.35f), OakLeafTiers, 2, seed + 95, true);
            grid.AddFoliageCluster(new Vector3(-3.85f, 0.45f,  1.85f), new Vector3(0.82f, 0.58f, 0.82f), OakLeafTiers, 3, seed + 96, true);

            return grid.BuildMesh("BTS_Casa02_ForjaHerreria_Voxel");
        }

        // =================================================================================================
        // CASA 3: CASA-TORRE DE VIGÍA / SANTUARIO DEL GUARDIÁN (BTS_Casa03_TorreVigia_Voxel)
        // Dos plantas con voladizo medieval (Jettying), balcón de madera, enredaderas y chapitel con cristal cian
        // =================================================================================================

        public static GameObject CreateWatchtowerHousePrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildWatchtowerHouseMesh(0.16f, 903), "Mesh_BTS_Casa03_TorreVigia_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildWatchtowerHouseMesh(0.28f, 903), "Mesh_BTS_Casa03_TorreVigia_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildWatchtowerHouseMesh(0.48f, 903), "Mesh_BTS_Casa03_TorreVigia_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Casa03_TorreVigia_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 8.2f, 0f),
                new Vector3(5.8f, 16.4f, 6.0f),
                new PointLightSpec(new Vector3(0f, 2.75f, 3.0f), new Color(0.32f, 0.88f, 1.0f), 2.2f, 7.5f),
                new PointLightSpec(new Vector3(0f, 9.95f, 4.0f), new Color(1.0f, 0.80f, 0.38f), 2.8f, 10.0f));
        }

        private static Mesh BuildWatchtowerHouseMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(8.0f / voxelSize);
            int gy = Mathf.CeilToInt(17.6f / voxelSize);
            int gz = Mathf.CeilToInt(8.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            float[] signs = { -1f, 1f };

            // 1. NIVEL 1: Planta Baja Fortificada de Piedra Antigua con Contrafuertes Altos (Y: -0.20 a 4.40)
            grid.AddBox(new Vector3(-2.45f, -0.20f, -2.45f), new Vector3(2.45f, 4.40f, 2.45f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.06f);

            // 4 Contrafuertes esquineros escalonados en 3 tramos de altura
            foreach (float sx in signs)
            {
                foreach (float sz in signs)
                {
                    grid.AddBox(
                        new Vector3(sx * 2.25f - 0.44f, -0.20f, sz * 2.25f - 0.44f),
                        new Vector3(sx * 2.25f + 0.44f,  2.60f, sz * 2.25f + 0.44f),
                        VoxelGrid.STONE, DarkIronPalette, seed + 5, 0.10f);
                    grid.AddBox(
                        new Vector3(sx * 2.15f - 0.34f,  2.60f, sz * 2.15f - 0.34f),
                        new Vector3(sx * 2.15f + 0.34f,  5.20f, sz * 2.15f + 0.34f),
                        VoxelGrid.STONE, FoundationStonePalette, seed + 6, 0.10f);
                    grid.AddBox(
                        new Vector3(sx * 2.05f - 0.26f,  5.20f, sz * 2.05f - 0.26f),
                        new Vector3(sx * 2.05f + 0.26f,  7.80f, sz * 2.05f + 0.26f),
                        VoxelGrid.STONE, DarkIronPalette, seed + 7, 0.10f);
                }
            }

            // Escalones y Gran Arco de Entrada en +Z
            grid.AddBox(new Vector3(-1.20f, -0.20f, 2.45f), new Vector3(1.20f, 0.50f, 3.25f), VoxelGrid.STONE, FoundationStonePalette, seed + 8);
            grid.AddBox(new Vector3(-0.95f, -0.20f, 3.25f), new Vector3(0.95f, 0.24f, 3.70f), VoxelGrid.STONE, FoundationStonePalette, seed + 9);
            grid.AddBox(new Vector3(-0.82f,  0.50f, 2.25f), new Vector3(0.82f, 2.85f, 2.65f), VoxelGrid.STONE, DarkIronPalette, seed + 10);
            grid.AddBox(new Vector3(-0.56f,  0.52f, 2.18f), new Vector3(0.56f, 2.58f, 2.48f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 11);
            // Runas cian en el dintel del arco
            grid.AddBox(new Vector3(-0.40f,  2.62f, 2.45f), new Vector3(0.40f, 2.78f, 2.68f), VoxelGrid.GLOW, CyanRuneGlow, seed + 12);

            // Ventanas estrechas / aspilleras iluminadas en Planta Baja (laterales y trasera)
            AddWindowX(grid, -2.45f, 2.35f,  0.00f, false, seed + 14);
            AddWindowX(grid,  2.45f, 2.35f,  0.00f, false, seed + 15);
            AddWindowZ(grid,  0.00f, 2.35f, -2.45f, false, seed + 16);

            // 2. NIVEL 2: Fuste Intermedio de la Torre (Piedra + Entramado Vertical de Roble, Y: 4.40 a 8.40)
            // Cornisa divisoria entre Nivel 1 y Nivel 2
            grid.AddBox(new Vector3(-2.62f, 4.25f, -2.62f), new Vector3(2.62f, 4.60f, 2.62f), VoxelGrid.BARK, TimberPalette, seed + 17);
            // Cuerpo del Nivel 2
            grid.AddBox(new Vector3(-2.28f, 4.60f, -2.28f), new Vector3(2.28f, 8.35f, 2.28f), VoxelGrid.STONE, FoundationStonePalette, seed + 18, 0.05f);
            // Paneles centrales de estuco enmarcados por piedra y vigas
            grid.AddBox(new Vector3(-1.65f, 4.85f, -2.34f), new Vector3(1.65f, 8.05f,  2.34f), VoxelGrid.STONE, PlasterPalette, seed + 19);
            grid.AddBox(new Vector3(-2.34f, 4.85f, -1.65f), new Vector3(2.34f, 8.05f,  1.65f), VoxelGrid.STONE, PlasterPalette, seed + 20);
            // Cinturón de madera a media altura del Nivel 2
            grid.AddBox(new Vector3(-2.45f, 6.30f, -2.45f), new Vector3(2.45f, 6.56f,  2.45f), VoxelGrid.BARK, TimberPalette, seed + 21);

            // Ventanales arqueados del Nivel 2 en las 4 caras
            AddWindowZ(grid,  0.00f, 6.45f,  2.34f, true,  seed + 22);
            AddWindowZ(grid,  0.00f, 6.45f, -2.34f, false, seed + 24);
            AddWindowX(grid, -2.34f, 6.45f,  0.00f, false, seed + 26);
            AddWindowX(grid,  2.34f, 6.45f,  0.00f, false, seed + 28);

            // 3. NIVEL 3: Cámara Alta de Vigía en Voladizo Medieval (Jettying, Y: 8.35 a 11.95)
            // Ménsulas escalonadas y plataforma voladiza
            grid.AddBox(new Vector3(-2.60f, 8.15f, -2.60f), new Vector3(2.60f, 8.42f, 2.60f), VoxelGrid.BARK, TimberPalette, seed + 30);
            grid.AddBox(new Vector3(-2.85f, 8.42f, -2.85f), new Vector3(2.85f, 8.78f, 2.85f), VoxelGrid.BARK, TimberPalette, seed + 31);

            // Paredes de entramado de madera y estuco de la Cámara de Vigía (Y: 8.78 a 11.90)
            grid.AddBox(new Vector3(-2.65f, 8.78f, -2.65f), new Vector3(2.65f, 11.90f, 2.65f), VoxelGrid.STONE, PlasterPalette, seed + 32);

            // Pilares esquineros y vigas de la Cámara de Vigía
            foreach (float sx in signs)
            {
                foreach (float sz in signs)
                {
                    grid.AddBox(
                        new Vector3(sx * 2.58f - 0.20f, 8.72f, sz * 2.58f - 0.20f),
                        new Vector3(sx * 2.58f + 0.20f, 11.98f, sz * 2.58f + 0.20f),
                        VoxelGrid.BARK, TimberPalette, seed + 33);
                }
            }
            grid.AddBox(new Vector3(-2.78f, 10.22f, -2.78f), new Vector3(2.78f, 10.46f, 2.78f), VoxelGrid.BARK, TimberPalette, seed + 34);
            grid.AddBox(new Vector3(-2.84f, 11.72f, -2.84f), new Vector3(2.84f, 12.00f, 2.84f), VoxelGrid.BARK, TimberPalette, seed + 35);
            grid.AddBox(new Vector3(-2.62f, 10.46f, -2.62f), new Vector3(2.62f, 11.72f, 2.62f), VoxelGrid.STONE, PlasterPalette, seed + 36);

            // Gran Balcón Mirador Frontal (+Z) en el Nivel 3 con Faroles
            grid.AddBox(new Vector3(-1.65f, 8.48f, 2.65f), new Vector3(1.65f, 8.80f, 3.65f), VoxelGrid.BARK, TimberPalette, seed + 37);
            grid.AddBox(new Vector3(-1.65f, 8.80f, 3.42f), new Vector3(1.65f, 9.62f, 3.65f), VoxelGrid.BARK, TimberPalette, seed + 38);
            grid.AddBox(new Vector3(-1.35f, 8.88f, 3.35f), new Vector3(1.35f, 9.40f, 3.72f), VoxelGrid.EMPTY, TimberPalette, seed + 39);
            // Postes y dos faroles encendidos en las esquinas del balcón alto
            grid.AddBox(new Vector3(-1.65f, 8.80f, 3.38f), new Vector3(-1.38f, 9.75f, 3.66f), VoxelGrid.BARK, TimberPalette, seed + 40);
            grid.AddBox(new Vector3( 1.38f, 8.80f, 3.38f), new Vector3( 1.65f, 9.75f, 3.66f), VoxelGrid.BARK, TimberPalette, seed + 41);
            grid.AddBox(new Vector3(-1.68f, 9.75f, 3.40f), new Vector3(-1.38f, 10.08f, 3.68f), VoxelGrid.GLOW, WarmWindowGlow, seed + 42);
            grid.AddBox(new Vector3( 1.38f, 9.75f, 3.40f), new Vector3( 1.68f, 10.08f, 3.68f), VoxelGrid.GLOW, WarmWindowGlow, seed + 43);

            // Ventanales de observación en los 4 lados del Nivel 3
            AddWindowZ(grid,  0.00f, 10.20f,  2.65f, false, seed + 44);
            AddWindowZ(grid,  0.00f, 10.20f, -2.65f, false, seed + 46);
            AddWindowX(grid, -2.65f, 10.20f,  0.00f, false, seed + 48);
            AddWindowX(grid,  2.65f, 10.20f,  0.00f, false, seed + 50);

            // 4. NIVEL 4: Chapitel Gótico Empinado a Cuatro Aguas + Buhardilla + Aguja Cian (Y: 11.95 a 17.20)
            int spireSteps = 24;
            for (int s = 0; s < spireSteps; s++)
            {
                float t = s / (float)(spireSteps - 1);
                float y0 = 11.92f + s * 0.19f;
                float halfSpan = Mathf.Lerp(3.30f, 0.28f, Mathf.Pow(t, 0.85f));
                grid.AddBox(
                    new Vector3(-halfSpan, y0, -halfSpan),
                    new Vector3( halfSpan, y0 + 0.24f,  halfSpan),
                    VoxelGrid.STONE, TowerRoofPalette, seed + 60 + s);
            }

            // Buhardilla / Lucernario frontal en la base del chapitel (+Z)
            grid.AddBox(new Vector3(-0.62f, 12.25f, 2.05f), new Vector3(0.62f, 13.45f, 3.05f), VoxelGrid.BARK, TimberPalette, seed + 86);
            grid.AddBox(new Vector3(-0.40f, 12.42f, 2.85f), new Vector3(0.40f, 13.20f, 3.12f), VoxelGrid.GLOW, CyanRuneGlow, seed + 87);

            // Aguja superior con Cristal de Resonancia Cian en la cúspide (~17.1m)
            grid.AddBox(new Vector3(-0.20f, 16.30f, -0.20f), new Vector3(0.20f, 17.05f, 0.20f), VoxelGrid.STONE, DarkIronPalette, seed + 90);
            grid.AddBox(new Vector3(-0.30f, 16.70f, -0.30f), new Vector3(0.30f, 17.25f, 0.30f), VoxelGrid.GLOW, CyanRuneGlow, seed + 91);

            // 5. Enredaderas y Follaje Trepador subiendo hasta el Nivel 2
            grid.AddCurvedBranch(
                new Vector3(-2.45f, -0.10f, 1.35f),
                new Vector3(-2.65f,  2.80f, 0.25f),
                new Vector3(-2.42f,  5.85f, -0.95f),
                0.26f, 0.13f, TimberPalette, seed + 95, false);

            grid.AddFoliageCluster(new Vector3(-2.45f, 5.20f, -0.75f), new Vector3(0.98f, 0.70f, 0.98f), OakLeafTiers, 3, seed + 96, true);
            grid.AddFoliageCluster(new Vector3(-2.55f, 2.85f,  0.30f), new Vector3(0.92f, 0.65f, 0.92f), OakLeafTiers, 3, seed + 97, true);
            grid.AddFoliageCluster(new Vector3(-2.45f, 0.65f,  1.45f), new Vector3(0.90f, 0.62f, 0.90f), OakLeafTiers, 2, seed + 98, true);
            grid.AddFoliageCluster(new Vector3( 2.25f, 12.15f, 1.75f), new Vector3(0.95f, 0.42f, 0.95f), OakLeafTiers, 4, seed + 99, true);

            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 100);

            return grid.BuildMesh("BTS_Casa03_TorreVigia_Voxel");
        }

        // ======================== HELPERS ARQUITECTÓNICOS VOXEL ========================

        private static void BuildGableRoofAlongZ(
            VoxelGrid grid,
            float minZ, float maxZ,
            float baseY, float halfWidthX, float roofHeight,
            Color[] roofPalette, byte roofVoxelType, int seed,
            float centerOffsetX = 0f)
        {
            int layers = 14;
            for (int i = 0; i < layers; i++)
            {
                float t = i / (float)(layers - 1);
                float nextT = (i + 1) / (float)(layers - 1);
                float y0 = baseY + t * roofHeight;
                float y1 = baseY + nextT * roofHeight + 0.16f;

                float outerHalfW = Mathf.Lerp(halfWidthX, 0.18f, t);
                float innerHalfW = Mathf.Max(0f, outerHalfW - 0.52f);

                // Faldón izquierdo y derecho del tejado
                grid.AddBox(
                    new Vector3(centerOffsetX - outerHalfW, y0, minZ),
                    new Vector3(centerOffsetX - innerHalfW, y1, maxZ),
                    roofVoxelType, roofPalette, seed + i * 2);

                grid.AddBox(
                    new Vector3(centerOffsetX + innerHalfW, y0, minZ),
                    new Vector3(centerOffsetX + outerHalfW, y1, maxZ),
                    roofVoxelType, roofPalette, seed + i * 2 + 1);

                // Rellenar los hastiales triangulares (Gable walls) de estuco en el frente y atrás
                if (innerHalfW > 0.12f)
                {
                    grid.AddBox(
                        new Vector3(centerOffsetX - innerHalfW, y0, minZ + 0.42f),
                        new Vector3(centerOffsetX + innerHalfW, y1, maxZ - 0.42f),
                        VoxelGrid.STONE, PlasterPalette, seed + 30 + i);
                }
            }

            // Viga cumbrera superior (Ridge beam) y cabrios en los bordes del alero
            float topY = baseY + roofHeight;
            grid.AddBox(
                new Vector3(centerOffsetX - 0.24f, topY - 0.08f, minZ - 0.18f),
                new Vector3(centerOffsetX + 0.24f, topY + 0.30f, maxZ + 0.18f),
                VoxelGrid.BARK, TimberPalette, seed + 80);
        }

        private static void AddWindowZ(VoxelGrid grid, float cx, float cy, float wallZ, bool withFlowerBox, int seed)
        {
            float dir = wallZ >= 0f ? 1f : -1f;
            float zIn = wallZ - dir * 0.08f;
            float zOut = wallZ + dir * 0.16f;
            float zMin = Mathf.Min(zIn, zOut);
            float zMax = Mathf.Max(zIn, zOut);

            // Marco exterior de madera
            grid.AddBox(new Vector3(cx - 0.52f, cy - 0.48f, zMin), new Vector3(cx + 0.52f, cy + 0.52f, zMax), VoxelGrid.BARK, TimberPalette, seed);
            // Cristal iluminado cálido
            grid.AddBox(new Vector3(cx - 0.36f, cy - 0.32f, zMin - 0.02f), new Vector3(cx + 0.36f, cy + 0.36f, zMax + 0.02f), VoxelGrid.GLOW, WarmWindowGlow, seed + 1);
            // Alféizar inferior de piedra
            grid.AddBox(new Vector3(cx - 0.58f, cy - 0.56f, zMin - 0.06f), new Vector3(cx + 0.58f, cy - 0.40f, zMax + 0.08f), VoxelGrid.STONE, FoundationStonePalette, seed + 2);

            if (withFlowerBox)
            {
                float boxZ = wallZ + dir * 0.22f;
                grid.AddBox(
                    new Vector3(cx - 0.50f, cy - 0.68f, Mathf.Min(wallZ, boxZ)),
                    new Vector3(cx + 0.50f, cy - 0.44f, Mathf.Max(wallZ, boxZ)),
                    VoxelGrid.BARK, TimberPalette, seed + 3);
                grid.AddFoliageCluster(new Vector3(cx, cy - 0.36f, boxZ), new Vector3(0.46f, 0.24f, 0.24f), OakLeafTiers, 4, seed + 4, false);
            }
        }

        private static void AddWindowX(VoxelGrid grid, float wallX, float cy, float cz, bool withFlowerBox, int seed)
        {
            float dir = wallX >= 0f ? 1f : -1f;
            float xIn = wallX - dir * 0.08f;
            float xOut = wallX + dir * 0.16f;
            float xMin = Mathf.Min(xIn, xOut);
            float xMax = Mathf.Max(xIn, xOut);

            grid.AddBox(new Vector3(xMin, cy - 0.48f, cz - 0.52f), new Vector3(xMax, cy + 0.52f, cz + 0.52f), VoxelGrid.BARK, TimberPalette, seed);
            grid.AddBox(new Vector3(xMin - 0.02f, cy - 0.32f, cz - 0.36f), new Vector3(xMax + 0.02f, cy + 0.36f, cz + 0.36f), VoxelGrid.GLOW, WarmWindowGlow, seed + 1);
            grid.AddBox(new Vector3(xMin - 0.06f, cy - 0.56f, cz - 0.58f), new Vector3(xMax + 0.08f, cy - 0.40f, cz + 0.58f), VoxelGrid.STONE, FoundationStonePalette, seed + 2);
        }

        private static void SprinkleFlowersOnLeaves(VoxelGrid grid, int gx, int gy, int gz, int seed)
        {
            for (int y = 2; y < gy - 1; y++)
            {
                for (int z = 1; z < gz - 1; z++)
                {
                    for (int x = 1; x < gx - 1; x++)
                    {
                        if (grid.GetType(x, y, z) == VoxelGrid.LEAF && grid.GetType(x, y + 1, z) == VoxelGrid.EMPTY)
                        {
                            if (VoxelGrid.Hash3(x, y, z, seed) > 0.86f)
                            {
                                Color fc = FlowerPalette[(x + z) % FlowerPalette.Length];
                                grid.Set(x, y, z, VoxelGrid.GLOW, fc, true);
                            }
                        }
                    }
                }
            }
        }

        // =================================================================================================
        // CATEGORÍA 2: POSTES DE FAROL CON ILUMINACIÓN REAL (3 MODELOS)
        // =================================================================================================

        public static GameObject CreateVillageLanternPostPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildVillageLanternPostMesh(0.08f, 1001), "Mesh_BTS_Farol01_PosteAldea_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildVillageLanternPostMesh(0.14f, 1001), "Mesh_BTS_Farol01_PosteAldea_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildVillageLanternPostMesh(0.24f, 1001), "Mesh_BTS_Farol01_PosteAldea_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Farol01_PosteAldea_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 1.95f, 0f),
                new Vector3(0.95f, 3.90f, 1.15f),
                new PointLightSpec(new Vector3(0f, 2.95f, 0.58f), new Color(1.00f, 0.80f, 0.38f), 3.4f, 10.5f));
        }

        private static Mesh BuildVillageLanternPostMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.2f / voxelSize);
            int gy = Mathf.CeilToInt(4.4f / voxelSize);
            int gz = Mathf.CeilToInt(2.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Base escalonada de piedra cincelada + refuerzo de hierro
            grid.AddBox(new Vector3(-0.46f, -0.15f, -0.46f), new Vector3(0.46f, 0.36f, 0.46f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-0.34f,  0.36f, -0.34f), new Vector3(0.34f, 0.72f, 0.34f), VoxelGrid.STONE, DarkIronPalette, seed + 2, 0.08f);

            // Poste vertical de madera de roble con anillos de hierro
            grid.AddBox(new Vector3(-0.14f, 0.72f, -0.14f), new Vector3(0.14f, 3.65f, 0.14f), VoxelGrid.BARK, TimberPalette, seed + 3);
            grid.AddBox(new Vector3(-0.18f, 1.75f, -0.18f), new Vector3(0.18f, 1.90f, 0.18f), VoxelGrid.STONE, DarkIronPalette, seed + 4);
            grid.AddBox(new Vector3(-0.18f, 3.35f, -0.18f), new Vector3(0.18f, 3.52f, 0.18f), VoxelGrid.STONE, DarkIronPalette, seed + 5);
            // Remate superior del poste
            grid.AddBox(new Vector3(-0.20f, 3.62f, -0.20f), new Vector3(0.20f, 3.82f, 0.20f), VoxelGrid.BARK, TimberPalette, seed + 6);

            // Brazo horizontal hacia +Z y ménsula diagonal
            grid.AddBox(new Vector3(-0.10f, 3.38f,  0.10f), new Vector3(0.10f, 3.56f, 0.78f), VoxelGrid.BARK, TimberPalette, seed + 7);
            grid.AddCurvedBranch(
                new Vector3(0f, 2.75f, 0.08f),
                new Vector3(0f, 3.12f, 0.28f),
                new Vector3(0f, 3.42f, 0.52f),
                0.09f, 0.08f, TimberPalette, seed + 8, false);

            // Cadena y Farol de Hierro con Núcleo Brillante Cálido
            grid.AddBox(new Vector3(-0.05f, 3.16f, 0.54f), new Vector3(0.05f, 3.40f, 0.64f), VoxelGrid.STONE, DarkIronPalette, seed + 9);
            grid.AddBox(new Vector3(-0.22f, 3.04f, 0.38f), new Vector3(0.22f, 3.18f, 0.80f), VoxelGrid.STONE, DarkIronPalette, seed + 10);
            grid.AddBox(new Vector3(-0.16f, 2.66f, 0.44f), new Vector3(0.16f, 3.04f, 0.74f), VoxelGrid.GLOW, WarmWindowGlow, seed + 11);
            grid.AddBox(new Vector3(-0.20f, 2.54f, 0.40f), new Vector3(0.20f, 2.66f, 0.78f), VoxelGrid.STONE, DarkIronPalette, seed + 12);

            // Pequeño arbusto con flores en la base del farol
            grid.AddFoliageCluster(new Vector3(0.32f, 0.25f, 0.28f), new Vector3(0.38f, 0.30f, 0.38f), OakLeafTiers, 3, seed + 15, false);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 16);

            return grid.BuildMesh("BTS_Farol01_PosteAldea_Voxel");
        }

        public static GameObject CreateDoubleStreetLampPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildDoubleStreetLampMesh(0.085f, 1002), "Mesh_BTS_Farol02_DobleCamino_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildDoubleStreetLampMesh(0.15f,  1002), "Mesh_BTS_Farol02_DobleCamino_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildDoubleStreetLampMesh(0.26f,  1002), "Mesh_BTS_Farol02_DobleCamino_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Farol02_DobleCamino_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.25f, 0f),
                new Vector3(1.85f, 4.50f, 0.95f),
                new PointLightSpec(new Vector3(-0.76f, 3.35f, 0f), new Color(1.00f, 0.80f, 0.38f), 2.8f, 10.0f),
                new PointLightSpec(new Vector3( 0.76f, 3.35f, 0f), new Color(1.00f, 0.80f, 0.38f), 2.8f, 10.0f));
        }

        private static Mesh BuildDoubleStreetLampMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.6f / voxelSize);
            int gy = Mathf.CeilToInt(5.0f / voxelSize);
            int gz = Mathf.CeilToInt(2.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Pedestal monumental de piedra y hierro
            grid.AddBox(new Vector3(-0.54f, -0.15f, -0.54f), new Vector3(0.54f, 0.42f, 0.54f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.10f);
            grid.AddBox(new Vector3(-0.38f,  0.42f, -0.38f), new Vector3(0.38f, 0.96f, 0.38f), VoxelGrid.STONE, DarkIronPalette, seed + 2, 0.08f);

            // Columna central de roble hasta 4.35m
            grid.AddBox(new Vector3(-0.16f, 0.96f, -0.16f), new Vector3(0.16f, 4.18f, 0.16f), VoxelGrid.BARK, TimberPalette, seed + 3);
            grid.AddBox(new Vector3(-0.22f, 4.18f, -0.22f), new Vector3(0.22f, 4.45f, 0.22f), VoxelGrid.STONE, DarkIronPalette, seed + 4);

            // Travesaño doble en X (-0.92 a +0.92)
            grid.AddBox(new Vector3(-0.92f, 3.85f, -0.11f), new Vector3(0.92f, 4.05f, 0.11f), VoxelGrid.BARK, TimberPalette, seed + 5);

            float[] sides = { -1f, 1f };
            foreach (float sx in sides)
            {
                grid.AddCurvedBranch(
                    new Vector3(sx * 0.12f, 3.20f, 0f),
                    new Vector3(sx * 0.42f, 3.55f, 0f),
                    new Vector3(sx * 0.68f, 3.88f, 0f),
                    0.09f, 0.08f, TimberPalette, seed + 10, false);

                float lx = sx * 0.76f;
                grid.AddBox(new Vector3(lx - 0.05f, 3.60f, -0.05f), new Vector3(lx + 0.05f, 3.86f, 0.05f), VoxelGrid.STONE, DarkIronPalette, seed + 12);
                grid.AddBox(new Vector3(lx - 0.22f, 3.46f, -0.22f), new Vector3(lx + 0.22f, 3.60f, 0.22f), VoxelGrid.STONE, DarkIronPalette, seed + 13);
                grid.AddBox(new Vector3(lx - 0.16f, 3.08f, -0.16f), new Vector3(lx + 0.16f, 3.46f, 0.16f), VoxelGrid.GLOW, WarmWindowGlow, seed + 14);
                grid.AddBox(new Vector3(lx - 0.20f, 2.95f, -0.20f), new Vector3(lx + 0.20f, 3.08f, 0.20f), VoxelGrid.STONE, DarkIronPalette, seed + 15);
            }

            grid.AddFoliageCluster(new Vector3(0f, 0.32f, 0.42f), new Vector3(0.45f, 0.32f, 0.38f), OakLeafTiers, 2, seed + 20, false);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 21);

            return grid.BuildMesh("BTS_Farol02_DobleCamino_Voxel");
        }

        public static GameObject CreateRunicBeaconPillarPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildRunicBeaconPillarMesh(0.09f, 1003), "Mesh_BTS_Farol03_BalizaRunica_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildRunicBeaconPillarMesh(0.16f, 1003), "Mesh_BTS_Farol03_BalizaRunica_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildRunicBeaconPillarMesh(0.28f, 1003), "Mesh_BTS_Farol03_BalizaRunica_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Farol03_BalizaRunica_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 1.85f, 0f),
                new Vector3(1.25f, 3.70f, 1.25f),
                new PointLightSpec(new Vector3(0f, 2.95f, 0f), new Color(0.28f, 0.88f, 1.00f), 3.2f, 9.5f));
        }

        private static Mesh BuildRunicBeaconPillarMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.2f / voxelSize);
            int gy = Mathf.CeilToInt(4.2f / voxelSize);
            int gz = Mathf.CeilToInt(2.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Basamento escalonado de piedra antigua
            grid.AddBox(new Vector3(-0.62f, -0.15f, -0.62f), new Vector3(0.62f, 0.35f, 0.62f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-0.46f,  0.35f, -0.46f), new Vector3(0.46f, 0.78f, 0.46f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.10f);

            // Fuste tallado con canaladuras luminosas cian
            grid.AddBox(new Vector3(-0.32f,  0.78f, -0.32f), new Vector3(0.32f, 2.45f, 0.32f), VoxelGrid.STONE, DarkIronPalette, seed + 3, 0.08f);
            grid.AddBox(new Vector3(-0.10f,  1.05f, -0.35f), new Vector3(0.10f, 2.15f, 0.35f), VoxelGrid.GLOW, CyanRuneGlow, seed + 4);
            grid.AddBox(new Vector3(-0.35f,  1.05f, -0.10f), new Vector3(0.35f, 2.15f, 0.10f), VoxelGrid.GLOW, CyanRuneGlow, seed + 5);

            // Brasero / Jaula superior con Cristal de Resonancia
            grid.AddBox(new Vector3(-0.44f,  2.45f, -0.44f), new Vector3(0.44f, 2.72f, 0.44f), VoxelGrid.STONE, FoundationStonePalette, seed + 6);
            grid.AddBox(new Vector3(-0.28f,  2.72f, -0.28f), new Vector3(0.28f, 3.38f, 0.28f), VoxelGrid.GLOW, CyanRuneGlow, seed + 7);
            grid.AddBox(new Vector3(-0.38f,  3.38f, -0.38f), new Vector3(0.38f, 3.60f, 0.38f), VoxelGrid.STONE, DarkIronPalette, seed + 8);

            // Musgo en la base
            grid.AddFoliageCluster(new Vector3(-0.42f, 0.35f, 0.40f), new Vector3(0.45f, 0.32f, 0.45f), OakLeafTiers, 2, seed + 10, true);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 11);

            return grid.BuildMesh("BTS_Farol03_BalizaRunica_Voxel");
        }

        // =================================================================================================
        // CATEGORÍA 3: RUINAS ANTIGUAS PARA EL MAPA Y LA ALDEA (3 MODELOS)
        // =================================================================================================

        public static GameObject CreateAncientRuinArchPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildAncientRuinArchMesh(0.14f, 1101), "Mesh_BTS_Ruina01_ArcoAntiguo_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildAncientRuinArchMesh(0.24f, 1101), "Mesh_BTS_Ruina01_ArcoAntiguo_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildAncientRuinArchMesh(0.42f, 1101), "Mesh_BTS_Ruina01_ArcoAntiguo_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Ruina01_ArcoAntiguo_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.9f, 0f),
                new Vector3(6.2f, 5.8f, 1.8f));
        }

        private static Mesh BuildAncientRuinArchMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(7.4f / voxelSize);
            int gy = Mathf.CeilToInt(6.6f / voxelSize);
            int gz = Mathf.CeilToInt(3.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            // Pilares izquierdo y derecho con basamentos pesados
            float[] sides = { -1f, 1f };
            foreach (float sx in sides)
            {
                float px = sx * 2.25f;
                grid.AddBox(new Vector3(px - 0.85f, -0.20f, -0.85f), new Vector3(px + 0.85f, 0.65f, 0.85f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.14f);
                grid.AddBox(new Vector3(px - 0.65f,  0.65f, -0.65f), new Vector3(px + 0.65f, 4.35f, 0.65f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.18f);
                grid.AddBox(new Vector3(px - 0.78f,  4.15f, -0.75f), new Vector3(px + 0.78f, 4.65f, 0.75f), VoxelGrid.STONE, DarkIronPalette, seed + 3, 0.12f);
            }

            // Arco superior escalonado con rotura asimétrica y clave rúnica
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float x = Mathf.Lerp(-2.25f, 2.25f, t);
                float archY = 4.45f + Mathf.Sin(t * Mathf.PI) * 1.15f;
                grid.AddBox(
                    new Vector3(x - 0.46f, archY - 0.38f, -0.58f),
                    new Vector3(x + 0.46f, archY + 0.44f,  0.58f),
                    VoxelGrid.STONE, FoundationStonePalette, seed + 10 + i, 0.22f);
            }
            // Runa brillante en la clave del arco
            grid.AddBox(new Vector3(-0.22f, 5.35f, -0.62f), new Vector3(0.22f, 5.75f, 0.62f), VoxelGrid.GLOW, CyanRuneGlow, seed + 25);

            // Enredaderas y mantos de musgo colgante
            grid.AddCurvedBranch(new Vector3(-2.35f, -0.10f, 0.65f), new Vector3(-2.55f, 2.20f, 0.45f), new Vector3(-1.85f, 4.65f, 0.25f), 0.22f, 0.11f, TimberPalette, seed + 30, false);
            grid.AddFoliageCluster(new Vector3(-1.65f, 5.25f, 0.0f), new Vector3(1.10f, 0.55f, 0.85f), OakLeafTiers, 3, seed + 31, true);
            grid.AddFoliageCluster(new Vector3( 1.45f, 5.15f, 0.1f), new Vector3(0.95f, 0.50f, 0.80f), OakLeafTiers, 2, seed + 32, true);
            grid.AddFoliageCluster(new Vector3(-2.45f, 0.55f, 0.65f), new Vector3(0.85f, 0.55f, 0.75f), OakLeafTiers, 2, seed + 33, true);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 35);

            return grid.BuildMesh("BTS_Ruina01_ArcoAntiguo_Voxel");
        }

        public static GameObject CreateRuinCornerWallPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildRuinCornerWallMesh(0.14f, 1102), "Mesh_BTS_Ruina02_MuroEsquina_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildRuinCornerWallMesh(0.24f, 1102), "Mesh_BTS_Ruina02_MuroEsquina_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildRuinCornerWallMesh(0.42f, 1102), "Mesh_BTS_Ruina02_MuroEsquina_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Ruina02_MuroEsquina_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.1f, 0f),
                new Vector3(5.2f, 4.2f, 4.4f));
        }

        private static Mesh BuildRuinCornerWallMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(6.0f / voxelSize);
            int gy = Mathf.CeilToInt(5.0f / voxelSize);
            int gz = Mathf.CeilToInt(5.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            // Zócalo en L de mampostería pesada
            grid.AddBox(new Vector3(-2.45f, -0.20f, -1.85f), new Vector3( 2.35f, 0.55f, -0.75f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.14f);
            grid.AddBox(new Vector3(-2.45f, -0.20f, -1.85f), new Vector3(-1.35f, 0.55f,  2.15f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.14f);

            // Muro principal en X con rotura escalonada y marco de ventana gótica rota
            float[] heightsX = { 3.95f, 3.85f, 3.35f, 2.75f, 1.95f, 1.15f };
            for (int i = 0; i < heightsX.Length; i++)
            {
                float x0 = -2.35f + i * 0.76f;
                grid.AddBox(new Vector3(x0, 0.55f, -1.70f), new Vector3(x0 + 0.72f, heightsX[i], -0.90f), VoxelGrid.STONE, FoundationStonePalette, seed + 10 + i, 0.22f);
            }
            // Hueco de ventana gótica en el muro
            grid.AddBox(new Vector3(-1.15f, 1.35f, -1.85f), new Vector3(-0.15f, 2.85f, -0.70f), VoxelGrid.EMPTY, FoundationStonePalette, seed + 20);

            // Ala lateral en Z escalonada
            float[] heightsZ = { 3.95f, 3.25f, 2.35f, 1.45f };
            for (int i = 0; i < heightsZ.Length; i++)
            {
                float z0 = -0.90f + i * 0.74f;
                grid.AddBox(new Vector3(-2.35f, 0.55f, z0), new Vector3(-1.50f, heightsZ[i], z0 + 0.70f), VoxelGrid.STONE, FoundationStonePalette, seed + 30 + i, 0.22f);
            }

            // Bloques de escombros caídos y manto de musgo florido
            grid.AddBox(new Vector3(1.15f, -0.15f, -0.45f), new Vector3(1.95f, 0.52f, 0.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 40, 0.28f);
            grid.AddFoliageCluster(new Vector3(-1.85f, 3.85f, -1.25f), new Vector3(1.05f, 0.48f, 0.85f), OakLeafTiers, 3, seed + 45, true);
            grid.AddFoliageCluster(new Vector3(-1.90f, 2.45f,  0.65f), new Vector3(0.85f, 0.44f, 0.95f), OakLeafTiers, 2, seed + 46, true);
            grid.AddFoliageCluster(new Vector3( 0.45f, 2.65f, -1.30f), new Vector3(0.90f, 0.42f, 0.75f), OakLeafTiers, 3, seed + 47, true);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 50);

            return grid.BuildMesh("BTS_Ruina02_MuroEsquina_Voxel");
        }

        public static GameObject CreateRuinedSanctuaryPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildRuinedSanctuaryMesh(0.14f, 1103), "Mesh_BTS_Ruina03_SantuarioDerruido_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildRuinedSanctuaryMesh(0.24f, 1103), "Mesh_BTS_Ruina03_SantuarioDerruido_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildRuinedSanctuaryMesh(0.42f, 1103), "Mesh_BTS_Ruina03_SantuarioDerruido_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Ruina03_SantuarioDerruido_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 2.2f, 0f),
                new Vector3(6.4f, 4.4f, 6.4f),
                new PointLightSpec(new Vector3(0f, 1.95f, 0f), new Color(0.28f, 0.90f, 1.00f), 3.0f, 9.5f));
        }

        private static Mesh BuildRuinedSanctuaryMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(7.4f / voxelSize);
            int gy = Mathf.CeilToInt(5.4f / voxelSize);
            int gz = Mathf.CeilToInt(7.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            // Plataforma escalonada de piedra antigua con pavimento
            grid.AddBox(new Vector3(-3.10f, -0.20f, -3.10f), new Vector3(3.10f, 0.28f, 3.10f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-2.55f,  0.28f, -2.55f), new Vector3(2.55f, 0.62f, 2.55f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.12f);

            // 4 Columnas esquineras a distintas alturas (2 conectadas por un dintel roto)
            grid.AddBox(new Vector3(-2.35f, 0.62f, -2.35f), new Vector3(-1.55f, 4.25f, -1.55f), VoxelGrid.STONE, FoundationStonePalette, seed + 5, 0.16f);
            grid.AddBox(new Vector3( 1.55f, 0.62f, -2.35f), new Vector3( 2.35f, 4.25f, -1.55f), VoxelGrid.STONE, FoundationStonePalette, seed + 6, 0.16f);
            // Arquitrabe superior uniendo las dos columnas traseras
            grid.AddBox(new Vector3(-2.50f, 4.10f, -2.45f), new Vector3( 2.50f, 4.75f, -1.45f), VoxelGrid.STONE, DarkIronPalette, seed + 7, 0.18f);

            // Columnas delanteras quebradas
            grid.AddBox(new Vector3(-2.35f, 0.62f,  1.55f), new Vector3(-1.55f, 2.65f,  2.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 8, 0.22f);
            grid.AddBox(new Vector3( 1.55f, 0.62f,  1.55f), new Vector3( 2.35f, 1.75f,  2.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 9, 0.22f);

            // Altar central con Cristal de Resonancia flotante
            grid.AddBox(new Vector3(-0.68f, 0.62f, -0.68f), new Vector3(0.68f, 1.45f, 0.68f), VoxelGrid.STONE, DarkIronPalette, seed + 12, 0.08f);
            grid.AddBox(new Vector3(-0.28f, 1.55f, -0.28f), new Vector3(0.28f, 2.45f, 0.28f), VoxelGrid.GLOW, CyanRuneGlow, seed + 13);

            // Vegetación y flores cubriendo el santuario
            grid.AddFoliageCluster(new Vector3( 0.00f, 4.75f, -1.95f), new Vector3(1.55f, 0.45f, 0.75f), OakLeafTiers, 3, seed + 20, true);
            grid.AddFoliageCluster(new Vector3(-2.35f, 0.65f,  0.00f), new Vector3(0.85f, 0.50f, 1.15f), OakLeafTiers, 2, seed + 21, true);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 25);

            return grid.BuildMesh("BTS_Ruina03_SantuarioDerruido_Voxel");
        }

        // =================================================================================================
        // CATEGORÍA 4: DECORACIÓN DE ALDEA (POZO, PUESTO DE MERCADO, CARRETA, CERCA Y BARRILES)
        // =================================================================================================

        public static GameObject CreateVillageWellPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildVillageWellMesh(0.10f, 1201), "Mesh_BTS_Aldea01_PozoPiedra_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildVillageWellMesh(0.18f, 1201), "Mesh_BTS_Aldea01_PozoPiedra_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildVillageWellMesh(0.32f, 1201), "Mesh_BTS_Aldea01_PozoPiedra_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Aldea01_PozoPiedra_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 1.85f, 0f),
                new Vector3(2.8f, 3.7f, 2.8f));
        }

        private static Mesh BuildVillageWellMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(3.6f / voxelSize);
            int gy = Mathf.CeilToInt(4.2f / voxelSize);
            int gz = Mathf.CeilToInt(3.6f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Plataforma empedrada y brocal de piedra con agua cian en el interior
            grid.AddBox(new Vector3(-1.35f, -0.15f, -1.35f), new Vector3(1.35f, 0.24f, 1.35f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-0.98f,  0.24f, -0.98f), new Vector3(0.98f, 1.22f, 0.98f), VoxelGrid.STONE, FoundationStonePalette, seed + 2, 0.10f);
            grid.AddBox(new Vector3(-0.62f,  0.55f, -0.62f), new Vector3(0.62f, 1.28f, 0.62f), VoxelGrid.EMPTY, FoundationStonePalette, seed + 3);
            grid.AddBox(new Vector3(-0.60f,  0.42f, -0.60f), new Vector3(0.60f, 0.68f, 0.60f), VoxelGrid.GLOW, CyanRuneGlow, seed + 4);

            // Postes de madera de roble, torno y cubo colgante
            grid.AddBox(new Vector3(-1.02f, 1.15f, -0.16f), new Vector3(-0.78f, 2.75f, 0.16f), VoxelGrid.BARK, TimberPalette, seed + 6);
            grid.AddBox(new Vector3( 0.78f, 1.15f, -0.16f), new Vector3( 1.02f, 2.75f, 0.16f), VoxelGrid.BARK, TimberPalette, seed + 7);
            grid.AddBox(new Vector3(-0.85f, 2.05f, -0.10f), new Vector3( 0.85f, 2.25f, 0.10f), VoxelGrid.BARK, TimberPalette, seed + 8);
            grid.AddBox(new Vector3(-0.18f, 1.45f, -0.18f), new Vector3( 0.18f, 1.82f, 0.18f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 9);

            // Tejadillo a dos aguas sobre el pozo con musgo
            BuildGableRoofAlongZ(grid, -1.25f, 1.25f, 2.65f, 1.38f, 0.95f, CottageRoofPalette, VoxelGrid.BARK, seed + 15);
            grid.AddFoliageCluster(new Vector3(0.55f, 3.15f, 0.25f), new Vector3(0.55f, 0.28f, 0.65f), OakLeafTiers, 3, seed + 30, false);
            grid.AddFoliageCluster(new Vector3(-1.05f, 0.35f, 0.85f), new Vector3(0.48f, 0.35f, 0.48f), OakLeafTiers, 2, seed + 31, false);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 35);

            return grid.BuildMesh("BTS_Aldea01_PozoPiedra_Voxel");
        }

        public static GameObject CreateMarketStallPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildMarketStallMesh(0.11f, 1202), "Mesh_BTS_Aldea02_PuestoMercado_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildMarketStallMesh(0.20f, 1202), "Mesh_BTS_Aldea02_PuestoMercado_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildMarketStallMesh(0.35f, 1202), "Mesh_BTS_Aldea02_PuestoMercado_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Aldea02_PuestoMercado_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 1.75f, 0f),
                new Vector3(4.2f, 3.5f, 3.0f),
                new PointLightSpec(new Vector3(1.65f, 2.35f, 1.15f), new Color(1.00f, 0.80f, 0.38f), 2.5f, 8.0f));
        }

        private static Mesh BuildMarketStallMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(4.8f / voxelSize);
            int gy = Mathf.CeilToInt(4.0f / voxelSize);
            int gz = Mathf.CeilToInt(3.6f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Base y 4 postes de madera del puesto
            grid.AddBox(new Vector3(-1.95f, -0.15f, -1.25f), new Vector3(1.95f, 0.16f, 1.25f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.10f);
            float[] xs = { -1.80f, 1.80f };
            float[] zs = { -1.10f, 1.10f };
            foreach (float px in xs)
                foreach (float pz in zs)
                    grid.AddBox(new Vector3(px - 0.12f, 0.16f, pz - 0.12f), new Vector3(px + 0.12f, 2.85f, pz + 0.12f), VoxelGrid.BARK, TimberPalette, seed + 2);

            // Mostrador frontal (+Z) y cajas/barriles de mercancía
            grid.AddBox(new Vector3(-1.85f, 0.16f, 0.55f), new Vector3(1.85f, 1.08f, 1.18f), VoxelGrid.BARK, TimberPalette, seed + 5);
            grid.AddBox(new Vector3(-1.92f, 1.02f, 0.48f), new Vector3(1.92f, 1.18f, 1.26f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 6);

            // Cajas y barriles detrás del mostrador
            grid.AddBox(new Vector3(-1.55f, 0.16f, -0.95f), new Vector3(-0.65f, 1.05f, -0.15f), VoxelGrid.BARK, TimberPalette, seed + 8);
            grid.AddBox(new Vector3( 0.75f, 0.16f, -0.95f), new Vector3( 1.55f, 1.15f, -0.20f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 9);
            // Mercancías coloridas sobre el mostrador
            grid.AddBox(new Vector3(-1.35f, 1.18f, 0.65f), new Vector3(-0.75f, 1.48f, 1.05f), VoxelGrid.GLOW, FlowerPalette, seed + 10);
            grid.AddBox(new Vector3(-0.25f, 1.18f, 0.65f), new Vector3( 0.45f, 1.52f, 1.05f), VoxelGrid.STONE, PlasterPalette, seed + 11);

            // Toldo inclinado a franjas cálidas
            for (int s = 0; s < 8; s++)
            {
                float t = s / 7f;
                float z0 = Mathf.Lerp(-1.35f, 1.15f, t);
                float y0 = Mathf.Lerp(3.15f, 2.48f, t);
                grid.AddBox(new Vector3(-2.05f, y0, z0), new Vector3(2.05f, y0 + 0.24f, z0 + 0.42f), VoxelGrid.BARK, (s % 2 == 0) ? CottageRoofPalette : PlasterPalette, seed + 20 + s);
            }

            // Farol colgante en la esquina frontal derecha
            grid.AddBox(new Vector3(1.58f, 2.15f, 1.02f), new Vector3(1.88f, 2.52f, 1.32f), VoxelGrid.GLOW, WarmWindowGlow, seed + 35);

            return grid.BuildMesh("BTS_Aldea02_PuestoMercado_Voxel");
        }

        public static GameObject CreateWoodenCartPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildWoodenCartMesh(0.10f, 1203), "Mesh_BTS_Aldea03_CarretaRustica_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildWoodenCartMesh(0.18f, 1203), "Mesh_BTS_Aldea03_CarretaRustica_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildWoodenCartMesh(0.32f, 1203), "Mesh_BTS_Aldea03_CarretaRustica_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Aldea03_CarretaRustica_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 1.05f, 0f),
                new Vector3(2.4f, 2.1f, 3.8f));
        }

        private static Mesh BuildWoodenCartMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(3.0f / voxelSize);
            int gy = Mathf.CeilToInt(2.6f / voxelSize);
            int gz = Mathf.CeilToInt(4.4f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.05f);

            // Eje y 2 Ruedas de madera con llanta de hierro oscuro
            grid.AddBox(new Vector3(-1.18f, 0.48f, -0.25f), new Vector3(1.18f, 0.66f, -0.05f), VoxelGrid.STONE, DarkIronPalette, seed + 1);
            float[] wheelX = { -1.08f, 1.08f };
            foreach (float wx in wheelX)
            {
                grid.AddBox(new Vector3(wx - 0.10f, 0.02f, -0.72f), new Vector3(wx + 0.10f, 1.12f, 0.40f), VoxelGrid.STONE, DarkIronPalette, seed + 2);
                grid.AddBox(new Vector3(wx - 0.12f, 0.18f, -0.56f), new Vector3(wx + 0.12f, 0.96f, 0.24f), VoxelGrid.BARK, TimberPalette, seed + 3);
            }

            // Caja de la carreta y barandillas laterales
            grid.AddBox(new Vector3(-0.95f, 0.62f, -1.45f), new Vector3(0.95f, 0.82f, 1.05f), VoxelGrid.BARK, TimberPalette, seed + 5);
            grid.AddBox(new Vector3(-0.95f, 0.82f, -1.45f), new Vector3(-0.78f, 1.48f, 1.05f), VoxelGrid.BARK, TimberPalette, seed + 6);
            grid.AddBox(new Vector3( 0.78f, 0.82f, -1.45f), new Vector3( 0.95f, 1.48f, 1.05f), VoxelGrid.BARK, TimberPalette, seed + 7);
            grid.AddBox(new Vector3(-0.95f, 0.82f, -1.45f), new Vector3( 0.95f, 1.48f, -1.25f), VoxelGrid.BARK, TimberPalette, seed + 8);

            // Varales delanteros (+Z) apoyados en el suelo
            grid.AddCurvedBranch(new Vector3(-0.55f, 0.70f, 1.00f), new Vector3(-0.55f, 0.42f, 1.55f), new Vector3(-0.55f, 0.12f, 2.05f), 0.09f, 0.07f, TimberPalette, seed + 10, false);
            grid.AddCurvedBranch(new Vector3( 0.55f, 0.70f, 1.00f), new Vector3( 0.55f, 0.42f, 1.55f), new Vector3( 0.55f, 0.12f, 2.05f), 0.09f, 0.07f, TimberPalette, seed + 11, false);

            // Carga: Barriles y Cajas en la carreta
            grid.AddBox(new Vector3(-0.68f, 0.82f, -1.15f), new Vector3(0.10f, 1.68f, -0.35f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 12);
            grid.AddBox(new Vector3( 0.05f, 0.82f, -0.20f), new Vector3(0.72f, 1.55f,  0.65f), VoxelGrid.BARK, CottageRoofPalette, seed + 13);
            grid.AddBox(new Vector3(-0.68f, 0.82f, -0.10f), new Vector3(-0.05f, 1.42f, 0.75f), VoxelGrid.STONE, PlasterPalette, seed + 14);

            return grid.BuildMesh("BTS_Aldea03_CarretaRustica_Voxel");
        }

        public static GameObject CreateVillageFenceAndBarrelsPrefab(Material mat)
        {
            var lod0 = SaveMeshAsset(BuildVillageFenceAndBarrelsMesh(0.10f, 1204), "Mesh_BTS_Aldea04_CercaYBarriles_LOD0.asset");
            var lod1 = SaveMeshAsset(BuildVillageFenceAndBarrelsMesh(0.18f, 1204), "Mesh_BTS_Aldea04_CercaYBarriles_LOD1.asset");
            var lod2 = SaveMeshAsset(BuildVillageFenceAndBarrelsMesh(0.32f, 1204), "Mesh_BTS_Aldea04_CercaYBarriles_LOD2.asset");

            return SaveLODHousePrefab(
                "BTS_Aldea04_CercaYBarriles_Voxel",
                lod0, lod1, lod2, mat,
                new Vector3(0f, 0.75f, 0f),
                new Vector3(4.4f, 1.5f, 1.4f));
        }

        private static Mesh BuildVillageFenceAndBarrelsMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(4.8f / voxelSize);
            int gy = Mathf.CeilToInt(2.0f / voxelSize);
            int gz = Mathf.CeilToInt(2.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.15f);

            // Murete bajo de piedra seca + 3 postes de roble + 2 travesaños
            grid.AddBox(new Vector3(-2.15f, -0.15f, -0.24f), new Vector3(2.15f, 0.42f, 0.24f), VoxelGrid.STONE, FoundationStonePalette, seed + 1, 0.18f);
            float[] postX = { -1.95f, 0.00f, 1.95f };
            foreach (float px in postX)
                grid.AddBox(new Vector3(px - 0.14f, 0.35f, -0.14f), new Vector3(px + 0.14f, 1.42f, 0.14f), VoxelGrid.BARK, TimberPalette, seed + 2);

            grid.AddBox(new Vector3(-2.05f, 0.68f, -0.08f), new Vector3(2.05f, 0.84f, 0.08f), VoxelGrid.BARK, TimberPalette, seed + 5);
            grid.AddBox(new Vector3(-2.05f, 1.08f, -0.08f), new Vector3(2.05f, 1.24f, 0.08f), VoxelGrid.BARK, TimberPalette, seed + 6);

            // Barriles y arbusto florido junto a la cerca
            grid.AddBox(new Vector3(-1.45f, -0.10f, 0.25f), new Vector3(-0.82f, 0.88f, 0.85f), VoxelGrid.BARK, DarkWoodDoorPalette, seed + 10);
            grid.AddBox(new Vector3(-0.75f, -0.10f, 0.30f), new Vector3(-0.22f, 0.68f, 0.82f), VoxelGrid.BARK, TimberPalette, seed + 11);
            grid.AddFoliageCluster(new Vector3(1.25f, 0.38f, 0.35f), new Vector3(0.65f, 0.48f, 0.55f), OakLeafTiers, 3, seed + 15, false);
            SprinkleFlowersOnLeaves(grid, gx, gy, gz, seed + 16);

            return grid.BuildMesh("BTS_Aldea04_CercaYBarriles_Voxel");
        }

        // ======================== GUARDADO DE PREFABS CON LOD, LUCES Y REGISTRO EN TERRAIN ========================

        public struct PointLightSpec
        {
            public Vector3 localPos;
            public Color color;
            public float intensity;
            public float range;

            public PointLightSpec(Vector3 localPos, Color color, float intensity, float range)
            {
                this.localPos = localPos;
                this.color = color;
                this.intensity = intensity;
                this.range = range;
            }
        }

        private static GameObject SaveLODHousePrefab(
            string prefabName, Mesh lod0Mesh, Mesh lod1Mesh, Mesh lod2Mesh, Material mat,
            Vector3 colliderCenter, Vector3 colliderSize, params PointLightSpec[] lights)
        {
            string path = $"{PrefabDir}/{prefabName}.prefab";
            var root = new GameObject(prefabName);

            var r0 = CreateLODChild(root.transform, "LOD0", lod0Mesh, mat);
            var r1 = CreateLODChild(root.transform, "LOD1", lod1Mesh, mat);
            var r2 = CreateLODChild(root.transform, "LOD2", lod2Mesh, mat);

            var lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.20f, new Renderer[] { r0 }),
                new LOD(0.07f, new Renderer[] { r1 }),
                new LOD(0.01f, new Renderer[] { r2 })
            });
            lodGroup.RecalculateBounds();

            if (prefabName == "BTS_Ruina01_ArcoAntiguo_Voxel")
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var jamb = root.AddComponent<BoxCollider>();
                    jamb.center = new Vector3(side * 2.25f, 2.2f, 0);
                    jamb.size = new Vector3(1.62f, 4.8f, 1.65f);
                }
                var lintel = root.AddComponent<BoxCollider>();
                lintel.center = new Vector3(0, 5.2f, 0);
                lintel.size = new Vector3(5.6f, 1.45f, 1.4f);
            }
            else
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = colliderCenter;
                box.size = colliderSize;
            }

            if (lights != null)
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    var spec = lights[i];
                    var lObj = new GameObject($"VoxelPointLight_{i + 1}");
                    lObj.transform.SetParent(root.transform, false);
                    lObj.transform.localPosition = spec.localPos;
                    var light = lObj.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = spec.color;
                    light.intensity = spec.intensity;
                    light.range = spec.range;
                    light.shadows = LightShadows.None;
                }
            }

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

        private static void RegisterHousesInTerrainPrototypes(params GameObject[] housePrefabs)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                var tObj = GameObject.Find("Nivel1");
                if (tObj != null) terrain = tObj.GetComponent<Terrain>();
            }
            if (terrain == null || terrain.terrainData == null) return;

            var td = terrain.terrainData;
            var list = new List<TreePrototype>(td.treePrototypes ?? new TreePrototype[0]);

            foreach (var hp in housePrefabs)
            {
                if (hp == null) continue;
                bool exists = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].prefab == hp)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    list.Add(new TreePrototype { prefab = hp, bendFactor = 0f });
                }
            }

            td.treePrototypes = list.ToArray();
            terrain.Flush();
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(terrain);
        }
    }

    // =================================================================================================
    // VENTANA DE PINCEL INTERACTIVO EN SCENE VIEW (CASAS, FAROLES ILUMINADOS, RUINAS, ALDEA Y ÁRBOLES)
    // =================================================================================================

    public class VoxelHouseBrushWindow : EditorWindow
    {
        private bool _brushActive;
        private int _categoryTab;
        private int _selectedIndex;
        private float _rotationY = 180f;
        private float _scale = 1.0f;
        private bool _randomYawQuarter;
        private float _cleanRadius = 25f;
        private Vector2 _scrollPos;

        private GameObject[] _prefabs;
        private string[] _labels;
        private int[] _categories; // 1=Casas, 2=Faroles, 3=Ruinas, 4=Aldea, 5=Vegetación
        private float[] _radii;

        private static readonly string[] CategoryNames =
        {
            "Todo", "Casas", "Faroles (Luz)", "Ruinas", "Aldea", "Árboles"
        };

        public static void ShowWindow()
        {
            var win = GetWindow<VoxelHouseBrushWindow>("Pincel Casas Voxel");
            win.minSize = new Vector2(360f, 440f);
            win.LoadPrefabs();
            win.Show();
        }

        public static void ShowTreeWindow()
        {
            var win = GetWindow<VoxelHouseBrushWindow>("Pincel Voxel");
            win.minSize = new Vector2(360f, 440f);
            win.LoadPrefabs();
            win._categoryTab = 5; // Pestaña Árboles
            win._selectedIndex = 13; // Árbol Mediano
            win._brushActive = true;
            win.Show();
            win.Repaint();
        }

        private void OnEnable()
        {
            LoadPrefabs();
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        public void LoadPrefabs()
        {
            string dir = "Assets/_BeyondTheSky/Prefabs/Environment";
            _prefabs = new[]
            {
                // 1. Casas (0..2)
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Casa01_CabanaAldeano_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Casa02_ForjaHerreria_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Casa03_TorreVigia_Voxel.prefab"),
                // 2. Faroles con Luz (3..5)
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Farol01_PosteAldea_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Farol02_DobleCamino_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Farol03_BalizaRunica_Voxel.prefab"),
                // 3. Ruinas Antiguas (6..8)
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Ruina01_ArcoAntiguo_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Ruina02_MuroEsquina_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Ruina03_SantuarioDerruido_Voxel.prefab"),
                // 4. Decoración de Aldea (9..12)
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Aldea01_PozoPiedra_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Aldea02_PuestoMercado_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Aldea03_CarretaRustica_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Aldea04_CercaYBarriles_Voxel.prefab"),
                // 5. Vegetación (13..16)
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_ArbolMediano_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_PinoConifera_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_Arbusto_Voxel.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/BTS_ArbolGigante_Landmark.prefab")
            };

            _labels = new[]
            {
                "[Casa] 1. Cabaña de Aldeano (con Luz)",
                "[Casa] 2. Forja y Herrería (con Luz)",
                "[Casa] 3. Torre de Vigía Alta 17.6m (con Luz)",
                "[Farol] 4. Poste de Farol de Aldea (con Luz)",
                "[Farol] 5. Farol Doble de Cruce/Plaza (con Luz)",
                "[Farol] 6. Baliza / Pilar Rúnico Cian (con Luz)",
                "[Ruina] 7. Gran Arco Antiguo Musgoso",
                "[Ruina] 8. Muro de Ruina en Esquina (L)",
                "[Ruina] 9. Santuario Derruido con Cristal (con Luz)",
                "[Aldea] 10. Pozo de Agua con Tejadillo",
                "[Aldea] 11. Puesto de Mercado con Toldo (con Luz)",
                "[Aldea] 12. Carreta Rústica con Barriles",
                "[Aldea] 13. Cerca de Madera, Piedra y Barriles",
                "[Árbol] 14. Árbol Mediano de Pradera",
                "[Árbol] 15. Pino Conífera",
                "[Árbol] 16. Arbusto Florido",
                "[Árbol] 17. Árbol Gigante (Landmark)"
            };

            _categories = new[] { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5 };
            _radii      = new[] { 3.2f, 3.8f, 3.4f, 0.8f, 1.1f, 0.9f, 3.0f, 2.6f, 3.2f, 1.5f, 2.2f, 1.8f, 2.2f, 1.6f, 1.5f, 1.1f, 3.8f };
        }

        private void OnGUI()
        {
            if (_prefabs == null || _prefabs.Length == 0 || _prefabs[0] == null)
                LoadPrefabs();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("PINCEL DE ALDEA, CASAS, FAROLES Y RUINAS", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "• MODO PINCEL: Activa el botón y haz Clic Izquierdo en la ventana Scene para plantar el elemento.\n" +
                "• ROTAR: Pulsa la tecla 'R' en la ventana Scene para girar 45°.\n" +
                "• GOMA DE BORRAR: Mantén Shift + Clic Izquierdo sobre cualquier estructura para borrarla.",
                MessageType.Info);

            EditorGUILayout.Space(4);
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = _brushActive ? new Color(0.25f, 0.92f, 0.55f) : new Color(0.85f, 0.85f, 0.85f);
            if (GUILayout.Button(_brushActive ? "● PINCEL ACTIVO EN SCENE (Clic para Desactivar)" : "○ ACTIVAR PINCEL EN SCENE VIEW", GUILayout.Height(32)))
            {
                _brushActive = !_brushActive;
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = prevBg;

            EditorGUILayout.Space(6);
            _categoryTab = GUILayout.Toolbar(_categoryTab, CategoryNames, GUILayout.Height(24));

            EditorGUILayout.Space(4);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.Height(195));
            for (int i = 0; i < _labels.Length; i++)
            {
                if (_categoryTab != 0 && _categories[i] != _categoryTab)
                    continue;

                bool isSel = (_selectedIndex == i);
                GUI.backgroundColor = isSel ? new Color(0.35f, 0.85f, 1.0f) : Color.white;
                if (GUILayout.Button(_labels[i], GUILayout.Height(24)))
                {
                    _selectedIndex = i;
                }
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6);
            _rotationY = EditorGUILayout.Slider("Rotación Y (Grados)", _rotationY, 0f, 360f);
            _scale = EditorGUILayout.Slider("Escala Uniforme", _scale, 0.6f, 1.6f);
            _randomYawQuarter = EditorGUILayout.Toggle("Rotar 90° al azar al plantar", _randomYawQuarter);

            EditorGUILayout.Space(6);
            if (GUILayout.Button("Insertar Ahora Frente a la Cámara de Scene", GUILayout.Height(26)))
            {
                SpawnInFrontOfSceneView();
            }

            if (GUILayout.Button("Ver Prefab Seleccionado en la Carpeta Project", GUILayout.Height(22)))
            {
                if (_prefabs != null && _selectedIndex < _prefabs.Length && _prefabs[_selectedIndex] != null)
                {
                    Selection.activeObject = _prefabs[_selectedIndex];
                    EditorGUIUtility.PingObject(_prefabs[_selectedIndex]);
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.BeginVertical("helpBox");
            EditorGUILayout.LabelField("🌲 LIMPIEZA Y EDICIÓN DE ÁRBOLES DEL TERRENO", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Los árboles del mapa están integrados en el Terreno (no son GameObjects sueltos). Por eso no se pueden seleccionar con clic normal.\n" +
                "• Con el pincel activo: Mantén Shift + Clic en el suelo para borrar árboles en el círculo rojo.\n" +
                "• O usa los botones de abajo para limpiar un área o convertir árboles en objetos seleccionables:",
                MessageType.None);

            _cleanRadius = EditorGUILayout.Slider("Radio de Limpieza (m)", _cleanRadius, 5f, 60f);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🧹 Borrar Árboles en Cámara", GUILayout.Height(28)))
            {
                var sv = SceneView.lastActiveSceneView;
                Vector3 p = sv != null ? (sv.camera.transform.position + sv.camera.transform.forward * 18f) : Vector3.zero;
                int n = EraseTerrainTreesAt(p, _cleanRadius);
                Debug.Log($"[Beyond the Sky] Se borraron {n} árboles del Terreno.");
            }
            if (GUILayout.Button("🔄 Convertir a Objetos Seleccionables", GUILayout.Height(28)))
            {
                var sv = SceneView.lastActiveSceneView;
                Vector3 p = sv != null ? (sv.camera.transform.position + sv.camera.transform.forward * 18f) : Vector3.zero;
                int n = ConvertNearbyTreesToGameObjects(p, _cleanRadius);
                Debug.Log($"[Beyond the Sky] Se convirtieron {n} árboles en GameObjects.");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);
            if (GUILayout.Button("🌼 Auto-Sembrar Pasto y Flores en Todos los Terrenos", GUILayout.Height(26)))
            {
                int count = AutoPopulateGrassAndFlowersAllTerrains();
                Debug.Log($"[Beyond the Sky] Pasto y flores distribuidos orgánicamente en {count} terrenos (respetando caminos de piedra).");
            }
            EditorGUILayout.EndVertical();
        }

        public static int AutoPopulateGrassAndFlowersAllTerrains()
        {
            var nivel1 = GameObject.Find("Nivel1")?.GetComponent<Terrain>() ?? Terrain.activeTerrain;
            if (nivel1 == null || nivel1.terrainData == null) return 0;

            var srcTd = nivel1.terrainData;
            var layers = srcTd.terrainLayers;
            if (srcTd.detailPrototypes == null || srcTd.detailPrototypes.Length < 2) return 0;

            var cleanProtos = new DetailPrototype[2];
            cleanProtos[0] = srcTd.detailPrototypes[0];
            cleanProtos[1] = srcTd.detailPrototypes[1];

            var terrains = Terrain.activeTerrains;
            int processed = 0;

            foreach (var t in terrains)
            {
                if (t == null || t.terrainData == null) continue;
                var td = t.terrainData;

                td.wavingGrassSpeed = srcTd.wavingGrassSpeed;
                td.wavingGrassAmount = srcTd.wavingGrassAmount;
                td.wavingGrassStrength = srcTd.wavingGrassStrength;
                td.wavingGrassTint = srcTd.wavingGrassTint;

                t.detailObjectDistance = nivel1.detailObjectDistance;
                t.detailObjectDensity = nivel1.detailObjectDensity;
                t.treeDistance = nivel1.treeDistance;
                t.treeBillboardDistance = nivel1.treeBillboardDistance;

                if (t != nivel1)
                {
                    td.terrainLayers = layers;
                    int aw = td.alphamapWidth;
                    int ah = td.alphamapHeight;
                    int numLayers = layers.Length;
                    float[,,] existingMaps = td.GetAlphamaps(0, 0, aw, ah);
                    float[,,] maps = new float[ah, aw, numLayers];

                    Vector3 tPos = t.transform.position;
                    Vector3 tSize = td.size;

                    for (int y = 0; y < ah; y++)
                    {
                        float normZ = (float)y / (ah - 1);
                        float worldZ = tPos.z + normZ * tSize.z;
                        for (int x = 0; x < aw; x++)
                        {
                            float normX = (float)x / (aw - 1);
                            float worldX = tPos.x + normX * tSize.x;

                            float existingCobble = (existingMaps.GetLength(2) >= 5) ? existingMaps[y, x, 4] : 0f;
                            if (existingCobble > 0.25f)
                            {
                                for (int l = 0; l < numLayers; l++)
                                    maps[y, x, l] = existingMaps[y, x, l];
                                continue;
                            }

                            float steepness = td.GetSteepness(normX, normZ);
                            float wMeadow = 0f, wDirtGrass = 0f, wDirt = 0f, wStoneGrass = 0f, wCobble = 0f;

                            if (steepness > 23f) { wStoneGrass = 0.75f; wDirt = 0.25f; }
                            else if (steepness > 11f) { wDirtGrass = 0.52f; wMeadow = 0.48f; }
                            else
                            {
                                float patch = Mathf.PerlinNoise(worldX * 0.065f + 100f, worldZ * 0.065f + 100f);
                                if (patch > 0.66f) { wDirtGrass = 0.38f; wMeadow = 0.62f; }
                                else if (patch < 0.24f) { wStoneGrass = 0.25f; wMeadow = 0.75f; }
                                else { wMeadow = 0.92f; wDirtGrass = 0.08f; }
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
                }

                td.detailPrototypes = cleanProtos;
                int dw = td.detailWidth;
                int dh = td.detailHeight;
                int awCheck = td.alphamapWidth;
                int ahCheck = td.alphamapHeight;
                float[,,] alphaCheck = td.GetAlphamaps(0, 0, awCheck, ahCheck);

                int[,] grassLayer = new int[dh, dw];
                int[,] flowerLayer = new int[dh, dw];

                Vector3 pos = t.transform.position;
                Vector3 size = td.size;

                for (int dy = 0; dy < dh; dy++)
                {
                    float normZ = (float)dy / dh;
                    float wz = pos.z + normZ * size.z;
                    int ay = Mathf.Clamp(Mathf.FloorToInt(normZ * (ahCheck - 1)), 0, ahCheck - 1);

                    for (int dx = 0; dx < dw; dx++)
                    {
                        float normX = (float)dx / dw;
                        float wx = pos.x + normX * size.x;
                        int ax = Mathf.Clamp(Mathf.FloorToInt(normX * (awCheck - 1)), 0, awCheck - 1);

                        float cobbleWeight = (alphaCheck.GetLength(2) >= 5) ? alphaCheck[ay, ax, 4] : 0f;
                        if (cobbleWeight > 0.32f || td.GetSteepness(normX, normZ) > 28f)
                        {
                            grassLayer[dy, dx] = 0;
                            flowerLayer[dy, dx] = 0;
                            continue;
                        }

                        float macro = Mathf.PerlinNoise(wx * 0.045f + 512f, wz * 0.045f + 512f);
                        float micro = Mathf.PerlinNoise(wx * 0.16f + 1024f, wz * 0.16f + 1024f);
                        float blend = macro * 0.7f + micro * 0.3f;

                        grassLayer[dy, dx] = (blend > 0.55f) ? 185 : 210;

                        if (blend > 0.58f) flowerLayer[dy, dx] = 204;
                        else if (blend > 0.42f) flowerLayer[dy, dx] = 115;
                        else if (micro > 0.68f) flowerLayer[dy, dx] = 75;
                        else flowerLayer[dy, dx] = 0;
                    }
                }

                td.SetDetailLayer(0, 0, 0, grassLayer);
                td.SetDetailLayer(0, 0, 1, flowerLayer);
                t.Flush();
                EditorUtility.SetDirty(td);
                EditorUtility.SetDirty(t);
                processed++;
            }

            return processed;
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (!_brushActive) return;

            Event e = Event.current;
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, 2500f))
            {
                Handles.color = e.shift ? new Color(1f, 0.25f, 0.25f, 0.9f) : new Color(0.15f, 0.95f, 1.0f, 0.9f);
                float baseRadius = (_radii != null && _selectedIndex < _radii.Length) ? _radii[_selectedIndex] : 1.5f;
                float radius = baseRadius * _scale;
                Handles.DrawWireDisc(hit.point, Vector3.up, radius);

                // Flecha indicando hacia dónde mirará el frente (+Z)
                Vector3 fwd = Quaternion.Euler(0f, _rotationY, 0f) * Vector3.forward;
                Handles.DrawLine(hit.point, hit.point + fwd * Mathf.Max(1.0f, radius * 1.25f));

                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.R)
                {
                    _rotationY = (_rotationY + 45f) % 360f;
                    e.Use();
                    Repaint();
                }

                int controlId = GUIUtility.GetControlID(FocusType.Passive);
                HandleUtility.AddDefaultControl(controlId);

                if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
                {
                    if (e.shift)
                    {
                        EraseStructureAt(hit);
                    }
                    else
                    {
                        PlaceSelectedPrefabAt(hit.point);
                    }
                    e.Use();
                }

                sceneView.Repaint();
            }
        }

        private static Terrain FindTerrainAt(Vector3 worldPoint)
        {
            var terrains = Terrain.activeTerrains;
            if (terrains != null)
            {
                for (int i = 0; i < terrains.Length; i++)
                {
                    var t = terrains[i];
                    if (t == null || t.terrainData == null) continue;
                    Vector3 pos = t.transform.position;
                    Vector3 size = t.terrainData.size;
                    if (worldPoint.x >= pos.x && worldPoint.x <= pos.x + size.x &&
                        worldPoint.z >= pos.z && worldPoint.z <= pos.z + size.z)
                    {
                        return t;
                    }
                }
            }
            return Terrain.activeTerrain;
        }

        private void PlaceSelectedPrefabAt(Vector3 worldPoint)
        {
            if (_prefabs == null || _selectedIndex < 0 || _selectedIndex >= _prefabs.Length) return;
            GameObject prefab = _prefabs[_selectedIndex];
            if (prefab == null) return;

            var terrain = FindTerrainAt(worldPoint);
            if (terrain != null)
            {
                worldPoint.y = terrain.SampleHeight(worldPoint) + terrain.transform.position.y;
            }

            var container = GetOrCreateHousesContainer();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container);
            Undo.RegisterCreatedObjectUndo(instance, "Colocar Estructura Voxel");

            float yaw = _randomYawQuarter ? (Random.Range(0, 4) * 90f) : _rotationY;
            instance.transform.position = worldPoint;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = Vector3.one * _scale;
        }

        private void EraseStructureAt(RaycastHit hit)
        {
            if (hit.collider == null) return;

            // Si se hace clic sobre el terreno, borrar árboles del terreno en el radio del pincel
            if (hit.collider.GetComponent<Terrain>() != null)
            {
                float baseRadius = (_radii != null && _selectedIndex < _radii.Length) ? _radii[_selectedIndex] : 3.0f;
                float radius = Mathf.Max(4.0f, baseRadius * _scale * 1.5f);
                int removed = EraseTerrainTreesAt(hit.point, radius);
                if (removed > 0)
                {
                    Debug.Log($"[Pincel Voxel] Se borraron {removed} árboles del Terreno en un radio de {radius:F1}m.");
                }
                return;
            }

            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(hit.collider.gameObject);
            if (root != null)
            {
                Undo.DestroyObjectImmediate(root);
            }
        }

        public static int EraseTerrainTreesAt(Vector3 centerPoint, float radius)
        {
            var terrains = Terrain.activeTerrains;
            if (terrains == null || terrains.Length == 0) return 0;

            float radiusSq = radius * radius;
            int totalRemoved = 0;

            for (int tIdx = 0; tIdx < terrains.Length; tIdx++)
            {
                var terrain = terrains[tIdx];
                if (terrain == null || terrain.terrainData == null) continue;
                var td = terrain.terrainData;
                var trees = td.treeInstances;
                if (trees == null || trees.Length == 0) continue;

                Vector3 tPos = terrain.transform.position;
                Vector3 tSize = td.size;
                var remaining = new System.Collections.Generic.List<TreeInstance>(trees.Length);
                int removed = 0;

                for (int i = 0; i < trees.Length; i++)
                {
                    var t = trees[i];
                    Vector3 worldPos = new Vector3(
                        tPos.x + t.position.x * tSize.x,
                        tPos.y + t.position.y * tSize.y,
                        tPos.z + t.position.z * tSize.z
                    );
                    if ((worldPos - centerPoint).sqrMagnitude <= radiusSq)
                    {
                        removed++;
                    }
                    else
                    {
                        remaining.Add(t);
                    }
                }

                if (removed > 0)
                {
                    Undo.RegisterCompleteObjectUndo(td, "Borrar Árboles del Terreno");
                    td.SetTreeInstances(remaining.ToArray(), true);
                    EditorUtility.SetDirty(td);
                    totalRemoved += removed;
                }
            }
            return totalRemoved;
        }

        public static int ConvertNearbyTreesToGameObjects(Vector3 centerPoint, float radius)
        {
            var terrains = Terrain.activeTerrains;
            if (terrains == null || terrains.Length == 0) return 0;

            float radiusSq = radius * radius;
            int totalConverted = 0;
            var container = GetOrCreateHeroicTreesContainer();

            for (int tIdx = 0; tIdx < terrains.Length; tIdx++)
            {
                var terrain = terrains[tIdx];
                if (terrain == null || terrain.terrainData == null) continue;
                var td = terrain.terrainData;
                var trees = td.treeInstances;
                if (trees == null || trees.Length == 0) continue;
                var protos = td.treePrototypes;

                Vector3 tPos = terrain.transform.position;
                Vector3 tSize = td.size;
                var remaining = new System.Collections.Generic.List<TreeInstance>(trees.Length);
                int converted = 0;

                for (int i = 0; i < trees.Length; i++)
                {
                    var t = trees[i];
                    Vector3 worldPos = new Vector3(
                        tPos.x + t.position.x * tSize.x,
                        tPos.y + t.position.y * tSize.y,
                        tPos.z + t.position.z * tSize.z
                    );
                    if ((worldPos - centerPoint).sqrMagnitude <= radiusSq && t.prototypeIndex < protos.Length)
                    {
                        var prefab = protos[t.prototypeIndex].prefab;
                        if (prefab != null)
                        {
                            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container);
                            go.transform.position = worldPos;
                            go.transform.rotation = Quaternion.Euler(0f, t.rotation * Mathf.Rad2Deg, 0f);
                            go.transform.localScale = new Vector3(t.widthScale, t.heightScale, t.widthScale);
                            Undo.RegisterCreatedObjectUndo(go, "Convertir Árbol a GameObject");
                            converted++;
                        }
                        else
                        {
                            remaining.Add(t);
                        }
                    }
                    else
                    {
                        remaining.Add(t);
                    }
                }

                if (converted > 0)
                {
                    Undo.RegisterCompleteObjectUndo(td, "Convertir Árboles del Terreno a GameObjects");
                    td.SetTreeInstances(remaining.ToArray(), true);
                    EditorUtility.SetDirty(td);
                    totalConverted += converted;
                }
            }

            if (totalConverted > 0)
            {
                Debug.Log($"[Pincel Voxel] Se convirtieron {totalConverted} árboles del Terreno a GameObjects individuales seleccionables.");
            }
            return totalConverted;
        }

        private static Transform GetOrCreateHeroicTreesContainer()
        {
            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null)
            {
                envRoot = new GameObject("PraderasDelOrigen_Entorno");
            }
            var treesRoot = envRoot.transform.Find("Arboles_Voxel_Heroicos");
            if (treesRoot == null)
            {
                var go = new GameObject("Arboles_Voxel_Heroicos");
                go.transform.SetParent(envRoot.transform, false);
                treesRoot = go.transform;
            }
            return treesRoot;
        }

        private void SpawnInFrontOfSceneView()
        {
            var sv = SceneView.lastActiveSceneView;
            Vector3 targetPos = sv != null ? (sv.camera.transform.position + sv.camera.transform.forward * 14f) : Vector3.zero;
            PlaceSelectedPrefabAt(targetPos);
        }

        private static Transform GetOrCreateHousesContainer()
        {
            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null)
            {
                envRoot = new GameObject("PraderasDelOrigen_Entorno");
            }
            var housesRoot = envRoot.transform.Find("Casas_Voxel_Mapa");
            if (housesRoot == null)
            {
                var go = new GameObject("Casas_Voxel_Mapa");
                go.transform.SetParent(envRoot.transform, false);
                housesRoot = go.transform;
            }
            return housesRoot;
        }
    }
}
