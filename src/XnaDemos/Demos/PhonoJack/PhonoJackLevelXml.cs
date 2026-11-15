namespace XnaDemos.Demos.PhonoJack;

/// <summary>
/// The original level files, carried as text because the project only copies assets/** to the
/// output and assets/PhonoJack/MANIFEST.md does not list them. Both are verbatim copies of
/// legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevelConfig.xml
/// and .../SimpleLevel.xml (a test compares them line by line with the legacy files).
/// </summary>
internal static class PhonoJackLevelXml
{
    /// <summary>legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevelConfig.xml</summary>
    internal const string SimpleLevelConfig = """
<?xml version="1.0" encoding="utf-8" ?>
<!--> PhonoJack/APE2D LEVEL CONFIG FILE-->
<!--
Contains start positions for all world objects
-->
<System>
  <Type>
    <leveltype value="PLATFORMER"/>
    <!--Type of Level we are loading (not used right now)-->
    <scrolling value="true"/> <!--Indicates Scrolling Level-->
  </Type>
  <Name>
    <!--String Name of the Level-->
    <levelname value="Phono Jack Simple Level"/>
    <!--String Name of the xml file that holds grid tile data-->
    <levelarrayxml value="SimpleLevel"/>
    <!--String Name of the xml file that holds world object data-->
    <levelarrayxml value="SimpleLevelObjects"/>
  </Name>
  <Properties>
    <Dimension>
      <grid tileswide="17" tileshigh="6"/>
      <tile width="256" height="256" numberattributes="2"/>
    </Dimension>
    <Layers>
      <!--Foreground layer properties (Moves 1:1 with playing layers)-->
      <Foreground>
        <!--Whether there is a Foreground layer or not-->
        <isforeground value="false"/>
      </Foreground>
      <!--Playing layer properties-->
      <PlayingLayer>
        <!--Playing Layer Tile sheets: the number, size, filenames and rows and columns of each-->
        <tilesheets rows="4" columns="4" number="1" filenames="/LevelOne/L1-BG1" numtilesonsheet="13"/>
        <!--Mask sheet properties, all the same as above accept file name-->
        <masksheets filenames="Content/LevelOne/L1-BGCol"/>
      </PlayingLayer>
      <!--Scrolling Background layer properties-->
      <Background>
        <!--Number of scrolling layers in background-->
        <numberofbglayers value="5"/>
        <!--Filename of the texture each layer uses-->
        <backgroundfilenames value="/LevelOne/L1-BG2,/LevelOne/L1-BG2,/LevelOne/L1-BG2,/LevelOne/L1-BG2,/LevelOne/L1-BG2"/>
        <!--How many tiles in a layers repeatable mini-grid-->
        <backgroundnumtilesinlayer value="2,2,1,1,3"/>
        <!--Mini Grid width-->
        <backgroundlayernumbertileswide value="1,2,1,1,1"/>
        <!--Mini Grid width-->
        <backgroundlayernumbertileshigh value="2,1,1,1,3"/>
        <!--Pixel width of the layer's tile sheet-->
        <backgroundtilessheetwidth value="1024,1024,1024,1024,1024"/>
        <!--Pixel height of the layer's tile sheet-->
        <backgroundtilesheetheight value="1024,1024,1024,1024,1024"/>
        <!--Scrolling background tile configs-->
        <backgroundtilegrids maxnum="3" maxwidth="2" maxheight="3" grid0="0,1,0,0,0,0" grid1="0,0,0,1,0,0" grid2="0,0,0,0,0,0" grid3="0,0,0,0,0,0" grid4="0,1,2,0,0,0"/>
        <backgroundtilesheetpositionsx grid0="0,256,0" grid1="512,768,0" grid2="0,0,0" grid3="256,0,0" grid4="768,512,512"/>
        <backgroundtilesheetpositionsy grid0="0,0,0" grid1="0,0,0" grid2="256,0,0" grid3="256,0,0" grid4="256,256,512"/>
        <backgroundtilewidth value="256,256,256,256,256"/>
        <backgroundtileheight value="256, 256, 256, 256, 256"/>
        <backgroundverticalscrollfactor value="0.008,0.035,0.042,0.052,0.07"/>
        <backgroundhorizontalscrollfactor value="0.04,0.08,0.12,0.17,0.3"/>
        <backgroundinitialbottomedgefromfloor value="438,435,425,415,-40"/>
    </Background>
    </Layers>
    <Player>
      <startx value="400"/>
      <starty value="400"/>
    </Player>
  </Properties>
</System>
""";

    /// <summary>legacy/PhonoJack/Beat/Content/ConfigFiles/GameLevels/Platformer/LevelData/SimpleLevel.xml (one line in the original).</summary>
    internal const string SimpleLevel = """
<?xml version="1.0" encoding="utf-8"?><Level><Properties><griddimensions width="17" height="6" /></Properties><LevelTileGrid><Row><tile index="3" rotation="1" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="2" rotation="0" /></Row><Row><tile index="2" rotation="1" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="2" rotation="0" /></Row><Row><tile index="2" rotation="3" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="2" rotation="0" /></Row><Row><tile index="2" rotation="1" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="3" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="1" rotation="0" /></Row><Row><tile index="2" rotation="1" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="2" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /></Row><Row><tile index="1" rotation="1" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="0" rotation="0" /><tile index="1" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /><tile index="13" rotation="0" /></Row></LevelTileGrid></Level>
""";
}
