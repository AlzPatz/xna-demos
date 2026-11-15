//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Ape2D.CoreEngine.Game;
using Ape2D.BeatGameScreens;

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelLayers
{
    //Level component..either background layer, level or foreground layer...
    public class TiledLevelLayer : BaseComponent
    {
        //temp
        bool tempbool;
        int count = 0;
        int pixelcount = 0;

        bool boolX = false;
        bool boolY = false;
        int currentrowtop;
        int currentcolumnleft;
        int currentcolumn;
        int currentrow;

        //Grid 
        uint NULL = 10;

        //Level variables
        int layertype;
        bool scrolling;
        int worldwidth;
        int worldheight;
        int screenwidth;
        int screenheight;

        string[] filename;

        int numoftilesheets;
        int[] numtilesonsheet;

        int numoftiles;

        int tilewidth;
        int tileheight;
        int numtilesheetrows;
        int numtilesheetcolumns;

        int[,,] leveltilearray;

        int levelnumberoftileswide;
        int levelnumberoftileshigh;

        
        //Playervariables
        float playerworldpositionx;
        float playerworldpositiony;
        float playerscreenpositionx;
        float playerscreenpositiony;

        //What point on world the centre of the screen corresponds to
        float centrescreenworldx;
        float centrescreenworldy;

        //When drawing the frames this is the top x and top y of the frames
        int topleftLevelTileRow; //which tile of level array is top left of screen in?
        int topleftLevelTileColumn;
        float topleftTileX; //Where abouts on the tile top left tile is top left point of screen
        float topleftTileY;

        //Tile Textures
        Texture2D[] tileTextures;

        //SpriteEffects Object
        SpriteEffects seffects = new SpriteEffects(); //Stores the current sprite effect for each drawn tile

        //Calculation Variables
        int x;
        int y;

        //Level layer
        public TiledLevelLayer(ref bool scroll, ref int ww, ref int wh, ref string[] fnameTileSheet, ref int[] numTilesOnSheet, ref int numTileSheets, ref int tileSheetRows,
                                            ref int tileSheetColumns, ref int tileWidth, ref int tileHeight, ref int lvlNumTilesWide, ref int lvlNumTilesHigh
                                            , ref int[,,] lvlTileArray, ref int resx, ref int resy)
        {
            scrolling = scroll;

            worldwidth = ww;
            worldheight = wh;

            numoftilesheets = numTileSheets;
            filename = new string[numoftilesheets];
            for (int i = 0; i < numTileSheets; i++) filename[i] = fnameTileSheet[i];

            numtilesonsheet = numTilesOnSheet;

            numtilesheetrows = tileSheetRows;
            numtilesheetcolumns = tileSheetColumns;

            tilewidth = tileWidth;
            tileheight = tileHeight;

            numoftiles = 0;
            for (int i = 0; i < numTileSheets; i++) numoftiles += numTilesOnSheet[i]; //Calculate number of tiles in total

            levelnumberoftileswide = lvlNumTilesWide;
            levelnumberoftileshigh = lvlNumTilesHigh;

            leveltilearray = lvlTileArray;

            screenwidth = resx;
            screenheight = resy;
        }

        //Load
        protected override void Load()
        {
                //Load the Texture Tiles sheets into large textures, before we pull off the smaller textures
                Texture2D[] tilesheetTextures = new Texture2D[numoftilesheets];
                for (int i = 0; i < numoftilesheets; i++)
                {
                    //need to pull out the levelone bit with paths etc
                    tilesheetTextures[i] = Parent.Engine.Content.Load<Texture2D>("Content" + filename[i]);
                    //Then we can unload these large textures...maybe the tilesheettextures going out of scope after this method will do that...or might have to 
                    //manually do it
                }

                //Asign size of texture array
                tileTextures = new Texture2D[numoftiles];

                //Create a render target
                //RenderTarget2D rtarget = new RenderTarget2D(Parent.Engine.GraphicsDevice, tilewidth, tileheight, 1, Parent.Engine.GraphicsDevice.DisplayMode.Format);
           
                //Create temporary colour arrays to hold our tilesheet
                Color[] tilesheetpixels1D = new Color[(numtilesheetcolumns * tilewidth) * (numtilesheetrows * tileheight)];
                Color[,] tilesheetpixels2D = new Color[numtilesheetcolumns * tilewidth, numtilesheetrows * tileheight];
                Color[] tileToCopy1D = new Color[tilewidth * tileheight];
                
                //Load the tile textures into the linear tile texture array from the tilesheets
                count = 0;
                for (int sheet = 0; sheet < numoftilesheets; sheet++)
                {
                    //New sheet, save the tilesheettexture data into arrays
                    tilesheetTextures[sheet].GetData<Color>(tilesheetpixels1D);
                    //Now save them into 2d array

                    for (int j = 0; j < numtilesheetrows * tileheight; j++)
                    {
                        for (int i = 0; i < numtilesheetcolumns * tilewidth; i++)
                        {
                            tilesheetpixels2D[i, j] = tilesheetpixels1D[(j * (numtilesheetcolumns * tilewidth)) + i];
                            //System.Diagnostics.Debug.WriteLine(tilesheetpixels2D[i, j].ToString());
                        }
                    }

                    //Now we cycle through the number of tiles that the tile sheets have and we copy data across into the texture
                    for (int tilerow = 0; tilerow < numtilesheetrows; tilerow++)
                    {
                        for (int tilecolumn = 0; tilecolumn < numtilesheetcolumns; tilecolumn++)
                        {
                            pixelcount = 0;
                            for (int py = tilerow * tileheight; py < (tilerow * tileheight) + tileheight; py++)
                            {
                                for (int px = tilecolumn * tilewidth; px < (tilecolumn * tilewidth) + tilewidth; px++)
                                {
                                    tileToCopy1D[pixelcount] = tilesheetpixels2D[px, py];
                                    pixelcount++;
                                }
                            }
                            tileTextures[count] = new Texture2D(Parent.Engine.GraphicsDevice, tilewidth , tileheight);
                            tileTextures[count].SetData<Color>(tileToCopy1D);

                            count++; //move along one in our array
                            //make sure we havent run out of textures on our sheet
                            if ((tilerow * numtilesheetcolumns) + tilecolumn >= numtilesonsheet[sheet] - 1)
                            {
                                //Wil just drop us out of the for loops
                                tilerow = numtilesheetrows;
                                tilecolumn = numtilesheetcolumns;
                            }
                        }
                    }
                }

                for (int i = 0; i < numoftilesheets; i++) tilesheetTextures[i].Dispose();
                //Try and garbage up the used up variables
        }


        public override void Update(ref GameTime gameTime)
        {
            UpdateWorldAndScreenPositionVariables();
            CalculateFocalPointOfView(); //Find the centre of the screen
            CalculateTopLeftTileAndPosition(); //Work out on which tile in the level array the top left of the screen points to, including position on the tile.

            base.Update(ref gameTime);
        }

        private void UpdateWorldAndScreenPositionVariables()
        {
            //Pull our static variables from the screenPlatformer. Dirty, but only way I can see (Parent. accesses gamescreen and engine, must make static
            //to see stuff from screenPlatformer
            playerworldpositionx = screenPlatformer.playerWorldx;
            playerworldpositiony = screenPlatformer.playerWorldy;
            playerscreenpositionx = screenPlatformer.playerScreenx;
            playerscreenpositiony = screenPlatformer.playerScreeny;
        }

        private void CalculateTopLeftTileAndPosition()
        {
            //Find the level array tile the top left of the screen corresponds to
            x = (int)(centrescreenworldx - (screenwidth / 2));
            y = (int)(centrescreenworldy - (screenheight / 2));


            if (Parent.engine.inputHandler.IsGamePadButtonPressed(0, Buttons.X)) System.Diagnostics.Debug.WriteLine(x.ToString() + "," + y.ToString());
            //Check the x axis
            count = 0;
            tempbool = false;
            do
            {
                if (x >= 0 && x < tilewidth)
                {
                    topleftLevelTileColumn = count;
                    topleftTileX = x;
                    tempbool = true;
                }
                else x -= tilewidth;
                count++;

            } while (!tempbool);

            //Check the y axis
            count = 0;
            tempbool = false;
            do
            {
                if (y >= 0 && y < tileheight)
                {
                    topleftLevelTileRow = count;
                    topleftTileY = y;
                    tempbool = true;
                }
                else y -= tilewidth;
                count++;

            } while (!tempbool);

            if (Parent.engine.inputHandler.IsGamePadButtonPressed(0, Buttons.X)) System.Diagnostics.Debug.WriteLine(x.ToString() + "," + y.ToString());
        }

        public override void Draw(ref GameTime gameTime)
        {
            //Start spritebatch
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);

                    if (scrolling)
                    {
                      
                        //So to draw the level we start at the top left corner of the screen an draw across and down until the screen is full
                        boolY = false; //Turns true once all the rows of tiles have been drawn
                        boolX = false; //Turns true once all the columns of a row have been draw

                        currentcolumn = topleftLevelTileColumn;
                        currentrow = topleftLevelTileRow;
                        currentcolumnleft = 0;
                        currentrowtop = 0;

                        do
                        {
                            boolX = false;
                            currentcolumnleft = 0;
                            currentcolumn = topleftLevelTileColumn;

                            do
                            {
                                //Check if we are at the top row
                                if (currentrowtop == 0)
                                {
                                    //Check we are at the very left
                                    if (currentcolumnleft == 0)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, 0),
                                                           new Rectangle((int)topleftTileX, (int)topleftTileY, (int)(tilewidth - topleftTileX), (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                           new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, 0),
                                                                    new Rectangle((int)0, (int)topleftTileY, (int)(tilewidth - topleftTileX), (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, 0),
                                                                    new Rectangle((int)topleftTileX, (int)0, (int)(tilewidth - topleftTileX), (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, 0),
                                                                    new Rectangle(0, 0, (int)(tilewidth - topleftTileX), (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }
                                    }
                                    //Else check if we are at the very end of the row
                                    else if (currentcolumnleft + tilewidth >= screenwidth)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                       new Rectangle(0, (int)topleftTileY, screenwidth - currentcolumnleft, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                       new Rectangle(tilewidth - (screenwidth - currentcolumnleft), (int)topleftTileY, screenwidth - currentcolumnleft, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                       new Rectangle(0, 0, screenwidth - currentcolumnleft, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                       new Rectangle(tilewidth - (screenwidth - currentcolumnleft), 0, screenwidth - currentcolumnleft, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                        //Have reached the end of the row
                                        boolX = true;
                                    }
                                    //In middle of row
                                    else
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                                    new Rectangle(0, (int)topleftTileY, tilewidth, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                                    new Rectangle(0, (int)topleftTileY, tilewidth, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                                    new Rectangle(0, 0, tilewidth, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, 0),
                                                                    new Rectangle(0, 0, tilewidth, (int)(tileheight - topleftTileY)), Color.White, 0.0f,
                                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                    }
                                }
                                //Check if we are on the bottom row
                                else if (currentrowtop + tileheight >= screenheight)
                                {
                                    //Check we are at the very left
                                    if (currentcolumnleft == 0)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                        new Rectangle((int)topleftTileX, 0, (int)(tilewidth - topleftTileX), (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                         new Rectangle(0, 0, (int)(tilewidth - topleftTileX), (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                         new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                          new Rectangle((int)topleftTileX, tileheight - ((int)(screenheight - currentrowtop)), (int)(tilewidth - topleftTileX), (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                          new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                          new Rectangle(0, tileheight - ((int)(screenheight - currentrowtop)), (int)(tilewidth - topleftTileX), (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                          new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }


                                    }
                                    //Else check if we are at the very end of the row
                                    else if (currentcolumnleft + tilewidth >= screenwidth)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                       new Rectangle(0, 0, screenwidth - currentcolumnleft, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                      new Rectangle(tilewidth - (screenwidth - currentcolumnleft), 0, screenwidth - currentcolumnleft, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                      new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                        new Rectangle(0, tileheight - (screenheight - currentrowtop), screenwidth - currentcolumnleft, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                        new Rectangle(tilewidth - (screenwidth - currentcolumnleft), tileheight - (screenheight - currentrowtop), screenwidth - currentcolumnleft, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                        //Have reached the end of the row
                                        boolX = true;
                                        boolY = true; //Get outta there
                                    }
                                    //In middle of row
                                    else
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                           new Rectangle(0, 0, tilewidth, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                           new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                        new Rectangle(0, 0, tilewidth, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                          new Rectangle(0, tileheight - (screenheight - currentrowtop), tilewidth, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                          new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                          new Rectangle(0, tileheight - (screenheight - currentrowtop), tilewidth, (int)(screenheight - currentrowtop)), Color.White, 0.0f,
                                                          new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                    }

                                }
                                //We are therefore not near the edges so just draw middle tiles
                                else
                                {
                                    //Check we are at the very left
                                    if (currentcolumnleft == 0)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);

                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                    new Rectangle((int)topleftTileX, 0, (int)(tilewidth - topleftTileX), tileheight), Color.White, 0.0f,
                                                    new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                     new Rectangle(0, 0, (int)(tilewidth - topleftTileX), tileheight), Color.White, 0.0f,
                                                     new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                                                                        new Rectangle((int)topleftTileX, 0, (int)(tilewidth - topleftTileX), tileheight), Color.White, 0.0f,
                                                                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(0, currentrowtop),
                                                                                                        new Rectangle(0, 0, (int)(tilewidth - topleftTileX), tileheight), Color.White, 0.0f,
                                                                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                    }
                                    //Else check if we are at the very end of the row
                                    else if (currentcolumnleft + tilewidth >= screenwidth)
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                       new Rectangle(0, 0, screenwidth - currentcolumnleft, tileheight), Color.White, 0.0f,
                                                       new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                      new Rectangle(tilewidth - (screenwidth - currentcolumnleft), 0, screenwidth - currentcolumnleft, tileheight), Color.White, 0.0f,
                                                      new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                        new Rectangle(0, 0, screenwidth - currentcolumnleft, tileheight), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                        new Rectangle(tilewidth - (screenwidth - currentcolumnleft), 0, screenwidth - currentcolumnleft, tileheight), Color.White, 0.0f,
                                                        new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }

                                        //Have reached the end of the row
                                        boolX = true;
                                    }
                                    //In middle of row
                                    else
                                    {
                                        seffects = ReturnSpriteEffects(ref leveltilearray[currentcolumn, currentrow, 1]);
                                        //Draw our top left tile
                                        if (leveltilearray[currentcolumn, currentrow, 0] < numoftiles)
                                        {
                                            //SWITCH NOT NEEDED!! ALL SAME
                                            switch (leveltilearray[currentcolumn, currentrow, 1])
                                            {
                                                case 0:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                         new Rectangle(0, 0, tilewidth, tileheight), Color.White, 0.0f,
                                                         new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 1:

                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                         new Rectangle(0, 0, tilewidth, tileheight), Color.White, 0.0f,
                                                         new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 2:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                           new Rectangle(0, 0, tilewidth, tileheight), Color.White, 0.0f,
                                                           new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                                case 3:
                                                    Parent.Engine.SpriteBatch.Draw(tileTextures[leveltilearray[currentcolumn, currentrow, 0]], new Vector2(currentcolumnleft, currentrowtop),
                                                           new Rectangle(0, 0, tilewidth, tileheight), Color.White, 0.0f,
                                                           new Vector2(0, 0), 1.0f, seffects, 1.0f);
                                                    break;
                                            }
                                        }
                                    }
                                }

                                //Add one to our column

                                if (currentcolumnleft == 0)
                                {
                                    currentcolumnleft = (int)(tilewidth - topleftTileX);
                                }
                                else
                                {
                                    currentcolumnleft += tilewidth;
                                }
                                currentcolumn++;

                            } while (!boolX);

                            //Add one to the row we are on 
                            if (currentrowtop == 0)
                            {
                                currentrowtop = (int)(tileheight - topleftTileY);
                            }
                            else
                            {
                                currentrowtop += tileheight;
                            }
                            currentrow++;

                        } while (!boolY);

                    }
                    else
                    {
                        //Only One Texture so draw that in top left
                        Parent.Engine.SpriteBatch.Draw(tileTextures[0], new Vector2(0, 0), Color.White);
                    }


            //End spritebatch 
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.End();

            //Set back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
            if (!Parent.Only2D) resetRenderStates();
            //Then run the component draw code - not needed as empty...

            base.Draw(ref gameTime);
        }

        //Return the sprite effect corresponding to an integer
        private SpriteEffects ReturnSpriteEffects(ref int i)
        {
            if (i == 0) return SpriteEffects.None;
            else if (i == 1) return SpriteEffects.FlipHorizontally;
            else if (i == 2) return SpriteEffects.FlipVertically;
            else
            {
                return SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically;
            }
        }

        private void CalculateFocalPointOfView()
        {
            if (playerscreenpositionx == screenwidth / 2) centrescreenworldx = playerworldpositionx;
            else
            {
                if (playerscreenpositionx < screenwidth / 2) centrescreenworldx = playerworldpositionx + ((screenwidth / 2) - playerworldpositionx);
                else
                {
                    centrescreenworldx = playerworldpositionx - (playerscreenpositionx - (screenwidth / 2));
                }
            }

            if (playerscreenpositiony == screenheight / 2) centrescreenworldy = playerworldpositiony;
            else
            {
                if (playerscreenpositiony < screenheight / 2) centrescreenworldy = playerworldpositiony + ((screenheight / 2) - playerworldpositiony);
                else
                {
                    centrescreenworldy = playerworldpositiony - (playerscreenpositiony - (screenheight / 2));
                }
            }

            //System.Diagnostics.Debug.WriteLine("PX: " + playerscreenpositionx.ToString() + " LX: " + centrescreenworldx.ToString() + " PY: " + playerscreenpositiony.ToString() + " LY: " + centrescreenworldy.ToString());
        }


        //Sets back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
        private void resetRenderStates()
        {
            Parent.Engine.GraphicsDevice.RenderState.DepthBufferEnable = true;
            Parent.Engine.GraphicsDevice.RenderState.AlphaBlendEnable = false;
            Parent.Engine.GraphicsDevice.RenderState.AlphaTestEnable = false;
        }

        public float WorldX
        {
            set { playerworldpositionx = value; }
        }
        public float WorldY
        {
            set { playerworldpositiony = value; }
        }
        public float PlayerScreenX
        {
            set { playerscreenpositionx = value; }
        }
        public float PlayerScreenY
        {
            set { playerscreenpositiony = value; }
        }
           public float CentreScreenWorldX
        {
            get { return centrescreenworldx; }
        }
        public float CentreScreenWorldY
        {
            get { return centrescreenworldy; }
        }
    }
}
