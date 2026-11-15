using System.Globalization;
using System.Numerics;
using System.Xml.Linq;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// One static wall polygon from the track collision XML (obj_StaticBody_Level: v2_Position and
/// Vectors, legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Track/obj_StaticBody_Level.cs).
/// </summary>
/// <param name="Centre">Mean of the vertices, world metres (Game1.cs:283).</param>
/// <param name="Vertices">Vertices relative to <paramref name="Centre"/>, metres (Game1.cs:284-287).</param>
public sealed record TrackPolygon(Vector2 Centre, Vector2[] Vertices);

/// <summary>
/// Port of LoadPhysicsBodies_StaticLevel, Game1.cs:254-295
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Game1.cs).
/// </summary>
public static class TrackCollisionXml
{
    /// <summary>
    /// The XML is traced at quarter size, so its coordinates are scaled by 4 track pixels
    /// (Game1.cs:234: f_pixelwidth * 4.0f).
    /// </summary>
    public const float QuarterSizeFactor = 4.0f;

    /// <summary>
    /// Reads every polygon element: num_vertices and its x{v}/y{v} attributes, scaled by
    /// <paramref name="pixelScale"/> (metres per quarter-size pixel), centred on the vertex mean.
    /// Numbers are parsed culture-invariantly (the original's Convert.ToDouble used the current
    /// culture, Game1.cs:276-277).
    /// </summary>
    public static List<TrackPolygon> Parse(string path, float pixelScale)
    {
        var doc = XDocument.Load(path); // Game1.cs:259
        var result = new List<TrackPolygon>();
        foreach (var element in doc.Descendants("polygon")) // Game1.cs:263-270
        {
            int count = int.Parse(Attr(element, "num_vertices"), NumberStyles.Integer, CultureInfo.InvariantCulture); // Game1.cs:271
            var vertices = new Vector2[count];
            Vector2 centre = Vector2.Zero;
            for (int v = 0; v < count; v++)
            {
                vertices[v].X = (float)double.Parse(Attr(element, "x" + v.ToString(CultureInfo.InvariantCulture)), NumberStyles.Float, CultureInfo.InvariantCulture); // Game1.cs:276
                vertices[v].Y = (float)double.Parse(Attr(element, "y" + v.ToString(CultureInfo.InvariantCulture)), NumberStyles.Float, CultureInfo.InvariantCulture); // Game1.cs:277

                vertices[v] *= pixelScale; // Game1.cs:280
                centre += vertices[v];     // Game1.cs:281
            }
            centre /= (1.0f * count); // Game1.cs:283
            for (int v = 0; v < count; v++)
                vertices[v] -= centre; // Game1.cs:284-287

            result.Add(new TrackPolygon(centre, vertices));
        }
        return result;
    }

    private static string Attr(XElement element, string name) =>
        element.Attribute(name)?.Value
        ?? throw new InvalidDataException($"polygon element has no '{name}' attribute.");
}
