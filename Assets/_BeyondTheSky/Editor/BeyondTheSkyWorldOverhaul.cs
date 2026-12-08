using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using BeyondTheSky.AI;
using BeyondTheSky.World;

namespace BeyondTheSky.EditorTools
{
    /// <summary>
    /// Reorganiza Nivel 1 (aldea natural, enemigos espaciados y props alineados) y reconstruye por completo
    /// Nivel 2 (Bosque Fragmentado) y Nivel 3 (Ciudad Vacía) con terrenos esculpidos más amplios,
    /// texturas pixel-art de Nivel 1, árboles/ruinas/casas voxel 3D y ambientación coherente.
    /// </summary>
    public static class BeyondTheSkyWorldOverhaul
    {
        private const string BaseDir = "Assets/_BeyondTheSky";
        private const string MeshDir = BaseDir + "/Meshes/VoxelStructures";
        private const string LayerDir = BaseDir + "/TerrainLayers";

        private static readonly Color[] StonePalette =
        {
            new Color(0.32f, 0.34f, 0.36f),
            new Color(0.42f, 0.44f, 0.45f),
            new Color(0.52f, 0.53f, 0.52f),
            new Color(0.60f, 0.60f, 0.58f)
        };

        private static readonly Color[] DarkStonePalette =
        {
            new Color(0.20f, 0.22f, 0.26f),
            new Color(0.28f, 0.30f, 0.35f),
            new Color(0.36f, 0.38f, 0.43f),
            new Color(0.44f, 0.46f, 0.50f)
        };

        private static readonly Color[] MossPalette =
        {
            new Color(0.18f, 0.29f, 0.15f),
            new Color(0.27f, 0.41f, 0.19f),
            new Color(0.38f, 0.53f, 0.22f),
            new Color(0.50f, 0.64f, 0.26f)
        };

        private static readonly Color[] WoodPalette =
        {
            new Color(0.28f, 0.18f, 0.11f),
            new Color(0.40f, 0.27f, 0.16f),
            new Color(0.52f, 0.35f, 0.21f),
            new Color(0.62f, 0.43f, 0.26f)
        };

        private static readonly Color[] IronTrimPalette =
        {
            new Color(0.22f, 0.24f, 0.28f),
            new Color(0.34f, 0.37f, 0.42f),
            new Color(0.48f, 0.51f, 0.56f)
        };

        private static readonly Color[] CyanGlowPalette =
        {
            new Color(0.25f, 0.90f, 1.00f),
            new Color(0.55f, 0.96f, 1.00f)
        };

        private static readonly Color[] GoldGlowPalette =
        {
            new Color(0.95f, 0.74f, 0.24f),
            new Color(1.00f, 0.86f, 0.42f)
        };

        private class SharedAssets
        {
            public Material voxelMat;
            public Material cyanMat;
            public Material amberMat;
            public TerrainLayer[] layers;
            public Texture2D grassDetailTex;
            public Texture2D flowerDetailTex;

            public GameObject oakPrefab, pinePrefab, giantTreePrefab, shrubPrefab;
            public GameObject cottagePrefab, forgePrefab, towerPrefab;
            public GameObject wellPrefab, marketPrefab, cartPrefab, fencePrefab;
            public GameObject lamp1Prefab, lamp2Prefab, beaconPrefab;
            public GameObject archPrefab, wallPrefab, sanctuaryPrefab;

            public Mesh grassClusterMesh, flowerClusterMesh;
            public Mesh checkpointMesh, ruinWallMesh, ruinPillarMesh, ruinArchMesh;
            public Mesh chestMesh, monolithMesh, terminalMesh, bridgeMesh, cityWallMesh, crystalMesh;
            public Mesh stalkerMesh, specterMesh, hunterMesh, soldierMesh, villagerMesh;
        }

        [MenuItem("Beyond the Sky/6. Reorganizar Nivel 1 y Renovar Estética Niveles 2 y 3")]
        public static string OverhaulAllLevels()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !GameObject.Find("Nivel1") ||
                !FindSceneRoot("Nivel 2 · Bosque Fragmentado") || !FindSceneRoot("Nivel 3 · Ciudad Vacía"))
                throw new InvalidOperationException("Abre SampleScene en modo edición.");
            var assets = LoadAndBuildSharedAssets();
            RemoveStalePreviewStage();

            ReorganizeLevel1(assets);
            RebuildLevel2(assets);
            RebuildLevel3(assets);

