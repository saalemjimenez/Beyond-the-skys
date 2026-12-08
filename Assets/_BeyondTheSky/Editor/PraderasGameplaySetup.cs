using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using BeyondTheSky.Core;
using BeyondTheSky.Combat;
using BeyondTheSky.AI;
using BeyondTheSky.World;
using BeyondTheSky.UI;

namespace BeyondTheSky.EditorTools
{
    public static class PraderasGameplaySetup
    {
        private const string MeshDir = "Assets/_BeyondTheSky/Meshes/VoxelCharacters";

        private static readonly Color[] WolfFurPalette =
        {
            new Color(0.16f, 0.17f, 0.20f),
            new Color(0.24f, 0.25f, 0.29f),
            new Color(0.34f, 0.35f, 0.39f),
            new Color(0.45f, 0.46f, 0.50f)
        };

        private static readonly Color[] ArmorPalette =
        {
            new Color(0.20f, 0.22f, 0.25f),
            new Color(0.30f, 0.33f, 0.37f),
            new Color(0.42f, 0.45f, 0.50f),
            new Color(0.55f, 0.58f, 0.63f)
        };

        private static readonly Color[] RustCloakPalette =
        {
            new Color(0.28f, 0.14f, 0.12f),
            new Color(0.40f, 0.20f, 0.16f),
            new Color(0.50f, 0.26f, 0.20f)
        };

        private static readonly Color[] WoodWeaponPalette =
        {
            new Color(0.34f, 0.22f, 0.14f),
            new Color(0.48f, 0.33f, 0.20f),
            new Color(0.60f, 0.42f, 0.26f),
            new Color(0.70f, 0.50f, 0.32f)
        };

        private static readonly Color[] IronBladePalette =
        {
            new Color(0.45f, 0.48f, 0.53f),
            new Color(0.62f, 0.66f, 0.72f),
            new Color(0.78f, 0.82f, 0.88f),
            new Color(0.88f, 0.92f, 0.96f)
        };

        private static readonly Color[] BlackBladePalette =
        {
            new Color(0.10f, 0.11f, 0.16f),
            new Color(0.18f, 0.20f, 0.28f),
            new Color(0.25f, 0.85f, 1.00f)
        };

