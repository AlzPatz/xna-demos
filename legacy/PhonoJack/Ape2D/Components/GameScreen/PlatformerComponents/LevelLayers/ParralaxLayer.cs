//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Ape2D.CoreEngine.Game;
using Ape2D.BeatGameScreens;

//BIG TO DO : NEED TO CHECK DEPENDENCY ON FRAMEWIDTH AS RESOLUTIONX etc. DIDNT REALISE HAD BEEN USING ONE FOR THE OTHER. FINE IF ALL FRAMES 1280x720, BUT IF WANT
//SQAURE POWER FRAMES OR OTHERS, NEEDS TO BE CHANGED (THINK MIGHT BE OK, SCREENW etc)

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelLayers
{
    //Level component..either background layer, level or foreground layer...
    public class ParralaxLayer : BaseComponent
    {
        //Variables
        //========================
        int numParLayers; //Holds number of parralax layers

        string[] layerTileSheetFilename; //Holds file name of layer sheets (can all use the same on)
        Texture2D[,] tileTextures; // Holds all the textures for each layer

        float[] layerVerticalScrollFactors; //Holds a value for each layer
        float[] layerHorizontalScrollFactors;
        int[] layerInitialBottomEdges; //Holds distance from bottom of world the bottom edge lines up when no scroll
        int[] layerScreenBottomEdges; //Screen coordinates of bottom edges used incalculation 

        int[] layerTileWidth; //tile dimensions
        int[] layerTileHeight;

        int[] layerNumTilesHigh; //how many tiles high and wide is the repeatable bit of layer
        int[] layerNumTilesWide;

        int[, ,] layerTilePositionGrid; //Holds which tile goes where in the repeatable bit of background

        int[] numTilesInLayer;  //Holds the number of tiles in each layer

        int[] tileSheetWidth; //Holds the dimension of each tile sheet we are loading
        int[] tileSheetHeight;

        int[,] layerTileSheetPosX; //The X and Y top left corners of each tile on the sheet
        int[,] laterTileSheetPosY;

        int[] layerLeftEdgeTile; //Holds the layer tile that corresponds to the very edge of the screen
        int[] layerLeftEdgeX; //Holds how far into the first tile the very left edge of the screen is
        bool[,] layerTilesVisible; //holds if the tiles of a layer are visible (i.e could be too far and off the screen vertically)
        int[,] layerTileTopY; //Holds the top y position of each of the frames to draw
        int[,] layerTileHeightToDraw; //Holds the height of the portion of each tile to draw
        int[,] layerTileYToDrawFrom; //Holds how far down the tile to start drawing

        //Playervariables
        float playerworldpositionx;
        float playerworldpositiony;
        float playerscreenpositionx;
        float playerscreenpositiony;

        //What point on world the centre of the screen corresponds to
        float centrescreenworldx;
        float centrescreenworldy;

        //Level variables
        int worldwidth;
        int worldheight;
        int screenwidth;
        int screenheight;

        //SpriteEffects Object
        SpriteEffects seffects = new SpriteEffects(); //Stores the current sprite effect for each drawn tile

        //temp
        int pixelcount = 0;
        int tempx = 0;
        bool tempbool = false;
        bool tempboolfirst = false;
        int count = 0;
         
        //Calculation Variables
        int x;
        int y;

        //========================


        //Parralax Scrolling layer Constructor
        public ParralaxLayer(ref int ww, ref int wh, ref int numLayers, ref string[] fNames, ref int[] numOfTilesInLayer, ref int[] numLayerTilesHigh, ref int[] numLayerTilesWide, ref int[] tSheetW,
                            ref int[] tSheetH, ref int[, ,] tileGrids, ref int[,] tilePosOnSheetX, ref int[,] tilePosOnSheetY,
                            ref float[] VscrollFactors, ref float[] HscrollFactors, ref int[] initalBottomEdgeDistanceFromFloor, ref int[] tileW, ref int[] tileH, ref int resX, ref int resY)
        {
            worldwidth = ww;
            worldheight = wh;

            //How many layers there are and the filenames for the tilesheets to use
            numParLayers = numLayers;
            layerTileSheetFilename = fNames;

            tileSheetWidth = tSheetW;
            tileSheetHeight = tSheetH;

            numTilesInLayer = numOfTilesInLayer;
            layerNumTilesHigh = numLayerTilesHigh;
            layerNumTilesWide = numLayerTilesWide;

            layerTilePositionGrid = tileGrids;

            layerTileSheetPosX = tilePosOnSheetX;
            laterTileSheetPosY = tilePosOnSheetY;

            layerVerticalScrollFactors = VscrollFactors;
            layerHorizontalScrollFactors = HscrollFactors;

            layerInitialBottomEdges = initalBottomEdgeDistanceFromFloor;
            layerScreenBottomEdges = new int[numParLayers];

            layerTileWidth = tileW;
            layerTileHeight = tileH;

            int highest = 0;
            for (int i = 0; i < numParLayers; i++)
                if (numTilesInLayer[i] > highest) highest = (numTilesInLayer[i]);
            tileTextures = new Texture2D[numParLayers, highest]; //Makes Texture array large enough to handle the layer with the most textures

            layerLeftEdgeTile = new int[numParLayers];
            layerLeftEdgeX = new int[numParLayers];
            layerTilesVisible = new bool[numParLayers, highest]; //set to highest any of the layers has
            layerTileTopY = new int[5, highest];
            layerTileHeightToDraw = new int[5, highest];
            layerTileYToDrawFrom = new int[5, highest];
            screenwidth = resX;
            screenheight = resY;
        }



        //Load
        protected override void Load()
        {
            //Load all of our Tiles into seperate texture array

            for (int layer = 0; layer < numParLayers; layer++)
            {
                //For each layer
                Texture2D tempTileTexture = Parent.Engine.Content.Load<Texture2D>("Content/" + layerTileSheetFilename[layer]);

                //Create temporary colour arrays to hold our tilesheet
                Color[] tilesheetpixels1D = new Color[tileSheetWidth[layer] * tileSheetHeight[layer]];
                Color[,] tilesheetpixels2D = new Color[tileSheetWidth[layer], tileSheetHeight[layer]];
                Color[] tileToCopy1D = new Color[layerTileWidth[layer] * layerTileHeight[layer]];

                //Load the tilesheet texture into the 1D array
                tempTileTexture.GetData<Color>(tilesheetpixels1D);

                //Now put the 1D data into a 2D array
                for (int j = 0; j < tileSheetHeight[layer]; j++)
                {
                    for (int i = 0; i < tileSheetWidth[layer]; i++)
                    {
                        tilesheetpixels2D[i, j] = tilesheetpixels1D[(j * tileSheetWidth[layer]) + i];
                    }
                }

                //Now copy each tile section into tileToCopy1D and paste that into the relevant TextureArray
                for (int tile = 0; tile < numTilesInLayer[layer]; tile++)
                {
                    pixelcount = 0;
                    for (int py = laterTileSheetPosY[layer, tile]; py < laterTileSheetPosY[layer, tile] + layerTileHeight[layer]; py++)
                    {
                        for (int px = layerTileSheetPosX[layer, tile]; px < layerTileSheetPosX[layer, tile] + layerTileWidth[layer]; px++)
                        {
                            tileToCopy1D[pixelcount] = tilesheetpixels2D[px, py];
                            pixelcount++;
                        }
                    }

                    //Save extracted data to texture
                    tileTextures[layer, tile] = new Texture2D(Parent.Engine.GraphicsDevice, layerTileWidth[layer], layerTileHeight[layer]);
                    tileTextures[layer, tile].SetData<Color>(tileToCopy1D);
                }
            }

        }



        public override void Update(ref GameTime gameTime)
        {
            //Grab the world and screen x and ys of the player
            UpdateWorldAndScreenPositionVariables();
            CalculateFocalPointOfView(); //Find the centre of the screen
            CalculateLayerEdgesAndPositions(); //Find scrolled world and screen coords of the bottom edge of each layer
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

        private void CalculateLayerEdgesAndPositions()
        {
            //Calculate the world y value of the bottom of the screen
            y = (int)(centrescreenworldy + (screenheight / 2));
            x = (int)(centrescreenworldx - (screenwidth / 2));

            //if (Parent.Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.DPadDown)) System.Diagnostics.Debug.WriteLine("y : " + centrescreenworldy.ToString());

            //Calculate Visibility and the vertical portion of each tile that can be seen, based on the top positions
            //Do for every parralax layer
            for (int layer = 0; layer < numParLayers; layer++)
            {
                //Store Screen y position of bottom of layer tiles
                //layerScreenBottomEdges[layer] = (int)(1.0f * (screenheight - layerInitialBottomEdges[layer]) + (1.0f * ((worldheight - y) * layerVerticalScrollFactors[layer])));
                layerScreenBottomEdges[layer] = (int)(1.0f * (screenheight - layerInitialBottomEdges[layer]) + (1.0f * ((worldheight - y) * layerVerticalScrollFactors[layer])));
                //Calculate Screen y position of top of each of the layer tiles
                for (int i = 0; i < layerNumTilesHigh[layer]; i++)
                {
                    layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] = layerScreenBottomEdges[layer] - ((i + 1) * layerTileHeight[layer]);

                    if (layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] < 0) //If edge is off the top of the screen
                    {
                        if (layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] < -(layerTileHeight[layer] - 1)) //If totally off screen (can see it)
                        {
                            layerTilesVisible[layer, layerNumTilesHigh[layer] - 1 - i] = false;
                        }
                        else //Partially on screen
                        {
                            //Store how far to draw
                            layerTileYToDrawFrom[layer, layerNumTilesHigh[layer] - 1 - i] = layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] * -1;
                            layerTileHeightToDraw[layer, layerNumTilesHigh[layer] - 1 - i] = layerTileHeight[layer] - layerTileYToDrawFrom[layer, layerNumTilesHigh[layer] - 1 - i];
                            //Rest top 
                            layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] = 0;
                            layerTilesVisible[layer, layerNumTilesHigh[layer] - 1 - i] = true;
                        }
                    }
                    else if (layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] + layerTileHeight[layer] > screenheight) //Bottom edge is off the bottom of the screen
                    {
                        if (layerTileTopY[layer, layerNumTilesHigh[layer] - 1 - i] > screenheight) //All the way off the screen
                        {
                            layerTilesVisible[layer, layerNumTilesHigh[layer] - 1 - i] = false;
                        }
                        else
                        {
                            //Partially on screen
                            layerTileYToDrawFrom[layer, layerNumTilesHigh[layer] - 1 - i] = 0;//Draw from top
                            layerTileHeightToDraw[layer, layerNumTilesHigh[layer] - 1 - i] = screenheight - layerTileYToDrawFrom[layer, layerNumTilesHigh[layer] - 1 - i]; //How far to draw for bottom of screen
                            layerTilesVisible[layer, layerNumTilesHigh[layer] - 1 - i] = true;

                        }
                    }
                    else //Fully on screen
                    {
                        layerTileYToDrawFrom[layer, layerNumTilesHigh[layer] - 1 - i] = 0;//Draw from top
                        layerTileHeightToDraw[layer, layerNumTilesHigh[layer] - 1 - i] = layerTileHeight[layer]; //How far to draw for bottom of screen
                        layerTilesVisible[layer, layerNumTilesHigh[layer] - 1 - i] = true;
                    }
                }

                //Calculate x positions
                //Scale x so that is as far as the layer has scrolled to the left
                tempx =(int)(1.0f * x * layerHorizontalScrollFactors[layer]);
                
                tempbool = false;
                count = 0; //Counts through the frame currently being used
                do
                {
                    if (tempx >= 0.0f && tempx < layerTileWidth[layer])
                    {
                        layerLeftEdgeTile[layer] = count;
                        layerLeftEdgeX[layer] = tempx;
                        tempbool = true;
                    }
                    else
                    {
                        count++;
                        if(count>= layerNumTilesWide[layer]) count = 0;
                        tempx -= layerTileWidth[layer];
                    }

                } while (!tempbool);
            }
        }

        public override void Draw(ref GameTime gameTime)
        {
            //Start spritebatch
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);


            //Parent.Engine.SpriteBatch.Draw(tileTextures[0, 0], new Vector2(0, 0), new Rectangle(0, 0, 256, 256), Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);


            //Draw each layer, in a tile fashion, from left of screen to right
             for (int layer = 0; layer < numParLayers;layer++)
            {
                for (int tilerow = 0; tilerow < layerNumTilesHigh[layer]; tilerow++)
                {
                    //Now from the left draw across the screen pasting in each tile
                    tempboolfirst = false;//If false it means we are dealing with the first tile on left
                    tempbool = false;
                    count = layerLeftEdgeTile[layer];
                    x = 0; //holds x position to draw from currently
                    do
                    {
                        if (!tempboolfirst)
                        {
                            //Marks the first on the very left
                            tempboolfirst = true;
                            if(layerTilesVisible[layer, tilerow])
                               Parent.Engine.SpriteBatch.Draw(tileTextures[layer, layerTilePositionGrid[layer, tilerow, count]], new Vector2(x, layerTileTopY[layer, tilerow]),
                               new Rectangle(layerLeftEdgeX[layer], layerTileYToDrawFrom[layer, tilerow], layerTileWidth[layer] - layerLeftEdgeX[layer], layerTileHeightToDraw[layer, tilerow]),
                               Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);
                            x = layerTileWidth[layer] - layerLeftEdgeX[layer];
                        }
                        else
                        {
                            if (x >= screenwidth) //If over the end, dont draw
                            {
                                tempbool = true;
                            }
                            else if (screenwidth - x < layerTileWidth[layer]) //if close to the end draw accordingly
                            {
                                if (layerTilesVisible[layer, tilerow])
                                    Parent.Engine.SpriteBatch.Draw(tileTextures[layer, layerTilePositionGrid[layer, tilerow, count]], new Vector2(x, layerTileTopY[layer, tilerow]),
                                    new Rectangle(0, layerTileYToDrawFrom[layer, tilerow], screenwidth - x, layerTileHeightToDraw[layer, tilerow]),
                                    Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);
                                x += layerTileWidth[layer];
                            }
                            else //if no where near the end draw full tiles
                            {
                                if (layerTilesVisible[layer, tilerow])
                                    Parent.Engine.SpriteBatch.Draw(tileTextures[layer, layerTilePositionGrid[layer, tilerow, count]], new Vector2(x, layerTileTopY[layer, tilerow]),
                                    new Rectangle(0, layerTileYToDrawFrom[layer, tilerow], layerTileWidth[layer], layerTileHeightToDraw[layer, tilerow]),
                                    Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);
                                x += layerTileWidth[layer];
                            }

                        }

                        count++;
                        if(count>= layerNumTilesWide[layer]) count = 0;

                    } while (!tempbool);
                }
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
            else return SpriteEffects.FlipVertically;
        }

        //For optimisation, this needs to be moved outside of the layers, and calculated once, rather than for every layer.. not v.important so just marking now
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
        }


        //Sets back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
        private void resetRenderStates()
        {
            Parent.Engine.GraphicsDevice.RenderState.DepthBufferEnable = true;
            Parent.Engine.GraphicsDevice.RenderState.AlphaBlendEnable = false;
            Parent.Engine.GraphicsDevice.RenderState.AlphaTestEnable = false;
        }
    }
}
