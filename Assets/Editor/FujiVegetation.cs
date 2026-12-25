using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Organic meshes and cutout foliage are authored in world space and saved as editable assets.
public static class FujiVegetation
{
    private static System.Random rng;
    private static Material cherry, needles, bark, flower, flowerCushion, grass, cover;
    private static int serial;

    private sealed class Geometry
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color> colors = new List<Color>();
        public readonly List<int> triangles = new List<int>();

        public void Quad(Vector3 p, Vector3 right, Vector3 up, Color color)
        {
            // Surface normals on flower heads and horizontal foliage must face the sky.
            if (Vector3.Cross(right, up).y < 0f) right = -right;
            int i = vertices.Count;
            vertices.Add(p - right - up); vertices.Add(p + right - up);
            vertices.Add(p + right + up); vertices.Add(p - right + up);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            for (int k = 0; k < 4; k++) colors.Add(color);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        public void GroundQuad(Vector3 p, Vector3 right, Vector3 up, Color color)
        {
            int start = vertices.Count;
            float offset = p.y - FujiRealism.Ground(p.x, p.z);
            Quad(p, right, up, color);
            for (int i = start; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                v.y = FujiRealism.Ground(v.x, v.z) + offset;
                vertices[i] = v;
            }
        }

        public void Limb(Vector3 start, Vector3 end, float radiusA, float radiusB, int sides = 7)
        {
            Vector3 direction = (end - start).normalized;
            Vector3 normal = Vector3.Cross(direction, Mathf.Abs(direction.y) > .92f ? Vector3.forward : Vector3.up).normalized;
            Vector3 tangent = Vector3.Cross(direction, normal);
            int first = vertices.Count;
            for (int row = 0; row < 2; row++)
            {
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    Vector3 radial = normal * Mathf.Cos(angle) + tangent * Mathf.Sin(angle);
                    vertices.Add((row == 0 ? start : end) + radial * (row == 0 ? radiusA : radiusB));
                    uv.Add(new Vector2(s / (float)sides, row * Vector3.Distance(start, end) / Mathf.Max(.2f, radiusA * 9f)));
                    colors.Add(new Color(.83f, .83f, .83f, 0));
                }
            }
            for (int s = 0; s < sides; s++)
            {
                int a = first + s, b = a + sides + 1;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(b);
            }
        }