        [MenuItem("Beyond the Sky/3. Configurar Mecánicas Soulslike, Enemigos, NPC y Jefe (Praderas del Origen)")]
        public static string SetupPraderasGameplay()
        {
            EnsureFolder();

            Material voxelMat = VoxelGrid.GetOrCreateVoxelLitMaterial();

            // 1. Generar Mallas Voxel 3D de Armas, Enemigos, NPC Bugueado y Jefe I (El Centinela)
            Mesh woodenSwordMesh = SaveCharacterMesh(BuildHandheldSwordMesh(WoodWeaponPalette, false, 801), "Mesh_BTS_Weapon_WoodenSword.asset");
            Mesh ironSwordMesh   = SaveCharacterMesh(BuildHandheldSwordMesh(IronBladePalette, true, 802),   "Mesh_BTS_Weapon_IronSword.asset");
            Mesh blackSwordMesh  = SaveCharacterMesh(BuildHandheldSwordMesh(BlackBladePalette, true, 803),  "Mesh_BTS_Weapon_BlackSword.asset");

            Mesh wolfMesh        = SaveCharacterMesh(BuildMeadowWolfMesh(0.08f, 810),     "Mesh_BTS_Enemy_Wolf_Voxel.asset");
            Mesh soldierMesh     = SaveCharacterMesh(BuildHollowSoldierMesh(0.09f, 820),  "Mesh_BTS_Enemy_HollowSoldier_Voxel.asset");
            Mesh npcMesh         = SaveCharacterMesh(BuildBuggedNpcMesh(0.09f, 830),      "Mesh_BTS_NPC_BuggedVillager_Voxel.asset");
            Mesh bossMesh        = SaveCharacterMesh(BuildBossCentinelaMesh(0.12f, 840),  "Mesh_BTS_Boss_Centinela_Voxel.asset");

            // 2. Configurar Protagonista (PlayerArmature) con Stats, Combate Soulslike y HUD
            var playerObj = GameObject.Find("PlayerArmature");
            Vector3 playerPos = playerObj != null ? playerObj.transform.position : new Vector3(694.03f, 71.92f, 220.30f);

            if (playerObj != null)
            {
                var stats = playerObj.GetComponent<PlayerStatsAndSaveSystem>();
                if (stats == null) stats = playerObj.AddComponent<PlayerStatsAndSaveSystem>();
                stats.equippedWeapon = WeaponType.WoodenSword;

                var combat = playerObj.GetComponent<SoulslikeCombatController>();
                if (combat == null) combat = playerObj.AddComponent<SoulslikeCombatController>();
                combat.woodenSwordMesh = woodenSwordMesh;
                combat.ironSwordMesh = ironSwordMesh;
                combat.blackSwordMesh = blackSwordMesh;
                combat.voxelWeaponMaterial = voxelMat;
                combat.SetupWeaponSockets();
                combat.RefreshWeaponVisuals();

                var hud = playerObj.GetComponent<BeyondTheSkyHUD>();
                if (hud == null) hud = playerObj.AddComponent<BeyondTheSkyHUD>();

                EditorUtility.SetDirty(playerObj);
            }

            // 3. Conectar Interactuables existentes (Altar de Espada de Madera y Checkpoint)
            WireExistingInteractables();

            // 4. Poblar Praderas del Origen con Enemigos (Lobos, Soldados Huecos), NPC Bugueado, Cofre de Espada de Hierro y Jefe I (El Centinela)
            var terrainObj = GameObject.Find("Nivel1");
            Terrain terrain = terrainObj != null ? terrainObj.GetComponent<Terrain>() : null;

            SpawnPraderasGameplayEntities(terrain, playerPos, voxelMat, wolfMesh, soldierMesh, npcMesh, bossMesh);

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            return "Mecánicas Soulslike (Combate, Stamina, Esquive, Bloqueo, Lock-On, Checkpoints, Ventanas Diegéticas 3D, Lobos, Soldados, NPC Bugueado y El Centinela) configuradas en Praderas del Origen.";
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_BeyondTheSky/Meshes"))
                AssetDatabase.CreateFolder("Assets/_BeyondTheSky", "Meshes");
            if (!AssetDatabase.IsValidFolder(MeshDir))
                AssetDatabase.CreateFolder("Assets/_BeyondTheSky/Meshes", "VoxelCharacters");
        }

        private static void WireExistingInteractables()
        {
            var swordAltar = GameObject.Find("EspadaDeMadera_Altar_Voxel");
            if (swordAltar != null)
            {
                var prop = swordAltar.GetComponent<InteractableProp>();
                if (prop == null) prop = swordAltar.AddComponent<InteractableProp>();
                prop.interactableType = InteractableType.WoodenSwordAltar;
                prop.promptLabel = "Inspeccionar Altar / Equipar Espada de Madera";
                prop.interactionRadius = 3.0f;
                prop.oneTimeUse = false;
                EditorUtility.SetDirty(swordAltar);
            }

            var checkpoint = GameObject.Find("Checkpoint_PraderaInicial_Voxel");
            if (checkpoint != null)
            {
                var prop = checkpoint.GetComponent<InteractableProp>();
                if (prop == null) prop = checkpoint.AddComponent<InteractableProp>();
                prop.interactableType = InteractableType.CheckpointShrine;
                prop.promptLabel = "Descansar en Checkpoint y Mejorar Atributos";
                prop.interactionRadius = 3.4f;
                prop.oneTimeUse = false;
                EditorUtility.SetDirty(checkpoint);
            }
        }

