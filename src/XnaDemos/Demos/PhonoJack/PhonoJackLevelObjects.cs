using System.Globalization;
using System.Xml.Linq;

namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The level's object file, the Flamer start points. Carried as text, like
/// <see cref="PhonoJackLevelXml"/>, because the project only copies assets/** to the output.
/// <see cref="SimpleLevelObjectsXml"/> is a verbatim copy of
/// legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevelObjects.xml.
/// </summary>
public static class PhonoJackLevelObjects
{
    /// <summary>legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevelObjects.xml</summary>
    internal const string SimpleLevelObjectsXml = """
<?xml version="1.0" encoding="utf-8" ?>
<!--> PhonoJack/APE2D LEVEL CONFIG FILE-->
<!--
Contains start positions for all world objects
-->
<Objects>
  <Enemies>
    <Flamers>
      <flamer worldx="400" worldy="400"/>
      <flamer worldx="500" worldy="400"/>
    </Flamers>
  </Enemies>
</Objects>
""";

    /// <summary>
    /// The extra Flamer screenPlatformer.Load adds by hand before the level objects
    /// (screenPlatformer.cs:296-299: b = c = 300, AddComponent(fr)). It is live in the original.
    /// </summary>
    public const float StrayFlamerX = 300.0f, StrayFlamerY = 300.0f;

    /// <summary>
    /// LoadLevelObjects (screenPlatformer.cs:497-510): every /Objects/Enemies/Flamers/flamer node's
    /// worldx / worldy, in file order.
    /// </summary>
    public static IReadOnlyList<(float X, float Y)> FlamerStarts()
    {
        var doc = XDocument.Parse(SimpleLevelObjectsXml);
        var list = new List<(float X, float Y)>();
        var flamers = doc.Root?.Element("Enemies")?.Element("Flamers");
        if (flamers == null) return list;
        foreach (var node in flamers.Elements("flamer"))
        {
            float x = float.Parse((string)node.Attribute("worldx")!, CultureInfo.InvariantCulture);
            float y = float.Parse((string)node.Attribute("worldy")!, CultureInfo.InvariantCulture);
            list.Add((x, y));
        }
        return list;
    }

    /// <summary>
    /// Every Flamer the original level runs, in its component (update) order: the stray one
    /// first (screenPlatformer.cs:296-299), then the XML ones (LoadLevelObjects, :321).
    /// </summary>
    public static IReadOnlyList<(float X, float Y)> AllFlamerStarts()
    {
        var list = new List<(float X, float Y)> { (StrayFlamerX, StrayFlamerY) };
        list.AddRange(FlamerStarts());
        return list;
    }
}
