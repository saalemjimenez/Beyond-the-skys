using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondTheSky.EditorTools
{
    /// <summary>
    /// Constructor unificado de mallas Voxel 3D con Oclusión Ambiental (AO) por vértice,
    /// variación cromática pixel-art y mapeo UV 1:1 por cara hacia el DetailAtlas (4 tiles de 8x8).
    /// </summary>
    public class VoxelGrid
    {
        public const byte EMPTY = 0;
        public const byte LEAF  = 1; // Tile 0 (u: 0.0 - 0.5, v: 0.0 - 0.5)
        public const byte BARK  = 2; // Tile 1 (u: 0.5 - 1.0, v: 0.0 - 0.5)
        public const byte STONE = 3; // Tile 2 (u: 0.0 - 0.5, v: 0.5 - 1.0)
        public const byte GLOW  = 4; // Tile 3 (u: 0.5 - 1.0, v: 0.5 - 1.0)

        public readonly int SizeX;
        public readonly int SizeY;
        public readonly int SizeZ;
        public readonly float VoxelSize;
        public readonly Vector3 OriginOffset;

        private readonly byte[] _types;
        private readonly Color32[] _colors;

        public VoxelGrid(int sizeX, int sizeY, int sizeZ, float voxelSize, float pivotYOffset = 0f)
        {
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
            VoxelSize = voxelSize;
            OriginOffset = new Vector3(-sizeX * 0.5f * voxelSize, pivotYOffset, -sizeZ * 0.5f * voxelSize);

            int total = sizeX * sizeY * sizeZ;
            _types = new byte[total];
            _colors = new Color32[total];
        }

        private int Index(int x, int y, int z) => (y * SizeZ + z) * SizeX + x;

        public bool InBounds(int x, int y, int z) =>
            x >= 0 && x < SizeX && y >= 0 && y < SizeY && z >= 0 && z < SizeZ;

        public byte GetType(int x, int y, int z) =>
            InBounds(x, y, z) ? _types[Index(x, y, z)] : EMPTY;

        public void Set(int x, int y, int z, byte type, Color color, bool overwriteBarkOrStone = true)
        {
            if (!InBounds(x, y, z)) return;
            int idx = Index(x, y, z);
            if (!overwriteBarkOrStone && (_types[idx] == BARK || _types[idx] == STONE))
                return;
            _types[idx] = type;
            _colors[idx] = color;
        }

        public void Clear(int x, int y, int z)
        {
            if (!InBounds(x, y, z)) return;
            _types[Index(x, y, z)] = EMPTY;
        }

        public Vector3 GridToLocal(float gx, float gy, float gz) =>
            OriginOffset + new Vector3(gx * VoxelSize, gy * VoxelSize, gz * VoxelSize);

        public Vector3 LocalToGrid(Vector3 localPos) =>
            (localPos - OriginOffset) / VoxelSize;

        public static float Hash3(int x, int y, int z, int seed = 0)
        {
            int n = x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ (seed * 39916801);
            n = (n << 13) ^ n;
            return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647.0f;
        }

        /// <summary>
        /// Rasteriza una rama o tronco continuo con curva cuadrática Bézier en la grilla Voxel,
        /// garantizando 0 huecos entre segmentos y textura de corteza pixel-art en cada cara.
        /// </summary>
        public void AddCurvedBranch(
            Vector3 startLocal,
            Vector3 controlLocal,
            Vector3 endLocal,
            float startRadiusWorld,
            float endRadiusWorld,
            Color[] barkPalette,
            int seed = 0,
            bool addBarkRidges = true)
        {
            Vector3 p0 = LocalToGrid(startLocal);
            Vector3 p1 = LocalToGrid(controlLocal);
            Vector3 p2 = LocalToGrid(endLocal);

            float r0 = startRadiusWorld / VoxelSize;
            float r1 = endRadiusWorld / VoxelSize;

            float approxLen = Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2);
            int steps = Mathf.Max(12, Mathf.CeilToInt(approxLen * 2.5f));

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector3 center = u * u * p0 + 2f * u * t * p1 + t * t * p2;
                float radius = Mathf.Lerp(r0, r1, t);

                int minX = Mathf.FloorToInt(center.x - radius - 1f);
                int maxX = Mathf.CeilToInt(center.x + radius + 1f);
                int minY = Mathf.FloorToInt(center.y - radius - 1f);
                int maxY = Mathf.CeilToInt(center.y + radius + 1f);
                int minZ = Mathf.FloorToInt(center.z - radius - 1f);
                int maxZ = Mathf.CeilToInt(center.z + radius + 1f);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            if (!InBounds(x, y, z)) continue;
                            float dx = (x + 0.5f) - center.x;
                            float dy = (y + 0.5f) - center.y;
                            float dz = (z + 0.5f) - center.z;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);

                            float ridge = 0f;
                            if (addBarkRidges && radius > 1.1f)
                            {
                                float angle = Mathf.Atan2(dz, dx);
                                ridge = Mathf.Sin(angle * 6f + y * 0.35f + seed) * 0.22f;
                            }

                            if (dist <= radius + ridge)
                            {
                                float h = Hash3(x >> 1, y / 3, z >> 1, seed);
                                int palIdx = Mathf.Clamp(Mathf.FloorToInt(h * barkPalette.Length), 0, barkPalette.Length - 1);
                                // Si está cerca de la superficie superior de una rama, iluminar ligeramente
                                Color col = barkPalette[palIdx];
                                if (dy > radius * 0.35f && palIdx < barkPalette.Length - 1)
                                    col = Color.Lerp(col, barkPalette[barkPalette.Length - 1], 0.35f);
                                else if (dy < -radius * 0.35f)
                                    col = Color.Lerp(col, barkPalette[0], 0.45f);

                                Set(x, y, z, BARK, col, true);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Rasteriza un cúmulo orgánico 3D de follaje cerrado por debajo, con faldones escalonados
        /// en la base y gradiente de iluminación desde el interior/base hasta la corona.
        /// </summary>
        public void AddFoliageCluster(
            Vector3 centerLocal,
            Vector3 radiiWorld,
            Color[] leafTiers,
            int baseTier,
            int seed = 0,
            bool addHangingSkirt = true)
        {
            Vector3 c = LocalToGrid(centerLocal);
            Vector3 r = radiiWorld / VoxelSize;

            int minX = Mathf.FloorToInt(c.x - r.x - 2f);
            int maxX = Mathf.CeilToInt(c.x + r.x + 2f);
            int minY = Mathf.FloorToInt(c.y - r.y - 3f);
            int maxY = Mathf.CeilToInt(c.y + r.y + 2f);
            int minZ = Mathf.FloorToInt(c.z - r.z - 2f);
            int maxZ = Mathf.CeilToInt(c.z + r.z + 2f);

            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (!InBounds(x, y, z)) continue;

                        float nx = ((x + 0.5f) - c.x) / Mathf.Max(0.5f, r.x);
                        float ny = ((y + 0.5f) - c.y) / Mathf.Max(0.5f, r.y);
                        float nz = ((z + 0.5f) - c.z) / Mathf.Max(0.5f, r.z);

                        // En la mitad inferior permitimos que el cúmulo sea bien redondeado y tenga mechones colgantes
                        // para que el árbol se vea 100% cerrado y escalonado desde abajo.
                        float horizDist = Mathf.Sqrt(nx * nx + nz * nz);
                        float skirtBonus = 0f;
                        if (addHangingSkirt && ny < 0f)
                        {
                            float angle = Mathf.Atan2(nz, nx);
                            float lobeWave = 0.5f + 0.5f * Mathf.Sin(angle * 5f + seed * 1.7f);
                            skirtBonus = lobeWave * 0.24f * Mathf.Clamp01(horizDist * 1.25f);
                        }

                        float distSq = nx * nx + (ny / (1f + skirtBonus)) * (ny / (1f + skirtBonus)) + nz * nz;

                        // Ruido celular en bloques de 2x2x2 para silueta escalonada pixel-art
                        float blockNoise = Hash3(x >> 1, y >> 1, z >> 1, seed);
                        float fineNoise = Hash3(x, y, z, seed + 77);
                        float threshold = 1.0f + (blockNoise - 0.45f) * 0.34f + (fineNoise - 0.5f) * 0.10f;

                        if (distSq <= threshold)
                        {
                            // Selección de tono de hoja según altura local dentro del cúmulo + tier global
                            float localHeight01 = Mathf.Clamp01((ny + 0.85f) / 1.75f);
                            int tierShift = 0;
                            if (localHeight01 > 0.68f && fineNoise > 0.32f) tierShift = 1;
                            else if (localHeight01 < 0.28f && fineNoise < 0.72f) tierShift = -1;

                            int finalTier = Mathf.Clamp(baseTier + tierShift, 0, leafTiers.Length - 1);
                            Color col = leafTiers[finalTier];

                            // Variación sutil por bloque de 2x2 para que cada grupo de voxels resalte
                            float shade = 0.94f + blockNoise * 0.12f;
                            col.r = Mathf.Clamp01(col.r * shade);
                            col.g = Mathf.Clamp01(col.g * shade);
                            col.b = Mathf.Clamp01(col.b * shade);

                            // No sobreescribimos las ramas principales gruesas dentro del tronco, pero sí cubrimos las puntas
                            Set(x, y, z, LEAF, col, overwriteBarkOrStone: false);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Rasteriza una caja de voxels (para mampostería de ruinas, altares, escalones o espadas voxel).
        /// </summary>
        public void AddBox(
            Vector3 minLocal,
            Vector3 maxLocal,
            byte type,
            Color[] palette,
            int seed = 0,
            float bevelChance = 0f,
            bool overwrite = true)
        {
            Vector3 gMin = LocalToGrid(minLocal);
            Vector3 gMax = LocalToGrid(maxLocal);

            int x0 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(gMin.x, gMax.x)), 0, SizeX - 1);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(gMin.x, gMax.x)), 0, SizeX - 1);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(gMin.y, gMax.y)), 0, SizeY - 1);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(gMin.y, gMax.y)), 0, SizeY - 1);
            int z0 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(gMin.z, gMax.z)), 0, SizeZ - 1);
            int z1 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(gMin.z, gMax.z)), 0, SizeZ - 1);

            for (int y = y0; y <= y1; y++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        bool isEdge = (x == x0 || x == x1) && (z == z0 || z == z1)
                                   || (y == y1 && (x == x0 || x == x1 || z == z0 || z == z1));
                        if (isEdge && bevelChance > 0f && Hash3(x, y, z, seed + 19) < bevelChance)
                            continue;

                        float h = Hash3(x / 2, y / 2, z / 2, seed);
                        int idx = Mathf.Clamp(Mathf.FloorToInt(h * palette.Length), 0, palette.Length - 1);
                        Color col = palette[idx];
                        float micro = 0.95f + Hash3(x, y, z, seed + 3) * 0.10f;
                        col.r = Mathf.Clamp01(col.r * micro);
                        col.g = Mathf.Clamp01(col.g * micro);
                        col.b = Mathf.Clamp01(col.b * micro);

                        Set(x, y, z, type, col, overwrite);
                    }
                }
            }
        }

        /// <summary>
        /// Convierte la grilla 3D en un Mesh optimizado con caras ocultas eliminadas,
        /// UV 1:1 hacia el DetailAtlas y Oclusión Ambiental (AO) calculada por vértice en Color.a.
        /// </summary>
        public Mesh BuildMesh(string meshName)
        {
            var verts = new List<Vector3>(16384);
            var norms = new List<Vector3>(16384);
            var uvs   = new List<Vector2>(16384);
            var cols  = new List<Color32>(16384);
            var tris  = new List<int>(24576);

            for (int y = 0; y < SizeY; y++)
            {
                for (int z = 0; z < SizeZ; z++)
                {
                    for (int x = 0; x < SizeX; x++)
                    {
                        byte t = _types[Index(x, y, z)];
                        if (t == EMPTY) continue;

                        Color32 baseCol = _colors[Index(x, y, z)];
                        Rect uvRect = GetTileUVRect(t);

                        Vector3 p0 = OriginOffset + new Vector3(x * VoxelSize, y * VoxelSize, z * VoxelSize);
                        Vector3 p1 = p0 + new Vector3(VoxelSize, VoxelSize, VoxelSize);

                        // +Y (Arriba)
                        if (GetType(x, y + 1, z) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p0.x, p1.y, p0.z),
                                new Vector3(p0.x, p1.y, p1.z),
                                new Vector3(p1.x, p1.y, p1.z),
                                new Vector3(p1.x, p1.y, p0.z),
                                Vector3.up, uvRect, baseCol,
                                CalcVertexAO(x, y + 1, z, -1, 0, -1, true),
                                CalcVertexAO(x, y + 1, z, -1, 0,  1, true),
                                CalcVertexAO(x, y + 1, z,  1, 0,  1, true),
                                CalcVertexAO(x, y + 1, z,  1, 0, -1, true),
                                1.05f);
                        }
                        // -Y (Abajo - Crucial para cuando se mira el árbol desde abajo)
                        if (GetType(x, y - 1, z) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p0.x, p0.y, p1.z),
                                new Vector3(p0.x, p0.y, p0.z),
                                new Vector3(p1.x, p0.y, p0.z),
                                new Vector3(p1.x, p0.y, p1.z),
                                Vector3.down, uvRect, baseCol,
                                CalcVertexAO(x, y - 1, z, -1, 0,  1, false) * 0.85f,
                                CalcVertexAO(x, y - 1, z, -1, 0, -1, false) * 0.85f,
                                CalcVertexAO(x, y - 1, z,  1, 0, -1, false) * 0.85f,
                                CalcVertexAO(x, y - 1, z,  1, 0,  1, false) * 0.85f,
                                0.88f);
                        }
                        // +X (Derecha)
                        if (GetType(x + 1, y, z) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p1.x, p0.y, p0.z),
                                new Vector3(p1.x, p1.y, p0.z),
                                new Vector3(p1.x, p1.y, p1.z),
                                new Vector3(p1.x, p0.y, p1.z),
                                Vector3.right, uvRect, baseCol,
                                CalcVertexAO(x + 1, y, z, 0, -1, -1, false),
                                CalcVertexAO(x + 1, y, z, 0,  1, -1, false),
                                CalcVertexAO(x + 1, y, z, 0,  1,  1, false),
                                CalcVertexAO(x + 1, y, z, 0, -1,  1, false),
                                0.98f);
                        }
                        // -X (Izquierda)
                        if (GetType(x - 1, y, z) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p0.x, p0.y, p1.z),
                                new Vector3(p0.x, p1.y, p1.z),
                                new Vector3(p0.x, p1.y, p0.z),
                                new Vector3(p0.x, p0.y, p0.z),
                                Vector3.left, uvRect, baseCol,
                                CalcVertexAO(x - 1, y, z, 0, -1,  1, false),
                                CalcVertexAO(x - 1, y, z, 0,  1,  1, false),
                                CalcVertexAO(x - 1, y, z, 0,  1, -1, false),
                                CalcVertexAO(x - 1, y, z, 0, -1, -1, false),
                                0.95f);
                        }
                        // +Z (Frente)
                        if (GetType(x, y, z + 1) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p1.x, p0.y, p1.z),
                                new Vector3(p1.x, p1.y, p1.z),
                                new Vector3(p0.x, p1.y, p1.z),
                                new Vector3(p0.x, p0.y, p1.z),
                                Vector3.forward, uvRect, baseCol,
                                CalcVertexAO(x, y, z + 1,  1, -1, 0, false),
                                CalcVertexAO(x, y, z + 1,  1,  1, 0, false),
                                CalcVertexAO(x, y, z + 1, -1,  1, 0, false),
                                CalcVertexAO(x, y, z + 1, -1, -1, 0, false),
                                0.98f);
                        }
                        // -Z (Atrás)
                        if (GetType(x, y, z - 1) == EMPTY)
                        {
                            EmitFaceWithAO(verts, norms, uvs, cols, tris,
                                new Vector3(p0.x, p0.y, p0.z),
                                new Vector3(p0.x, p1.y, p0.z),
                                new Vector3(p1.x, p1.y, p0.z),
                                new Vector3(p1.x, p0.y, p0.z),
                                Vector3.back, uvRect, baseCol,
                                CalcVertexAO(x, y, z - 1, -1, -1, 0, false),
                                CalcVertexAO(x, y, z - 1, -1,  1, 0, false),
                                CalcVertexAO(x, y, z - 1,  1,  1, 0, false),
                                CalcVertexAO(x, y, z - 1,  1, -1, 0, false),
                                0.94f);
                        }
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            if (verts.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private float CalcVertexAO(int airX, int airY, int airZ, int dx, int dy, int dz, bool horizontalPlane)
        {
            int s1, s2, corner;
            if (dy == 0) // Cara +Y o -Y (plano XZ)
            {
                s1 = GetType(airX + dx, airY, airZ) != EMPTY ? 1 : 0;
                s2 = GetType(airX, airY, airZ + dz) != EMPTY ? 1 : 0;
                corner = (s1 == 1 && s2 == 1) ? 1 : (GetType(airX + dx, airY, airZ + dz) != EMPTY ? 1 : 0);
            }
            else if (dx == 0) // Cara +X o -X (plano YZ)
            {
                s1 = GetType(airX, airY + dy, airZ) != EMPTY ? 1 : 0;
                s2 = GetType(airX, airY, airZ + dz) != EMPTY ? 1 : 0;
                corner = (s1 == 1 && s2 == 1) ? 1 : (GetType(airX, airY + dy, airZ + dz) != EMPTY ? 1 : 0);
            }
            else // Cara +Z o -Z (plano XY)
            {
                s1 = GetType(airX + dx, airY, airZ) != EMPTY ? 1 : 0;
                s2 = GetType(airX, airY + dy, airZ) != EMPTY ? 1 : 0;
                corner = (s1 == 1 && s2 == 1) ? 1 : (GetType(airX + dx, airY + dy, airZ) != EMPTY ? 1 : 0);
            }

            int occ = s1 + s2 + corner; // 0..3
            switch (occ)
            {
                case 0: return 1.00f;
                case 1: return 0.78f;
                case 2: return 0.58f;
                default: return 0.42f;
            }
        }

        private static Rect GetTileUVRect(byte type)
        {
            // Margen interno de medio texel para Point Filter perfecto en el DetailAtlas de 16x16 (4 tiles de 8x8)
            const float pad = 0.02f;
            switch (type)
            {
                case LEAF:  return new Rect(0.00f + pad, 0.00f + pad, 0.50f - pad * 2f, 0.50f - pad * 2f);
                case BARK:  return new Rect(0.50f + pad, 0.00f + pad, 0.50f - pad * 2f, 0.50f - pad * 2f);
                case STONE: return new Rect(0.00f + pad, 0.50f + pad, 0.50f - pad * 2f, 0.50f - pad * 2f);
                default:    return new Rect(0.50f + pad, 0.50f + pad, 0.50f - pad * 2f, 0.50f - pad * 2f);
            }
        }

        private static void EmitFaceWithAO(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color32> cols, List<int> tris,
            Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
            Vector3 normal, Rect uvRect, Color32 baseCol,
            float ao0, float ao1, float ao2, float ao3,
            float faceBrightness)
        {
            int idx = verts.Count;
            verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
            norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);

            uvs.Add(new Vector2(uvRect.xMin, uvRect.yMin));
            uvs.Add(new Vector2(uvRect.xMin, uvRect.yMax));
            uvs.Add(new Vector2(uvRect.xMax, uvRect.yMax));
            uvs.Add(new Vector2(uvRect.xMax, uvRect.yMin));

            byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.r * faceBrightness), 0, 255);
            byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.g * faceBrightness), 0, 255);
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.b * faceBrightness), 0, 255);

            cols.Add(new Color32(r, g, b, (byte)Mathf.Clamp(Mathf.RoundToInt(ao0 * 255f), 0, 255)));
            cols.Add(new Color32(r, g, b, (byte)Mathf.Clamp(Mathf.RoundToInt(ao1 * 255f), 0, 255)));
            cols.Add(new Color32(r, g, b, (byte)Mathf.Clamp(Mathf.RoundToInt(ao2 * 255f), 0, 255)));
            cols.Add(new Color32(r, g, b, (byte)Mathf.Clamp(Mathf.RoundToInt(ao3 * 255f), 0, 255)));

            // Elegir la diagonal que evita artefactos de interpolación de AO en las esquinas
            if (ao0 + ao2 > ao1 + ao3)
            {
                tris.Add(idx + 0); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 3);
            }
            else
            {
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                tris.Add(idx + 1); tris.Add(idx + 3); tris.Add(idx + 0);
            }
        }

        // ======================== MATERIAL & DETAIL ATLAS COMPARTIDO ========================

        public static Material GetOrCreateVoxelLitMaterial()
        {
            const string texDir = "Assets/_BeyondTheSky/Textures/PixelTerrain";
            const string matDir = "Assets/_BeyondTheSky/Materials";

            if (!AssetDatabase.IsValidFolder(texDir))
                Directory.CreateDirectory(texDir);
            if (!AssetDatabase.IsValidFolder(matDir))
                Directory.CreateDirectory(matDir);

            string atlasPath = texDir + "/BTS_VoxelDetail_Atlas16.png";
            Texture2D detailTex = BuildDetailAtlas16();
            File.WriteAllBytes(atlasPath, detailTex.EncodeToPNG());
            Object.DestroyImmediate(detailTex);
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);

            var ti = AssetImporter.GetAtPath(atlasPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }

            var loadedAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
            Shader shader = Shader.Find("BeyondTheSky/VoxelLit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");

            string matPath = matDir + "/M_VoxelTree_Atlas.mat";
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

            mat.SetTexture("_DetailAtlas", loadedAtlas);
            mat.SetFloat("_DetailStrength", 0.42f);
            mat.SetColor("_Tint", Color.white);
            mat.SetFloat("_WrapLighting", 0.30f);
            mat.SetFloat("_AmbientStrength", 1.12f);
            mat.SetColor("_ShadowTint", new Color(0.58f, 0.66f, 0.85f, 1f));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D BuildDetailAtlas16()
        {
            // 16x16 texture dividida en 4 tiles de 8x8:
            // Tile (0,0) [0..7, 0..7]  = LEAF: patrón de hojitas pixeladas en clusters 2x2
            // Tile (1,0) [8..15, 0..7] = BARK: vetas verticales de corteza nudosa
            // Tile (0,1) [0..7, 8..15] = STONE: cincelado de piedra y borde biselado
            // Tile (1,1) [8..15, 8..15]= GLOW/ACCENT: faceta limpia brillante
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int lx = x % 8;
                    int ly = y % 8;
                    float v = 0.5f;

                    if (x < 8 && y < 8)
                    {
                        // LEAF tile: borde sutil + clusters de hojas de 2x2
                        float h = Hash3(lx / 2, ly / 2, 11);
                        bool leafHighlight = ((lx + ly) % 3 == 0);
                        v = 0.44f + h * 0.14f + (leafHighlight ? 0.04f : -0.03f);
                        if (lx == 0 || ly == 0) v -= 0.06f;
                        if (lx == 7 || ly == 7) v += 0.04f;
                    }
                    else if (x >= 8 && y < 8)
                    {
                        // BARK tile: estrías verticales de corteza
                        float colGrain = Hash3(lx, ly / 3, 23);
                        bool fissure = (lx == 2 || lx == 5) && (ly != 3);
                        v = fissure ? 0.36f : (0.48f + colGrain * 0.14f);
                        if (ly == 0) v -= 0.05f;
                    }
                    else if (x < 8 && y >= 8)
                    {
                        // STONE tile: bloque de piedra biselado
                        bool border = (lx == 0 || ly == 0 || lx == 7 || ly == 7);
                        float ch = Hash3(lx / 2, ly / 2, 37);
                        v = border ? 0.40f : (0.47f + ch * 0.12f);
                        if (ly == 7 && lx > 0 && lx < 7) v = 0.58f;
                    }
                    else
                    {
                        // GLOW / FLOWER tile
                        v = 0.52f + Hash3(lx, ly, 51) * 0.08f;
                    }

                    v = Mathf.Clamp01(v);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
