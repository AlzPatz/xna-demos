using System.Globalization;
using System.Numerics;
using XnaDemos.Demos.CarHandling;
using XnaDemos.Demos.CarHandling.Model;

namespace XnaDemos.Tests.CarHandling;

public class TrackCollisionXmlTests
{
    internal static string XmlPath =>
        Path.Combine(AppContext.BaseDirectory, "assets", "CarPhysicsFarseer", "track_collision_quarter_size.xml");

    internal static float PixelScale => CarModel.MetresPerPixel * TrackCollisionXml.QuarterSizeFactor; // Game1.cs:234

    [Fact]
    public void AssetParsesTo167PolygonsOf3To8Vertices()
    {
        var polygons = TrackCollisionXml.Parse(XmlPath, PixelScale);
        Assert.Equal(167, polygons.Count); // ArraySize Number="167"
        Assert.All(polygons, p => Assert.InRange(p.Vertices.Length, 3, 8));
    }

    [Fact]
    public void ParsingIgnoresTheCurrentCulture()
    {
        // A comma-decimal culture would read "12.875" wrongly with Convert.ToDouble.
        var saved = CultureInfo.CurrentCulture;
        try
        {
            var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            comma.NumberFormat.NumberDecimalSeparator = ",";
            comma.NumberFormat.NumberGroupSeparator = ".";
            CultureInfo.CurrentCulture = comma;
            var polygons = TrackCollisionXml.Parse(XmlPath, 1f);
            // First polygon: (12.875,16) (12.875,64) (0,64) (0,0); its centre is the vertex mean.
            var first = polygons[0];
            Assert.Equal(new Vector2(6.4375f, 36f), first.Centre);
            Assert.Equal(new Vector2(12.875f, 16f) - first.Centre, first.Vertices[0]);
            Assert.Equal(new Vector2(0f, 0f) - first.Centre, first.Vertices[3]);
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Fact]
    public void VerticesAreRelativeToTheCentreAndScaled()
    {
        var unit = TrackCollisionXml.Parse(XmlPath, 1f);
        var scaled = TrackCollisionXml.Parse(XmlPath, PixelScale);
        for (int i = 0; i < unit.Count; i++)
        {
            Vector2 sum = Vector2.Zero;
            foreach (var v in scaled[i].Vertices) sum += v;
            Assert.True((sum / scaled[i].Vertices.Length).Length() < 1e-3f, $"polygon {i} vertex mean {sum}");
            Assert.True(Vector2.Distance(unit[i].Centre * PixelScale, scaled[i].Centre) < 1e-3f, $"polygon {i} centre");
        }
    }
}