        private static void SpawnPraderasGameplayEntities(
            Terrain terrain, Vector3 playerPos, Material voxelMat,
            Mesh wolfMesh, Mesh soldierMesh, Mesh npcMesh, Mesh bossMesh)
        {
            var envRoot = GameObject.Find("PraderasDelOrigen_Entorno");
            if (envRoot == null)
                envRoot = new GameObject("PraderasDelOrigen_Entorno");

            var oldGameplay = envRoot.transform.Find("Entidades_Gameplay_Soulslike");
            if (oldGameplay != null)
                Object.DestroyImmediate(oldGameplay.gameObject);

            var gpRoot = new GameObject("Entidades_Gameplay_Soulslike");
            gpRoot.transform.SetParent(envRoot.transform, false);

            System.Func<float, float, float> getGroundY = (wx, wz) =>
            {
                if (terrain != null)
                    return terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                return playerPos.y;
            };

            System.Func<float, float> getRoadX = (zOff) => playerPos.x + Mathf.Sin(zOff * 0.075f) * 3.8f;

            // 1. PRIMER CONFLICTO: Manada de 2 Lobos de Pradera a -11.5m y -13.5m (GDD Sección 8 y 12)
            // Al vencerlos por primera vez otorgan la ventana diegética "Resistencia +1"
            SpawnEnemy(gpRoot.transform, "Lobo_Pradera_01", EnemyArchetype.MeadowWolf, wolfMesh, voxelMat,
                new Vector3(getRoadX(-11.5f) - 1.5f, getGroundY(getRoadX(-11.5f) - 1.5f, playerPos.z - 11.5f), playerPos.z - 11.5f), 15f);

            SpawnEnemy(gpRoot.transform, "Lobo_Pradera_02", EnemyArchetype.MeadowWolf, wolfMesh, voxelMat,
                new Vector3(getRoadX(-13.2f) + 1.8f, getGroundY(getRoadX(-13.2f) + 1.8f, playerPos.z - 13.2f), playerPos.z - 13.2f), -20f);

            // 2. NPC BUGUEADO + MARCADOR FLOTANTE ANÓMALO junto al Checkpoint/Arco (-20.5m) (GDD Sección 8 y 11)
            float npcZ = -20.5f;
            float npcX = getRoadX(npcZ) + 3.4f;
            Vector3 npcPos = new Vector3(npcX, getGroundY(npcX, playerPos.z + npcZ), playerPos.z + npcZ);
            var npcGo = CreateVoxelEntityObject(gpRoot.transform, "Aldeano_Bugueado_NPC", npcMesh, voxelMat, npcPos, -45f);
            var npcInteract = npcGo.AddComponent<InteractableProp>();
            npcInteract.interactableType = InteractableType.BuggedNPC;
            npcInteract.promptLabel = "Hablar con Habitante de la Pradera";
            npcInteract.interactionRadius = 3.2f;

            // Marcador flotante diegético cian sobre el NPC bugueado
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.name = "MarcadorDiegetico_Anomalo";
            marker.transform.SetParent(npcGo.transform, false);
            marker.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            marker.transform.localScale = new Vector3(0.32f, 0.48f, 0.32f);
            marker.GetComponent<MeshRenderer>().sharedMaterial = voxelMat;

            // 3. COFRE / RELIQUIA DE ESPADA DE HIERRO junto a las ruinas (-22.0m a la izquierda) (GDD Sección 18)
            float chestZ = -22.0f;
            float chestX = getRoadX(chestZ) - 4.2f;
            Vector3 chestPos = new Vector3(chestX, getGroundY(chestX, playerPos.z + chestZ), playerPos.z + chestZ);
            var chestGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chestGo.name = "Reliquia_EspadaDeHierro";
            chestGo.transform.SetParent(gpRoot.transform, false);
            chestGo.transform.position = chestPos + Vector3.up * 0.35f;
            chestGo.transform.localScale = new Vector3(0.85f, 0.65f, 0.55f);
            chestGo.GetComponent<MeshRenderer>().sharedMaterial = voxelMat;
            var chestInteract = chestGo.AddComponent<InteractableProp>();
            chestInteract.interactableType = InteractableType.IronSwordChest;
            chestInteract.promptLabel = "Abrir Cofre Antiguo (Espada de Hierro)";
            chestInteract.interactionRadius = 3.0f;
            chestInteract.oneTimeUse = true;

            // 4. SOLDADOS HUECOS custodiando el Arco Antiguo (-27m y -32m) (GDD Sección 12)
            SpawnEnemy(gpRoot.transform, "Soldado_Hueco_01", EnemyArchetype.HollowSoldier, soldierMesh, voxelMat,
                new Vector3(getRoadX(-27.5f) - 1.8f, getGroundY(getRoadX(-27.5f) - 1.8f, playerPos.z - 27.5f), playerPos.z - 27.5f), 10f);

            SpawnEnemy(gpRoot.transform, "Soldado_Hueco_02", EnemyArchetype.HollowSoldier, soldierMesh, voxelMat,
                new Vector3(getRoadX(-31.5f) + 1.9f, getGroundY(getRoadX(-31.5f) + 1.9f, playerPos.z - 31.5f), playerPos.z - 31.5f), -15f);

            // 5. FRAGMENTO INESTABLE OCULTO 1/3 (GDD Sección 10 y 18: al pie del Árbol Gigante Landmark)
            Vector3 fragPos = playerPos + new Vector3(-21.5f, 0f, -39.5f);
            fragPos.y = getGroundY(fragPos.x, fragPos.z) + 0.65f;
            var fragGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fragGo.name = "Fragmento_Inestable_Area1";
            fragGo.transform.SetParent(gpRoot.transform, false);
            fragGo.transform.position = fragPos;
            fragGo.transform.rotation = Quaternion.Euler(35f, 45f, 20f);
            fragGo.transform.localScale = new Vector3(0.45f, 0.70f, 0.45f);
            fragGo.GetComponent<MeshRenderer>().sharedMaterial = voxelMat;
            var fragInteract = fragGo.AddComponent<InteractableProp>();
            fragInteract.interactableType = InteractableType.UnstableFragment;
            fragInteract.promptLabel = "Absorber Fragmento Inestable (1/3)";
            fragInteract.interactionRadius = 3.2f;
            fragInteract.oneTimeUse = true;

            // 6. JEFE I: EL CENTINELA custodiando el claro al final del camino (-44m) (GDD Sección 11 y 13)
            float bossZ = -44.0f;
            float bossX = getRoadX(bossZ);
            Vector3 bossPos = new Vector3(bossX, getGroundY(bossX, playerPos.z + bossZ), playerPos.z + bossZ);
            SpawnEnemy(gpRoot.transform, "Jefe1_ElCentinela", EnemyArchetype.BossCentinela, bossMesh, voxelMat, bossPos, 0f);
        }

