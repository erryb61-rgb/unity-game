# Mount Fuji elevation source

Terrain Tiles by Mapzen. SRTM data courtesy of the U.S. Geological Survey.

Nine Terrarium DEM tiles were obtained on 2026-12-15 from the public Terrain Tiles bucket on AWS. The underlying terrain is real geospatial elevation data, rather than a generated cone. Attribution and redistribution information are provided by the dataset publisher:

- Dataset: https://registry.opendata.aws/terrain-tiles/
- Format: https://github.com/tilezen/joerd/blob/master/docs/formats.md
- Sources and rights: https://github.com/tilezen/joerd/blob/master/docs/attribution.md

Tiles are zoom 12, X = 3625, 3626, 3627 and Y = 1616, 1617, 1618:

```
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3625/1616.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3625/1617.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3625/1618.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3626/1616.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3626/1617.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3626/1618.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3627/1616.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3627/1617.png
https://elevation-tiles-prod.s3.amazonaws.com/terrarium/12/3627/1618.png
```

Each PNG is a 256 by 256 Web Mercator raster. Decode raw RGB bytes as `R * 256 + G + B / 256 - 32768` meters. The observed maximum in this nine-tile set is 3754 meters, at tile 3626/1617, local pixel 104/101. Raster resolution cannot reproduce the exact surveyed summit height.

The scene uses the landmark location 35.3606 N, 138.7274 E at world X = 0, Z = 1100. Geographic north points toward world positive Z. The DEM mosaic is compressed horizontally to 1100 scene units and vertically scaled by 0.095 scene units per meter for the game composition. The outermost 24-pixel border is feathered down into the scene's distant foothills. These presentation changes are artistic modifications and are not survey data suitable for navigation. The source DEM PNGs remain unchanged.

Raw tiles must be imported with sRGB disabled, no compression, no mipmaps, readable pixels and point filtering. `FujiDemMountain.Build` sets these import options and generates a 384 by 384 cell mesh. All files are local; neither gameplay nor scene generation downloads anything.

For the final composition, the landmark is rotated 180 degrees around its summit so the northern face looks toward the lake, and widened 1.6 times along world X. The wooded elevation pedestal below 1000m is removed, then remaining heights are scaled by0.128 and offset8sceneunits to avoid a visible raster cliff. These changes affect only the generated display mesh, not the source tiles.
