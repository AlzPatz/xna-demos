namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The scroll maths of ParralaxLayer.cs:205-287 for one layer, as pure functions of the camera.
/// Screen size is the original's 1280x720 resolution.
/// </summary>
public static class PhonoJackParallax
{
    /// <summary>
    /// How far the layer has scrolled left, in pixels: (int)(x * horizontal factor), where x is the
    /// world x of the screen's left edge (ParralaxLayer.cs:209, :266).
    /// </summary>
    public static int OffsetX(PhonoJackParallaxLayer layer, int cameraLeft) =>
        (int)(1.0f * cameraLeft * layer.HorizontalFactor);

    /// <summary>
    /// The layer grid column at the screen's left edge (ParralaxLayer.cs:268-285: step one tile
    /// width at a time, wrapping the column at the grid width). The original loops forever on a
    /// negative offset; the camera never goes left of 0, and this clamps it to 0.
    /// </summary>
    public static int FirstColumn(PhonoJackParallaxLayer layer, int offsetX) =>
        Math.Max(0, offsetX) / layer.TileWidth % layer.TilesWide;

    /// <summary>How far into that first tile the screen's left edge is (ParralaxLayer.cs:272-275).</summary>
    public static int InTileX(PhonoJackParallaxLayer layer, int offsetX) =>
        Math.Max(0, offsetX) % layer.TileWidth;

    /// <summary>
    /// Screen y of the layer's bottom edge (ParralaxLayer.cs:219): its initial distance from the
    /// screen bottom, plus how far the camera is above the world floor times the vertical factor.
    /// <paramref name="cameraBottom"/> is (int)(centre y + screen height / 2) (:208).
    /// </summary>
    public static int BottomEdge(PhonoJackParallaxLayer layer, int worldHeight, int cameraBottom, int screenHeight) =>
        (int)(1.0f * (screenHeight - layer.BottomOffset) + (1.0f * ((worldHeight - cameraBottom) * layer.VerticalFactor)));

    /// <summary>
    /// Screen y of the top of grid row <paramref name="row"/>; the bottom row sits on the bottom edge
    /// (ParralaxLayer.cs:221-223: top[tilesHigh - 1 - i] = bottom - (i + 1) * tileHeight).
    /// </summary>
    public static int RowTop(PhonoJackParallaxLayer layer, int bottomEdge, int row) =>
        bottomEdge - ((layer.TilesHigh - row) * layer.TileHeight);

    /// <summary>
    /// The original's visibility test (ParralaxLayer.cs:225-261): hidden only when wholly above the
    /// screen (top &lt; -(tileHeight - 1)) or starting below it (top &gt; screen height).
    /// </summary>
    public static bool RowVisible(PhonoJackParallaxLayer layer, int rowTop, int screenHeight) =>
        rowTop >= -(layer.TileHeight - 1) && rowTop <= screenHeight;
}