        public void Save(string name, Material material, Transform parent)
        {
            if (vertices.Count == 0) return;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            FujiRealism.MeshGO(name, FujiRealism.SaveMesh(mesh, "Vegetation_" + name + "_" + serial++), material, parent);
        }
    }

    public static void Build(Transform root)
    {
        rng = new System.Random(73294);
        serial = 0;
        CreateMaterials();
        var parent = new GameObject("Living landscape - detailed trees, grass and flowers").transform;
        parent.SetParent(root);
        BuildCherryTrees(parent);
        BuildPineForest(parent);
        BuildFlowerMeadows(parent);
        BuildGrass(parent);
    }

    private static float Rand(float low, float high) { return low + (float)rng.NextDouble() * (high - low); }
    private static Vector3 Unit()
    {
        float a = Rand(0, Mathf.PI * 2), y = Rand(-1, 1), r = Mathf.Sqrt(1 - y * y);
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }

    private static Material Foliage(string name, Texture2D texture, Color tint, float breeze, float translucency)
    {
        var mat = FujiRealism.Material(name, tint, .12f);
        mat.shader = Shader.Find("Fuji/Vegetation Double Sided");
        mat.SetTexture("_MainTex", texture);
        mat.SetColor("_Color", tint);
        mat.SetFloat("_Cutoff", .36f);
        mat.SetFloat("_Wind", breeze);
        mat.SetFloat("_Translucency", translucency);
        mat.enableInstancing = true;
        return mat;
    }

    private static Texture2D SaveAlpha(Color[] pixels, int size, string name)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.SetPixels(pixels); tex.Apply();
        tex = FujiRealism.SaveTexture(tex, name);
        string path = AssetDatabase.GetAssetPath(tex);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .36f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return tex;
    }

    private static void CreateMaterials()
    {
        cherry = Foliage("Sakura petals - clustered five petal blossoms", CherryTexture(), new Color(1f, 1f, 1f), .055f, .075f);
        needles = Foliage("Pine needle sprays", PineTexture(), new Color(.43f, .53f, .43f), .07f, .018f);
        flower = Foliage("Shibazakura five petal flowers", FlowerTexture(), new Color(1f, .66f, .87f), .015f, .03f);
        flowerCushion = Foliage("Shibazakura dense flowering cushions", FlowerCushionTexture(), new Color(1f, 1f, 1f), .015f, .035f);
        grass = Foliage("Meadow grass and narrow leaves", GrassTexture(), new Color(.38f, .56f, .28f), .075f, .035f);
        cover = Foliage("Fine groundcover leaves", GrassTexture(), new Color(.31f, .46f, .22f), .018f, .025f);
        bark = FujiRealism.Material("Cherry and pine ridged bark", new Color(.36f, .29f, .24f), .08f);
        const int size = 512;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * .11f, y * .014f) * .7f + Mathf.PerlinNoise(x * .35f, y * .06f) * .3f;
            float crack = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(x * .19f + Mathf.PerlinNoise(x * .025f, y * .007f) * 6f) * .5f + .5f), 12f);
            float shade = .45f + n * .5f - crack * .18f;
            pixels[y * size + x] = new Color(shade, shade * .91f, shade * .83f, 1f);
        }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true); tex.SetPixels(pixels); tex.Apply();
        bark.mainTexture = FujiRealism.SaveTexture(tex, "Ridged bark color");
        bark.mainTextureScale = new Vector2(2f, 1f);
    }

    // Raster petals use a rounded notched tip, a darker base and fine central stamens.
    private static void PetalFlower(Color[] pixels, int size, float cx, float cy, float radius, Color tint, float rotation, bool phlox)
    {
        int loX = Mathf.Max(0, (int)(cx - radius * 1.2f)), hiX = Mathf.Min(size - 1, (int)(cx + radius * 1.2f));
        int loY = Mathf.Max(0, (int)(cy - radius * 1.2f)), hiY = Mathf.Min(size - 1, (int)(cy + radius * 1.2f));
        for (int y = loY; y <= hiY; y++)
        for (int x = loX; x <= hiX; x++)
        {
            float dx = (x - cx) / radius, dy = (y - cy) / radius;
            float d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx) - rotation;
            float lobe = Mathf.Pow(Mathf.Max(0f, .5f + .5f * Mathf.Cos(a * 5f)), .34f);
            float edge = .48f + lobe * .47f;
            // The small dip at the end of each petal is characteristic of cherry and moss phlox.
            edge -= Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a * 5f)), 25f) * (phlox ? .14f : .07f);
            if (d > edge) continue;
            float petalShade = .81f + .17f * d + .025f * Mathf.Sin(a * 32f + d * 6f);
            Color c = tint * petalShade;
            float center = 1f - Mathf.Clamp01(d * 3.8f);
            c = Color.Lerp(c, phlox ? new Color(.45f, .035f, .30f) : new Color(.77f, .35f, .49f), center * .57f);
            c.a = Mathf.Clamp01((edge - d) * radius);
            int idx = y * size + x;
            if (c.a > pixels[idx].a * .95f) pixels[idx] = c;
        }
        int dots = phlox ? 5 : 9;
        for (int i = 0; i < dots; i++)
        {
            float a = rotation + i * Mathf.PI * 2 / dots;
            int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * radius * .15f);
            int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * radius * .15f);
            int r = Mathf.Max(1, Mathf.RoundToInt(radius * .035f));
            for (int yy = -r; yy <= r; yy++) for (int xx = -r; xx <= r; xx++)
            {
                if (x + xx < 0 || x + xx >= size || y + yy < 0 || y + yy >= size) continue;
                if (xx * xx + yy * yy <= r * r) pixels[(y + yy) * size + x + xx] = new Color(.92f, .71f, .38f, 1f);
            }
        }
    }

    private static Texture2D CherryTexture()
    {
        string photographicPath = FujiRealism.Out + "/Textures/SakuraPhotographicAlpha.png";
        var photographic = AssetDatabase.LoadAssetAtPath<Texture2D>(photographicPath);
        if (photographic != null)
        {
            var importer = AssetImporter.GetAtPath(photographicPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = .36f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                photographic = AssetDatabase.LoadAssetAtPath<Texture2D>(photographicPath);
            }
            return photographic;
        }
        const int size = 1024;
        var pixels = new Color[size * size];
        // A leafy branch cluster breaks up the card boundary instead of producing opaque pink blobs.
        for (int i = 0; i < 135; i++)
        {
            float x = Rand(.13f, .87f), y = Rand(.12f, .88f);
            float shape = (x - .5f) * (x - .5f) / .16f + (y - .5f) * (y - .5f) / .13f;
            if (shape > .93f) continue;
            float shade = Rand(.87f, 1f);
            PetalFlower(pixels, size, x * size, y * size, Rand(24f, 46f), new Color(shade, shade * Rand(.80f, .94f), shade * Rand(.84f, .96f)), Rand(0, 6.28f), false);
        }
        return SaveAlpha(pixels, size, "Sakura blossom cluster alpha");
    }

    private static void Line(Color[] pixels, int size, Vector2 a, Vector2 b, float width, Color color)
    {
        int minX = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - width));
        int maxX = Mathf.Min(size - 1, (int)(Mathf.Max(a.x, b.x) + width));
        int minY = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - width));
        int maxY = Mathf.Min(size - 1, (int)(Mathf.Max(a.y, b.y) + width));
        Vector2 delta = b - a;
        float sq = delta.sqrMagnitude;
        for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
        {
            Vector2 p = new Vector2(x, y), closest = a + delta * Mathf.Clamp01(Vector2.Dot(p - a, delta) / Mathf.Max(.001f, sq));
            float alpha = Mathf.Clamp01(width - Vector2.Distance(p, closest));
            if (alpha > pixels[y * size + x].a) { Color c = color; c.a = alpha; pixels[y * size + x] = c; }
        }
    }

    private static Texture2D PineTexture()
    {
        const int size = 512;
        var pixels = new Color[size * size];
        Vector2 start = new Vector2(256, 33), tip = new Vector2(250, 466);
        Line(pixels, size, start, tip, 4f, new Color(.32f, .26f, .13f, 1));
        for (int b = 0; b < 25; b++)
        {
            float q = b / 25f;
            Vector2 branchStart = Vector2.Lerp(start, tip, q);
            float reach = Mathf.Sin(q * Mathf.PI) * 135f + 14f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 end = branchStart + new Vector2(reach * side, 42f);
                Line(pixels, size, branchStart, end, 1.7f, new Color(.28f, .33f, .14f));
                for (int j = 0; j < 13; j++)
                {
                    Vector2 basePoint = Vector2.Lerp(branchStart, end, j / 13f);
                    for (int needle = 0; needle < 3; needle++)
                    {
                        Vector2 n = basePoint + new Vector2(Rand(12, 31) * side, Rand(19, 40));
                        float green = Rand(.42f, .72f);
                        Line(pixels, size, basePoint, n, Rand(1.6f, 3.1f), new Color(green * .69f, green, green * .55f));
                    }
                }
            }
        }
        return SaveAlpha(pixels, size, "Pine branch and needle alpha");
    }

    private static Texture2D FlowerTexture()
    {
        const int size = 512; var pixels = new Color[size * size];
        PetalFlower(pixels, size, 256, 256, 226f, new Color(1f, .42f, .76f), .14f, true);
        return SaveAlpha(pixels, size, "Moss phlox five petal alpha");
    }

    private static Texture2D FlowerCushionTexture()
    {
        string photographicPath = FujiRealism.Out + "/Textures/PhloxPhotographicAlpha.png";
        var photographic = AssetDatabase.LoadAssetAtPath<Texture2D>(photographicPath);
        if (photographic != null)
        {
            var importer = AssetImporter.GetAtPath(photographicPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = .36f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                photographic = AssetDatabase.LoadAssetAtPath<Texture2D>(photographicPath);
            }
            return photographic;
        }
        const int size = 1024;
        var pixels = new Color[size * size];
        // A compact cushion carries many small separate blooms with a ragged natural edge.
        // Fewer cards can therefore form a genuinely dense carpet at game-view distances.
        for (int i = 0; i < 180; i++)
        {
            float angle = Rand(0, Mathf.PI * 2), radius = Mathf.Sqrt(Rand(0, 1)) * 390f;
            Vector2 p = new Vector2(512 + Mathf.Cos(angle) * radius, 512 + Mathf.Sin(angle) * radius * .84f);
            Line(pixels, size, p, p + new Vector2(Rand(-39, 39), Rand(-32, 32)), Rand(2, 5), new Color(.19f, Rand(.26f, .39f), .12f));
        }
        for (int i = 0; i < 88; i++)
        {
            float angle = Rand(0, Mathf.PI * 2), radius = Mathf.Sqrt(Rand(0, 1)) * 377f;
            float x = 512 + Mathf.Cos(angle) * radius, y = 512 + Mathf.Sin(angle) * radius * .84f;
            Color tint = Color.Lerp(new Color(.76f, .09f, .43f), new Color(1f, .47f, .77f), Rand(0, 1));
            PetalFlower(pixels, size, x, y, Rand(33f, 58f), tint, Rand(0, 6.28f), true);
        }
        return SaveAlpha(pixels, size, "Moss phlox dense flowering cushion alpha");
    }

    private static Texture2D GrassTexture()
    {
        const int size = 256; var pixels = new Color[size * size];
        for (int i = 0; i < 19; i++)
        {
            Vector2 start = new Vector2(Rand(24, 230), Rand(5, 32));
            Vector2 end = start + new Vector2(Rand(-53, 53), Rand(117, 206));
            float shade = Rand(.62f, .98f);
            for (int seg = 0; seg < 12; seg++)
            {
                float a = seg / 12f, b = (seg + 1) / 12f;
                Vector2 p = Vector2.Lerp(start, end, a) + new Vector2(a * a * 21f, -a * a * 9f);
                Vector2 q = Vector2.Lerp(start, end, b) + new Vector2(b * b * 21f, -b * b * 9f);
                Line(pixels, size, p, q, Mathf.Max(.6f, (1 - a) * Rand(1.6f, 3.6f)), new Color(shade * .65f, shade, shade * .39f));
            }
        }
        return SaveAlpha(pixels, size, "Meadow grass tuft alpha");
    }

    private static void Cluster(Geometry leaves, Vector3 center, float radius, Color tint, bool pine)
    {
        Vector3 normal = Unit();
        Vector3 right = Vector3.Cross(normal, Vector3.up).normalized;
        if (right.sqrMagnitude < .01f) right = Vector3.right;
        Vector3 up = Vector3.Cross(right, normal).normalized;
        leaves.Quad(center, right * radius, up * radius, tint);
        leaves.Quad(center + Vector3.up * radius * .07f, (right + up).normalized * radius * .94f, Vector3.Cross((right + up).normalized, normal).normalized * radius * .94f, tint);
        if (!pine) leaves.Quad(center, Vector3.right * radius * .87f, Vector3.forward * radius * .87f, tint);
    }

    private static void CherryTree(Vector3 basePoint, float size, Geometry limbs, Geometry blossoms)
    {
        Vector3 p0 = basePoint;
        float yaw = Rand(0, Mathf.PI * 2);
        Vector3 lean = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
        Vector3 p1 = p0 + lean * size * .035f + Vector3.up * size * .23f;
        Vector3 p2 = p1 - lean * size * .055f + Vector3.up * size * .20f;
        limbs.Limb(p0, p1, size * .030f, size * .024f, 10);
        limbs.Limb(p1, p2, size * .024f, size * .017f, 9);
        for (int root = 0; root < 4; root++)
        {
            float a = yaw + root * Mathf.PI * .5f;
            Vector3 r = p0 + new Vector3(Mathf.Cos(a) * size * .08f, -.08f, Mathf.Sin(a) * size * .08f);
            limbs.Limb(r, p0 + Vector3.up * size * .10f, size * .013f, size * .025f);
        }
        // Four asymmetric main forks bend twice; fine flowering branches grow from the forks.
        // This avoids the former thick radial starburst silhouette.
        for (int i = 0; i < 4; i++)
        {
            float a = yaw + i * 2.137f + Rand(-.45f, .45f);
            float bend = a + Rand(-.48f, .48f);
            Vector3 start = Vector3.Lerp(p1, p2, Rand(.08f, .96f));
            Vector3 joint = start + new Vector3(Mathf.Cos(a) * Rand(.10f, .17f), Rand(.11f, .19f), Mathf.Sin(a) * Rand(.10f, .17f)) * size;
            Vector3 joint2 = joint + new Vector3(Mathf.Cos(bend) * Rand(.10f, .17f), Rand(.12f, .19f), Mathf.Sin(bend) * Rand(.10f, .17f)) * size;
            Vector3 end = joint2 + new Vector3(Mathf.Cos(bend + .25f) * .075f, Rand(.07f, .13f), Mathf.Sin(bend + .25f) * .075f) * size;
            limbs.Limb(start, joint, size * .017f, size * .0105f, 8);
            limbs.Limb(joint, joint2, size * .0105f, size * .0055f, 7);
            limbs.Limb(joint2, end, size * .0055f, size * .0016f, 6);
            for (int j = 0; j < 5; j++)
            {
                float a2 = bend + Rand(-1.15f, 1.15f);
                float q = .08f + j * .205f;
                Vector3 start2 = q < .5f ? Vector3.Lerp(joint, joint2, q * 2) : Vector3.Lerp(joint2, end, (q - .5f) * 2);
                Vector3 mid = start2 + new Vector3(Mathf.Cos(a2) * Rand(.055f, .105f), Rand(.045f, .105f), Mathf.Sin(a2) * Rand(.055f, .105f)) * size;
                Vector3 tip = mid + new Vector3(Mathf.Cos(a2 + .38f) * Rand(.035f, .075f), Rand(.035f, .075f), Mathf.Sin(a2 + .38f) * Rand(.035f, .075f)) * size;
                limbs.Limb(start2, mid, size * .0045f, size * .0020f, 5);
                limbs.Limb(mid, tip, size * .0020f, size * .0007f, 4);
                float shade = Rand(.80f, 1f);
                Color tint = new Color(shade, shade * Rand(.92f, 1f), shade * Rand(.95f, 1f), .7f);
                for (int cluster = 0; cluster < 6; cluster++)
                {
                    float s = (cluster + .25f) / 6f;
                    Vector3 at = s < .5f ? Vector3.Lerp(start2, mid, s * 2) : Vector3.Lerp(mid, tip, (s - .5f) * 2);
                    at += Unit() * size * .023f;
                    CherryCluster(blossoms, at, size * Rand(.027f, .045f), tint, basePoint);
                }
                for (int twig = 0; twig < 3; twig++)
                {
                    Vector3 twigStart = Vector3.Lerp(mid, tip, Rand(.15f, .95f));
                    Vector3 twigEnd = twigStart + Unit() * size * .055f + Vector3.up * size * .035f;
                    limbs.Limb(twigStart, twigEnd, size * .0013f, size * .00025f, 4);
                    CherryCluster(blossoms, Vector3.Lerp(twigStart, twigEnd, .45f), size * Rand(.024f, .039f), tint, basePoint);
                    CherryCluster(blossoms, twigEnd, size * Rand(.027f, .044f), tint, basePoint);
                }
            }
            // Many smaller sprays fill irregular overlapping domes instead of bare-ended spikes.
            for (int fill = 0; fill < 28; fill++)
            {
                Vector3 delta = Unit();
                delta.y = Mathf.Abs(delta.y) * .67f - .17f;
                Vector3 at = Vector3.Lerp(joint2, end, Rand(.1f, 1f)) + delta * size * Rand(.045f, .115f);
                float shade = Rand(.80f, 1f);
                CherryCluster(blossoms, at, size * Rand(.031f, .050f), new Color(shade, shade * .97f, shade * .99f, .7f), basePoint);
            }
            for (int fill = 0; fill < 10; fill++)
            {
                Vector3 at = Vector3.Lerp(joint, joint2, Rand(.25f, 1f)) + Unit() * size * .048f;
                CherryCluster(blossoms, at, size * Rand(.028f, .045f), new Color(.92f, .89f, .91f, .7f), basePoint);
            }
        }
    }

    private static void CherryCluster(Geometry blossoms, Vector3 center, float radius, Color tint, Vector3 treeBase)
    {
        // The two framing trees keep a feathered opening toward Fuji rather than a solid pink wall.
        if (treeBase.z > -15f && treeBase.z < 0 && Mathf.Abs(treeBase.x) < 24f)
        {
            float opening = treeBase.x < 0 ? Mathf.InverseLerp(-8f, -4f, center.x) : Mathf.InverseLerp(10f, 6f, center.x);
            if (Rand(0, 1) < opening) return;
        }
        Cluster(blossoms, center, radius, tint, false);
    }

    private static void BuildCherryTrees(Transform parent)
    {
        var positions = new List<Vector3>();
        // Two hero trees frame the initial view without closing the central vista.
        positions.Add(new Vector3(-12, 0, -9)); positions.Add(new Vector3(17, 0, -7));
        positions.Add(new Vector3(-32, 0, -19)); positions.Add(new Vector3(37, 0, -18));
        for (int i = 0; i < 48; i++)
        {
            float x = Rand(151, 276), z = Rand(-28, 213);
            if (Vector2.Distance(new Vector2(x, z), new Vector2(205, 88)) < 32f) continue;
            if (LakeDistance(x, z) < 1.2f) continue;
            positions.Add(new Vector3(x, 0, z));
        }
        for (int i = 0; i < 19; i++)
        {
            float x = Rand(-218, 65), z = Rand(-265, -118);
            if (Mathf.Abs(x + 85f) < 12f) continue;
            positions.Add(new Vector3(x, 0, z));
        }
        // A continuous but varied cherry band follows the shore beyond the walking loop.
        for (int i = 0; i < 80; i++)
        {
            float a = i * Mathf.PI * 2f / 80f + Rand(-.015f, .015f);
            float x = Mathf.Cos(a) * Rand(184f, 198f);
            float z = 82f + Mathf.Sin(a) * Rand(119f, 131f);
            if (z < -26f && Mathf.Abs(x) < 72f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(205, 88)) < 32f) continue;
            positions.Add(new Vector3(x, 0, z));
        }
        for (int batch = 0; batch < positions.Count; batch += 6)
        {
            var limbs = new Geometry(); var blossoms = new Geometry();
            for (int i = batch; i < Mathf.Min(batch + 6, positions.Count); i++)
            {
                Vector3 p = positions[i]; p.y = FujiRealism.Ground(p.x, p.z);
                float size = i < 2 ? Rand(17.5f, 18.7f) : i < 4 ? Rand(12.5f, 15.2f) : Rand(8.3f, 14.3f);
                CherryTree(p, size, limbs, blossoms);
            }
            limbs.Save("Sakura branching trunks " + batch, bark, parent);
            blossoms.Save("Sakura individual blossom sprays " + batch, cherry, parent);
        }
    }

    private static float LakeDistance(float x, float z)
    {
        return Mathf.Sqrt(x * x / (153f * 153f) + (z - 82f) * (z - 82f) / (93f * 93f));
    }

    private static bool Trail(float x, float z)
    {
        float ring = Mathf.Sqrt(x * x / (174f * 174f) + (z - 82f) * (z - 82f) / (110f * 110f));
        if (Mathf.Abs(ring - 1f) < .022f) return true;
        if (z < -35 && z > -290)
        {
            float center=z<-220?Mathf.Lerp(-83,-75,Mathf.InverseLerp(-300,-220,z)):
                z<-150?Mathf.Lerp(-75,-53,Mathf.InverseLerp(-220,-150,z)):
                z<-80?Mathf.Lerp(-53,-20,Mathf.InverseLerp(-150,-80,z)):
                Mathf.Lerp(-20,0,Mathf.InverseLerp(-80,-35,z));
            if(Mathf.Abs(x-center)<3.2f)return true;
        }
        if (x > 80 && x < 220 && Mathf.Abs(z - ((x - 80) * .71f - 35)) < 7) return true;
        if (x < -167 && Mathf.Abs(z - (x + 170) * 1.4f - 20) < 9) return true;
        return false;
    }

    private static void BuildPineForest(Transform parent)
    {
        var positions = new List<Vector3>();
        // An uneven canopy encloses all edges, with groves on the west and behind the lake.
        for (int i = 0; i < 600; i++)
        {
            float x = Rand(-318, 318), z = Rand(-315, 306);
            bool border = Mathf.Abs(x) > 270 || Mathf.Abs(z) > 267;
            bool woodland = x < -193 && z > -163;
            bool north = z > 201;
            bool east = x > 261 && z > -65;
            if (!(border || woodland || north || east) || LakeDistance(x, z) < 1.26f || Trail(x, z)) continue;
            positions.Add(new Vector3(x, 0, z));
        }
        for (int i = 0; i < 18; i++)
        {
            float x = Rand(-250, -175), z = Rand(-150, 70);
            if (!Trail(x, z)) positions.Add(new Vector3(x, 0, z));
        }
        // Guaranteed staggered rows remove large empty gaps left by purely random sampling.
        for (int row = 0; row < 4; row++)
        for (int i = 0; i < 46; i++)
        {
            float x = -279f + i * 12.3f + Rand(-6, 6);
            float z = 218f + row * 19f + Rand(-9, 9);
            if (LakeDistance(x, z) > 1.27f && !Trail(x, z)) positions.Add(new Vector3(x, 0, z));
        }
        for (int col = 0; col < 4; col++)
        for (int i = 0; i < 34; i++)
        {
            float x = -221f - col * 21f + Rand(-8, 8);
            float z = -203f + i * 14f + Rand(-7, 7);
            if (!Trail(x, z)) positions.Add(new Vector3(x, 0, z));
        }
        for (int b = 0; b < positions.Count; b += 14)
        {
            var limbs = new Geometry(); var leaves = new Geometry();
            for (int i = b; i < Mathf.Min(b + 14, positions.Count); i++)
            {
                Vector3 p = positions[i]; p.y = FujiRealism.Ground(p.x, p.z);
                PineTree(p, Rand(18, 31), limbs, leaves);
            }
            limbs.Save("Forest trunks " + b, bark, parent);
            leaves.Save("Forest needle branch sprays " + b, needles, parent);
        }
    }

    private static void PineTree(Vector3 p, float height, Geometry limbs, Geometry leaves)
    {
        bool broadCrown = Rand(0, 1) < .43f;
        Vector3 tip = p + new Vector3(Rand(-1.7f, 1.7f), height, Rand(-1.7f, 1.7f));
        limbs.Limb(p, tip, height * .019f, .045f, 9);
        bool distant = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-1f, -54f)) > 190f;
        int levels = distant ? 8 : 11;
        for (int level = 0; level < levels; level++)
        {
            float t = broadCrown ? .48f + level * (.46f / (levels - 1)) : .27f + level * (.64f / (levels - 1));
            t += Rand(-.019f, .019f);
            float profile = broadCrown ? Mathf.Sin((t - .37f) * Mathf.PI / .74f) * .72f + .20f : Mathf.Pow(1f - t, .67f);
            float canopy = profile * height * (broadCrown ? .29f : .38f) * Rand(.83f, 1.14f);
            int branches = distant ? rng.Next(3, 6) : level > 8 ? rng.Next(3, 6) : rng.Next(4, 8);
            for (int b = 0; b < branches; b++)
            {
                float a = b * Mathf.PI * 2 / branches + level * 1.79f + Rand(-.22f, .22f);
                Vector3 start = Vector3.Lerp(p, tip, t + Rand(-.018f, .018f));
                Vector3 ray = new Vector3(Mathf.Cos(a), broadCrown ? Rand(.04f, .16f) : Rand(-.13f, .03f), Mathf.Sin(a));
                float len = canopy * Rand(.75f, 1.17f);
                Vector3 joint = start + ray * len * .6f - Vector3.up * height * .018f;
                Vector3 end = start + ray * len + Vector3.up * height * .023f;
                limbs.Limb(start, joint, height * .0049f * (1 - t), height * .0022f, 5);
                limbs.Limb(joint, end, height * .0022f, .006f, 4);
                int sprays = distant ? 3 : 5;
                for (int k = 0; k < sprays; k++)
                {
                    float q = .24f + k * (.76f / (sprays - 1));
                    Vector3 at = Vector3.Lerp(start, end, q);
                    Vector3 tangent = new Vector3(-ray.z, 0, ray.x);
                    float width = len * (.36f - .15f * q);
                    float shade = Rand(.68f, .95f);
                    Color tint = new Color(shade, shade * .98f, shade * .92f, .8f);
                    leaves.Quad(at + Vector3.up * .12f, tangent * width, (ray * .52f + Vector3.up * .7f) * height * .063f, tint);
                    leaves.Quad(at, tangent * width, ray * height * .071f, tint);
                }
            }
        }
    }

    private static bool FlowerRegion(float x, float z)
    {
        if (Trail(x, z)) return false;
        // Close mixed flower beds and large south-east fields follow ground contours.
        bool close = z > -126 && z < -15 && Mathf.Abs(x) < 125;
        bool south = x > 25 && x < 269 && z > -278 && z < -111;
        float wobble = Mathf.PerlinNoise(x * .024f + 32f, z * .024f + 21f);
        return (close || south) && wobble > .30f;
    }

    private static void BuildFlowerMeadows(Transform parent)
    {
        // Shibazakura foliage and flowers are individual plants, never a colored rectangular sheet.
        var petals = new Geometry(); var greenery = new Geometry(); var raised = new Geometry(); int chunk = 0;
        for (int i = 0; i < 103000; i++)
        {
            bool close = i < 80000;
            bool front = close && i >= 60000;
            float x = close ? front ? Rand(-40, 45) : Rand(-110, 120) : Rand(27, 270);
            float z = close ? front ? Rand(-50, -16) : Rand(-105, -15) : Rand(-278, -110);
            if (!FlowerRegion(x, z)) continue;
            float y = FujiRealism.Ground(x, z);
            Color tint = Color.Lerp(new Color(.76f, .67f, .84f, .2f), new Color(1f, .96f, .99f, .2f), Rand(0, 1));
            float rad = close ? Rand(.54f, .82f) : Rand(.80f, 1.26f), a = Rand(0, Mathf.PI * 2);
            Vector3 right = new Vector3(Mathf.Cos(a), .04f, Mathf.Sin(a));
            Vector3 up = new Vector3(-Mathf.Sin(a), Rand(.02f, .10f), Mathf.Cos(a));
            Vector3 p = new Vector3(x, y + Rand(.16f, .23f), z);
            petals.GroundQuad(p, right * rad, up * rad, tint);
            greenery.GroundQuad(new Vector3(x, y + .045f, z), Vector3.right * rad * 1.12f, Vector3.forward * rad * 1.12f, new Color(.64f, .78f, .45f, .15f));
            if (front && i % 2 == 0)
            {
                // Small inclined flowering stems break the planar carpet at human eye height.
                Vector3 flowerTip = p + Vector3.up * Rand(.13f, .28f);
                raised.Quad(flowerTip, right.normalized * .10f, (up.normalized + Vector3.up * .44f).normalized * .10f, tint);
                raised.Quad(flowerTip + right.normalized * .12f - Vector3.up * .045f, up.normalized * .08f, (right.normalized + Vector3.up * .55f).normalized * .08f, tint);
                greenery.Quad(p + Vector3.up * .09f, right * .27f, Vector3.up * .20f, new Color(.57f, .72f, .43f, .3f));
            }
            if (petals.vertices.Count > 62000)
            {
                petals.Save("Shibazakura flowers " + chunk, flowerCushion, parent);
                greenery.Save("Shibazakura ground foliage " + chunk, cover, parent);
                petals = new Geometry(); greenery = new Geometry(); chunk++;
            }
        }
        petals.Save("Shibazakura flowers " + chunk, flowerCushion, parent);
        greenery.Save("Shibazakura ground foliage " + chunk, cover, parent);
        raised.Save("Raised phlox flower stems", flower, parent);
        // Fallen sakura petals around the viewing trees lend a sense of scale.
        var fallen = new Geometry();
        for (int i = 0; i < 1400; i++)
        {
            float x = Rand(-37, 43), z = Rand(-88, -30);
            if (Rand(0, 1) > .4f) continue;
            Vector3 p = new Vector3(x, FujiRealism.Ground(x, z) + .045f, z);
            float s = Rand(.02f, .065f);
            fallen.Quad(p, Vector3.right * s, Vector3.forward * s, new Color(1f, .91f, .93f, 0f));
        }
        fallen.Save("Fallen blossom petals", flower, parent);
    }

    private static void BuildGrass(Transform parent)
    {
        var geo = new Geometry(); int chunk = 0;
        for (int i = 0; i < 41000; i++)
        {
            float x, z;
            if (i < 27000) { x = Rand(-105, 110); z = Rand(-98, -16); }
            else { x = Rand(-292, 293); z = Rand(-287, 252); }
            float lake = LakeDistance(x, z);
            if (lake < 1.11f || Trail(x, z)) continue;
            // Grass must not exclude an entire conceptual bed when its flowers were not sampled.
            // A light understory also fills natural gaps between flowering cushions.
            if (FlowerRegion(x, z) && Rand(0, 1) > .32f) continue;
            float y = FujiRealism.Ground(x, z), h = Rand(.30f, .64f), a = Rand(0, Mathf.PI * 2);
            Vector3 p = new Vector3(x, y + h * .45f, z);
            Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * .47f;
            Color tint = new Color(Rand(.60f, .89f), Rand(.73f, .95f), Rand(.59f, .79f), .6f);
            geo.Quad(p, side, Vector3.up * h * .5f, tint);
            geo.Quad(p, new Vector3(-side.z, 0, side.x), Vector3.up * h * .5f, tint);
            geo.Quad(p + side * .4f, (side + new Vector3(-side.z, 0, side.x)).normalized * h * .46f, Vector3.up * h * .55f, tint);
            if (geo.vertices.Count > 62000)
            {
                geo.Save("Wild meadow grasses " + chunk++, grass, parent); geo = new Geometry();
            }
        }
        geo.Save("Wild meadow grasses " + chunk, grass, parent);
    }
}
