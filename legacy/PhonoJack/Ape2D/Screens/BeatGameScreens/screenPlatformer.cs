//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.Components.GameScreen;
using Ape2D.Components.GameScreen.PlatformerComponents.LevelLayers;
using Ape2D.Components.GameScreen.PlatformerComponents.LevelObjects;
using Ape2D.Components.GameScreen.PlatformerComponents.LevelCharacters;
using Ape2D.CoreEngine.Game;
using Ape2D.EngineClasses;
using System.Xml;


namespace Ape2D.BeatGameScreens
{
    //Beat platform level, handles loading of level, inherits from gamescreen
    //Controls all objects on level
    public class screenPlatformer : GameScreen
    {
        //Temporary variables (clean later)
        int tempint = 0;
        float x = 1200;
        float y = 650;
        bool boolTemp = false;

        //System
        bool scroll; //if level is scrolling or not
        
        //File paths
        string apppath;
        string configxmlpath;

        //Level Objects
        ParralaxLayer parralaxbackgrounds; //our parralax background object
        TiledLevelLayer level; //our level object


        //Player Objects
        public PhonoJackPlatformer player; //Our player object
        public Sprite playersprite; //Our player sprite

        //Lists

        //Enemy Lists
        List<FlamerPlatormer> listFlamers = new List<FlamerPlatormer>();
        //Projectile Lists
        List<Projectile> listProjectiles = new List<Projectile>();
        static public List<Projectile> listProjectilesToAdd = new List<Projectile>();

        //Store player position in world and on screen, static so all can access them
        static public float playerWorldx;
        static public float playerWorldy;
        static public float playerScreenx;
        static public float playerScreeny;

        //Cleaned and Loaded Variables
        int worldwidth; //World width
        int worldheight; //World height
        float worldstartx = 100.0f; //startx
        float worldstarty = 100.0f; //starty

        //Layers

        //Foreground 1:1 scrolling with playing level
        bool isforeground;

        //Level Playing Layer Tile Array
        int[, ,] levelTileArray;
        int levelNumberTilesWide;
        int levelNumberTilesHigh;
        int levelNumberTileAttributes; //For each tile in the xml, how many attributes there are  //Currently is the tile index frame and rotation number
        int tilewidth;  //Playing layer tile dimensions
        int tileheight;
        string[] tilesheetfilenames;
        int numberoftilesheets;
        int[] numberoftilesonsheet;
        int tilesheetrows;
        int tilesheetcolumns;
        string[] tilemasksheetfilenames;

        //Scrolling Background
        int numberofbackgroundlayers; //Holds the number of background layers
        string[] backgroundfilenames; //Holds file name that each layer of the paralax bgs uses
        int[] backgroundnumtilesinlayer; //Holds the number of tiles each bg layer's repeating patern has
        int[] backgroundnumtileslayerwide; //How many tiles wide the bg layer's repeat grid is
        int[] backgroundnumtileslayerhigh; //How many tiles high the bg layer's repeat grid is
        int[] backgroundtilesheetwidth; //Width of the background tilesheets
        int[] backgroundtilesheetheight; //Height of the background tilesheets
        int[] backgroundinitialbottomedgefromfloor;//How far bottom of each scrolling layer is from 'floor' of map
        int[] backgroundtilewidth; //Width of Scrolling layer tile
        int[] backgroundtileheight; //Height of scrolling layer tile
        float[] backgroundverticalscrollfactor; //Horizontal scroll factors of bg layers
        float[] backgroundhorizontalscrollfactor; //Vertical scroll factors of bg layers
        int[, ,] backgroundtilegrids; //Holds the mini-grids of the backgrounds
        int backgroundtilegridmaxwidth; //Each mini-grid has a different dimension, but the 
        int backgroundtilegridmaxheight;//array that stores them all must have dimensions of the widest and highest grid
        int backgroundtilegridmaxnumtilesinlayer;//stores the highest number of tiles found in a mini-grid layer
        int[,] backgroundtilepositionx; //Pixel position of the top left corner of each background tile on tilesheet
        int[,] backgroundtilepositiony;

        //Background objects (Need to refine)
        int maxnumberofblimps = 200;
        Random rnd = new Random();
        BaseBackgroundObject[] blimps;
        int currentnumblimps = 0;
        int blimptiming = 100;


