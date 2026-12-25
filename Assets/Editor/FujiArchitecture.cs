using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Volumetric architecture for the explorable scene. All authored vertices use world space.
public static class FujiArchitecture
{
    private sealed class Batch
    {
        public readonly string name;
        public readonly Material material;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> indices = new List<int>();
        public Batch(string n, Material m) { name = n; material = m; }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 tile, bool flip = false)
        {
            QuadUV(a,b,c,d,Vector2.zero,new Vector2(tile.x,0),tile,new Vector2(0,tile.y),flip);
        }

        public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, bool flip = false)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(ta); uv.Add(tb); uv.Add(tc); uv.Add(td);
            if (flip)
            {
                indices.Add(n); indices.Add(n + 2); indices.Add(n + 1);
                indices.Add(n); indices.Add(n + 3); indices.Add(n + 2);
            }
            else
            {
                indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
                indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
            }
        }

        public void Box(Vector3 center, Vector3 size)
        {
            Vector3 h = size * .5f;
            Vector3 a = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 b = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 c = center + new Vector3(h.x, h.y, -h.z);
            Vector3 d = center + new Vector3(-h.x, h.y, -h.z);
            Vector3 e = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 f = center + new Vector3(h.x, -h.y, h.z);
            Vector3 g = center + new Vector3(h.x, h.y, h.z);
            Vector3 k = center + new Vector3(-h.x, h.y, h.z);
            Quad(b, a, d, c, new Vector2(size.x * .7f, size.y * .7f));
            Quad(e, f, g, k, new Vector2(size.x * .7f, size.y * .7f));
            Quad(a, e, k, d, new Vector2(size.z * .7f, size.y * .7f));
            Quad(f, b, c, g, new Vector2(size.z * .7f, size.y * .7f));
            Quad(d, k, g, c, new Vector2(size.x * .7f, size.z * .7f));
            Quad(a, b, f, e, new Vector2(size.x * .7f, size.z * .7f));
        }

        public void Cylinder(Vector3 a, Vector3 b, float radiusA, float radiusB, int sides = 8)
        {
            Vector3 direction = (b - a).normalized;
            if (direction.sqrMagnitude < .1f) return;
            Vector3 u = Vector3.Cross(direction, Mathf.Abs(direction.y) > .95f ? Vector3.right : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(direction, u).normalized;
            float length = Vector3.Distance(a, b);
            for (int i = 0; i < sides; i++)
            {
                float r0 = i * Mathf.PI * 2 / sides, r1 = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 s0 = u * Mathf.Cos(r0) + v * Mathf.Sin(r0);
                Vector3 s1 = u * Mathf.Cos(r1) + v * Mathf.Sin(r1);
                Quad(a + s0 * radiusA, a + s1 * radiusA, b + s1 * radiusB, b + s0 * radiusB,
                    new Vector2(Mathf.PI * 2 * radiusA / sides, length));
                // Closed ends, so the object remains solid from any exploration camera.
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(a + s1 * radiusA); vertices.Add(a + s0 * radiusA);
                vertices.Add(b); vertices.Add(b + s0 * radiusB); vertices.Add(b + s1 * radiusB);
                for (int j = 0; j < 6; j++) uv.Add(Vector2.zero);
                indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
                indices.Add(n + 3); indices.Add(n + 4); indices.Add(n + 5);
            }
        }

        public GameObject Finish(Transform parent, bool collision = false)
        {
            if (vertices.Count == 0) return null;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            return FujiRealism.MeshGO(name, FujiRealism.SaveMesh(mesh, name), material, parent, collision);
        }
    }

    private static Material cedar, vermilion, plaster, tile, tileRidge, stone, bronze, paper;
    private static System.Random random;
    private static float Rand(float a, float b) { return a + (float)random.NextDouble() * (b - a); }

    public static void Build(Transform root)
    {
        random = new System.Random(63321);
        Materials();
        var architecture = new GameObject("Architecture - Pagoda, Village, Garden and Bridge").transform;
        architecture.SetParent(root);
        Pagoda(architecture);
        Village(architecture);
        LakeGarden(architecture);
        Bridge(architecture);
    }

    private static Material Textured(string name, Color color, float smooth, int kind)
    {
        var m = FujiRealism.Material(name, Color.white, smooth);
        const int n = 512;
        var texture = new Texture2D(n, n, TextureFormat.RGB24, true, false);
        texture.name = name + " Albedo";
        var pixels = new Color[n * n];
        var height = new float[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = x / (float)n, v = y / (float)n;
            float fine = Mathf.PerlinNoise(u * 94f + 17f, v * 76f + 7f);
            float broad = Mathf.PerlinNoise(u * 7f + 3f, v * 9f + 31f);
            float amount = .82f + broad * .23f + fine * .11f;
            if (kind == 3) amount = .95f + broad * .055f + fine * .018f;
            if (kind == 0)
            {
                float grain = Mathf.Sin(u * 530f + Mathf.Sin(v * 13f) * 4f + broad * 13f);
                amount *= .86f + grain * .08f;
                if (Mathf.Repeat(u * 4f, 1f) < .014f) amount *= .48f;
            }
            if (kind == 1)
            {
                float tileX = Mathf.Repeat(u * 8f, 1f), tileY = Mathf.Repeat(v * 8f, 1f);
                amount *= .72f + .28f * Mathf.Sin(tileX * Mathf.PI);
                if (tileX < .03f || tileY < .055f) amount *= .55f;
                if (tileY > .91f) amount *= 1.22f;
            }
            if (kind == 2)
            {
                int row = Mathf.FloorToInt(v * 4f);
                float blockX = Mathf.Repeat(u * 3f + (row % 2) * .5f, 1f);
                float blockY = Mathf.Repeat(v * 4f, 1f);
                if (blockX < .025f || blockY < .035f) amount *= .47f;
                amount *= .85f + Mathf.PerlinNoise(u * 36f, v * 36f) * .3f;
            }
            pixels[y * n + x] = new Color(color.r * amount, color.g * amount, color.b * amount, 1f);
            height[y * n + x] = amount;
        }
        texture.SetPixels(pixels); texture.Apply(true, false);
        m.mainTexture = FujiRealism.SaveTexture(texture, name + "_albedo");
        m.mainTexture.wrapMode = TextureWrapMode.Repeat;
        m.mainTexture.anisoLevel = 8;
        var normals = new Texture2D(n, n, TextureFormat.RGB24, true, true);
        var normalPixels = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = height[y * n + (x + 1) % n] - height[y * n + (x + n - 1) % n];
            float dy = height[((y + 1) % n) * n + x] - height[((y + n - 1) % n) * n + x];
            Vector3 normal = new Vector3(-dx * 2.5f, -dy * 2.5f, 1f).normalized;
            normalPixels[y * n + x] = new Color(normal.x * .5f + .5f, normal.y * .5f + .5f, normal.z * .5f + .5f);
        }
        normals.SetPixels(normalPixels); normals.Apply(true, false);
        var normalMap = FujiRealism.SaveTexture(normals, name + "_normal");
        string normalPath = AssetDatabase.GetAssetPath(normalMap);
        var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.SaveAndReimport();
            normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        }
        m.SetTexture("_BumpMap", normalMap);
        m.SetFloat("_BumpScale", kind == 1 ? .7f : kind == 3 ? .045f : .32f);
        m.EnableKeyword("_NORMALMAP");
        m.enableInstancing = true;
        return m;
    }

    private static void Materials()
    {
        cedar = Textured("Architecture_WeatheredCedar", new Color(.30f, .205f, .13f), .16f, 0);
        vermilion = Textured("Architecture_VermilionLacquer", new Color(.56f, .075f, .037f), .3f, 0);
        plaster = Textured("Architecture_LimePlaster", new Color(.87f, .844f, .779f), .06f, 3);
        tile = Textured("Architecture_KawaraRoofTiles", new Color(.135f, .165f, .18f), .3f, 1);
        tileRidge = Textured("Architecture_TileRidges", new Color(.20f, .23f, .24f), .3f, 3);
        stone = Textured("Architecture_GraniteMasonry", new Color(.43f, .445f, .41f), .08f, 2);
        bronze = FujiRealism.Material("Architecture_OldBronze", new Color(.16f, .15f, .095f), .36f);
        bronze.SetFloat("_Metallic", .65f);
        paper = FujiRealism.Material("Architecture_ShojiPaper", new Color(.74f, .705f, .59f), .08f);
    }

    private static Vector3 RoofPoint(Vector3 center, float half, float rise, int face, float t, float s)
    {
        float x, z;
        switch (face)
        {
            case 0: x = s * half * t; z = -half * t; break;
            case 1: x = half * t; z = s * half * t; break;
            case 2: x = -s * half * t; z = half * t; break;
            default: x = -half * t; z = -s * half * t; break;
        }
        // The eave turns upward gently; the corners rise further, with a broad curved tile slope.
        float y = rise * Mathf.Pow(1f - t, 1.3f) + .68f * Mathf.Pow(t, 9f) + .6f * Mathf.Pow(Mathf.Abs(s), 6f) * Mathf.Pow(t, 6f);
        return center + new Vector3(x, y, z);
    }

    private static void HipRoof(Batch roofs, Batch underside, Batch ribs, Batch rafters, Vector3 center, float width, float rise)
    {
        float half = width * .5f;
        const int radial = 20, across = 32;
        for (int face = 0; face < 4; face++)
        {
            for (int i = 0; i < radial; i++)
            for (int j = 0; j < across; j++)
            {
                float t0 = Mathf.Lerp(.025f, 1f, i / (float)radial), t1 = Mathf.Lerp(.025f, 1f, (i + 1f) / radial);
                float s0 = -1f + 2f * j / across, s1 = -1f + 2f * (j + 1f) / across;
                Vector3 a = RoofPoint(center, half, rise, face, t0, s0);
                Vector3 b = RoofPoint(center, half, rise, face, t0, s1);
                Vector3 c = RoofPoint(center, half, rise, face, t1, s1);
                Vector3 d = RoofPoint(center, half, rise, face, t1, s0);
                bool flip = Vector3.Cross(b - a, c - a).y < 0;
                roofs.QuadUV(a, b, c, d,
                    new Vector2((s0+1f)*half*.5f,t0*half*.5f),new Vector2((s1+1f)*half*.5f,t0*half*.5f),
                    new Vector2((s1+1f)*half*.5f,t1*half*.5f),new Vector2((s0+1f)*half*.5f,t1*half*.5f),flip);
                if (i > radial - 5)
                    underside.Quad(a - Vector3.up * .19f, b - Vector3.up * .19f, c - Vector3.up * .19f, d - Vector3.up * .19f,
                        new Vector2(.6f, .7f), !flip);
            }
            // Actual raised tile runs catch sunlight and make the roof readable without a flat texture illusion.
            int runs = Mathf.CeilToInt(width / .7f);
            for (int j = 0; j <= runs; j++)
            {
                float s = Mathf.Lerp(-1f, 1f, j / (float)runs);
                for (int i = 5; i < 18; i++)
                {
                    float t0 = i / 18f, t1 = (i + 1f) / 18f;
                    ribs.Cylinder(RoofPoint(center, half, rise, face, t0, s) + Vector3.up * .04f,
                        RoofPoint(center, half, rise, face, t1, s) + Vector3.up * .04f, .066f, .066f, 6);
                }
            }
            for (int j = 0; j <= 20; j++)
            {
                float s = Mathf.Lerp(-.97f, .97f, j / 20f);
                rafters.Cylinder(RoofPoint(center, half, rise, face, .72f, s) - Vector3.up * .3f,
                    RoofPoint(center, half, rise, face, 1.025f, s) - Vector3.up * .3f, .105f, .105f, 6);
            }
            for (int i = 0; i < 14; i++)
            {
                float s0 = -1f + 2f * i / 14f, s1 = -1f + 2f * (i + 1f) / 14f;
                ribs.Cylinder(RoofPoint(center, half, rise, face, 1f, s0), RoofPoint(center, half, rise, face, 1f, s1), .13f, .13f, 7);
            }
            for (int i = 1; i < 18; i++)
                ribs.Cylinder(RoofPoint(center, half, rise, face, i / 18f, 1), RoofPoint(center, half, rise, face, (i + 1f) / 18f, 1), .14f, .14f, 8);
        }
    }

    private static void Pagoda(Transform parent)
    {
        Vector3 site = new Vector3(205f, FujiRealism.Ground(205f, 88f), 88f);
        var structure = new Batch("Pagoda_VermilionJoinery", vermilion);
        var walls = new Batch("Pagoda_LimePlasterPanels", plaster);
        var roof = new Batch("Pagoda_FiveCurvedTileRoofs", tile);
        var underside = new Batch("Pagoda_TimberRoofUndersides", cedar);
        var roofDetail = new Batch("Pagoda_RaisedTileCourses", tileRidge);
        var masonry = new Batch("Pagoda_StonePlinthAndStairway", stone);
        var trim = new Batch("Pagoda_BronzeFinialAndBells", bronze);
        masonry.Box(site + new Vector3(0, .65f, 0), new Vector3(29f, 1.3f, 29f));
        masonry.Box(site + new Vector3(0, 1.45f, 0), new Vector3(25f, .6f, 25f));
        masonry.Box(site + new Vector3(0, 1.88f, 0), new Vector3(23f, .3f, 23f));

        for (int floor = 0; floor < 5; floor++)
        {
            float w = 20f - floor * 2.5f;
            float half = w * .5f;
            float y = site.y + 2.1f + floor * 8.5f;
            Vector3 center = new Vector3(site.x, y, site.z);
            walls.Box(center + Vector3.up * 2.6f, new Vector3(w - 3.4f, 5.2f, w - 3.4f));
            structure.Box(center + Vector3.up * .17f, new Vector3(w + .9f, .34f, w + .9f));
            structure.Box(center + Vector3.up * 5.4f, new Vector3(w + .5f, .55f, w + .5f));
            // Four sides each get a real timber bay rhythm, balcony and fine railing.
            for (int side = 0; side < 4; side++)
            {
                Vector3 tangent = side % 2 == 0 ? Vector3.right : Vector3.forward;
                Vector3 normal = side == 0 ? Vector3.back : side == 1 ? Vector3.right : side == 2 ? Vector3.forward : Vector3.left;
                for (int bay = -2; bay <= 2; bay++)
                {
                    Vector3 p = center + normal * (half - .85f) + tangent * (bay * (w - 2f) * .25f);
                    structure.Cylinder(p, p + Vector3.up * 5.4f, .24f, .22f, 10);
                    structure.Box(p + Vector3.up * 4.9f, new Vector3(.7f, .5f, .7f));
                    // Layered bracket sets below each beam.
                    structure.Box(p + Vector3.up * 5.65f, new Vector3(.9f, .35f, .9f));
                    structure.Box(p + Vector3.up * 6.02f, new Vector3(1.45f, .32f, 1.45f));
                }
                for (int rail = 0; rail < 2; rail++)
                {
                    Vector3 a = center + normal * (half + .1f) - tangent * half + Vector3.up * (.65f + rail * .73f);
                    Vector3 b = center + normal * (half + .1f) + tangent * half + Vector3.up * (.65f + rail * .73f);
                    structure.Cylinder(a, b, .10f + rail * .035f, .10f + rail * .035f, 8);
                }
                int balusters = Mathf.CeilToInt(w / 1.65f);
                for (int b = 0; b <= balusters; b++)
                {
                    Vector3 p = center + normal * (half + .1f) + tangent * Mathf.Lerp(-half, half, b / (float)balusters);
                    structure.Box(p + Vector3.up * .8f, new Vector3(.20f, 1.6f, .20f));
                    structure.Box(p + Vector3.up * 1.62f, new Vector3(.35f, .10f, .35f));
                }
                // Decorative shutter panel between middle pillars.
                for (int slat = -4; slat <= 4; slat++)
                {
                    Vector3 p = center + normal * (half - 1.57f) + tangent * slat * .27f + Vector3.up * 2.7f;
                    structure.Box(p, side % 2 == 0 ? new Vector3(.075f, 2.6f, .14f) : new Vector3(.14f, 2.6f, .075f));
                }
            }
            HipRoof(roof, underside, roofDetail, structure, new Vector3(site.x, y + 6.15f, site.z), w + 7f, 4.2f - floor * .28f);
            // Small bronze bells hanging under each corner eave.
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            {
                Vector3 p = new Vector3(site.x + sx * (half + 2.7f), y + 6.3f, site.z + sz * (half + 2.7f));
                trim.Cylinder(p, p - Vector3.up * .75f, .025f, .025f, 6);
                trim.Cylinder(p - Vector3.up * .75f, p - Vector3.up * 1.05f, .10f, .19f, 8);
            }
        }
        float finialY = site.y + 2.1f + 4 * 8.5f + 9.7f;
        Vector3 axis = new Vector3(site.x, finialY, site.z);
        trim.Cylinder(axis, axis + Vector3.up * 9.2f, .19f, .07f, 12);
        for (int i = 0; i < 9; i++)
        {
            float h = .7f + i * .76f, radius = 1.03f - i * .055f;
            trim.Cylinder(axis + Vector3.up * h, axis + Vector3.up * (h + .16f), radius, radius * .95f, 20);
        }
        trim.Cylinder(axis + Vector3.up * 8f, axis + Vector3.up * 8.45f, .42f, .04f, 12);

        // A continuous sloped stair flight, with small rises suitable for the first-person controller.
        float lowerZ = 28f, upperZ = 72f;
        int stepCount = 70;
        float bottomY = FujiRealism.Ground(205f, lowerZ), topY = site.y + 1.9f;
        for (int i = 0; i < stepCount; i++)
        {
            float t = (i + .5f) / stepCount;
            float z = Mathf.Lerp(lowerZ, upperZ, t);
            float y = Mathf.Lerp(bottomY, topY, t);
            float thickness = Mathf.Max(.35f, y - FujiRealism.Ground(205f, z) + .7f);
            masonry.Box(new Vector3(205f, y - thickness * .5f, z), new Vector3(7f, thickness, (upperZ - lowerZ) / stepCount + .05f));
        }
        for (int i = 0; i <= 14; i++)
        {
            float t = i / 14f;
            float z = Mathf.Lerp(lowerZ, upperZ, t), y = Mathf.Lerp(bottomY, topY, t);
            foreach (int side in new[] { -1, 1 })
            {
                masonry.Box(new Vector3(205f + side * 4.1f, y + .55f, z), new Vector3(.7f, 1.1f, .7f));
                if (i < 14)
                {
                    float z2 = Mathf.Lerp(lowerZ, upperZ, (i + 1f) / 14f), y2 = Mathf.Lerp(bottomY, topY, (i + 1f) / 14f);
                    masonry.Cylinder(new Vector3(205f + side * 4.1f, y + 1.05f, z), new Vector3(205f + side * 4.1f, y2 + 1.05f, z2), .15f, .15f, 8);
                }
            }
        }
        structure.Finish(parent, true); walls.Finish(parent, true); masonry.Finish(parent, true);
        roof.Finish(parent); underside.Finish(parent); roofDetail.Finish(parent); trim.Finish(parent);
    }

    private static void GableRoof(Batch roofs, Batch tileLines, Vector3 c, float width, float depth)
    {
        float h = 3.8f, halfW = width * .5f, halfD = depth * .5f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 a = c + new Vector3(0, h, -halfD), b = c + new Vector3(0, h, halfD);
            Vector3 d = c + new Vector3(side * halfW, .35f, -halfD), e = c + new Vector3(side * halfW, .35f, halfD);
            bool flip = Vector3.Cross(b - a, e - a).y < 0;
            roofs.Quad(a, b, e, d, new Vector2(depth * .4f, width * .25f), flip);
            roofs.Quad(a - Vector3.up * .18f, b - Vector3.up * .18f, e - Vector3.up * .18f, d - Vector3.up * .18f, new Vector2(1, 1), !flip);
            int rows = Mathf.CeilToInt(depth / .65f);
            for (int i = 0; i <= rows; i++)
            {
                float z = Mathf.Lerp(-halfD, halfD, i / (float)rows);
                tileLines.Cylinder(c + new Vector3(0, h + .04f, z), c + new Vector3(side * halfW, .39f, z), .065f, .065f, 6);
            }
        }
        tileLines.Cylinder(c + new Vector3(0, h + .17f, -halfD - .3f), c + new Vector3(0, h + .17f, halfD + .3f), .23f, .23f, 10);
    }

    private static void Village(Transform parent)
    {
        var wood = new Batch("Village_WeatheredCedarFrames", cedar);
        var white = new Batch("Village_PlasterWalls", plaster);
        var roofs = new Batch("Village_SlopedKawaraRoofs", tile);
        var tileLines = new Batch("Village_TileAndRidgeDetails", tileRidge);
        var stones = new Batch("Village_FoundationsAndSteps", stone);
        var screens = new Batch("Village_ShojiPanels", paper);
        var hardware = new Batch("Village_RainChainsAndDoorHardware", bronze);
        var ceramic = new Batch("Village_WeatheredCeramicPots", Textured("Architecture_WeatheredPottery",new Color(.36f,.21f,.12f),.12f,3));
        Vector2[] sites = { new Vector2(-192,-238),new Vector2(-146,-251),new Vector2(-103,-224),new Vector2(-196,-194),new Vector2(-145,-197),new Vector2(-103,-177),new Vector2(-207,-147) };
        for (int house = 0; house < sites.Length; house++)
        {
            float x = sites[house].x, z = sites[house].y;
            float w = Rand(15f, 21f), d = Rand(12f, 17f), y = FujiRealism.Ground(x,z);
            Vector3 c = new Vector3(x,y,z);
            stones.Box(c + Vector3.up * -.15f, new Vector3(w + .9f, 2.3f, d + .9f));
            white.Box(c + Vector3.up * 3.5f, new Vector3(w, 6f, d));
            wood.Box(c + Vector3.up * 1.35f, new Vector3(w + .15f, 1.7f, d + .15f));
            foreach (int sx in new[] { -1,1 }) foreach (int sz in new[] { -1,1 })
                wood.Box(c + new Vector3(sx * w * .5f,3.6f,sz * d * .5f),new Vector3(.33f,6.2f,.33f));
            wood.Box(c + Vector3.up * 6.35f,new Vector3(w + .6f,.4f,d + .6f));
            // Side elevations carry timber framing and recessed shutter bays as well as the front.
            foreach (int side in new[] {-1,1})
            {
                float sideX=x+side*(w*.5f+.13f);
                for(int column=-1;column<=1;column++)
                {
                    float sideZ=z+column*d*.3f;
                    wood.Box(new Vector3(sideX,y+3.7f,sideZ),new Vector3(.22f,5.1f,.23f));
                    if(column!=0)continue;
                    screens.Box(new Vector3(sideX,y+3.8f,sideZ),new Vector3(.15f,2.6f,d*.36f));
                    for(int slat=-5;slat<=5;slat++)
                        wood.Box(new Vector3(sideX+side*.14f,y+3.8f,sideZ+slat*d*.031f),new Vector3(.07f,2.75f,.075f));
                    foreach(float h in new[]{2.42f,3.1f,4.5f,5.18f})
                        wood.Box(new Vector3(sideX+side*.14f,y+h,sideZ),new Vector3(.09f,.1f,d*.38f));
                }
                wood.Box(new Vector3(sideX,y+2.08f,z),new Vector3(.22f,.22f,d+.3f));
                wood.Box(new Vector3(sideX,y+5.8f,z),new Vector3(.22f,.20f,d+.3f));
                // Hanging rain chain from the eave to a small drain stone.
                Vector3 chainTop=new Vector3(sideX+side*.7f,y+5.6f,z+d*.5f+1.45f);
                hardware.Cylinder(chainTop-Vector3.up*4.7f,chainTop,.018f,.018f,6);
                for(int link=0;link<12;link++)
                {
                    Vector3 cup=chainTop-Vector3.up*(link*.36f);
                    hardware.Cylinder(cup-Vector3.up*.1f,cup+Vector3.up*.1f,.065f,.13f,8);
                }
                stones.Cylinder(new Vector3(chainTop.x,y+.12f,chainTop.z),new Vector3(chainTop.x,y+.35f,chainTop.z),.55f,.5f,12);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float frontZ = z + side * (d * .5f + .12f);
                for (int column = -1; column <= 1; column++)
                {
                    Vector3 panel = new Vector3(x + column * w * .28f,y + 3.7f,frontZ);
                    screens.Box(panel,new Vector3(w * .225f,3.2f,.15f));
                    for (int slat = -3; slat <= 3; slat++)
                        wood.Box(panel + new Vector3(slat * w * .029f,0,side * .13f),new Vector3(.06f,3.2f,.065f));
                    for (int cross = -2; cross <= 2; cross++)
                        wood.Box(panel + new Vector3(0,cross * .62f,side * .13f),new Vector3(w * .225f,.06f,.065f));
                    wood.Box(panel + new Vector3(w * .126f,0,0),new Vector3(.19f,4f,.24f));
                }
            }
            // Narrow veranda and a real porch roof on the lake-facing side.
            wood.Box(c + new Vector3(0,1f,d * .5f + 1f),new Vector3(w + 1.8f,.3f,3.1f));
            for (int p = -1; p <= 1; p += 2)
                wood.Box(c + new Vector3(p * (w * .5f + .2f),2.7f,d * .5f + 2.1f),new Vector3(.23f,3.5f,.23f));
            Vector3 porchA=c+new Vector3(-w*.53f,4.9f,d*.5f-.08f),porchB=c+new Vector3(w*.53f,4.9f,d*.5f-.08f);
            Vector3 porchC=c+new Vector3(w*.53f,4.15f,d*.5f+3.4f),porchD=c+new Vector3(-w*.53f,4.15f,d*.5f+3.4f);
            roofs.Quad(porchA,porchB,porchC,porchD,new Vector2(w*.35f,1.5f),true);
            roofs.Quad(porchA-Vector3.up*.14f,porchB-Vector3.up*.14f,porchC-Vector3.up*.14f,porchD-Vector3.up*.14f,new Vector2(w*.35f,1.5f));
            for(int r=0;r<=Mathf.CeilToInt(w/.7f);r++)
            {
                float px=Mathf.Lerp(-w*.53f,w*.53f,r/(float)Mathf.CeilToInt(w/.7f));
                tileLines.Cylinder(c+new Vector3(px,4.96f,d*.5f-.08f),c+new Vector3(px,4.21f,d*.5f+3.4f),.055f,.055f,6);
            }
            for (int i = 0; i < 3; i++)
                stones.Box(c + new Vector3(0,.18f + i * .28f,d * .5f + 3.1f - i * .6f),new Vector3(4f,.36f + i * .56f,1.8f));
            GableRoof(roofs,tileLines,c + Vector3.up * 6.45f,w + 3.7f,d + 3.5f);
            // Uneven stepping stones and a low timber garden boundary make the houses inhabit a site.
            for(int p=0;p<10;p++)
            {
                float px=x+Mathf.Sin(p*.8f+house)*.43f,pz=z+d*.5f+4.8f+p*1.48f;
                float ground=FujiRealism.Ground(px,pz);
                stones.Cylinder(new Vector3(px,ground+.03f,pz),new Vector3(px,ground+.17f,pz),Rand(.61f,.84f),Rand(.64f,.87f),7);
            }
            float fenceZ=z-d*.5f-4f;
            for(int p=0;p<=8;p++)
            {
                float px=x-w*.6f+p*w*1.2f/8f,ground=FujiRealism.Ground(px,fenceZ);
                wood.Cylinder(new Vector3(px,ground,fenceZ),new Vector3(px,ground+1.25f,fenceZ),.075f,.06f,6);
                if(p<8)
                {
                    float nx=px+w*1.2f/8f,ng=FujiRealism.Ground(nx,fenceZ);
                    for(int rail=0;rail<2;rail++)
                        wood.Cylinder(new Vector3(px,ground+.44f+rail*.52f,fenceZ),new Vector3(nx,ng+.44f+rail*.52f,fenceZ),.045f,.045f,6);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                Vector3 pot=c+new Vector3(side*w*.35f,.93f,d*.5f+1.9f);
                ceramic.Cylinder(pot,pot+Vector3.up*.65f,.32f,.43f,12);
                ceramic.Cylinder(pot+Vector3.up*.65f,pot+Vector3.up*.72f,.45f,.45f,12);
                hardware.Cylinder(pot+Vector3.up*.73f,pot+Vector3.up*.74f,.36f,.36f,12);
            }
            // Triangular gable infill in timber keeps the house closed under the sloped roof.
            foreach (int side in new[] { -1,1 })
            {
                Vector3 a = c + new Vector3(-w*.5f,6.5f,side*d*.5f), b = c + new Vector3(w*.5f,6.5f,side*d*.5f), t = c + new Vector3(0,9.95f,side*d*.5f);
                wood.Quad(a,b,t,t,new Vector2(w*.6f,2f),side>0);
                wood.Cylinder(a,t,.12f,.12f,6);wood.Cylinder(b,t,.12f,.12f,6);
            }
        }
        wood.Finish(parent,true);white.Finish(parent,true);roofs.Finish(parent);tileLines.Finish(parent);stones.Finish(parent,true);screens.Finish(parent);hardware.Finish(parent);ceramic.Finish(parent);
        Torii(parent,new Vector3(-80f,FujiRealism.Ground(-80f,-281f),-281f));
    }

    private static void Torii(Transform parent, Vector3 c)
    {
        var red = new Batch("VillageEntrance_VermilionTorii",vermilion);
        var cap = new Batch("VillageEntrance_DarkCoping",tile);
        foreach(int s in new[]{-1,1})
        {
            red.Cylinder(c+new Vector3(s*5.1f,0,0),c+new Vector3(s*4.8f,7.5f,0),.42f,.34f,12);
            red.Box(c+new Vector3(s*4.8f,5.8f,0),new Vector3(.8f,.65f,1.2f));
        }
        red.Box(c+Vector3.up*5.8f,new Vector3(13.7f,.42f,.6f));
        red.Box(c+Vector3.up*7.4f,new Vector3(15.3f,.65f,1.1f));
        cap.Cylinder(c+new Vector3(-8f,8.05f,0),c+new Vector3(8f,8.05f,0),.27f,.27f,10);
        red.Finish(parent,true);cap.Finish(parent);
    }

    private static void Lantern(Batch granite, Batch glass, Vector3 basePosition, float scale)
    {
        Vector3 c = basePosition;
        granite.Box(c+Vector3.up*.15f*scale,new Vector3(.95f,.3f,.95f)*scale);
        granite.Box(c+Vector3.up*.36f*scale,new Vector3(.65f,.2f,.65f)*scale);
        granite.Cylinder(c+Vector3.up*.45f*scale,c+Vector3.up*1.5f*scale,.22f*scale,.17f*scale,8);
        granite.Box(c+Vector3.up*1.53f*scale,new Vector3(.85f,.16f,.85f)*scale);
        glass.Box(c+Vector3.up*1.85f*scale,new Vector3(.49f,.52f,.49f)*scale);
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            granite.Box(c+new Vector3(sx*.32f,1.85f,sz*.32f)*scale,new Vector3(.14f,.65f,.14f)*scale);
        // Squared stone cap, taper and finial.
        granite.Box(c+Vector3.up*2.16f*scale,new Vector3(1.05f,.17f,1.05f)*scale);
        granite.Cylinder(c+Vector3.up*2.28f*scale,c+Vector3.up*2.58f*scale,.5f*scale,.07f*scale,4);
        granite.Cylinder(c+Vector3.up*2.6f*scale,c+Vector3.up*2.81f*scale,.10f*scale,.01f*scale,8);
    }

    private static void LakeGarden(Transform parent)
    {
        var granite=new Batch("Garden_GraniteLanterns",stone);
        var windows=new Batch("Garden_LanternLightPanels",paper);
        var timber=new Batch("Lake_WoodenBalustrade",cedar);
        float[] xs={-19f,19f,-35f,35f};
        for(int i=0;i<xs.Length;i++)
        {
            float z=i<2?-49f:-69f,x=xs[i];
            Lantern(granite,windows,new Vector3(x,FujiRealism.Ground(x,z),z),1.2f);
        }
        for(int i=0;i<9;i++)
        {
            float t=i/8f;float x=-27f+t*54f,z=-33f+Mathf.Cos(t*Mathf.PI*2f)*2f;
            float y=FujiRealism.Ground(x,z)+.1f;
            timber.Box(new Vector3(x,y+.9f,z),new Vector3(.24f,1.8f,.24f));
            timber.Box(new Vector3(x,y+1.86f,z),new Vector3(.38f,.14f,.38f));
            if(i<8)
            {
                float nx=-27f+(i+1)/8f*54f,nz=-33f+Mathf.Cos((i+1)/8f*Mathf.PI*2f)*2f;
                float ny=FujiRealism.Ground(nx,nz)+.1f;
                for(int rail=0;rail<2;rail++)
                    timber.Cylinder(new Vector3(x,y+.55f+rail*.8f,z),new Vector3(nx,ny+.55f+rail*.8f,nz),.085f,.085f,8);
            }
        }
        for(int i=0;i<5;i++)
        {
            float z=28f+i*10f;
            foreach(int s in new[]{-1,1}) Lantern(granite,windows,new Vector3(205+s*6.2f,FujiRealism.Ground(205+s*6.2f,z),z),1f);
        }
        granite.Finish(parent,true);windows.Finish(parent);timber.Finish(parent,true);
    }

    private static void Bridge(Transform parent)
    {
        var wood=new Batch("Forest_ArchedTimberBridge",cedar);
        var detail=new Batch("Forest_BridgeRailings",vermilion);
        float x=-238f,z=-61f;
        float westY=FujiRealism.Ground(x-14.5f,z)+.16f,eastY=FujiRealism.Ground(x+14.5f,z)+.16f;
        const int segments=32;
        for(int i=0;i<segments;i++)
        {
            float t=(i+.5f)/segments;
            float px=x+Mathf.Lerp(-14.5f,14.5f,t);
            float y=Mathf.Lerp(westY,eastY,t)+Mathf.Sin(t*Mathf.PI)*1.7f;
            wood.Box(new Vector3(px,y,z),new Vector3(29f/segments+.025f,.30f,5f));
            if(i%4==0)
            {
                foreach(int side in new[]{-1,1})
                {
                    detail.Box(new Vector3(px,y+.8f,z+side*2.55f),new Vector3(.25f,1.9f,.25f));
                    detail.Box(new Vector3(px,y+1.8f,z+side*2.55f),new Vector3(.4f,.12f,.4f));
                }
            }
            if(i<segments-1)
            {
                float t2=(i+1.5f)/segments,px2=x+Mathf.Lerp(-14.5f,14.5f,t2),y2=Mathf.Lerp(westY,eastY,t2)+Mathf.Sin(t2*Mathf.PI)*1.7f;
                foreach(int side in new[]{-1,1})
                for(int rail=0;rail<2;rail++)
                    detail.Cylinder(new Vector3(px,y+.5f+rail*.95f,z+side*2.55f),new Vector3(px2,y2+.5f+rail*.95f,z+side*2.55f),.09f,.09f,8);
            }
        }
        wood.Finish(parent,true);detail.Finish(parent,true);
    }
}