        private static GameObject SpawnEnemy(
            Transform parent, string name, EnemyArchetype archetype, Mesh mesh, Material mat, Vector3 pos, float rotY)
        {
            var root = CreateVoxelEntityObject(parent, name, mesh, mat, pos, rotY);
            var ai = root.AddComponent<VoxelEnemyAI>();
            ai.archetype = archetype;
            ai.ConfigureStatsByArchetype();
            return root;
        }

        private static GameObject CreateVoxelEntityObject(
            Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, float rotY)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var visual = new GameObject("VisualMesh");
            visual.transform.SetParent(root.transform, false);
            var mf = visual.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = visual.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            if (mesh != null)
            {
                var col = root.AddComponent<BoxCollider>();
                col.center = mesh.bounds.center;
                col.size = mesh.bounds.size;
            }

            return root;
        }

        // ======================== GENERADORES DE MALLAS VOXEL 3D DE PERSONAJES Y ARMAS ========================

        private static Mesh BuildHandheldSwordMesh(Color[] bladePalette, bool isLongSword, int seed)
        {
            float voxelSize = 0.035f;
            int gx = 16, gy = isLongSword ? 36 : 28, gz = 10;
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, -0.18f);

            Color[] hiltCols = { new Color(0.28f, 0.18f, 0.11f), new Color(0.42f, 0.28f, 0.16f) };
            // Pomo y Empuñadura
            grid.AddBox(new Vector3(-0.05f, -0.16f, -0.05f), new Vector3(0.05f, -0.09f, 0.05f), VoxelGrid.BARK, hiltCols, seed + 1);
            grid.AddBox(new Vector3(-0.03f, -0.09f, -0.03f), new Vector3(0.03f,  0.08f, 0.03f), VoxelGrid.BARK, hiltCols, seed + 2);
            // Guarda cruzada
            grid.AddBox(new Vector3(-0.18f,  0.08f, -0.04f), new Vector3(0.18f,  0.14f, 0.04f), VoxelGrid.BARK, hiltCols, seed + 3);
            // Hoja de la espada
            float tipY = isLongSword ? 0.98f : 0.72f;
            grid.AddBox(new Vector3(-0.05f,  0.14f, -0.02f), new Vector3(0.05f, tipY - 0.10f, 0.02f),
                isLongSword ? VoxelGrid.STONE : VoxelGrid.BARK, bladePalette, seed + 4);
            grid.AddBox(new Vector3(-0.03f, tipY - 0.10f, -0.02f), new Vector3(0.03f, tipY, 0.02f),
                isLongSword ? VoxelGrid.STONE : VoxelGrid.BARK, bladePalette, seed + 5);