        //Constructor for scrolling platformer level
        public screenPlatformer(ref XmlDocument xml, ref string ap, ref string cp)
        {
            //REMEMBER YOU CANNOT LOAD ANY CONTENT WITHIN THE CONSTRUCTOR - THE PARENT ENGINE OF THE SCREEN IS LIKELY UNASSIGNED!!

            //TEMP
            blimps = new BaseBackgroundObject[maxnumberofblimps];

            apppath = ap;
            configxmlpath = cp;

            //XML Level Loader
            XmlReaderWriter xmlrw = new XmlReaderWriter();
            #region Load_Level_Data_From_XML
            //START THE MADNESS

            //Load the Level Array
            string xmldata = xmlrw.ReturnNodeValue(xml, "/System/Name/levelarrayxml");
            levelNumberTileAttributes = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/tile", "numberattributes"));

            System.IO.StreamReader streamreader = new System.IO.StreamReader(apppath + configxmlpath + "/GameLevels/Platformer/LevelData/" + xmldata + ".xml");
            XmlTextReader reader = new XmlTextReader(streamreader);

            int countx = -1;
            int county = -1;
            int index = 0;
            int rotation = 0;

            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element: // The node is an Element.
                        if (reader.Name == "Row")
                        {
                            countx = -1;
                            county++;
                        }
                        while (reader.MoveToNextAttribute()) // Read attributes.
                        {
                            switch (reader.Name)
                            {
                                case "width":
                                    levelNumberTilesWide = Convert.ToInt32(reader.Value);
                                    break;
                                case "height":
                                    levelNumberTilesHigh = Convert.ToInt32(reader.Value);
                                    levelTileArray = new int[levelNumberTilesWide, levelNumberTilesHigh, levelNumberTileAttributes];
                                    break;
                                case "index":
                                    index = Convert.ToInt32(reader.Value);
                                    countx++;
                                    break;
                                case "rotation":
                                    rotation = Convert.ToInt32(reader.Value);
                                    levelTileArray[countx, county, 0] = index;
                                    levelTileArray[countx, county, 1] = rotation;
                                    break;
                                default:
                                    break;
                            }
                        }
                        break;
                    case XmlNodeType.EndElement: //Display end of element.
                        System.Diagnostics.Debug.Write(reader.Name);
                        break;
                }
            }

            tilewidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/tile", "width"));
            tileheight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/tile", "height"));
            worldwidth = levelNumberTilesWide * tilewidth;
            worldheight = levelNumberTilesHigh * tileheight;

