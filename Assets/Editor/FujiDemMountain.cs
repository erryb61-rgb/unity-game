using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the actual, north-up Mount Fuji terrain from the bundled Mapzen
/// Terrarium DEM. Raw PNGs are data, not display textures. No network is used.
/// </summary>
public static class FujiDemMountain
{
    private const string TileDirectory = "Assets/FujiRealism/Textures/DEM/";
    private const int Zoom = 12;
    private const int FirstTileX = 3625;
    private const int FirstTileY = 1616;
    private const int TileSize = 256;
    private const int MosaicSize = TileSize * 3;

    // Pixel centers relative to the top-left of the nine-tile mosaic. These are
    // computed by Web Mercator projection of 35.3606 N, 138.7274 E, minus 0.5
    // to align the coordinates with the sampled raster pixel-center grid.
    private const double SummitPixelX = 360.339395555551;
    private const double SummitPixelY = 357.129066477821;
    private const float WorldWidth = 1100f;
    private const float ElevationScale = 0.095f;

    public static bool Build(Transform root, Material material)
    {
        if (root == null || material == null) return false;

        // Validate the entire source set before changing the scene.
        for (int ty = 0; ty < 3; ty++)
        for (int tx = 0; tx < 3; tx++)
            if (!File.Exists(TilePath(tx, ty))) return false;

        float[] heights = new float[MosaicSize * MosaicSize];
        for (int ty = 0; ty < 3; ty++)
        for (int tx = 0; tx < 3; tx++)
        {
            string path = TilePath(tx, ty);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            // Compression and sRGB conversion would corrupt encoded elevations.
            bool dirty = importer.textureType != TextureImporterType.Default
                || importer.sRGBTexture || importer.mipmapEnabled || !importer.isReadable
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.filterMode != FilterMode.Point || importer.npotScale != TextureImporterNPOTScale.None
                || importer.maxTextureSize < TileSize;
            if (dirty)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.isReadable = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Point;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = TileSize;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }

            Texture2D tile = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tile == null || tile.width != TileSize || tile.height != TileSize) return false;
            Color32[] pixels = tile.GetPixels32();
            for (int row = 0; row < TileSize; row++)
            for (int col = 0; col < TileSize; col++)
            {
                // Unity pixel row zero is at the bottom; XYZ tile row zero is north.
                Color32 p = pixels[(TileSize - 1 - row) * TileSize + col];
                float meters = p.r * 256f + p.g + p.b / 256f - 32768f;
                heights[(ty * TileSize + row) * MosaicSize + tx * TileSize + col] = meters;
            }
        }

        const int segments = 384;
        int stride = segments + 1;
        Vector3[] vertices = new Vector3[stride * stride];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[segments * segments * 6];
        float worldPerPixel = WorldWidth / (MosaicSize - 1f);

        for (int row = 0; row <= segments; row++)
        for (int col = 0; col <= segments; col++)
        {
            float px = col * (MosaicSize - 1f) / segments;
            float py = row * (MosaicSize - 1f) / segments;
            float elevation = Bilinear(heights, px, py);
            float x = (float)(px - SummitPixelX) * worldPerPixel;
            float z = 1100f + (float)(SummitPixelY - py) * worldPerPixel;
            float edge = Mathf.Min(px, py, MosaicSize - 1f - px, MosaicSize - 1f - py);
            // Feather only the outermost ~35 world units into the existing distant
            // foothills so no raised, rectangular tile border is visible.
            float edgeWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / 24f));
            // The distant landmark begins at its wooded 1km contour. Removing
            // that hidden pedestal keeps the raster boundary below the forest.
            float mountainHeight = 8f + Mathf.Max(0f,elevation - 1000f)*.128f;
            float y = Mathf.Lerp(8f, mountainHeight, edgeWeight);
            int index = row * stride + col;
            vertices[index] = new Vector3(x, y, z);
            uv[index] = new Vector2(px / (MosaicSize - 1f), 1f - py / (MosaicSize - 1f));
        }

        int k = 0;
        for (int row = 0; row < segments; row++)
        for (int col = 0; col < segments; col++)
        {
            int i = row * stride + col;
            triangles[k++] = i; triangles[k++] = i + 1; triangles[k++] = i + stride;
            triangles[k++] = i + 1; triangles[k++] = i + stride + 1; triangles[k++] = i + stride;
        }

        Mesh mesh = new Mesh
        {
            name = "Mount Fuji real DEM - Mapzen Terrarium 12",
            indexFormat = IndexFormat.UInt32,
            vertices = vertices,
            uv = uv,
            triangles = triangles
        };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var mountain = FujiRealism.MeshGO("Mount Fuji | real DEM ridges and crater", FujiRealism.SaveMesh(mesh, "Fuji_Actual_DEM"), material, root);
        // Present Fuji's quieter northern face toward the lake, and widen its
        // distant silhouette for the composition without altering source data.
        mountain.transform.position = new Vector3(0,0,2200f);
        mountain.transform.rotation = Quaternion.Euler(0,180,0);
        mountain.transform.localScale = new Vector3(1.6f,1,1);
        return true;
    }

    private static string TilePath(int x, int y)
    {
        return TileDirectory + Zoom + "_" + (FirstTileX + x) + "_" + (FirstTileY + y) + ".png";
    }

    private static float Bilinear(float[] grid, float x, float y)
    {
        int ix = Mathf.Clamp(Mathf.FloorToInt(x), 0, MosaicSize - 2);
        int iy = Mathf.Clamp(Mathf.FloorToInt(y), 0, MosaicSize - 2);
        float a = Mathf.Lerp(grid[iy * MosaicSize + ix], grid[iy * MosaicSize + ix + 1], x - ix);
        float b = Mathf.Lerp(grid[(iy + 1) * MosaicSize + ix], grid[(iy + 1) * MosaicSize + ix + 1], x - ix);
        return Mathf.Lerp(a, b, y - iy);
    }
}