            foreach (var root in scene.GetRootGameObjects())
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                    if (PrefabUtility.IsPartOfPrefabInstance(tr) && tr.hasChanged)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return "Nivel 1 reorganizado y Niveles 2 y 3 reconstruidos con estética voxel 3D y texturas de Nivel 1.";
        }

        private static void RemoveStalePreviewStage()
        {
            var stale = GameObject.Find("[BTS_PlayerPreviewStage]");
            if (stale != null)
                UnityEngine.Object.DestroyImmediate(stale);
        }

        private static SharedAssets LoadAndBuildSharedAssets()
        {
            var a = new SharedAssets
            {
                voxelMat = VoxelGrid.GetOrCreateVoxelLitMaterial(),
                cyanMat = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/M_DiegeticSystemCyan.mat"),
                amberMat = AssetDatabase.LoadAssetAtPath<Material>(BaseDir + "/Materials/M_LanternGlow.mat"),
                layers = new[]
                {
                    AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerDir + "/Layer_01_Pradera.terrainlayer"),
                    AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerDir + "/Layer_02_TierraPasto.terrainlayer"),
                    AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerDir + "/Layer_03_Tierra.terrainlayer"),
                    AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerDir + "/Layer_04_PiedraPasto.terrainlayer"),
                    AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerDir + "/Layer_05_CaminoPiedra.terrainlayer")
                },
                grassDetailTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseDir + "/Textures/PixelTerrain/BTS_Detail_PixelGrass.png"),
                flowerDetailTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseDir + "/Textures/PixelTerrain/BTS_Detail_PixelFlowers.png"),

                oakPrefab = LoadEnvPrefab("BTS_ArbolMediano_Voxel"),
                pinePrefab = LoadEnvPrefab("BTS_PinoConifera_Voxel"),
                giantTreePrefab = LoadEnvPrefab("BTS_ArbolGigante_Landmark"),
                shrubPrefab = LoadEnvPrefab("BTS_Arbusto_Voxel"),
                cottagePrefab = LoadEnvPrefab("BTS_Casa01_CabanaAldeano_Voxel"),
                forgePrefab = LoadEnvPrefab("BTS_Casa02_ForjaHerreria_Voxel"),
                towerPrefab = LoadEnvPrefab("BTS_Casa03_TorreVigia_Voxel"),
                wellPrefab = LoadEnvPrefab("BTS_Aldea01_PozoPiedra_Voxel"),
                marketPrefab = LoadEnvPrefab("BTS_Aldea02_PuestoMercado_Voxel"),
                cartPrefab = LoadEnvPrefab("BTS_Aldea03_CarretaRustica_Voxel"),
                fencePrefab = LoadEnvPrefab("BTS_Aldea04_CercaYBarriles_Voxel"),
                lamp1Prefab = LoadEnvPrefab("BTS_Farol01_PosteAldea_Voxel"),
                lamp2Prefab = LoadEnvPrefab("BTS_Farol02_DobleCamino_Voxel"),
                beaconPrefab = LoadEnvPrefab("BTS_Farol03_BalizaRunica_Voxel"),
                archPrefab = LoadEnvPrefab("BTS_Ruina01_ArcoAntiguo_Voxel"),
                wallPrefab = LoadEnvPrefab("BTS_Ruina02_MuroEsquina_Voxel"),
                sanctuaryPrefab = LoadEnvPrefab("BTS_Ruina03_SantuarioDerruido_Voxel"),

                grassClusterMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_GrassCluster3D.asset"),
                flowerClusterMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_FlowerCluster3D.asset"),
                checkpointMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_CheckpointAltar_Voxel.asset"),
                ruinWallMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_RuinWall_Voxel.asset"),
                ruinPillarMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_RuinPillar_Voxel.asset"),
                ruinArchMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshDir + "/Mesh_BTS_RuinArchway_Voxel.asset"),

                stalkerMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/Meshes/VoxelCharacters/Mesh_BTS_Enemy_Wolf_Voxel.asset"),
                specterMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/Meshes/VoxelCharacters/Mesh_BTS_Enemy_HollowSoldier_Voxel.asset"),
                hunterMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/Meshes/VoxelCharacters/Mesh_BTS_Enemy_HollowSoldier_Voxel.asset"),
                soldierMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/Meshes/VoxelCharacters/Mesh_BTS_Enemy_HollowSoldier_Voxel.asset"),
                villagerMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseDir + "/Meshes/VoxelCharacters/Mesh_BTS_NPC_BuggedVillager_Voxel.asset"),

                chestMesh = SaveStructureMesh(BuildVoxelChestMesh(0.06f, 910), "Mesh_BTS_IronChest_Voxel.asset"),
                monolithMesh = SaveStructureMesh(BuildVoxelMonolithMesh(0.12f, 920), "Mesh_BTS_VoxelMonolith_Voxel.asset"),
                terminalMesh = SaveStructureMesh(BuildVoxelTerminalMesh(0.10f, 930), "Mesh_BTS_VoxelTerminal_Voxel.asset"),
                bridgeMesh = SaveStructureMesh(BuildVoxelBridgeSegmentMesh(0.18f, 940), "Mesh_BTS_VoxelBridgeSeg_Voxel.asset"),
                cityWallMesh = SaveStructureMesh(BuildVoxelCityWallMesh(0.24f, 950), "Mesh_BTS_VoxelCityWall_Voxel.asset"),
                crystalMesh = SaveStructureMesh(BuildVoxelCrystalShardMesh(0.055f, 960), "Mesh_BTS_VoxelCrystalShard.asset")
            };
            return a;
        }

        private static GameObject LoadEnvPrefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{BaseDir}/Prefabs/Environment/{name}.prefab");

        // =================================================================================================
        // NIVEL 1: REORGANIZACIÓN NATURAL DE ALDEA, ENEMIGOS Y PROGRESIÓN
        // =================================================================================================

        private static void ReorganizeLevel1(SharedAssets a)
        {
            var terrainObj = GameObject.Find("Nivel1");
            Terrain terrain = terrainObj != null ? terrainObj.GetComponent<Terrain>() : null;
            if (terrain == null || terrain.terrainData == null) return;

            var td = terrain.terrainData;

            // 1. Nivelar suavemente la plaza de la aldea (674..714, z=210..234) y la arena del jefe (680..708, z=152..172)
            SmoothVillageAndArenaPads(terrain);

            // 2. Limpiar árboles de Terrain dentro del corredor, plaza de la aldea y arenas para evitar clipping
            FilterLevel1TerrainTrees(terrain);

            // 3. Pintar caminos de adoquín, plaza de aldea y senderos secundarios hacia la tumba y cofre
            PaintLevel1PathsAndVillage(terrain, a);

            float GroundY(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

            // 4. Ubicar al jugador al inicio de la pradera mirando hacia el pueblo (-Z)
            var playerObj = GameObject.Find("PlayerArmature");
            if (playerObj != null)
            {
                float py = GroundY(694.0f, 303.0f);
                playerObj.transform.position = new Vector3(694.0f, py + 0.05f, 303.0f);
                playerObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                EditorUtility.SetDirty(playerObj);
            }

            // 5. Corregir Checkpoint_Inicio_Praderas (antes el Altar visual estaba desfasado 9m del trigger!)
            var cpStart = GameObject.Find("Checkpoint_Inicio_Praderas");
            if (cpStart != null)
            {
                cpStart.transform.position = new Vector3(700.5f, GroundY(700.5f, 299.0f), 299.0f);
                cpStart.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
                var altar = cpStart.transform.Find("Altar");
                if (altar != null)
                {
                    altar.localPosition = Vector3.zero;
                    altar.localRotation = Quaternion.identity;
                }
                var ip = cpStart.GetComponent<InteractableProp>();
                if (ip != null) ip.interactionRadius = 3.2f;
                EditorUtility.SetDirty(cpStart);
            }

            // 6. Altar de Espada de Madera (Zona 1: Despertar)
            var swordAltar = GameObject.Find("EspadaDeMadera_Altar_Voxel");
            if (swordAltar != null)
            {
                swordAltar.transform.position = new Vector3(689.5f, GroundY(689.5f, 293.5f) - 0.04f, 293.5f);
                swordAltar.transform.rotation = Quaternion.Euler(0f, -25f, 0f);
                EditorUtility.SetDirty(swordAltar);
            }

            // 7. Reorganizar Ruinas, Checkpoint de Aldea y Entidades de Gameplay
            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null) envRoot = new GameObject("PraderasDelOrigen_Entorno");

            // Ruinas del camino y zona de lobos (antes de la aldea)
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_PilarMusgoso_Izq", 686.0f, 248.0f, GroundY, -0.12f, 18f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_PilarMusgoso_Der", 703.0f, 244.0f, GroundY, -0.12f, -22f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_MuroEscalonado_Izq", 684.5f, 200.5f, GroundY, -0.15f, 12f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_MuroEscalonado_Der", 702.5f, 200.5f, GroundY, -0.15f, -160f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_ArcoAntiguo_Voxel", 693.5f, 193.0f, GroundY, -0.18f, 6f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_MuroLejano_Izq", 682.5f, 189.0f, GroundY, -0.15f, 45f);
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Ruina_PilarLejano_Der", 701.0f, 187.0f, GroundY, -0.12f, -35f);

            // Checkpoint dentro de la plaza de la aldea
            MoveIfFound("Ruinas_Y_Altares_Voxel3D/Checkpoint_PraderaInicial_Voxel", 697.5f, 220.5f, GroundY, -0.06f, 25f);

            // Primer encuentro: 2 Lobos en el claro silvestre (z=245 y z=240.5, bien separados de la aldea!)
            MoveEnemy("Entidades_Gameplay_Soulslike/Lobo_Pradera_01", 690.5f, 272.5f, GroundY, 20f);
            MoveEnemy("Entidades_Gameplay_Soulslike/Lobo_Pradera_02", 701.5f, 251.5f, GroundY, -25f);

            // NPC Bugueado frente a su cabaña en la aldea
            var npc = GameObject.Find("Aldeano_Bugueado_NPC");
            if (npc != null)
            {
                npc.transform.position = new Vector3(684.5f, GroundY(684.5f, 222.5f), 222.5f);
                npc.transform.rotation = Quaternion.Euler(0f, 95f, 0f);
                var marker = npc.transform.Find("MarcadorDiegetico_Anomalo");
                if (marker != null && a.cyanMat != null)
                    marker.GetComponent<MeshRenderer>().sharedMaterial = a.cyanMat;
                EditorUtility.SetDirty(npc);
            }

            // Herrera junto a su Forja y Yunque
            var smith = GameObject.Find("Herrera_del_Sendero");
            if (smith != null)
            {
                smith.transform.position = new Vector3(703.2f, GroundY(703.2f, 223.5f), 223.5f);
                smith.transform.rotation = Quaternion.Euler(0f, -88f, 0f);
                EditorUtility.SetDirty(smith);
            }
            var anvil = GameObject.Find("Yunque_de_la_herrera");
            if (anvil != null)
            {
                anvil.transform.position = new Vector3(704.0f, GroundY(704.0f, 225.4f), 225.4f);
                anvil.transform.rotation = Quaternion.Euler(0f, -40f, 0f);
                EditorUtility.SetDirty(anvil);
            }

            // Soldados Huecos espaciados en las ruinas (z=200 y z=187)
            MoveEnemy("Entidades_Gameplay_Soulslike/Soldado_Hueco_01", 700.5f, 198.0f, GroundY, 15f);
            MoveEnemy("Entidades_Gameplay_Soulslike/Soldado_Hueco_02", 705.0f, 178.0f, GroundY, -35f);

            // Guardián del Cofre + Cofre Voxel de Espada de Hierro en la zona oeste de las ruinas
            MoveEnemy("Praderas_Nivel1_Recorrido/Guardian_del_Cofre", 681.5f, 195.5f, GroundY, 45f);
            var chest = GameObject.Find("Reliquia_EspadaDeHierro");
            if (chest != null)
            {
                chest.transform.position = new Vector3(678.5f, GroundY(678.5f, 197.5f), 197.5f);
                chest.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
                chest.transform.localScale = Vector3.one;
                var mf = chest.GetComponent<MeshFilter>();
                var mr = chest.GetComponent<MeshRenderer>();
                var col = chest.GetComponent<BoxCollider>();
                if (mf != null && a.chestMesh != null) mf.sharedMesh = a.chestMesh;
                if (mr != null && a.voxelMat != null) mr.sharedMaterial = a.voxelMat;
                if (col != null && a.chestMesh != null)
                {
                    col.center = a.chestMesh.bounds.center;
                    col.size = a.chestMesh.bounds.size;
                }
                EditorUtility.SetDirty(chest);
            }

            // Tumba de la Espada Negra + Fragmento Inestable 1/3 junto al Árbol Gigante
            var grave = GameObject.Find("Tumba_de_la_espada_negra");
            if (grave != null)
            {
                grave.transform.position = new Vector3(674.0f, GroundY(674.0f, 183.5f), 183.5f);
                EditorUtility.SetDirty(grave);
            }
            var frag1 = GameObject.Find("Fragmento_Inestable_Area1");
            if (frag1 != null)
            {
                frag1.transform.position = new Vector3(669.5f, GroundY(669.5f, 178.5f) + 0.45f, 178.5f);
                frag1.transform.localScale = Vector3.one;
                var mf = frag1.GetComponent<MeshFilter>();
                var mr = frag1.GetComponent<MeshRenderer>();
                if (mf != null && a.crystalMesh != null) mf.sharedMesh = a.crystalMesh;
                if (mr != null && a.voxelMat != null) mr.sharedMaterial = a.voxelMat;
                EditorUtility.SetDirty(frag1);
            }

            // Reacomodar las piedras de la senda hacia la tumba (685,188 -> 674,183.5)
            var hitos = GameObject.Find("Hitos del sendero");
            if (hitos != null)
            {
                var steppingStones = new List<Transform>();
                for (int i = 0; i < hitos.transform.childCount; i++)
                {
                    var ch = hitos.transform.GetChild(i);
                    if (ch.name == "Piedra de la senda") steppingStones.Add(ch);
                }
                for (int i = 0; i < steppingStones.Count; i++)
                {
                    float t = steppingStones.Count > 1 ? i / (float)(steppingStones.Count - 1) : 0f;
                    float sx = Mathf.Lerp(686.5f, 675.2f, t);
                    float sz = Mathf.Lerp(188.5f, 184.0f, t) + Mathf.Sin(t * Mathf.PI) * 1.6f;
                    steppingStones[i].position = new Vector3(sx, GroundY(sx, sz) + 0.04f, sz);
                }

                // Arreglar Señal ALDEA (tenía el Poste flotando a y=6.73!) y reubicar señales a los lados del camino
                FixSign(hitos.transform.Find("Señal ALDEA"), 698.0f, 234.5f, GroundY, 162f);
                FixSign(hitos.transform.Find("Señal RUINAS"), 690.5f, 205.5f, GroundY, 176f);
                FixSign(hitos.transform.Find("Señal UMBRAL"), 698.0f, 180.5f, GroundY, 195f);

                // Reubicar Pozo y Carreta dentro de la nueva plaza de la aldea
                var pozo = hitos.transform.Find("BTS_Aldea01_PozoPiedra_Voxel");
                if (pozo != null) { pozo.position = new Vector3(691.5f, GroundY(691.5f, 223.5f), 223.5f); pozo.rotation = Quaternion.Euler(0f, 20f, 0f); }
                var carreta = hitos.transform.Find("BTS_Aldea03_CarretaRustica_Voxel");
                if (carreta != null) { carreta.position = new Vector3(684.5f, GroundY(684.5f, 229.5f), 229.5f); carreta.rotation = Quaternion.Euler(0f, 40f, 0f); }
            }

            // 8. Reconstruir Casas_Voxel_Mapa como una verdadera Aldea Medieval Voxel coherente
            var oldVillage = envRoot.transform.Find("Casas_Voxel_Mapa");
            if (oldVillage != null) UnityEngine.Object.DestroyImmediate(oldVillage.gameObject);
            var villageRoot = new GameObject("Casas_Voxel_Mapa");
            villageRoot.transform.SetParent(envRoot.transform, false);

            SpawnPrefabOnGround(villageRoot.transform, a.cottagePrefab, "Casa_Aldeano_Oeste", 677.5f, 220.5f, GroundY, -0.05f, 67f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.forgePrefab, "Forja_Herreria_Este", 709.5f, 224.0f, GroundY, -0.05f, -77f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.towerPrefab, "Torre_Vigia_Aldea", 680.0f, 211.0f, GroundY, -0.08f, 45f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.marketPrefab, "Puesto_Mercado_Aldea", 703.5f, 215.5f, GroundY, -0.03f, -125f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.fencePrefab, "Cerca_Barriles_Oeste", 679.0f, 229.5f, GroundY, -0.02f, 15f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.fencePrefab, "Cerca_Barriles_Este", 708.5f, 216.5f, GroundY, -0.02f, -25f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.sanctuaryPrefab, "Santuario_Cofre_Ruinas", 674.0f, 195.0f, GroundY, -0.06f, 35f, Vector3.one * 0.9f);
            SpawnPrefabOnGround(villageRoot.transform, a.wallPrefab, "Muro_Claro_Lobos", 684.5f, 273.0f, GroundY, -0.08f, 110f, Vector3.one);

            // Faroles de aldea y camino
            SpawnPrefabOnGround(villageRoot.transform, a.lamp1Prefab, "Farol_Inicio_Derecha", 702.5f, 299.5f, GroundY, -0.04f, -75f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.lamp1Prefab, "Farol_Entrada_Aldea_Izq", 689.5f, 233.5f, GroundY, -0.04f, 90f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.lamp1Prefab, "Farol_Entrada_Aldea_Der", 698.8f, 231.5f, GroundY, -0.04f, -90f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.lamp2Prefab, "Farol_Plaza_Sur", 700.2f, 227.5f, GroundY, -0.04f, -45f, Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform, a.lamp2Prefab, "Farol_Plaza_Norte", 688.8f, 215.5f, GroundY, -0.04f, 45f, Vector3.one);

            // 9. Reacomodar Arboles_Voxel_Heroicos para enmarcar aldea, ruinas, secreto y arena sin estorbar
            var oldTrees = envRoot.transform.Find("Arboles_Voxel_Heroicos");
            if (oldTrees != null) UnityEngine.Object.DestroyImmediate(oldTrees.gameObject);
            var treesRoot = new GameObject("Arboles_Voxel_Heroicos");
            treesRoot.transform.SetParent(envRoot.transform, false);

            SpawnPrefabOnGround(treesRoot.transform, a.giantTreePrefab, "ArbolGigante_Landmark_01", 666.0f, 176.0f, GroundY, -0.15f, 25f, Vector3.one * 1.12f);
            SpawnPrefabOnGround(treesRoot.transform, a.giantTreePrefab, "ArbolGigante_Landmark_02", 726.0f, 156.0f, GroundY, -0.15f, 140f, Vector3.one * 1.22f);
            SpawnPrefabOnGround(treesRoot.transform, a.giantTreePrefab, "ArbolGigante_AldeaFondo", 665.0f, 224.0f, GroundY, -0.15f, 70f, Vector3.one * 1.08f);

            Vector2[] oakCoords =
            {
                new Vector2(682f, 307f), new Vector2(706f, 292f),
                new Vector2(679f, 284f), new Vector2(704f, 275f),
                new Vector2(681.5f, 256.0f), new Vector2(708.5f, 255.0f),
                new Vector2(675.5f, 239.0f), new Vector2(713.5f, 238.0f),
                new Vector2(720.0f, 220.0f), new Vector2(669.0f, 206.0f),
                new Vector2(712.0f, 198.0f), new Vector2(671.0f, 166.0f),
                new Vector2(716.0f, 165.0f)
            };
            for (int i = 0; i < oakCoords.Length; i++)
            {
                float s = 0.94f + (i % 3) * 0.11f;
                SpawnPrefabOnGround(treesRoot.transform, a.oakPrefab, $"ArbolMediano_Voxel_{i + 1:00}", oakCoords[i].x, oakCoords[i].y, GroundY, -0.12f, i * 53f, Vector3.one * s);
            }

            Vector2[] pineCoords =
            {
                new Vector2(716.0f, 248.0f), new Vector2(674.0f, 250.0f),
                new Vector2(722.0f, 205.0f), new Vector2(667.0f, 191.0f),
                new Vector2(715.0f, 178.0f), new Vector2(674.0f, 149.0f),
                new Vector2(714.0f, 149.0f)
            };
            for (int i = 0; i < pineCoords.Length; i++)
            {
                float s = 0.96f + (i % 2) * 0.14f;
                SpawnPrefabOnGround(treesRoot.transform, a.pinePrefab, $"PinoConifera_Voxel_{i + 1:00}", pineCoords[i].x, pineCoords[i].y, GroundY, -0.12f, i * 79f, Vector3.one * s);
            }

            Vector2[] shrubCoords =
            {
                new Vector2(685.5f, 260.0f), new Vector2(704.0f, 258.5f),
                new Vector2(686.5f, 236.0f), new Vector2(702.5f, 236.0f),
                new Vector2(674.5f, 217.5f), new Vector2(711.5f, 215.0f),
                new Vector2(686.5f, 204.0f), new Vector2(701.5f, 203.0f),
                new Vector2(687.0f, 191.0f), new Vector2(700.5f, 190.5f)
            };
            for (int i = 0; i < shrubCoords.Length; i++)
            {
                float s = 0.82f + (i % 3) * 0.13f;
                SpawnPrefabOnGround(treesRoot.transform, a.shrubPrefab, $"Arbusto_Voxel_{i + 1:00}", shrubCoords[i].x, shrubCoords[i].y, GroundY, -0.05f, i * 41f, Vector3.one * s);
            }

            // 10. Umbral & Jefe I (El Centinela)
            MoveIfFound("Umbral_ElCentinela/Checkpoint_Umbral", 688.0f, 181.5f, GroundY, -0.05f, 25f);
            MoveIfFound("Umbral_ElCentinela/Muro_Oeste_Arena", 683.5f, 165.0f, GroundY, -0.12f, 20f);
            MoveIfFound("Umbral_ElCentinela/Muro_Este_Arena", 704.5f, 165.0f, GroundY, -0.12f, 160f);
            MoveEnemy("Umbral_ElCentinela/Jefe1_ElCentinela", 694.0f, 162.5f, GroundY, 0f);

            var gate = GameObject.Find("Puerta_del_Bosque_Fragmentado");
            if (gate != null)
            {
                gate.transform.position = new Vector3(694.0f, GroundY(694.0f, 150.5f), 150.5f);
                EditorUtility.SetDirty(gate);
            }
            MoveIfFound("Umbral_ElCentinela/Baliza_Salida_Oeste", 689.5f, 150.5f, GroundY, -0.05f, 0f);
            MoveIfFound("Umbral_ElCentinela/Baliza_Salida_Este", 698.5f, 150.5f, GroundY, -0.05f, 0f);

            // 11. Re-sembrar Pasto y Flores 3D respetando caminos y casas de la aldea
            var oldFlora = envRoot.transform.Find("Pasto_Y_Flores_Clusters3D");
            if (oldFlora != null) UnityEngine.Object.DestroyImmediate(oldFlora.gameObject);
            var floraRoot = new GameObject("Pasto_Y_Flores_Clusters3D");
            floraRoot.transform.SetParent(envRoot.transform, false);

            var rng = new System.Random(101);
            for (int i = 0; i < 190; i++)
            {
                float wz = Mathf.Lerp(148f, 268f, i / 190f) + ((float)rng.NextDouble() - 0.5f) * 2f;
                float wx = 694f + (float)(rng.NextDouble() * 44.0 - 22.0);
                if (IsInsideLevel1ClearedFootprint(wx, wz)) continue;
                bool isFlower = (i % 3 == 0);
                float sc = 0.85f + (float)rng.NextDouble() * 0.45f;
                SpawnMeshProp(floraRoot.transform, isFlower ? $"Flores3D_{i:000}" : $"Pasto3D_{i:000}",
                    isFlower ? a.flowerClusterMesh : a.grassClusterMesh, a.voxelMat,
                    new Vector3(wx, GroundY(wx, wz) - 0.02f, wz), (float)rng.NextDouble() * 360f, Vector3.one * sc, false);
            }

            SpawnPrefabOnGround(villageRoot.transform,a.lamp1Prefab,"Luz del lindero",686.8f,292,GroundY,-.1f,90,Vector3.one);
            SpawnPrefabOnGround(villageRoot.transform,a.archPrefab,"Umbral de la senda",688,281,GroundY,-.36f,-12,Vector3.one*1.14f);
            SpawnPrefabOnGround(villageRoot.transform,a.lamp1Prefab,"Luz del vado",697,260,GroundY,-.08f,-70,Vector3.one);
            terrain.Flush();
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(terrain);
        }

        // Bake small architectural details into one mesh per material and landmark.
        private sealed class Landmark
        {
            private readonly Dictionary<string,List<CombineInstance>> pieces = new();
            private readonly Mesh block = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

            public void Box(string stone, float x, float y, float z, float w, float h, float d, float tilt=0)
            {
                if (!pieces.TryGetValue(stone,out var shapes))
                    pieces[stone] = shapes = new List<CombineInstance>();
                shapes.Add(new CombineInstance { mesh=block,
                    transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,tilt),new Vector3(w,h,d)) });
            }

            public void Ring(string stone, float y, float z, float radius, float thickness, int sides, int gap=0)
            {
                for (int i=0; i<sides; i++)
                {
                    if (gap>0 && i%gap==1) continue;
                    float a=i*2*Mathf.PI/sides;
                    Box(stone,radius*Mathf.Sin(a),y+radius*Mathf.Cos(a),z,
                        2*radius*Mathf.Tan(Mathf.PI/sides)+.02f,thickness,thickness,-a*Mathf.Rad2Deg);
                }
            }

            public void Bake(Transform parent, string name, Vector3 origin)
            {
                foreach (var group in pieces)
                {
                    var mesh=new Mesh();
                    mesh.CombineMeshes(group.Value.ToArray());
                    mesh=SaveStructureMesh(mesh,name+"_"+group.Key+".asset");
                    var material=AssetDatabase.LoadAssetAtPath<Material>(BaseDir+"/Materials/Campana/"+group.Key+".mat");
                    SpawnMeshProp(parent,name+" · "+group.Key,mesh,material,origin,0,Vector3.one,false);
                }
            }
        }

        private static void DressForest(Transform parent, SharedAssets a, Func<float,float,float> ground)
        {
            var fragments=new Landmark();
            var random=new System.Random(58);
            // Torn columns hang over the chasm, clear of the playable bridge.
            for(int i=0;i<46;i++)
            {
                float x=(7f+(float)random.NextDouble()*52f)*(i%2==0?1:-1);
                float z=(float)random.NextDouble()*12f-6f;
                float y=(float)random.NextDouble()*22f-7;
                float w= .55f+(float)random.NextDouble()*2.7f;
                float h=w*(1.8f+(float)random.NextDouble()*2.5f);
                fragments.Box("Obsidiana",x,y,z,w,h,w);
                fragments.Box("Basalto",x,y-h*.55f,z,w*.58f,h*.45f,w*.55f);
                fragments.Box("Falla",x,y+h*.51f,z,w*.80f,.1f,w*.84f);
                fragments.Box("Pizarra",x,y+h*.57f,z,w*.95f,h*.09f,w*.98f);
                if(i%3==0) fragments.Box("Falla",x,y,z-w*.51f,.09f,h*.8f,.07f);
            }
            fragments.Ring("Falla",17,0,8,.18f,36,6);
            fragments.Ring("Bronce",17,0,9,.30f,36,9);
            fragments.Ring("Runas",17,0,4.4f,.08f,24,4);
            for (int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;
                bool major=i%3==0;
                float x=Mathf.Sin(angle),y=Mathf.Cos(angle);
                fragments.Box("Bronce",6.5f*x,17+6.5f*y,0,.13f,major?2.1f:.66f,.2f,-30*i);
                fragments.Box("Runas",9*x,17+9*y,-.15f,.36f,.36f,.22f,45-30*i);
                if(major) fragments.Box("Falla",10.2f*x,17+10.2f*y,0,.7f,.7f,.22f,45);
            }
            fragments.Box("Obsidiana",0,17,0,3.2f,3.2f,1.6f,45);
            fragments.Box("Falla",0,17,-.82f,1.25f,1.25f,.14f,45);
            fragments.Bake(parent,"Falla",new Vector3(3100,82,129));

            // A broken colonnade follows the ridge between the Sun seal and the bridge.
            foreach (int side in new[]{-1,1})
                for (int i=0;i<3;i++)
                {
                    float x=3100+side*(11+i*.4f),z=97+i*5;
                    SpawnMeshProp(parent,"Columnata del Sol",a.ruinPillarMesh,a.voxelMat,
                        new Vector3(x,ground(x,z)-.20f,z),13*i,
                        new Vector3(1.2f,(i+side)%2==0?1.9f:.86f,1.2f),true);
                }
        }

        private static void DressCity(Transform parent, SharedAssets a, Func<float,float,float> ground, CampaignArea city)
        {
            // The vertical archive and its clock mark the end of the avenue.
            var spire=new Landmark();
            for (int i=-4;i<=4;i++)
            {
                float x=i*5.2f;
                float h=68-Mathf.Abs(i)*9+(i%2==0?4:0);
                spire.Box("Basalto",x,h/2,0,5.3f,h,16);
                spire.Box("Obsidiana",x,h/2,-8.1f,3.6f,h-2,.55f);
                spire.Box("Caliza",x-2.3f,h/2,-8.5f,.5f,h,1.4f);
                spire.Box("Bronce",x,h,-.2f,5.9f,1,17);
                spire.Box("Pizarra",x,h+3,0,3,6,8);
                spire.Box("Bronce",x,h+8,0,.68f,7,.68f);
                for (int k=0;k<3;k++)
                    spire.Box(k==1?"Ascua":"Bronce",x+(k-1)*.75f,h/2,-8.55f,.23f,h-6,.20f);
            }
            spire.Box("Obsidiana",0,42,-9.3f,17,17,1,45);
            spire.Ring("Bronce",42,-10,10,.55f,48);
            spire.Ring("Ascua",42,-10.3f,9.25f,.25f,48);
            spire.Ring("Bronce",42,-10.5f,7,.14f,24);
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;
                spire.Box("Ascua",8.1f*Mathf.Sin(angle),42+8.1f*Mathf.Cos(angle),-10.5f,.25f,1.15f,.3f,-30*i);
            }
            spire.Box("Ascua",0,45.1f,-10.4f,.32f,6.2f,.4f);
            spire.Box("Ascua",-1.86f,43.07f,-10.4f,.42f,4.3f,.4f,60);
            spire.Box("Runas",0,42,-10.6f,1.1f,1.1f,.38f,45);
            spire.Bake(parent,"ArchivoCentral",new Vector3(3500,82,217));
            var towerBody=new GameObject("Base del archivo").AddComponent<BoxCollider>();
            towerBody.transform.SetParent(parent,false);
            towerBody.transform.position=new Vector3(3500,99,217);
            towerBody.size=new Vector3(47,36,19);
            // The portcullis and flanking walls close the courtyard until all terminals are read.
            var gate=city.passage.GetComponent<BoxCollider>() ?? city.passage.AddComponent<BoxCollider>();
            gate.center=new Vector3(0,2.8f,0);
            gate.size=new Vector3(8.4f,5.8f,.52f);
            foreach (int side in new[]{-1,1})
            {
                foreach(int z in new[]{161,195})
                    SpawnMeshProp(parent,"Muralla del patio",a.cityWallMesh,a.voxelMat,
                        new Vector3(3500+side*39,82,z),90,Vector3.one,true);
                SpawnMeshProp(parent,"Cierre del patio",a.cityWallMesh,a.voxelMat,
                    new Vector3(3500+side*32,82,211),0,new Vector3(.5f,1,1),true);
                SpawnMeshProp(parent,"Contrafuerte de la reja",a.cityWallMesh,a.voxelMat,
                    new Vector3(3500+side*7.6f,82,144),0,new Vector3(.21f,1,1),true);
                foreach(int z in side<0?new[]{36,70,83,98,128}:new[]{37,50,62,98,128})
                {
                    var prefab=(z==70||z==50)?a.towerPrefab:a.cottagePrefab;
                    SpawnPrefabOnGround(parent,prefab,"Casas de la avenida",3500+side*(14+z%3),z,
                        ground,-.12f,-90*side,Vector3.one*(z%2==0?1.35f:1.12f));
                }
                foreach(int z in new[]{158,169,181,192})
                    SpawnMeshProp(parent,"Pilares de la audiencia",a.ruinPillarMesh,a.voxelMat,
                        new Vector3(3500+side*19,81.8f,z),0,new Vector3(2,3.6f,2),true);
            }
        }

        private static float Ease(float start, float end, float value)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));

        private static readonly Vector2[] MeadowTrail =
        {
            new Vector2(694,305), new Vector2(694,299), new Vector2(690,294),
            new Vector2(687,282), new Vector2(690,272), new Vector2(700,258),
            new Vector2(702,250), new Vector2(695,237), new Vector2(694,222),
            new Vector2(691,213), new Vector2(694,195), new Vector2(695,179),
            new Vector2(694,150)
        };

        private static float MeadowPathDistance(float x, float z)
        {
            var p = new Vector2(x,z);
            float d = DistToSegment(p,new Vector2(694,299),new Vector2(701,299));
            for (int i=1; i<MeadowTrail.Length; i++)
                d = Mathf.Min(d,DistToSegment(p,MeadowTrail[i-1],MeadowTrail[i]));
            return d;
        }

        private static int MeadowDetail(float x, float z, int layer)
        {
            float patch = Mathf.PerlinNoise(x*.19f,z*.19f);
            float grove = Mathf.PerlinNoise(x*.056f+13f,z*.056f);
            if (layer == 1) return Mathf.RoundToInt(112 * Ease(.48f,.73f,grove) * Ease(.45f,.69f,patch));
            return Mathf.RoundToInt(Mathf.Lerp(42,185,patch) * (.62f + grove * .66f));
        }

        private static void SmoothVillageAndArenaPads(Terrain terrain)
        {
            var td = terrain.terrainData;
            int res = td.heightmapResolution;
            float[,] h = td.GetHeights(0, 0, res, res);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;

            // Altura objetivo suave en el centro de la aldea (x=694, z=223) y arena (x=694, z=162)
            float villageTargetY = (terrain.SampleHeight(new Vector3(694f, 0f, 223f))) / tSize.y;
            float arenaTargetY = (terrain.SampleHeight(new Vector3(694f, 0f, 162f))) / tSize.y;

            for (int z = 0; z < res; z++)
            {
                float wz = tPos.z + (z / (float)(res - 1)) * tSize.z;
                for (int x = 0; x < res; x++)
                {
                    float wx = tPos.x + (x / (float)(res - 1)) * tSize.x;

                    // Pad de la aldea: elipse centrada en (694, 223), radios (22, 13)
                    float dv = Mathf.Sqrt(Mathf.Pow((wx - 694f) / 29f, 2f) + Mathf.Pow((wz - 223f) / 19f, 2f));
                    if (dv < 1.35f)
                    {
                        float blend = 1f - Ease(.78f, 1.35f, dv);
                        h[z, x] = Mathf.Lerp(h[z, x], villageTargetY, blend);
                    }

                    // Pad de la arena del Centinela: círculo en (694, 162), radio 14
                    float da = Vector2.Distance(new Vector2(wx, wz), new Vector2(694f, 162f)) / 18f;
                    if (da < 1.35f)
                    {
                        float blend = 1f - Ease(.79f,1.35f,da);
                        h[z, x] = Mathf.Lerp(h[z, x], arenaTargetY, blend);
                    }
                    // Smoothly grade the full approach, including the returns to each plateau.
                    if (wz > 158f && wz < 284f)
                    {
                        float profile = Mathf.Lerp(arenaTargetY, 75.4f/tSize.y, Ease(176,190,wz));
                        profile = Mathf.Lerp(profile, villageTargetY, Ease(193,213,wz));
                        profile = Mathf.Lerp(profile, 55.8f/tSize.y, Ease(233,278,wz));
                        float blend = (1f-Ease(21,35,Mathf.Abs(wx-694))) *
                            Ease(158,173,wz) * (1f-Ease(273,284,wz));
                        h[z,x] = Mathf.Lerp(h[z,x],profile,blend);
                    }
                }
            }

            td.SetHeights(0, 0, h);
        }

        private static void FilterLevel1TerrainTrees(Terrain terrain)
        {
            var td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            var kept = new List<TreeInstance>(td.treeInstances.Length);

            foreach (var inst in td.treeInstances)
            {
                float wx = tPos.x + inst.position.x * tSize.x;
                float wz = tPos.z + inst.position.z * tSize.z;

                bool inVillage = wx > 664f && wx < 724f && wz > 204f && wz < 240f;
                bool inCorridor = wx > 676f && wx < 712f && wz > 144f && wz < 310f;
                bool inSecret = wx > 660f && wx < 688f && wz > 170f && wz < 205f;
                if (inVillage || inCorridor || inSecret) continue;

                kept.Add(inst);
            }
            td.SetTreeInstances(kept.ToArray(), true);
        }

        private static void PaintLevel1PathsAndVillage(Terrain terrain, SharedAssets a)
        {
            var td = terrain.terrainData;
            td.terrainLayers = a.layers;
            int aw = td.alphamapWidth;
            int ah = td.alphamapHeight;
            float[,,] maps = td.GetAlphamaps(0, 0, aw, ah);
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;

            for (int y = 0; y < ah; y++)
            {
                float wz = tPos.z + (y / (float)(ah - 1)) * tSize.z;
                if (wz < 138f || wz > 312f) continue;

                for (int x = 0; x < aw; x++)
                {
                    float wx = tPos.x + (x / (float)(aw - 1)) * tSize.x;
                    if (wx < 655f || wx > 735f) continue;

                    float roadDist = MeadowPathDistance(wx, wz);
                    float plazaDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(694f, 223f));
                    float westYard = DistToSegment(new Vector2(wx, wz), new Vector2(694f, 223f), new Vector2(678f, 223f));
                    float eastYard = DistToSegment(new Vector2(wx, wz), new Vector2(694f, 223f), new Vector2(709f, 224f));
                    float chestTrail = DistToSegment(new Vector2(wx, wz), new Vector2(694f, 194f), new Vector2(679f, 197.5f));
                    float graveTrail = DistToSegment(new Vector2(wx, wz), new Vector2(688f, 188f), new Vector2(670f, 179f));
                    float arenaDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(694f, 162.5f));

                    float w0 = 0f, w1 = 0f, w2 = 0f, w3 = 0f, w4 = 0f;
                    if (roadDist < 2.4f || plazaDist < 6.8f || arenaDist < 8.5f)
                    {
                        float stone = plazaDist < 7f || arenaDist < 10f ? .92f :
                            Mathf.Lerp(.12f, .82f, Mathf.PerlinNoise(wx*.13f, wz*.13f));
                        w4 = stone; w2 = (1f - stone) * .72f; w3 = 1f - w4 - w2;
                    }
                    else if (westYard < 3.6f || eastYard < 3.6f || chestTrail < 2.2f || graveTrail < 2.0f || plazaDist < 12.5f || arenaDist < 12.0f)
                    {
                        w3 = 0.42f; w1 = 0.40f; w2 = 0.18f;
                    }
                    else
                    {
                        float patch = Mathf.PerlinNoise(wx * 0.07f, wz * 0.07f);
                        w0 = patch > 0.65f ? 0.72f : 0.92f;
                        w1 = 1f - w0;
                    }

                    float sum = w0 + w1 + w2 + w3 + w4;
                    maps[y, x, 0] = w0 / sum;
                    maps[y, x, 1] = w1 / sum;
                    maps[y, x, 2] = w2 / sum;
                    maps[y, x, 3] = w3 / sum;
                    maps[y, x, 4] = w4 / sum;
                }
            }
            td.SetAlphamaps(0, 0, maps);

            int dw = td.detailWidth;
            int dh = td.detailHeight;
            for (int layer = 0; layer < td.detailPrototypes.Length; layer++)
            {
                int[,] dMap = td.GetDetailLayer(0, 0, dw, dh, layer);
                for (int dy = 0; dy < dh; dy++)
                {
                    float wz = tPos.z + (dy / (float)dh) * tSize.z;
                    if (wz < 142f || wz > 312f) continue;
                    for (int dx = 0; dx < dw; dx++)
                    {
                        float wx = tPos.x + (dx / (float)dw) * tSize.x;
                        if (wx < 658f || wx > 730f) continue;

                        if (IsInsideLevel1ClearedFootprint(wx, wz))
                            dMap[dy, dx] = 0;
                        else if (wx > 670f && wx < 718f && wz > 148f && wz < 307f)
                        dMap[dy, dx] = MeadowDetail(wx, wz, layer);
                    }
                }
                td.SetDetailLayer(0, 0, layer, dMap);
            }
        }

        private static bool IsInsideLevel1ClearedFootprint(float wx, float wz)
        {
            if (MeadowPathDistance(wx, wz) < 2.65f) return true;
            if (wz > 217f && wz < 229f && wx > 674f && wx < 715f) return true;
            if (DistToSegment(new Vector2(wx,wz),new Vector2(694,194),new Vector2(679,197.5f))<2f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(694f, 223f)) < 8.5f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(678f, 223f)) < 5.0f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(709.5f, 224f)) < 5.5f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(680f, 211f)) < 4.5f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(694f, 162.5f)) < 10f) return true;
            return false;
        }

        // =================================================================================================
        // NIVEL 2: BOSQUE FRAGMENTADO (MÁS GRANDE, TERRENO ESCULPIDO, ÁRBOLES Y TEXTURAS DE NIVEL 1)
        // =================================================================================================

        private static void RebuildLevel2(SharedAssets a)
        {
            var areaGo = FindSceneRoot("Nivel 2 · Bosque Fragmentado");
            if (areaGo == null) return;
            var area = areaGo.GetComponent<CampaignArea>();
            bool wasActive = areaGo.activeSelf;
            areaGo.SetActive(true);

            // Limpiar decoraciones antiguas basadas en cubos planos
            DestroyChildIfExists(areaGo.transform, "Terreno y caminos");
            DestroyChildIfExists(areaGo.transform, "Arquitectura y vegetación");
            DestroyChildIfExists(areaGo.transform, "Sotobosque y arboledas");
            DestroyChildIfExists(areaGo.transform, "Puente reconstruido");
            DestroyChildIfExists(areaGo.transform, "Suelo del Bosque Fragmentado");

            // 1. Crear Terreno amplio 260m x 300m centrado alrededor de (3100, 82, 0..215)
            // Posición del Terrain: (2970, 72, -45), Base walkable = y=82.0 (height = 10/40 = 0.25)
            var terrain = CreateOrUpdateAreaTerrain(
                areaGo.transform,
                "Suelo del Bosque Fragmentado",
                LayerDir + "/BosqueFragmentado_Terrain.asset",
                new Vector3(2970f, 72f, -45f),
                new Vector3(260f, 40f, 300f),
                a,
                (wx, wz) => EvaluateLevel2Height(wx, wz),
                (wx, wz, steep) => EvaluateLevel2Layers(wx, wz, steep),
                (wx, wz) => IsOnLevel2TrailOrClearing(wx, wz));

            float GroundY(float wx, float wz) => terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;

            // Poblar bosques densos alrededor de los senderos y colinas con los árboles de Nivel 1
            PopulateTerrainTrees(terrain, 2026, 840, (wx, wz) =>
            {
                if (wz > 116f && wz < 142f) return false; // No poner árboles dentro del barranco
                if (IsOnLevel2TrailOrClearing(wx, wz, 5.5f)) return false;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3100f, 176f)) < 24f) return false; // Arena boss
                return true;
            });

            // 2. Reubicar Entry y Exit
            if (area.entry != null)
                area.entry.position = new Vector3(3100f, 82.05f, 0f);

            var returnProp = areaGo.transform.Find("Volver a las Praderas");
            if (returnProp != null)
            {
                RebuildPortalFrame(returnProp, a, false, true);
                returnProp.position = new Vector3(3093.5f, GroundY(3093.5f, -5.5f), -5.5f);
                returnProp.rotation = Quaternion.Euler(0f, 162f, 0f);
            }

            var cpEntry = areaGo.transform.Find("Descansar en el santuario de entrada");
            if (cpEntry != null)
            {
                ReskinAsVoxelAltar(cpEntry, a.checkpointMesh, a.voxelMat, new Color(1.0f, 0.78f, 0.36f));
                cpEntry.position = new Vector3(3106.5f, GroundY(3106.5f, 2.5f), 2.5f);
            }

            var cpEchoes = areaGo.transform.Find("Santuario de los ecos");
            if (cpEchoes != null)
            {
                ReskinAsVoxelAltar(cpEchoes, a.checkpointMesh, a.voxelMat, new Color(0.32f, 0.90f, 1.0f));
                cpEchoes.position = new Vector3(3106.5f, GroundY(3106.5f, 108.5f), 108.5f);
            }

            // 3. Reubicar y embellecer los 3 Monolitos Rúnicos (Raíz, Luna, Sol) en claros amplios
            Vector3[] stationCoords =
            {
                new Vector3(3064f, 0f, 44f), // Raíz (Claro Oeste)
                new Vector3(3138f, 0f, 64f), // Luna (Santuario Este)
                new Vector3(3098f, 0f, 96f)  // Sol  (Círculo Norte ante el barranco)
            };
            float[] stationYaw = { -35f, 35f, 0f };
            for (int i = 0; i < area.stations.Length && i < 3; i++)
            {
                var st = area.stations[i];
                if (st == null) continue;
                Vector3 p = stationCoords[i];
                p.y = GroundY(p.x, p.z);
                st.position = p;
                st.rotation = Quaternion.Euler(0f, stationYaw[i], 0f);
                ReskinStationAsVoxelMonolith(st, a);
            }

            // 4. Esquirla oculta 2/3 en el Claro Secreto del Oeste
            if (area.shard != null)
            {
                ReskinAsVoxelAltar(area.shard.transform, a.crystalMesh, a.voxelMat, new Color(0.75f, 0.36f, 1.0f), 0.55f);
                area.shard.transform.position = new Vector3(3044f, GroundY(3044f, 90f), 90f);
            }

            // 5. Construir Puente Reconstruido Voxel 3D sobre el Barranco (z = 117..141, y = 82.0)
            var bridgeRoot = new GameObject("Puente reconstruido");
            bridgeRoot.transform.SetParent(areaGo.transform, false);
            BuildVoxelBridge(bridgeRoot.transform, a, 3100f, 82.0f, 117f, 141f);
            area.passage = bridgeRoot;

            // 6. Portal de salida a Ciudad Vacía tras la Arena
            if (area.exit != null)
            {
                RebuildPortalFrame(area.exit, a, true, false);
                area.exit.position = new Vector3(3100f, GroundY(3100f, 208f), 208f);
                area.exit.rotation = Quaternion.identity;
            }

            // 7. Reubicar Enemigos y Jefe en el nuevo mapa ampliado
            var encounters = areaGo.transform.Find("Encuentros");
            if (encounters != null)
            {
                var used = new HashSet<Transform>();
                var s1 = FindUnusedEncounter(encounters, EnemyArchetype.Stalker, used);
                if (s1 != null) PlaceEncounter(s1, 3082f, 26f, GroundY, 20f);

                var sp1 = FindUnusedEncounter(encounters, EnemyArchetype.FalseSpecter, used);
                if (sp1 != null) PlaceEncounter(sp1, 3122f, 54f, GroundY, -35f);

                var s2 = FindUnusedEncounter(encounters, EnemyArchetype.Stalker, used);
                if (s2 != null) PlaceEncounter(s2, 3094f, 82f, GroundY, 10f);

                var sp2 = FindUnusedEncounter(encounters, EnemyArchetype.FalseSpecter, used);
                if (sp2 != null) PlaceEncounter(sp2, 3056f, 80f, GroundY, 45f);

                // Añadir un Acechador adicional custodiando el camino oriental
                if (encounters.Find("Acechador_BosqueEste") == null)
                {
                    var extra = SpawnNewVoxelEnemy(encounters, "Acechador_BosqueEste", EnemyArchetype.Stalker, a.stalkerMesh, a.voxelMat,
                        new Vector3(3130f, GroundY(3130f, 38f), 38f), -25f);
                }

                if (area.boss != null)
                {
                    area.boss.transform.position = new Vector3(3100f, 82.0f, 176f);
                    area.boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            // 8. Arquitectura Voxel, Árboles Heroicos, Ruinas, Balizas Rúnicas y Flora 3D
            var archRoot = new GameObject("Arquitectura y vegetación");
            archRoot.transform.SetParent(areaGo.transform, false);

            // Árboles Gigantes Landmark en puntos clave
            SpawnPrefabOnGround(archRoot.transform, a.giantTreePrefab, "ArbolGigante_Raiz", 3054f, 44f, GroundY, -0.15f, 30f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.giantTreePrefab, "ArbolGigante_Secreto", 3036f, 94f, GroundY, -0.15f, 115f, Vector3.one * 1.10f);
            SpawnPrefabOnGround(archRoot.transform, a.giantTreePrefab, "ArbolGigante_ArenaOeste", 3070f, 176f, GroundY, -0.15f, 45f, Vector3.one * 1.25f);
            SpawnPrefabOnGround(archRoot.transform, a.giantTreePrefab, "ArbolGigante_ArenaEste", 3130f, 176f, GroundY, -0.15f, 210f, Vector3.one * 1.25f);

            // Ruinas y Balizas Rúnicas en los 3 claros y el puente
            SpawnPrefabOnGround(archRoot.transform, a.sanctuaryPrefab, "Santuario_ClaroLuna", 3144f, 68f, GroundY, -0.06f, -135f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_ClaroSol", 3098f, 88f, GroundY, -0.15f, 0f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_Secreto", 3054f, 74f, GroundY, -0.15f, 55f, Vector3.one * 0.9f);
            SpawnPrefabOnGround(archRoot.transform, a.wallPrefab, "Muro_ClaroRaiz", 3060f, 38f, GroundY, -0.10f, 40f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.wallPrefab, "Muro_BarrancoOeste", 3092f, 116f, GroundY, -0.10f, 15f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.wallPrefab, "Muro_BarrancoEste", 3108f, 116f, GroundY, -0.10f, -15f, Vector3.one);

            // Balizas Rúnicas iluminando los senderos y el puente roto
            var signGo = new GameObject("Inscripción de entrada");
            signGo.transform.SetParent(archRoot.transform, false);
            signGo.transform.position = new Vector3(3103.5f, GroundY(3103.5f, 8.5f), 8.5f);
            var ped = new GameObject("Pedestal");
            ped.transform.SetParent(signGo.transform, false);
            ped.AddComponent<MeshFilter>().sharedMesh = a.monolithMesh;
            ped.AddComponent<MeshRenderer>().sharedMaterial = a.voxelMat;
            ped.transform.localScale = new Vector3(0.75f, 0.52f, 0.75f);
            var txtGo = new GameObject("Texto");
            txtGo.transform.SetParent(signGo.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 1.35f, -0.51f);
            txtGo.transform.localScale = Vector3.one * 0.036f;
            var tm = txtGo.AddComponent<TextMesh>();
            tm.text = "RAÍZ · LUNA · SOL";
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.32f, 0.92f, 1.0f);

            Vector2[] beacons =
            {
                new Vector2(3095f, 12f), new Vector2(3105f, 12f),
                new Vector2(3068f, 40f), new Vector2(3134f, 60f),
                new Vector2(3093f, 99f), new Vector2(3103f, 99f),
                new Vector2(3095f, 116f), new Vector2(3105f, 116f),
                new Vector2(3095f, 142f), new Vector2(3105f, 142f),
                new Vector2(3082f, 165f), new Vector2(3118f, 165f),
                new Vector2(3082f, 189f), new Vector2(3118f, 189f)
            };
            for (int i = 0; i < beacons.Length; i++)
                SpawnPrefabOnGround(archRoot.transform, a.beaconPrefab, $"BalizaRunica_N2_{i + 1:00}", beacons[i].x, beacons[i].y, GroundY, -0.05f, i * 45f, Vector3.one);

            // Anillo de ruinas y arcos alrededor de la Arena de La Aberración
            for (int k = 0; k < 8; k++)
            {
                float ang = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                float rx = 3100f + Mathf.Cos(ang) * 24.5f;
                float rz = 176f + Mathf.Sin(ang) * 24.5f;
                var pref = (k % 2 == 0) ? a.wallPrefab : a.sanctuaryPrefab;
                SpawnPrefabOnGround(archRoot.transform, pref, $"Ruina_ArenaN2_{k + 1:00}", rx, rz, GroundY, -0.10f, -k * 45f, Vector3.one);
            }

            // Árboles heroicos & arbustos junto a los senderos
            var rng = new System.Random(2026);
            for (int i = 0; i < 36; i++)
            {
                float wx = 3022f + (float)rng.NextDouble() * 156f;
                float wz = -10f + (float)rng.NextDouble() * 220f;
                if (wz > 115f && wz < 143f) continue;
                if (IsOnLevel2TrailOrClearing(wx, wz, 4.2f)) continue;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3100f, 176f)) < 22f) continue;
                var treePref = (i % 3 == 0) ? a.oakPrefab : a.pinePrefab;
                float sc = 0.90f + (float)rng.NextDouble() * 0.35f;
                SpawnPrefabOnGround(archRoot.transform, treePref, $"ArbolHeroe_N2_{i + 1:00}", wx, wz, GroundY, -0.12f, (float)rng.NextDouble() * 360f, Vector3.one * sc);
            }
            for (int i = 0; i < 45; i++)
            {
                float wx = 3032f + (float)rng.NextDouble() * 136f;
                float wz = -6f + (float)rng.NextDouble() * 212f;
                if (wz > 116f && wz < 142f) continue;
                if (IsOnLevel2TrailOrClearing(wx, wz, 2.5f)) continue;
                float sc = 0.78f + (float)rng.NextDouble() * 0.35f;
                SpawnPrefabOnGround(archRoot.transform, a.shrubPrefab, $"Arbusto_N2_{i + 1:00}", wx, wz, GroundY, -0.04f, (float)rng.NextDouble() * 360f, Vector3.one * sc);
            }

            // Cristales voxel corruptos sutiles junto a las ruinas del bosque
            Vector2[] shardSpots = { new Vector2(3091f, 118f), new Vector2(3109f, 118f), new Vector2(3061f, 47f), new Vector2(3141f, 61f), new Vector2(3094f, 99f) };
            for (int i = 0; i < shardSpots.Length; i++)
                SpawnMeshProp(archRoot.transform, $"CristalFragmentado_N2_{i + 1:00}", a.crystalMesh, a.voxelMat,
                    new Vector3(shardSpots[i].x, GroundY(shardSpots[i].x, shardSpots[i].y), shardSpots[i].y), i * 60f, Vector3.one * 1.4f, false);

            // 220 Clusters 3D de Pasto y Flores de Nivel 1
            for (int i = 0; i < 220; i++)
            {
                float wx = 3030f + (float)rng.NextDouble() * 140f;
                float wz = -8f + (float)rng.NextDouble() * 218f;
                if (wz > 116f && wz < 142f) continue;
                if (IsOnLevel2TrailOrClearing(wx, wz, 1.8f)) continue;
                bool isFlower = (i % 4 == 0);
                float sc = 0.85f + (float)rng.NextDouble() * 0.45f;
                SpawnMeshProp(archRoot.transform, isFlower ? $"Flores3D_N2_{i:000}" : $"Pasto3D_N2_{i:000}",
                    isFlower ? a.flowerClusterMesh : a.grassClusterMesh, a.voxelMat,
                    new Vector3(wx, GroundY(wx, wz) - 0.02f, wz), (float)rng.NextDouble() * 360f, Vector3.one * sc, false);
            }

            DressForest(archRoot.transform, a, GroundY);
            EditorUtility.SetDirty(areaGo);
            areaGo.SetActive(wasActive);
        }

        private static float EvaluateLevel2Height(float wx, float wz)
        {
            // Base = 10.0m (world y = 82.0m sobre Terrain.y=72)
            float h = 10.0f;

            // Suave relieve orgánico fuera de los claros principales y arena
            float hillNoise = (Mathf.PerlinNoise(wx * 0.022f, wz * 0.022f) - 0.45f) * 3.8f;
            float outerDist = Mathf.Max(Mathf.Abs(wx - 3100f) / 72f, Mathf.Abs(wz - 100f) / 122f);
            float rimRise = Ease(.85f, 1.52f, outerDist) * (9f + 15f * Mathf.PerlinNoise(wx*.027f,wz*.027f));
            var p = new Vector2(wx,wz);
            float flatFactor = Ease(13,23,Vector2.Distance(p,new Vector2(3100,0)))
                * Ease(26,37,Vector2.Distance(p,new Vector2(3100,176)))
                * Ease(10,17,Vector2.Distance(p,new Vector2(3064,44)))
                * Ease(11,19,Vector2.Distance(p,new Vector2(3138,64)))
                * Ease(9,17,Vector2.Distance(p,new Vector2(3098,96)))
                * Ease(7,14,Vector2.Distance(p,new Vector2(3044,90)))
                * Ease(7,14,Vector2.Distance(p,new Vector2(3100,208)))
                * Ease(16,23,Mathf.Abs(wz-129f));
            h += (hillNoise * 2.3f + rimRise) * flatFactor;
            // Both lips are level with the deck. The ravine spans the entire terrain.
            h = Mathf.Lerp(.25f,h,Ease(8.6f,11.3f,Mathf.Abs(wz-129f)));

            return h;
        }

        private static bool IsOnLevel2TrailOrClearing(float wx, float wz, float extraMargin = 0f)
        {
            Vector2 p = new Vector2(wx + 2.3f * Mathf.Sin(wz * .19f) * Ease(14,25,Mathf.Abs(wz-129)), wz);
            float d = 999f;
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3100f, -6f), new Vector2(3100f, 24f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3100f, 22f), new Vector2(3064f, 44f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3100f, 22f), new Vector2(3138f, 64f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3064f, 44f), new Vector2(3098f, 96f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3138f, 64f), new Vector2(3098f, 96f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3064f, 44f), new Vector2(3044f, 90f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3098f, 96f), new Vector2(3100f, 117f)));
            d = Mathf.Min(d, DistToSegment(p, new Vector2(3100f, 141f), new Vector2(3100f, 212f)));
            if (d < 2.6f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3100f, 0f)) < 9f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3064f, 44f)) < 8f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3138f, 64f)) < 8f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3098f, 96f)) < 9f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3044f, 90f)) < 7f + extraMargin) return true;
            if (Vector2.Distance(p, new Vector2(3100f, 176f)) < 22f + extraMargin) return true;
            if (Vector2.Distance(p,new Vector2(3100,208))<10+extraMargin ||
                Vector2.Distance(p,new Vector2(3106,108))<4+extraMargin) return true;
            return false;
        }

        private static float[] EvaluateLevel2Layers(float wx, float wz, float steep)
        {
            if (wz > 116f && wz < 142f)
                return new[] { 0.05f, 0.15f, 0.20f, 0.60f, 0.0f }; // Piedra y tierra en el barranco
            if (IsOnLevel2TrailOrClearing(wx, wz, -0.3f))
                return IsOnLevel2TrailOrClearing(wx,wz,-3f)
                    ? new[] { 0f, 0f, .14f, .14f, .72f }
                    : new[] { 0f, .12f, .72f, .14f, .02f };
            if (steep > 22f)
                return new[] { 0.05f, 0.15f, 0.25f, 0.55f, 0.0f };
            float n = Mathf.PerlinNoise(wx * 0.05f, wz * 0.05f);
            return n > 0.58f
                ? new[] { 0.62f, 0.32f, 0.06f, 0.0f, 0.0f }
                : new[] { 0.88f, 0.08f, 0.0f, 0.04f, 0.0f };
        }

        // =================================================================================================
        // NIVEL 3: CIUDAD VACÍA (AMPLIADA, CON TEXTURAS DE NIVEL 1, CASAS/TORRES VOXEL Y ÁRBOLES)
        // =================================================================================================

        private static void RebuildLevel3(SharedAssets a)
        {
            var areaGo = FindSceneRoot("Nivel 3 · Ciudad Vacía");
            if (areaGo == null) return;
            var area = areaGo.GetComponent<CampaignArea>();
            bool wasActive = areaGo.activeSelf;
            areaGo.SetActive(true);

            // Recoger ecos de habitantes existentes antes de limpiar Arquitectura y vegetación
            var savedEchoes = new List<Transform>();
            var oldArch = areaGo.transform.Find("Arquitectura y vegetación");
            if (oldArch != null)
            {
                for (int i = 0; i < oldArch.childCount; i++)
                {
                    var ch = oldArch.GetChild(i);
                    if (ch.name == "Eco de habitante") savedEchoes.Add(ch);
                }
            }
            var echoesHold = new GameObject("_TempEchoes");
            echoesHold.transform.SetParent(areaGo.transform, false);
            foreach (var ec in savedEchoes) ec.SetParent(echoesHold.transform, true);

            DestroyChildIfExists(areaGo.transform, "Terreno y caminos");
            DestroyChildIfExists(areaGo.transform, "Arquitectura y vegetación");
            DestroyChildIfExists(areaGo.transform, "Suelo de la Ciudad Vacía");

            // 1. Terreno amplio 260m x 300m para la Ciudad Vacía y sus murallas/bosques periféricos
            var terrain = CreateOrUpdateAreaTerrain(
                areaGo.transform,
                "Suelo de la Ciudad Vacía",
                LayerDir + "/CiudadVacia_Terrain.asset",
                new Vector3(3370f, 72f, -45f),
                new Vector3(260f, 40f, 300f),
                a,
                (wx, wz) => EvaluateLevel3Height(wx, wz),
                (wx, wz, steep) => EvaluateLevel3Layers(wx, wz, steep),
                (wx, wz) => IsOnLevel3StreetOrPlaza(wx, wz));

            float GroundY(float wx, float wz) => terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;

            // Arboledas rodeando los murallones exteriores de la ciudad abandonada
            PopulateTerrainTrees(terrain, 3033, 520, (wx, wz) =>
            {
                bool insideCity = wx > 3432f && wx < 3568f && wz > -22f && wz < 224f;
                return !insideCity;
            });

            // 2. Entry, Return, Exit y Checkpoints
            if (area.entry != null)
                area.entry.position = new Vector3(3500f, 82.05f, 0f);

            var returnProp = areaGo.transform.Find("Volver al Bosque");
            if (returnProp != null)
            {
                RebuildPortalFrame(returnProp, a, false, true);
                returnProp.position = new Vector3(3493.5f, GroundY(3493.5f, -6.0f), -6.0f);
                returnProp.rotation = Quaternion.Euler(0f, 162f, 0f);
            }

            var cpEntry = areaGo.transform.Find("Descansar en el santuario de entrada");
            if (cpEntry != null)
            {
                ReskinAsVoxelAltar(cpEntry, a.checkpointMesh, a.voxelMat, new Color(1.0f, 0.78f, 0.36f));
                cpEntry.position = new Vector3(3507.0f, GroundY(3507.0f, 2.5f), 2.5f);
            }

            var cpTower = areaGo.transform.Find("Santuario ante la torre");
            if (cpTower != null)
            {
                ReskinAsVoxelAltar(cpTower, a.checkpointMesh, a.voxelMat, new Color(1.0f, 0.78f, 0.36f));
                cpTower.position = new Vector3(3508.5f, GroundY(3508.5f, 134.0f), 134.0f);
            }

            // 3. Reubicar y rediseñar las 3 Terminales (Censo, Vigilancia, Archivo) en 3 distritos amplios
            Vector3[] termCoords =
            {
                new Vector3(3462f, 0f, 54f),  // Censo (Distrito Oeste)
                new Vector3(3538f, 0f, 82f),  // Vigilancia (Patio Este)
                new Vector3(3466f, 0f, 112f)  // Archivo (Claustro Noroeste)
            };
            float[] termYaw = { 90f, -90f, 90f };
            for (int i = 0; i < area.stations.Length && i < 3; i++)
            {
                var st = area.stations[i];
                if (st == null) continue;
                Vector3 p = termCoords[i];
                p.y = GroundY(p.x, p.z);
                st.position = p;
                st.rotation = Quaternion.Euler(0f, termYaw[i], 0f);
                ReskinStationAsVoxelTerminal(st, a);
            }

            // 4. Tercera Esquirla en Patio Secreto Noreste
            if (area.shard != null)
            {
                ReskinAsVoxelAltar(area.shard.transform, a.crystalMesh, a.voxelMat, new Color(0.75f, 0.36f, 1.0f), 0.55f);
                area.shard.transform.position = new Vector3(3548f, GroundY(3548f, 118f), 118f);
            }

            // 5. Reja de acceso de la Torre Central (z = 144)
            var gateBars = areaGo.transform.Find("Reja de acceso");
            if (gateBars != null)
            {
                gateBars.position = new Vector3(3500f, 82.0f, 144f);
                area.passage = gateBars.gameObject;
            }

            // 6. Interfaz Central Final tras la arena del Administrador
            if (area.exit != null)
            {
                ReskinAsVoxelAltar(area.exit, a.terminalMesh, a.voxelMat, new Color(0.28f, 0.92f, 1.0f), 0.25f);
                area.exit.position = new Vector3(3500f, 82.0f, 198f);
            }

            // 7. Reubicar Cazadores, Soldados Huecos y El Administrador
            var encounters = areaGo.transform.Find("Encuentros");
            if (encounters != null)
            {
                var used = new HashSet<Transform>();
                var h1 = FindUnusedEncounter(encounters, EnemyArchetype.Hunter, used);
                if (h1 != null) PlaceEncounter(h1, 3476f, 46f, GroundY, 135f);

                var s1 = FindUnusedEncounter(encounters, EnemyArchetype.HollowSoldier, used);
                if (s1 != null) PlaceEncounter(s1, 3522f, 68f, GroundY, -90f);

                var h2 = FindUnusedEncounter(encounters, EnemyArchetype.Hunter, used);
                if (h2 != null) PlaceEncounter(h2, 3526f, 92f, GroundY, -145f);

                var s2 = FindUnusedEncounter(encounters, EnemyArchetype.HollowSoldier, used);
                if (s2 != null) PlaceEncounter(s2, 3482f, 108f, GroundY, 110f);

                if (encounters.Find("Cazador_AvenidaCentral") == null)
                {
                    SpawnNewVoxelEnemy(encounters, "Cazador_AvenidaCentral", EnemyArchetype.Hunter, a.hunterMesh, a.voxelMat,
                        new Vector3(3500f, GroundY(3500f, 88f), 88f), 180f);
                }

                if (area.boss != null)
                {
                    area.boss.transform.position = new Vector3(3500f, 82.0f, 174f);
                    area.boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            // 8. Arquitectura Medieval Voxel 3D, Árboles en Plazas y Murallas de la Ciudadela
            var archRoot = new GameObject("Arquitectura y vegetación");
            archRoot.transform.SetParent(areaGo.transform, false);

            // Re-parentar los Ecos de Habitantes congelados en plazas y calles
            Vector2[] echoSpots =
            {
                new Vector2(3491f, 18f), new Vector2(3510f, 24f), new Vector2(3472f, 52f),
                new Vector2(3530f, 76f), new Vector2(3474f, 108f), new Vector2(3494f, 126f),
                new Vector2(3512f, 64f)
            };
            for (int i = 0; i < savedEchoes.Count; i++)
            {
                var ec = savedEchoes[i];
                ec.SetParent(archRoot.transform, false);
                var pt = echoSpots[i % echoSpots.Length];
                ec.position = new Vector3(pt.x, GroundY(pt.x, pt.y), pt.y);
                ec.rotation = Quaternion.Euler(0f, i * 65f + 20f, 0f);
            }
            UnityEngine.Object.DestroyImmediate(echoesHold);

            // Plaza Sur / Mercado abandonado (z = 12..34)
            SpawnPrefabOnGround(archRoot.transform, a.wellPrefab, "Pozo_PlazaSur", 3492f, 20f, GroundY, -0.02f, 25f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.marketPrefab, "Mercado_Sur_01", 3510f, 18f, GroundY, -0.02f, -110f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.marketPrefab, "Mercado_Sur_02", 3510f, 27f, GroundY, -0.02f, -80f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.cartPrefab, "Carreta_Abandonada", 3488f, 29f, GroundY, -0.02f, 40f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.fencePrefab, "Cerca_Mercado", 3484f, 14f, GroundY, -0.02f, 15f, Vector3.one);

            // Casas, Forjas y Torres Voxel 3D formando manzanas y calles con cobertura táctica!
            SpawnPrefabOnGround(archRoot.transform, a.cottagePrefab, "Casa_SurOeste", 3482f, 22f, GroundY, -0.05f, 90f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.forgePrefab, "Forja_SurEste", 3520f, 24f, GroundY, -0.05f, -90f, Vector3.one * 1.1f);
            SpawnPrefabOnGround(archRoot.transform, a.cottagePrefab, "Casa_Censo_Norte", 3464f, 64f, GroundY, -0.05f, 180f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.cottagePrefab, "Casa_Censo_Sur", 3464f, 42f, GroundY, -0.05f, 0f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_DistritoCenso", 3452f, 54f, GroundY, -0.08f, 90f, Vector3.one * 1.05f);

            SpawnPrefabOnGround(archRoot.transform, a.forgePrefab, "Forja_Vigilancia", 3538f, 68f, GroundY, -0.05f, 0f, Vector3.one * 1.1f);
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_VigilanciaEste", 3548f, 82f, GroundY, -0.08f, -90f, Vector3.one * 1.08f);
            SpawnPrefabOnGround(archRoot.transform, a.cottagePrefab, "Casa_Vigilancia_Norte", 3536f, 96f, GroundY, -0.05f, 180f, Vector3.one * 1.15f);

            SpawnPrefabOnGround(archRoot.transform, a.sanctuaryPrefab, "Claustro_Archivo", 3466f, 120f, GroundY, -0.06f, 180f, Vector3.one * 1.1f);
            SpawnPrefabOnGround(archRoot.transform, a.cottagePrefab, "Casa_Archivo_Oeste", 3455f, 110f, GroundY, -0.05f, 90f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_AvenidaCentral_1", 3500f, 38f, GroundY, -0.15f, 0f, Vector3.one * 1.6f);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_AvenidaCentral_2", 3500f, 96f, GroundY, -0.15f, 0f, Vector3.one * 1.6f);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_PatioSecreto", 3534f, 118f, GroundY, -0.15f, 90f, Vector3.one * 0.95f);

            // Muralla de la Ciudadela (z = 144) construida con malla voxel stone + 2 Torres Voxel flanqueando la Reja
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_Portada_Oeste", 3492.5f, 144f, GroundY, -0.08f, 180f, Vector3.one * 1.1f);
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_Portada_Este", 3507.5f, 144f, GroundY, -0.08f, 180f, Vector3.one * 1.1f);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_Portada_Ciudadela", 3500f, 144f, GroundY, -0.15f, 0f, new Vector3(1.45f, 1.35f, 1.2f));
            SpawnMeshProp(archRoot.transform, "MurallaVoxel_Oeste", a.cityWallMesh, a.voxelMat, new Vector3(3472f, 82f, 144f), 0f, Vector3.one, true);
            SpawnMeshProp(archRoot.transform, "MurallaVoxel_Este", a.cityWallMesh, a.voxelMat, new Vector3(3528f, 82f, 144f), 0f, Vector3.one, true);
            SpawnMeshProp(archRoot.transform, "MurallaVoxel_ExtOeste", a.cityWallMesh, a.voxelMat, new Vector3(3440f, 82f, 144f), 0f, Vector3.one, true);
            SpawnMeshProp(archRoot.transform, "MurallaVoxel_ExtEste", a.cityWallMesh, a.voxelMat, new Vector3(3560f, 82f, 144f), 0f, Vector3.one, true);

            // Gran Plaza de la Ciudadela (Arena de El Administrador: 4 Torres Voxel + Arcos + Balizas)
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_Arena_NO", 3476f, 194f, GroundY, -0.08f, 135f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.towerPrefab, "Torre_Arena_NE", 3524f, 194f, GroundY, -0.08f, -135f, Vector3.one * 1.15f);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_Arena_Oeste", 3476f, 174f, GroundY, -0.15f, 90f, Vector3.one);
            SpawnPrefabOnGround(archRoot.transform, a.archPrefab, "Arco_Arena_Este", 3524f, 174f, GroundY, -0.15f, 90f, Vector3.one);

            // Faroles voxel y Balizas a lo largo de la Avenida y Plazas
            for (int z = 8; z <= 132; z += 18)
            {
                SpawnPrefabOnGround(archRoot.transform, (z % 36 == 8) ? a.lamp2Prefab : a.lamp1Prefab, $"Farol_Av_Izq_{z}", 3494.5f, z == 80 ? 75 : z, GroundY, -0.04f, 90f, Vector3.one);
                SpawnPrefabOnGround(archRoot.transform, (z % 36 == 8) ? a.lamp2Prefab : a.lamp1Prefab, $"Farol_Av_Der_{z}", 3505.5f, z == 80 ? 75 : z, GroundY, -0.04f, -90f, Vector3.one);
            }
            Vector2[] cityBeacons =
            {
                new Vector2(3468f, 57.6f), new Vector2(3532f, 85.6f), new Vector2(3472f, 115.6f),
                new Vector2(3543f, 118f), new Vector2(3482f, 160f), new Vector2(3518f, 160f),
                new Vector2(3482f, 188f), new Vector2(3518f, 188f)
            };
            for (int i = 0; i < cityBeacons.Length; i++)
                SpawnPrefabOnGround(archRoot.transform, a.beaconPrefab, $"BalizaRunica_N3_{i + 1:00}", cityBeacons[i].x, cityBeacons[i].y, GroundY, -0.05f, i * 45f, Vector3.one);

            // Árboles de Nivel 1 creciendo en jardines abandonados, parques y el Patio Secreto
            SpawnPrefabOnGround(archRoot.transform, a.giantTreePrefab, "ArbolGigante_PatioSecreto", 3556f, 122f, GroundY, -0.15f, 120f, Vector3.one * 1.1f);

            Vector2[] cityTrees =
            {
                new Vector2(3474f, 14f), new Vector2(3528f, 14f),
                new Vector2(3482f, 44f), new Vector2(3529f, 48f),
                new Vector2(3475f, 76f), new Vector2(3530f, 102f),
                new Vector2(3455f, 88f), new Vector2(3548f, 44f),
                new Vector2(3476f, 134f), new Vector2(3524f, 134f),
                new Vector2(3468f, 164f), new Vector2(3532f, 164f),
                new Vector2(3468f, 198f), new Vector2(3532f, 198f)
            };
            for (int i = 0; i < cityTrees.Length; i++)
            {
                var pref = (i % 3 == 0) ? a.pinePrefab : a.oakPrefab;
                SpawnPrefabOnGround(archRoot.transform, pref, $"ArbolCiudad_N3_{i + 1:00}", cityTrees[i].x, cityTrees[i].y, GroundY, -0.12f, i * 51f, Vector3.one * (0.92f + (i % 3) * 0.10f));
            }

            // Arbustos y 200 clusters 3D de pasto/flores brotando entre los adoquines y muros
            var rng = new System.Random(3033);
            for (int i = 0; i < 42; i++)
            {
                float wx = 3452f + (float)rng.NextDouble() * 96f;
                float wz = -6f + (float)rng.NextDouble() * 212f;
                if (Mathf.Abs(wx - 3500f) < 5f) continue;
                SpawnPrefabOnGround(archRoot.transform, a.shrubPrefab, $"Arbusto_N3_{i + 1:00}", wx, wz, GroundY, -0.04f, (float)rng.NextDouble() * 360f, Vector3.one * (0.75f + (float)rng.NextDouble() * 0.3f));
            }
            for (int i = 0; i < 200; i++)
            {
                float wx = 3448f + (float)rng.NextDouble() * 104f;
                float wz = -8f + (float)rng.NextDouble() * 218f;
                if (Mathf.Abs(wx - 3500f) < 4.5f && wz < 142f) continue;
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3500f, 174f)) < 19f) continue;
                bool isFlower = (i % 4 == 0);
                float sc = 0.78f + (float)rng.NextDouble() * 0.42f;
                SpawnMeshProp(archRoot.transform, isFlower ? $"Flores3D_N3_{i:000}" : $"Pasto3D_N3_{i:000}",
                    isFlower ? a.flowerClusterMesh : a.grassClusterMesh, a.voxelMat,
                    new Vector3(wx, GroundY(wx, wz) - 0.02f, wz), (float)rng.NextDouble() * 360f, Vector3.one * sc, false);
            }

            DressCity(archRoot.transform, a, GroundY, area);
            EditorUtility.SetDirty(areaGo);
            areaGo.SetActive(wasActive);
        }

        private static float EvaluateLevel3Height(float wx, float wz)
        {
            float h = 10.0f; // Base y = 82.0 sobre Terrain.y=72
            bool insideCity = wx > 3442f && wx < 3558f && wz > -16f && wz < 212f;
            if (!insideCity)
            {
                float dist = Mathf.Max(
                    Mathf.Max(3442f - wx, wx - 3558f),
                    Mathf.Max(-16f - wz, wz - 212f));
                float rise = Ease(0f, 38f, dist) * 14f;
                float hill = (Mathf.PerlinNoise(wx * 0.03f, wz * 0.03f) - 0.3f) * 3.5f;
                h += rise + Mathf.Max(0f, hill) * Ease(0f,10f,dist);
            }
            return h;
        }

        private static bool IsOnLevel3StreetOrPlaza(float wx, float wz)
        {
            if (Mathf.Abs(wx - 3500f) < 4.8f && wz > -12f && wz < 208f) return true; // Avenida Central
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3500f, 18f)) < 18f) return true; // Plaza Sur
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3468f, 54f)) < 14f) return true; // Plaza Censo
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3532f, 82f)) < 14f) return true; // Patio Vigilancia
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3472f, 112f)) < 14f) return true; // Claustro Archivo
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3546f, 118f)) < 10f) return true; // Patio Secreto
            if (Mathf.Abs(wz - 54f) < 3.6f && wx >= 3466f && wx <= 3500f) return true;
            if (Mathf.Abs(wz - 82f) < 3.6f && wx >= 3500f && wx <= 3534f) return true;
            if (Mathf.Abs(wz - 112f) < 3.6f && wx >= 3470f && wx <= 3548f) return true;
            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(3500f, 174f)) < 25f) return true; // Arena Ciudadela
            return false;
        }

        private static float[] EvaluateLevel3Layers(float wx, float wz, float steep)
        {
            if (IsOnLevel3StreetOrPlaza(wx, wz))
            {
                float n = Mathf.PerlinNoise(wx * 0.14f, wz * 0.14f);
                return n > 0.68f
                    ? new[] { 0.05f, 0.05f, 0.0f, 0.42f, 0.48f } // Adoquín desgastado con musgo
                    : new[] { 0.0f, 0.0f, 0.0f, 0.15f, 0.85f };   // Adoquín medieval nítido
            }
            bool insideWalls = wx > 3442f && wx < 3558f && wz > -15f && wz < 210f;
            if (insideWalls)
            {
                float p = Mathf.PerlinNoise(wx * 0.08f, wz * 0.08f);
                return p > 0.52f
                    ? new[] { 0.35f, 0.25f, 0.05f, 0.35f, 0.0f }  // Jardines abandonados sobre piedra
                    : new[] { 0.10f, 0.25f, 0.15f, 0.50f, 0.0f }; // Patio empedrado con hierba
            }
            if (steep > 18f)
                return new[] { 0.15f, 0.20f, 0.15f, 0.50f, 0.0f };
            return new[] { 0.82f, 0.15f, 0.03f, 0.0f, 0.0f };
        }

        // =================================================================================================
        // UTILIDADES DE TERRENO, PORTALES, MONOLITOS Y PUENTE VOXEL
        // =================================================================================================

        private static Terrain CreateOrUpdateAreaTerrain(
            Transform parent, string objName, string assetPath, Vector3 worldPos, Vector3 size, SharedAssets a,
            Func<float, float, float> heightFunc,
            Func<float, float, float, float[]> layerWeightsFunc,
            Func<float, float, bool> clearDetailFunc)
        {
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, assetPath);
            }

            td.heightmapResolution = 513;
            td.alphamapResolution = 512;
            td.SetDetailResolution(256, 16);
            td.size = size;
            td.terrainLayers = a.layers;

            // Prototipos de Pasto y Flores Pixel-Art de Nivel 1
            var reference = GameObject.Find("Nivel1").GetComponent<Terrain>();
            td.SetDetailScatterMode(reference.terrainData.detailScatterMode);
            td.detailPrototypes = reference.terrainData.detailPrototypes;
            var solid = new bool[td.holesResolution,td.holesResolution];
            for(int z=0;z<td.holesResolution;z++)
                for(int x=0;x<td.holesResolution;x++)
                    solid[z,x] = true;
            td.SetHoles(0,0,solid);

            // Prototipos de Árboles Voxel de Nivel 1
            var tProtos = new TreePrototype[2];
            tProtos[0] = new TreePrototype { prefab = a.oakPrefab, bendFactor = 0.05f };
            tProtos[1] = new TreePrototype { prefab = a.pinePrefab, bendFactor = 0.05f };
            td.treePrototypes = tProtos;

            // Heightmap
            int hRes = td.heightmapResolution;
            float[,] heights = new float[hRes, hRes];
            for (int z = 0; z < hRes; z++)
            {
                float wz = worldPos.z + (z / (float)(hRes - 1)) * size.z;
                for (int x = 0; x < hRes; x++)
                {
                    float wx = worldPos.x + (x / (float)(hRes - 1)) * size.x;
                    heights[z, x] = Mathf.Clamp01(heightFunc(wx, wz) / size.y);
                }
            }
            td.SetHeights(0, 0, heights);

            // Alphamaps
            int aW = td.alphamapWidth;
            int aH = td.alphamapHeight;
            float[,,] maps = new float[aH, aW, a.layers.Length];
            for (int y = 0; y < aH; y++)
            {
                float nz = y / (float)(aH - 1);
                float wz = worldPos.z + nz * size.z;
                for (int x = 0; x < aW; x++)
                {
                    float nx = x / (float)(aW - 1);
                    float wx = worldPos.x + nx * size.x;
                    float steep = td.GetSteepness(nx, nz);
                    float[] w = layerWeightsFunc(wx, wz, steep);
                    float sum = 0f;
                    for (int k = 0; k < w.Length; k++) sum += w[k];
                    if (sum < 0.001f) sum = 1f;
                    for (int k = 0; k < w.Length; k++) maps[y, x, k] = w[k] / sum;
                }
            }
            td.SetAlphamaps(0, 0, maps);

            // Details (Pasto & Flores)
            int dW = td.detailWidth;
            int dH = td.detailHeight;

            for (int layer = 0; layer < 2; layer++)
            {
                int[,] dMap = new int[dH, dW];
                for (int dy = 0; dy < dH; dy++)
                {
                    float wz = worldPos.z + (dy / (float)dH) * size.z;
                    for (int dx = 0; dx < dW; dx++)
                    {
                        float wx = worldPos.x + (dx / (float)dW) * size.x;
                        if (clearDetailFunc(wx, wz)) continue;
                        if (wx < 3300f && Mathf.Abs(wz - 129f) < 13f) continue;
                        dMap[dy,dx] = MeadowDetail(wx, wz, layer);
                    }
                }
                td.SetDetailLayer(0, 0, layer, dMap);
            }

            var tGo = Terrain.CreateTerrainGameObject(td);
            tGo.name = objName;
            tGo.transform.SetParent(parent, true);
            tGo.transform.position = worldPos;
            tGo.isStatic = true;

            var ter = tGo.GetComponent<Terrain>();
            ter.basemapDistance = 185f;
            ter.materialTemplate = reference.materialTemplate;
            ter.allowAutoConnect = false;
            ter.drawInstanced = true;
            ter.heightmapPixelError = 2f;
            ter.detailObjectDistance = 65f;
            ter.detailObjectDensity = 0.80f;
            ter.treeDistance = 240f;
            ter.treeBillboardDistance = 120f;
            ter.treeCrossFadeLength = 25f;
            ter.treeMaximumFullLODCount = 40;
            ter.Flush();
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(ter);
            return ter;
        }

        private static void PopulateTerrainTrees(Terrain terrain, int seed, int targetCount, Func<float, float, bool> canPlace)
        {
            var td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            Vector3 tSize = td.size;
            var rng = new System.Random(seed);
            var list = new List<TreeInstance>(targetCount);

            for (int attempt = 0; attempt < targetCount * 3 && list.Count < targetCount; attempt++)
            {
                float nx = (float)rng.NextDouble();
                float nz = (float)rng.NextDouble();
                float wx = tPos.x + nx * tSize.x;
                float wz = tPos.z + nz * tSize.z;
                if (!canPlace(wx, wz)) continue;
                if (list.Exists(t => Mathf.Pow((nx-t.position.x)*tSize.x,2) + Mathf.Pow((nz-t.position.z)*tSize.z,2) < 19f)) continue;
                float ny = td.GetInterpolatedHeight(nx, nz) / tSize.y;
                float sc = 0.88f + (float)rng.NextDouble() * 0.42f;
                list.Add(new TreeInstance
                {
                    position = new Vector3(nx, ny, nz),
                    prototypeIndex = rng.Next(0, 2),
                    widthScale = sc,
                    heightScale = sc,
                    rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
                    color = Color.white,
                    lightmapColor = Color.white
                });
            }
            td.SetTreeInstances(list.ToArray(), true);
            terrain.Flush();
        }

        private static void ReskinAsVoxelAltar(Transform t, Mesh mesh, Material mat, Color lightColor, float yOffset = 0f)
        {
            ClearVisualChildren(t);
            var mfGo = new GameObject("AltarVoxelMesh");
            mfGo.transform.SetParent(t, false);
            mfGo.transform.localPosition = new Vector3(0f, yOffset, 0f);
            var mf = mfGo.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = mfGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            var lGo = new GameObject("Luz_Altar");
            lGo.transform.SetParent(t, false);
            lGo.transform.localPosition = new Vector3(0f, 1.85f + yOffset, 0f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lightColor;
            l.intensity = 3.2f;
            l.range = 9.0f;
            l.shadows = LightShadows.None;
        }

        private static void ReskinStationAsVoxelMonolith(Transform st, SharedAssets a)
        {
            var glyph = st.Find("Símbolo visible con Visión");
            if (glyph != null) glyph.SetParent(null, false);
            ClearVisualChildren(st);

            var vis = new GameObject("MonolitoVoxelMesh");
            vis.transform.SetParent(st, false);
            vis.AddComponent<MeshFilter>().sharedMesh = a.monolithMesh;
            vis.AddComponent<MeshRenderer>().sharedMaterial = a.voxelMat;
            var col = vis.AddComponent<BoxCollider>();
            col.center = a.monolithMesh.bounds.center;
            col.size = a.monolithMesh.bounds.size;
            vis.isStatic = true;

            if (glyph != null)
            {
                glyph.SetParent(st, false);
                glyph.localPosition = new Vector3(0f, 1.85f, -0.58f);
                glyph.localScale = Vector3.one * 1.15f;
            }
        }

        private static void ReskinStationAsVoxelTerminal(Transform st, SharedAssets a)
        {
            Transform labelChild = null;
            for (int i = 0; i < st.childCount; i++)
            {
                var ch = st.GetChild(i);
                if (ch.GetComponent<TextMesh>() != null) { labelChild = ch; break; }
            }
            if (labelChild != null) labelChild.SetParent(null, false);
            ClearVisualChildren(st);

            var vis = new GameObject("TerminalVoxelMesh");
            vis.transform.SetParent(st, false);
            vis.AddComponent<MeshFilter>().sharedMesh = a.terminalMesh;
            vis.AddComponent<MeshRenderer>().sharedMaterial = a.voxelMat;
            var col = vis.AddComponent<BoxCollider>();
            col.center = a.terminalMesh.bounds.center;
            col.size = a.terminalMesh.bounds.size;
            vis.isStatic = true;

            if (labelChild != null)
            {
                labelChild.SetParent(st, false);
                labelChild.localPosition = new Vector3(0f, 1.68f, -0.52f);
            }

            var lGo = new GameObject("Luz_Terminal");
            lGo.transform.SetParent(st, false);
            lGo.transform.localPosition = new Vector3(0f, 1.8f, -0.9f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.28f, 0.92f, 1.0f);
            l.intensity = 2.6f;
            l.range = 8.0f;
            l.shadows = LightShadows.None;
        }

        private static void RebuildPortalFrame(Transform portal, SharedAssets a, bool isBossExit, bool keepVisualsOnly)
        {
            ClearVisualChildren(portal);
            var arch = (GameObject)PrefabUtility.InstantiatePrefab(a.archPrefab, portal);
            arch.name = "ArcoPortal_Voxel";
            arch.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            arch.transform.localScale = isBossExit ? Vector3.one * 1.25f : Vector3.one;

            var b1 = (GameObject)PrefabUtility.InstantiatePrefab(a.beaconPrefab, portal);
            b1.name = "Baliza_Portal_Izq";
            b1.transform.localPosition = new Vector3(-3.8f, -0.05f, 0f);

            var b2 = (GameObject)PrefabUtility.InstantiatePrefab(a.beaconPrefab, portal);
            b2.name = "Baliza_Portal_Der";
            b2.transform.localPosition = new Vector3(3.8f, -0.05f, 0f);
        }

        private static void BuildVoxelBridge(Transform parent, SharedAssets a, float centerX, float deckY, float startZ, float endZ)
        {
            // Colisionador continuo de suelo sobre el barranco para caminar suave sin tropiezos
            var deckCol = new GameObject("Paso continuo");
            deckCol.transform.SetParent(parent, false);
            deckCol.transform.position = new Vector3(centerX, deckY - 0.25f, (startZ + endZ) * 0.5f);
            deckCol.isStatic = true;
            var box = deckCol.AddComponent<BoxCollider>();
            box.size = new Vector3(6.0f, 0.55f, (endZ - startZ) + 2.0f);
            foreach (int side in new[] { -1, 1 })
            {
                var rail = deckCol.AddComponent<BoxCollider>();
                rail.center = new Vector3(side * 2.88f, .65f, 0f);
                rail.size = new Vector3(.46f, .85f, endZ-startZ);
            }

            // Tramos voxel de puente de piedra y madera (cada 4.0m)
            float segLen = 4.0f;
            for (float z = startZ + 2.0f; z < endZ; z += segLen)
            {
                var seg = new GameObject("TramoPuente_Voxel");
                seg.transform.SetParent(parent, false);
                seg.transform.localScale = new Vector3(1f,1f,4.02f / a.bridgeMesh.bounds.size.z);
                seg.transform.position = new Vector3(centerX, deckY, z);
                seg.AddComponent<MeshFilter>().sharedMesh = a.bridgeMesh;
                seg.AddComponent<MeshRenderer>().sharedMaterial = a.voxelMat;
            }
        }

        // =================================================================================================
        // GENERADORES DE MALLAS VOXEL 3D PARA COFRES, MONOLITOS, TERMINALES, PUENTE Y MURALLAS
        // =================================================================================================

        private static Mesh BuildVoxelChestMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(1.6f / voxelSize);
            int gy = Mathf.CeilToInt(1.3f / voxelSize);
            int gz = Mathf.CeilToInt(1.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            grid.AddBox(new Vector3(-0.62f, 0.0f, -0.40f), new Vector3(0.62f, 0.56f, 0.40f), VoxelGrid.BARK, WoodPalette, seed + 1);
            grid.AddBox(new Vector3(-0.66f, 0.52f, -0.44f), new Vector3(0.66f, 0.86f, 0.44f), VoxelGrid.BARK, WoodPalette, seed + 2);
            // Bandas de hierro y cerradura dorada
            grid.AddBox(new Vector3(-0.50f, 0.0f, -0.46f), new Vector3(-0.38f, 0.88f, 0.46f), VoxelGrid.STONE, IronTrimPalette, seed + 3);
            grid.AddBox(new Vector3(0.38f, 0.0f, -0.46f), new Vector3(0.50f, 0.88f, 0.46f), VoxelGrid.STONE, IronTrimPalette, seed + 4);
            grid.AddBox(new Vector3(-0.12f, 0.36f, 0.40f), new Vector3(0.12f, 0.62f, 0.50f), VoxelGrid.GLOW, GoldGlowPalette, seed + 5);
            return grid.BuildMesh("BTS_IronChest_Voxel");
        }

        private static Mesh BuildVoxelMonolithMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.6f / voxelSize);
            int gy = Mathf.CeilToInt(4.2f / voxelSize);
            int gz = Mathf.CeilToInt(1.8f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.10f);

            grid.AddBox(new Vector3(-1.10f, -0.10f, -0.75f), new Vector3(1.10f, 0.45f, 0.75f), VoxelGrid.STONE, DarkStonePalette, seed + 1, 0.2f);
            grid.AddBox(new Vector3(-0.82f, 0.45f, -0.48f), new Vector3(0.82f, 3.20f, 0.48f), VoxelGrid.STONE, StonePalette, seed + 2, 0.25f);
            grid.AddBox(new Vector3(-0.56f, 3.20f, -0.35f), new Vector3(0.56f, 3.75f, 0.35f), VoxelGrid.STONE, DarkStonePalette, seed + 3, 0.25f);
            grid.AddBox(new Vector3(-0.22f, 2.55f, -0.52f), new Vector3(0.22f, 3.05f, 0.52f), VoxelGrid.GLOW, CyanGlowPalette, seed + 4);
            grid.AddFoliageCluster(new Vector3(-0.65f, 3.25f, 0.1f), new Vector3(0.60f, 0.35f, 0.45f), MossPalette, 2, seed + 5, true);
            grid.AddFoliageCluster(new Vector3(0.75f, 0.42f, 0.50f), new Vector3(0.55f, 0.30f, 0.45f), MossPalette, 1, seed + 6, false);
            return grid.BuildMesh("BTS_VoxelMonolith_Voxel");
        }

        private static Mesh BuildVoxelTerminalMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(2.8f / voxelSize);
            int gy = Mathf.CeilToInt(3.4f / voxelSize);
            int gz = Mathf.CeilToInt(2.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.10f);

            grid.AddBox(new Vector3(-1.25f, -0.10f, -0.85f), new Vector3(1.25f, 0.42f, 0.85f), VoxelGrid.STONE, DarkStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-0.98f, 0.42f, -0.45f), new Vector3(0.98f, 2.75f, 0.45f), VoxelGrid.STONE, DarkStonePalette, seed + 2, 0.12f);
            grid.AddBox(new Vector3(-0.78f, 0.90f, -0.48f), new Vector3(0.78f, 2.40f, -0.40f), VoxelGrid.GLOW, CyanGlowPalette, seed + 3);
            grid.AddBox(new Vector3(-1.10f, 2.75f, -0.56f), new Vector3(1.10f, 3.05f, 0.56f), VoxelGrid.STONE, IronTrimPalette, seed + 4);
            return grid.BuildMesh("BTS_VoxelTerminal_Voxel");
        }

        private static Mesh BuildVoxelBridgeSegmentMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(6.8f / voxelSize);
            int gy = Mathf.CeilToInt(2.2f / voxelSize);
            int gz = Mathf.CeilToInt(4.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.60f);

            // Vigas inferiores de piedra y tablones de roble encima
            grid.AddBox(new Vector3(-3.0f, -0.50f, -1.95f), new Vector3(3.0f, -0.15f, 1.95f), VoxelGrid.STONE, DarkStonePalette, seed + 1, 0.12f);
            grid.AddBox(new Vector3(-2.85f, -0.15f, -1.95f), new Vector3(2.85f, 0.05f, 1.95f), VoxelGrid.BARK, WoodPalette, seed + 2);
            // Pretiles laterales de piedra + antorcha rúnica en esquina
            grid.AddBox(new Vector3(-3.10f, -0.20f, -1.95f), new Vector3(-2.65f, 0.85f, 1.95f), VoxelGrid.STONE, StonePalette, seed + 3, 0.15f);
            grid.AddBox(new Vector3(2.65f, -0.20f, -1.95f), new Vector3(3.10f, 0.85f, 1.95f), VoxelGrid.STONE, StonePalette, seed + 4, 0.15f);
            grid.AddBox(new Vector3(-3.02f, 0.85f, -0.22f), new Vector3(-2.72f, 1.15f, 0.22f), VoxelGrid.GLOW, CyanGlowPalette, seed + 5);
            grid.AddBox(new Vector3(2.72f, 0.85f, -0.22f), new Vector3(3.02f, 1.15f, 0.22f), VoxelGrid.GLOW, CyanGlowPalette, seed + 6);
            return grid.BuildMesh("BTS_VoxelBridgeSeg_Voxel");
        }

        private static Mesh BuildVoxelCityWallMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(36.0f / voxelSize);
            int gy = Mathf.CeilToInt(8.6f / voxelSize);
            int gz = Mathf.CeilToInt(3.2f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.20f);

            grid.AddBox(new Vector3(-17.5f, -0.20f, -1.30f), new Vector3(17.5f, 1.20f, 1.30f), VoxelGrid.STONE, DarkStonePalette, seed + 1, 0.1f);
            grid.AddBox(new Vector3(-17.5f, 1.20f, -1.05f), new Vector3(17.5f, 6.20f, 1.05f), VoxelGrid.STONE, StonePalette, seed + 2, 0.1f);
            grid.AddBox(new Vector3(-17.5f, 6.20f, -1.25f), new Vector3(17.5f, 6.75f, 1.25f), VoxelGrid.STONE, DarkStonePalette, seed + 3);
            for (float mx = -16.0f; mx <= 16.0f; mx += 3.2f)
            {
                grid.AddBox(new Vector3(mx - 0.75f, 6.75f, -1.10f), new Vector3(mx + 0.75f, 7.90f, 1.10f), VoxelGrid.STONE, StonePalette, seed + 10 + (int)mx, 0.15f);
            }
            grid.AddFoliageCluster(new Vector3(-8.0f, 6.6f, 0f), new Vector3(2.5f, 0.6f, 1.1f), MossPalette, 2, seed + 20, true);
            grid.AddFoliageCluster(new Vector3(9.5f, 6.6f, 0f), new Vector3(2.2f, 0.55f, 1.1f), MossPalette, 2, seed + 21, true);
            return grid.BuildMesh("BTS_VoxelCityWall_Voxel");
        }

        private static Mesh BuildVoxelCrystalShardMesh(float voxelSize, int seed)
        {
            int gx = Mathf.CeilToInt(1.0f / voxelSize);
            int gy = Mathf.CeilToInt(1.6f / voxelSize);
            int gz = Mathf.CeilToInt(1.0f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            Color[] crystal = { new Color(0.28f, 0.88f, 1.0f), new Color(0.68f, 0.42f, 1.0f), new Color(0.82f, 0.96f, 1.0f) };
            grid.AddBox(new Vector3(-0.22f, 0.0f, -0.22f), new Vector3(0.22f, 0.95f, 0.22f), VoxelGrid.GLOW, crystal, seed + 1);
            grid.AddBox(new Vector3(-0.14f, 0.95f, -0.14f), new Vector3(0.14f, 1.32f, 0.14f), VoxelGrid.GLOW, crystal, seed + 2);
            grid.AddBox(new Vector3(0.18f, 0.0f, -0.12f), new Vector3(0.38f, 0.58f, 0.12f), VoxelGrid.GLOW, crystal, seed + 3);
            grid.AddBox(new Vector3(-0.36f, 0.0f, 0.08f), new Vector3(-0.16f, 0.52f, 0.28f), VoxelGrid.GLOW, crystal, seed + 4);
            return grid.BuildMesh("BTS_VoxelCrystalShard");
        }

        // =================================================================================================
        // HELPERS GENERALES
        // =================================================================================================

        private static GameObject FindSceneRoot(string name)
        {
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            var t = parent.Find(childName);
            if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        private static void ClearVisualChildren(Transform t)
        {
            var toDel = new List<GameObject>();
            for (int i = 0; i < t.childCount; i++) toDel.Add(t.GetChild(i).gameObject);
            foreach (var go in toDel) UnityEngine.Object.DestroyImmediate(go);
        }

        private static void MoveIfFound(string path, float wx, float wz, Func<float, float, float> groundY, float yOffset, float rotY)
        {
            var go = GameObject.Find(path);
            if (go == null) return;
            go.transform.position = new Vector3(wx, groundY(wx, wz) + yOffset, wz);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            EditorUtility.SetDirty(go);
        }

        private static void MoveEnemy(string path, float wx, float wz, Func<float, float, float> groundY, float rotY)
        {
            var go = GameObject.Find(path);
            if (go == null) return;
            go.transform.position = new Vector3(wx, groundY(wx, wz), wz);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            EditorUtility.SetDirty(go);
        }

        private static void FixSign(Transform sign, float wx, float wz, Func<float, float, float> groundY, float rotY)
        {
            if (sign == null) return;
            sign.position = new Vector3(wx, groundY(wx, wz), wz);
            sign.rotation = Quaternion.Euler(0f, rotY, 0f);
            var poste = sign.Find("Poste");
            if (poste != null) poste.localPosition = new Vector3(0f, 0.83f, 0f);
            EditorUtility.SetDirty(sign.gameObject);
        }

        private static Transform FindUnusedEncounter(Transform parent, EnemyArchetype arch, HashSet<Transform> used)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var ch = parent.GetChild(i);
                if (used.Contains(ch)) continue;
                var ai = ch.GetComponent<VoxelEnemyAI>();
                if (ai != null && ai.archetype == arch) { used.Add(ch); return ch; }
            }
            return null;
        }

        private static void PlaceEncounter(Transform t, float wx, float wz, Func<float, float, float> groundY, float rotY)
        {
            t.position = new Vector3(wx, groundY(wx, wz), wz);
            t.rotation = Quaternion.Euler(0f, rotY, 0f);
        }

        private static GameObject SpawnNewVoxelEnemy(Transform parent, string name, EnemyArchetype arch, Mesh mesh, Material mat, Vector3 pos, float rotY)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var visual = new GameObject("VisualMesh");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = visual.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            var col = root.AddComponent<BoxCollider>();
            if (mesh != null) { col.center = mesh.bounds.center; col.size = mesh.bounds.size; }
            var ai = root.AddComponent<VoxelEnemyAI>();
            ai.archetype = arch;
            ai.ConfigureStatsByArchetype();
            return root;
        }

        private static GameObject SpawnPrefabOnGround(Transform parent, GameObject prefab, string name, float wx, float wz,
            Func<float, float, float> groundY, float yOffset, float rotY, Vector3 scale)
        {
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = new Vector3(wx, groundY(wx, wz) + yOffset, wz);
            inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            inst.transform.localScale = scale;
            return inst;
        }

        private static GameObject SpawnMeshProp(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, float rotY, Vector3 scale, bool addCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            if (addCollider && mesh != null)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
                go.isStatic = true;
            }
            return go;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static Mesh SaveStructureMesh(Mesh mesh, string fileName)
        {
            if (!AssetDatabase.IsValidFolder(MeshDir))
                Directory.CreateDirectory(MeshDir);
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
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