            //Scrolling
            scroll = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xml, "/System/Type/scrolling"));

            //Level Dimensions
            //worldwidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/level", "width"));
            //worldheight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/level", "height"));
            //levelNumberTilesWide = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/grid", "tileswide"));
            //levelNumberTilesHigh = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/grid", "tileshigh"));
            //levelNumberTileAttributes = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Dimension/tile", "numberattributes"));
            //Initialise the level array
            //levelTileArray = new int[levelNumberTilesWide, levelNumberTilesHigh, levelNumberTileAttributes];

            numberoftilesheets = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/tilesheets", "number"));
            tilesheetrows = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/tilesheets", "rows"));
            tilesheetcolumns = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/tilesheets", "columns"));
            tilesheetfilenames = new string[numberoftilesheets];
            tilesheetfilenames = xmlrw.ParseStringList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/tilesheets", "filenames"), numberoftilesheets);
            numberoftilesonsheet = new int[numberoftilesheets];
            numberoftilesonsheet = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/tilesheets", "numtilesonsheet"), numberoftilesheets);
            tilemasksheetfilenames = new string[numberoftilesheets];
            tilemasksheetfilenames = xmlrw.ParseStringList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/PlayingLayer/masksheets", "filenames"), numberoftilesheets);

            //Starting Position
            worldstartx = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Player/startx"));
            worldstarty = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Player/starty"));

            //Layer Properties

            //Foreground
            isforeground = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Foreground/isforeground"));

            //Background
            numberofbackgroundlayers = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/numberofbglayers"));
            backgroundfilenames = new string[numberofbackgroundlayers];
            backgroundfilenames = xmlrw.ParseStringList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundfilenames"), numberofbackgroundlayers);
            backgroundnumtilesinlayer = new int[numberofbackgroundlayers];
            backgroundnumtilesinlayer = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundnumtilesinlayer"), numberofbackgroundlayers);
            backgroundnumtileslayerwide = new int[numberofbackgroundlayers];
            backgroundnumtileslayerwide = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundlayernumbertileswide"), numberofbackgroundlayers);
            backgroundnumtileslayerhigh = new int[numberofbackgroundlayers];
            backgroundnumtileslayerhigh = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundlayernumbertileshigh"), numberofbackgroundlayers);
            backgroundtilesheetwidth = new int[numberofbackgroundlayers];
            backgroundtilesheetwidth = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilessheetwidth"), numberofbackgroundlayers);
            backgroundtilesheetheight = new int[numberofbackgroundlayers];
            backgroundtilesheetheight = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilesheetheight"), numberofbackgroundlayers);

            backgroundverticalscrollfactor = new float[5];
            backgroundverticalscrollfactor = xmlrw.ParseFloatList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundverticalscrollfactor"), numberofbackgroundlayers);
            backgroundhorizontalscrollfactor = new float[5];
            backgroundhorizontalscrollfactor = xmlrw.ParseFloatList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundhorizontalscrollfactor"), numberofbackgroundlayers);

            backgroundinitialbottomedgefromfloor = new int[5];
            backgroundinitialbottomedgefromfloor = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundinitialbottomedgefromfloor"), numberofbackgroundlayers);
            backgroundtilewidth = new int[5];
            backgroundtilewidth = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilewidth"), numberofbackgroundlayers);
            backgroundtileheight = new int[5];
            backgroundtileheight = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtileheight"), numberofbackgroundlayers);

            backgroundtilegridmaxwidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilegrids", "maxwidth"));
            backgroundtilegridmaxheight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilegrids", "maxheight"));
            backgroundtilegrids = new int[numberofbackgroundlayers, backgroundtilegridmaxheight, backgroundtilegridmaxwidth];//odd way round
            for (int i = 0; i < numberofbackgroundlayers; i++)
            {
                int[] lineargrid = new int[backgroundtilegridmaxwidth * backgroundtilegridmaxheight];
                lineargrid = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilegrids", "grid" + i.ToString()), backgroundtilegridmaxwidth * backgroundtilegridmaxheight);
                for (int j = 0; j < backgroundtilegridmaxwidth; j++)
                {
                    for (int k = 0; k < backgroundtilegridmaxheight; k++)
                    {
                        backgroundtilegrids[i, k, j] = lineargrid[(j * backgroundtilegridmaxwidth) + k];
                    }
                }
            }

            backgroundtilegridmaxnumtilesinlayer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilegrids", "maxnum"));
            backgroundtilepositionx = new int[numberofbackgroundlayers, backgroundtilegridmaxnumtilesinlayer];
            backgroundtilepositiony = new int[numberofbackgroundlayers, backgroundtilegridmaxnumtilesinlayer];

            for (int i = 0; i < numberofbackgroundlayers; i++)
            {
                int[] singlegrid = new int[backgroundtilegridmaxnumtilesinlayer];
                singlegrid = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilesheetpositionsx", "grid" + i.ToString()), backgroundtilegridmaxnumtilesinlayer);
                for (int j = 0; j < backgroundtilegridmaxnumtilesinlayer; j++) backgroundtilepositionx[i, j] = singlegrid[j];
                singlegrid = xmlrw.ParseIntegerList(xmlrw.ReturnNodeValue(xml, "/System/Properties/Layers/Background/backgroundtilesheetpositionsy", "grid" + i.ToString()), backgroundtilegridmaxnumtilesinlayer);
                for (int j = 0; j < backgroundtilegridmaxnumtilesinlayer; j++) backgroundtilepositiony[i, j] = singlegrid[j];
            }




            //STOP THE MADNESS
            #endregion Load_Level_Data_From_XML
            xmlrw = null;
        }

        protected override void Load()
        {
            //Temp Sprite (the cross hair pointer)
            //-------------------------
            playersprite = new Sprite(0, 0, "Content\\Random\\target", true);
            AddComponent(playersprite);
            //-------------------------


            //Initialise player
            player = new PhonoJackPlatformer(0, ref worldwidth, ref worldheight, ref Engine.ResolutionX, ref Engine.ResolutionY, ref worldstartx, ref worldstarty,
                                                        ref apppath, ref configxmlpath);
                                            //0 is the pad number to use
            AddComponent(player);

            float b = 300.0f;
            float c = 300.0f;
            FlamerPlatormer fr = new FlamerPlatormer(ref worldwidth, ref worldheight, ref Engine.ResolutionX, ref Engine.ResolutionY, ref b, ref c, ref apppath, ref configxmlpath);
            AddComponent(fr);

            //Update Static World Position Variables
            level = new TiledLevelLayer(ref scroll, ref worldwidth, ref worldheight, ref tilesheetfilenames, ref numberoftilesonsheet, ref numberoftilesheets,
                                        ref tilesheetrows, ref tilesheetcolumns, ref tilewidth, ref tileheight, ref levelNumberTilesWide, ref levelNumberTilesHigh, ref levelTileArray,
                                        ref Engine.ResolutionX, ref Engine.ResolutionY);
            AddComponent(level);
            level.DrawOrder = 2;

            //Load up the mask tiles into the collisioncalculator
            Engine.canvasGame.collisionCalculator.LoadTileMasks(ref numberoftilesheets, ref numberoftilesonsheet, ref tilesheetrows, ref tilesheetcolumns, ref tilewidth, ref tileheight,
                                                        ref levelTileArray, ref worldwidth, ref worldheight, ref tilemasksheetfilenames, Engine);

            parralaxbackgrounds = new ParralaxLayer(ref worldwidth, ref worldheight, ref  numberofbackgroundlayers, ref backgroundfilenames, ref backgroundnumtilesinlayer,
                                                    ref backgroundnumtileslayerhigh, ref backgroundnumtileslayerwide, ref backgroundtilesheetwidth, ref backgroundtilesheetheight,
                                                    ref backgroundtilegrids, ref backgroundtilepositionx, ref backgroundtilepositiony,
                                                    ref backgroundverticalscrollfactor, ref backgroundhorizontalscrollfactor, ref  backgroundinitialbottomedgefromfloor,
                                                    ref backgroundtilewidth, ref backgroundtileheight, ref Engine.ResolutionX, ref Engine.ResolutionY);
            AddComponent(parralaxbackgrounds);
            parralaxbackgrounds.DrawOrder = 0;

            //Add Level Objects
            LoadLevelObjects();

            //Initialise the projectile loader
            Engine.canvasGame.projectileLoader.LoadProjectileTexturesAndReferenceList(Engine);

            base.Load();
        }

        //Update override
        public override void UpdateComponents(ref GameTime gameTime)
        {
            //move my cursor around
            if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.RightShoulder))
            {
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadLeft)) x -= 5;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadRight)) x += 5;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadUp)) y -= 5;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadDown)) y += 5;
            }
            else
            {
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadLeft)) x -= 1;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadRight)) x += 2;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadUp)) y -= 1;
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadDown)) y += 1;
            }
            if (x < 0) x = 0;
            if (x >= Engine.ResolutionX) x = Engine.ResolutionX - 1;
            if (y < 0) y = 0;
            if (y >= Engine.ResolutionY) y = Engine.ResolutionY - 1;
            playersprite.ScreenX = x;
            playersprite.ScreenY = y;
            if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.X)) System.Diagnostics.Debug.WriteLine(Engine.canvasGame.CollisionCalculator.ReturnCollisionPoint(ref x, ref y).ToString());


            //Store player world and screen x and ys into variable of screenPlatformer
            playerWorldx = player.WorldX;
            playerWorldy = player.WorldY;
            playerScreenx = player.ScreenX;
            playerScreeny = player.ScreenY;

            ManageWorldObjectsAndCollisions();


            //exit on button press
            if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Back) || Engine.inputHandler.IsKeyBoardKeyPressed(Keys.Escape)) { exitgame = true; }
            base.UpdateComponents(ref gameTime);
        }

        private void AddBlimp()
        {
            tempint = rnd.Next(blimptiming);
            if (tempint == 1 && currentnumblimps < maxnumberofblimps)
            {
                blimps[currentnumblimps] = new BaseBackgroundObject(0.0f, 0.0f, worldwidth, worldheight, Engine.ResolutionX, Engine.ResolutionY, 1.0f, 0.0f, "Content\\BackgroundObjects\\Dstrip1", 13, 0.5f, 0.5f, 150, Color.White, SpriteEffects.None);
                AddComponent(blimps[currentnumblimps]);
                blimps[currentnumblimps].DrawOrder = 1;
                currentnumblimps++;
            }
        }


        private void ManageWorldObjectsAndCollisions()
        {
            //temporary projectile code
            //Check if we need to add projectiles
            if (listProjectilesToAdd.Count > 0)
            {
                for (int i = 0; i < listProjectilesToAdd.Count; i++)
                {
                    //This projectile as component
                    AddComponent(listProjectilesToAdd[i]);
                    listProjectilesToAdd[i].DrawOrder = 3;
                    //Add to our list of projectiles
                    listProjectiles.Add(listProjectilesToAdd[i]);
                }

                //Clear the 'projectiles to add' list
                listProjectilesToAdd.Clear();
            }
            //Check for dead bullets and remove appropriately
            if(listProjectiles.Count > 0)
            {
                do
                {
                    boolTemp = true;

                    for (int i = 0; i < listProjectiles.Count; i++)
                    {
                        if (!listProjectiles[i].Alive)
                        {
                            RemoveComponent(listProjectiles[i]);
                            listProjectiles.RemoveAt(i);
                            boolTemp = false;
                            break;
                        }
                    }

                } while (!boolTemp);
            }

            //temp blimp code
            AddBlimp();
            for (int i = 0; i < currentnumblimps; i++)
            {
                blimps[i].CentreScreenWorldX = level.CentreScreenWorldX;
                blimps[i].CentreScreenWorldY = level.CentreScreenWorldY;

                if (!blimps[i].IsAlive)
                {
                    RemoveComponent(blimps[i]);
                    blimps[i] = null;
                    currentnumblimps--;
                }
            }
            //Resuffle array
            //Check and reorder the array (make sure we have all the suits in order so dont hit nulls
            for (int j = 0; j < currentnumblimps; j++)
            {
                boolTemp = false;
                do
                {
                    if (blimps[j] != null)
                    {
                        boolTemp = true;
                    }
                    else
                    {
                        tempint = 1;
                        //Now find one to fill
                        do
                        {
                            if (blimps[j + tempint] != null)
                            {
                                //Copy and make null
                                blimps[j] = blimps[j + tempint];
                                blimps[j + tempint] = null;
                                boolTemp = true;
                            }
                            else
                            {
                                tempint++;
                            }

                        } while (!boolTemp);
                    }

                } while (!boolTemp);

            }

            
            //Temporary Flamer Code

            //Check for flamers dead, remove if so
            for (int i = 0; i < listFlamers.Count; i++)
            {
                if (!listFlamers[i].Alive) listFlamers.RemoveAt(i);
            }
        }

        private void LoadLevelObjects()
        {
            //Flamer

            //Now check the xml level objects file and load the flamers we need
            //temppositions for the flamers
            float tempstartx;
            float tempstarty;

            //Load PhonoJack Configuration
            //Create XML Reader/Writer
            XmlReaderWriter xmlrw = new XmlReaderWriter();
            //Create XML Document and Load settings
            XmlDocument xmldoc = new XmlDocument();

            xmldoc.Load(apppath + configxmlpath + "/GameLevels/Platformer/LevelData/SimpleLevelObjects.xml");


            XmlNodeList flamernodes = xmldoc.SelectNodes("/Objects/Enemies/Flamers/flamer");
            foreach (XmlNode node in flamernodes)
            {
                tempstartx = xmlrw.ParseFloat(node.Attributes["worldx"].Value);
                tempstarty = xmlrw.ParseFloat(node.Attributes["worldy"].Value);

                FlamerPlatormer flamer = new FlamerPlatormer(ref worldwidth, ref worldheight, ref Engine.ResolutionX, ref Engine.ResolutionY,
                                                                        ref tempstartx, ref tempstarty, ref apppath, ref configxmlpath);
                AddComponent(flamer);
                listFlamers.Add(flamer);
            }

        }

        //Properties (not sure how many of these needed, world height etc...)
        public bool IsForeGround { get { return isforeground; } }
        public int WorldWidth { get { return worldwidth; } }
        public int Worldheight { get { return worldheight; } }
    }
}