            return grid.BuildMesh(isLongSword ? "BTS_HandheldSword_Long" : "BTS_HandheldSword_Wood");
        }

        private static Mesh BuildMeadowWolfMesh(float voxelSize, int seed)
        {
            // Lobo de Pradera Voxel 3D (1.5m largo, 1.05m alto)
            int gx = Mathf.CeilToInt(1.2f / voxelSize);
            int gy = Mathf.CeilToInt(1.3f / voxelSize);
            int gz = Mathf.CeilToInt(1.9f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            // 4 Patas
            grid.AddBox(new Vector3(-0.24f, 0.0f,  0.28f), new Vector3(-0.10f, 0.44f,  0.44f), VoxelGrid.STONE, WolfFurPalette, seed + 1);
            grid.AddBox(new Vector3( 0.10f, 0.0f,  0.28f), new Vector3( 0.24f, 0.44f,  0.44f), VoxelGrid.STONE, WolfFurPalette, seed + 2);
            grid.AddBox(new Vector3(-0.24f, 0.0f, -0.44f), new Vector3(-0.10f, 0.44f, -0.26f), VoxelGrid.STONE, WolfFurPalette, seed + 3);
            grid.AddBox(new Vector3( 0.10f, 0.0f, -0.44f), new Vector3( 0.24f, 0.44f, -0.26f), VoxelGrid.STONE, WolfFurPalette, seed + 4);

            // Torso y Melena del pecho
            grid.AddBox(new Vector3(-0.28f, 0.40f, -0.46f), new Vector3(0.28f, 0.78f, 0.46f), VoxelGrid.STONE, WolfFurPalette, seed + 5, 0.15f);
            grid.AddBox(new Vector3(-0.32f, 0.44f,  0.12f), new Vector3(0.32f, 0.86f, 0.52f), VoxelGrid.STONE, WolfFurPalette, seed + 6, 0.20f);

            // Cabeza, Hocico, Orejas y Ojos brillantes
            grid.AddBox(new Vector3(-0.24f, 0.68f, 0.42f), new Vector3(0.24f, 1.04f, 0.76f), VoxelGrid.STONE, WolfFurPalette, seed + 7);
            grid.AddBox(new Vector3(-0.14f, 0.68f, 0.74f), new Vector3(0.14f, 0.88f, 0.96f), VoxelGrid.STONE, WolfFurPalette, seed + 8);
            grid.AddBox(new Vector3(-0.22f, 1.02f, 0.48f), new Vector3(-0.10f, 1.18f, 0.60f), VoxelGrid.STONE, WolfFurPalette, seed + 9);
            grid.AddBox(new Vector3( 0.10f, 1.02f, 0.48f), new Vector3( 0.22f, 1.18f, 0.60f), VoxelGrid.STONE, WolfFurPalette, seed + 10);

            Color[] eyeGlow = { new Color(1.0f, 0.32f, 0.18f) };
            grid.AddBox(new Vector3(-0.20f, 0.88f, 0.72f), new Vector3(-0.08f, 0.96f, 0.79f), VoxelGrid.GLOW, eyeGlow, seed + 11);
            grid.AddBox(new Vector3( 0.08f, 0.88f, 0.72f), new Vector3( 0.20f, 0.96f, 0.79f), VoxelGrid.GLOW, eyeGlow, seed + 12);

            // Cola tupida
            grid.AddBox(new Vector3(-0.12f, 0.52f, -0.82f), new Vector3(0.12f, 0.74f, -0.44f), VoxelGrid.STONE, WolfFurPalette, seed + 13);

            return grid.BuildMesh("BTS_MeadowWolf_Voxel");
        }

        private static Mesh BuildHollowSoldierMesh(float voxelSize, int seed)
        {
            // Soldado Hueco Voxel 3D (1.9m alto, con escudo y espada oxidada)
            int gx = Mathf.CeilToInt(1.6f / voxelSize);
            int gy = Mathf.CeilToInt(2.1f / voxelSize);
            int gz = Mathf.CeilToInt(1.6f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            // Piernas acorazadas
            grid.AddBox(new Vector3(-0.24f, 0.0f, -0.12f), new Vector3(-0.06f, 0.75f, 0.12f), VoxelGrid.STONE, ArmorPalette, seed + 1);
            grid.AddBox(new Vector3( 0.06f, 0.0f, -0.12f), new Vector3( 0.24f, 0.75f, 0.12f), VoxelGrid.STONE, ArmorPalette, seed + 2);

            // Torso y Tabardo rasgado
            grid.AddBox(new Vector3(-0.30f, 0.72f, -0.18f), new Vector3(0.30f, 1.42f, 0.18f), VoxelGrid.STONE, ArmorPalette, seed + 3);
            grid.AddBox(new Vector3(-0.26f, 0.58f, -0.22f), new Vector3(0.26f, 1.35f, -0.14f), VoxelGrid.BARK, RustCloakPalette, seed + 4);

            // Yelmo con visera oscura
            grid.AddBox(new Vector3(-0.20f, 1.42f, -0.18f), new Vector3(0.20f, 1.82f, 0.20f), VoxelGrid.STONE, ArmorPalette, seed + 5);
            Color[] eyeCols = { new Color(0.95f, 0.45f, 0.20f) };
            grid.AddBox(new Vector3(-0.14f, 1.56f, 0.16f), new Vector3(0.14f, 1.64f, 0.23f), VoxelGrid.GLOW, eyeCols, seed + 6);

            // Brazo izquierdo + Escudo desgastado
            grid.AddBox(new Vector3(-0.46f, 0.85f, -0.10f), new Vector3(-0.30f, 1.38f, 0.18f), VoxelGrid.STONE, ArmorPalette, seed + 7);
            grid.AddBox(new Vector3(-0.56f, 0.68f, -0.05f), new Vector3(-0.44f, 1.42f, 0.52f), VoxelGrid.BARK, WoodWeaponPalette, seed + 8);

            // Brazo derecho + Espada oxidada
            grid.AddBox(new Vector3(0.30f, 0.85f, -0.10f), new Vector3(0.46f, 1.38f, 0.22f), VoxelGrid.STONE, ArmorPalette, seed + 9);
            grid.AddBox(new Vector3(0.34f, 0.92f,  0.22f), new Vector3(0.44f, 1.88f, 0.34f), VoxelGrid.STONE, ArmorPalette, seed + 10);

            return grid.BuildMesh("BTS_HollowSoldier_Voxel");
        }

        private static Mesh BuildBuggedNpcMesh(float voxelSize, int seed)
        {
            // Aldeano Bugueado Voxel 3D con fragmentos de glitch cian flotando alrededor (GDD Sección 8 y 11)
            int gx = Mathf.CeilToInt(1.5f / voxelSize);
            int gy = Mathf.CeilToInt(2.1f / voxelSize);
            int gz = Mathf.CeilToInt(1.5f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            Color[] tunicCols =
            {
                new Color(0.22f, 0.28f, 0.32f),
                new Color(0.30f, 0.38f, 0.42f),
                new Color(0.38f, 0.46f, 0.50f)
            };
            Color[] skinCols = { new Color(0.76f, 0.64f, 0.54f), new Color(0.84f, 0.72f, 0.62f) };
            Color[] glitchCyan = { new Color(0.25f, 0.92f, 1.0f), new Color(0.65f, 0.98f, 1.0f) };

            grid.AddBox(new Vector3(-0.22f, 0.0f, -0.12f), new Vector3(-0.05f, 0.72f, 0.12f), VoxelGrid.BARK, WoodWeaponPalette, seed + 1);
            grid.AddBox(new Vector3( 0.05f, 0.0f, -0.12f), new Vector3( 0.22f, 0.72f, 0.12f), VoxelGrid.BARK, WoodWeaponPalette, seed + 2);
            grid.AddBox(new Vector3(-0.28f, 0.65f, -0.18f), new Vector3(0.28f, 1.40f, 0.18f), VoxelGrid.STONE, tunicCols, seed + 3);
            grid.AddBox(new Vector3(-0.42f, 0.80f, -0.12f), new Vector3(-0.28f, 1.36f, 0.12f), VoxelGrid.STONE, tunicCols, seed + 4);
            grid.AddBox(new Vector3( 0.28f, 0.80f, -0.12f), new Vector3( 0.42f, 1.36f, 0.12f), VoxelGrid.STONE, tunicCols, seed + 5);
            grid.AddBox(new Vector3(-0.18f, 1.40f, -0.18f), new Vector3(0.18f, 1.76f, 0.18f), VoxelGrid.STONE, skinCols, seed + 6);

            // Bloques de error diegético / glitch desprendiéndose del NPC
            grid.AddBox(new Vector3( 0.26f, 1.55f,  0.15f), new Vector3( 0.42f, 1.72f,  0.30f), VoxelGrid.GLOW, glitchCyan, seed + 7);
            grid.AddBox(new Vector3(-0.45f, 1.25f, -0.20f), new Vector3(-0.30f, 1.42f, -0.05f), VoxelGrid.GLOW, glitchCyan, seed + 8);
            grid.AddBox(new Vector3( 0.05f, 1.82f, -0.10f), new Vector3( 0.22f, 1.96f,  0.08f), VoxelGrid.GLOW, glitchCyan, seed + 9);

            return grid.BuildMesh("BTS_BuggedNPC_Voxel");
        }

        private static Mesh BuildBossCentinelaMesh(float voxelSize, int seed)
        {
            // Jefe I: El Centinela (Guerrero colosal blindado de 3.2m de alto - GDD Sección 11 y 13)
            int gx = Mathf.CeilToInt(2.8f / voxelSize);
            int gy = Mathf.CeilToInt(3.5f / voxelSize);
            int gz = Mathf.CeilToInt(2.6f / voxelSize);
            var grid = new VoxelGrid(gx, gy, gz, voxelSize, 0f);

            Color[] goldTrim = { new Color(0.78f, 0.62f, 0.24f), new Color(0.92f, 0.76f, 0.32f) };
            Color[] coreGlow = { new Color(0.28f, 0.90f, 1.00f), new Color(0.95f, 0.35f, 0.30f) };

            // Grebas pesadas
            grid.AddBox(new Vector3(-0.45f, 0.0f, -0.24f), new Vector3(-0.12f, 1.18f, 0.24f), VoxelGrid.STONE, ArmorPalette, seed + 1);
            grid.AddBox(new Vector3( 0.12f, 0.0f, -0.24f), new Vector3( 0.45f, 1.18f, 0.24f), VoxelGrid.STONE, ArmorPalette, seed + 2);

            // Coraza y Capa Real
            grid.AddBox(new Vector3(-0.58f, 1.12f, -0.32f), new Vector3(0.58f, 2.28f, 0.32f), VoxelGrid.STONE, ArmorPalette, seed + 3);
            grid.AddBox(new Vector3(-0.54f, 0.65f, -0.44f), new Vector3(0.54f, 2.22f, -0.28f), VoxelGrid.BARK, RustCloakPalette, seed + 4);

            // Núcleo rúnico luminoso en el pecho
            grid.AddBox(new Vector3(-0.18f, 1.58f, 0.26f), new Vector3(0.18f, 1.96f, 0.38f), VoxelGrid.GLOW, coreGlow, seed + 5);

            // Hombreras monumentales con ribetes dorados
            grid.AddBox(new Vector3(-0.96f, 1.82f, -0.34f), new Vector3(-0.52f, 2.42f, 0.34f), VoxelGrid.STONE, ArmorPalette, seed + 6);
            grid.AddBox(new Vector3( 0.52f, 1.82f, -0.34f), new Vector3( 0.96f, 2.42f, 0.34f), VoxelGrid.STONE, ArmorPalette, seed + 7);
            grid.AddBox(new Vector3(-0.98f, 2.35f, -0.25f), new Vector3(-0.55f, 2.52f, 0.25f), VoxelGrid.GLOW, goldTrim, seed + 8);
            grid.AddBox(new Vector3( 0.55f, 2.35f, -0.25f), new Vector3( 0.98f, 2.52f, 0.25f), VoxelGrid.GLOW, goldTrim, seed + 9);

            // Yelmo Cornudo de El Centinela
            grid.AddBox(new Vector3(-0.32f, 2.28f, -0.28f), new Vector3(0.32f, 2.88f, 0.28f), VoxelGrid.STONE, ArmorPalette, seed + 10);
            grid.AddBox(new Vector3(-0.22f, 2.52f,  0.24f), new Vector3(0.22f, 2.66f, 0.34f), VoxelGrid.GLOW, coreGlow, seed + 11);
            grid.AddBox(new Vector3(-0.48f, 2.72f, -0.08f), new Vector3(-0.28f, 3.22f, 0.12f), VoxelGrid.GLOW, goldTrim, seed + 12);
            grid.AddBox(new Vector3( 0.28f, 2.72f, -0.08f), new Vector3( 0.48f, 3.22f, 0.12f), VoxelGrid.GLOW, goldTrim, seed + 13);

            // Brazos y Mandoble Colosal
            grid.AddBox(new Vector3(-0.88f, 1.15f, -0.18f), new Vector3(-0.58f, 1.85f, 0.24f), VoxelGrid.STONE, ArmorPalette, seed + 14);
            grid.AddBox(new Vector3( 0.58f, 1.15f, -0.18f), new Vector3( 0.88f, 1.85f, 0.32f), VoxelGrid.STONE, ArmorPalette, seed + 15);
            // Mandoble en la mano derecha
            grid.AddBox(new Vector3( 0.62f, 0.45f,  0.32f), new Vector3( 0.84f, 3.15f, 0.56f), VoxelGrid.STONE, IronBladePalette, seed + 16);

            return grid.BuildMesh("BTS_BossCentinela_Voxel");
        }

        private static Mesh SaveCharacterMesh(Mesh mesh, string fileName)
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

        [MenuItem("Beyond the Sky/Configurar UI Cyber (Mockup)", priority = 2)]
        public static void ConfigureCyberUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            string uiDir = "Assets/_BeyondTheSky/Textures/UI";
            if (!Directory.Exists(uiDir)) Directory.CreateDirectory(uiDir);

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { uiDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    bool changed = false;
                    if (importer.textureType != TextureImporterType.GUI)
                    {
                        importer.textureType = TextureImporterType.GUI;
                        changed = true;
                    }
                    if (!importer.alphaIsTransparency)
                    {
                        importer.alphaIsTransparency = true;
                        changed = true;
                    }
                    if (importer.wrapMode != TextureWrapMode.Clamp)
                    {
                        importer.wrapMode = TextureWrapMode.Clamp;
                        changed = true;
                    }
                    if (importer.filterMode != FilterMode.Bilinear)
                    {
                        importer.filterMode = FilterMode.Bilinear;
                        changed = true;
                    }
                    if (importer.npotScale != TextureImporterNPOTScale.None)
                    {
                        importer.npotScale = TextureImporterNPOTScale.None;
                        changed = true;
                    }
                    if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        changed = true;
                    }
                    if (changed)
                    {
                        importer.SaveAndReimport();
                    }
                }
            }

            var playerObj = GameObject.Find("PlayerArmature");
            if (playerObj != null && playerObj.GetComponent<BeyondTheSkyHUD>() == null)
            {
                Undo.AddComponent<BeyondTheSkyHUD>(playerObj);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(playerObj.scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[BeyondTheSky] UI Cyber configurada e importada con éxito.");
        }
    }
}
