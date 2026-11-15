//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine;

namespace Ape2D.EngineClasses.Game.PlatformerClasses
{
    public class WorldCollisionCalculator
    {
        //Loads collision mask and performs collision detection from world coordinates
        //Level Screens (screenLevel) will call the Parent.Engine.CollisionCalculator to load
        //the masks and screen components will use calls to the collision calculator
        uint temp = 0;

        uint CLEAR = 16777215;

        string[] maskfilenames;
        int numberoftilemasksheets;
        int[] numberoftilesonsheets;
        int numberoftiles;
        int tilewidth;
        int tileheight;
        int numtilerows;
        int numtilecolumns;
        int[, ,] leveltilearray;

        int worldwidth;
        int worldheight;


        uint[, ,] maskPixelDataArray;

        //Calculation variables
        int tilerow;
        int tilecolumn;
        int tilex;
        int tiley;
        bool tempbool;
        int count;

        public WorldCollisionCalculator()
        {

        }

        public void LoadTileMasks(ref int numTileMaskSheets, ref int[] numTilesOnSheets, ref int numTileRows, ref int numTileColumns,
                            ref int tileWidth, ref int tileHeight, ref int[, ,] levelTileArray, ref int worldWidth, ref int worldHeight,
                            ref string[] maskFileNames, Engine engine)
        {
            maskfilenames = maskFileNames;
            //Can prob get rid of a load of these that end up not being used after this load...
            numberoftilemasksheets = numTileMaskSheets;
            numberoftilesonsheets = numTilesOnSheets;
            numberoftiles = 0;
            for (int i = 0; i < numberoftilemasksheets; i++) numberoftiles += numberoftilesonsheets[i];
            tilewidth = tileWidth;
            tileheight = tileHeight;
            numtilerows = numTileRows;
            numtilecolumns = numTileColumns;
            //Level Array
            leveltilearray = levelTileArray;

            worldwidth = worldWidth;
            worldheight = worldHeight;

            Texture2D[] maskTileSheetsTextures = new Texture2D[numberoftilemasksheets];
            for (int i = 0; i < numberoftilemasksheets; i++) maskTileSheetsTextures[i] = engine.Content.Load<Texture2D>(maskfilenames[i]);

            int count = 0;
            int maskcount = 0;
            uint[] maskPixelDataLinear = new uint[(numtilecolumns * tilewidth) * (numtilerows * tileheight)];
            uint[,] maskPixelDataTwoDimensional = new uint[(numtilecolumns * tilewidth), (numtilerows * tileheight)];
            maskPixelDataArray = new uint[numberoftiles, tilewidth, tileheight];

            for (int sheet = 0; sheet < numberoftilemasksheets; sheet++)
            {
                maskcount = 0;

                //Load up the linear array
                maskTileSheetsTextures[sheet].GetData(maskPixelDataLinear, 0, (numtilecolumns * tilewidth) * (numtilerows * tileheight));
                //Put in two dimensional array

                for (int l = 0; l < (numtilerows * tileheight); l++)
                {
                    for (int k = 0; k < (numtilecolumns * tilewidth); k++)
                    {
                        maskPixelDataTwoDimensional[k, l] = maskPixelDataLinear[(l * (numtilecolumns * tilewidth)) + k];
                        //System.Diagnostics.Debug.WriteLine(maskPixelDataTwoDimensional[k, l].ToString());
                    }
                }

                //Now save them into 3 dimensional array x number of 2d masks
               
                    for (int j = 0; j < numtilerows; j++)
                    {
                        for (int i = 0; i < numtilecolumns; i++)
                        {
                        for (int k = 0; k < tilewidth; k++)
                        {
                            for (int l = 0; l < tileheight; l++)
                            {
                                maskPixelDataArray[count, k, l] = maskPixelDataTwoDimensional[k + (i * tilewidth), l + (j * tileheight)];
                                //if(maskPixelDataArray[count, k, l]!=0) System.Diagnostics.Debug.WriteLine(maskPixelDataArray[count, k, l].ToString());
                            }
                        }
                        count++;
                        maskcount++;
                        if (maskcount >= numberoftilesonsheets[sheet])
                        {
                            //break out of loops
                            i = numtilecolumns;
                            j = numtilerows;
                        }
                    }
                }
            }
        }

        public uint ReturnCollisionPoint(ref float worldx, ref float worldy)
        {
            //Find out which grid reference we are in

            tilex = (int)worldx;
            tiley = (int)worldy;
            tempbool = false;

            if (tilex >= 0 && tilex < worldwidth && tiley >= 0 && tiley < worldheight)
            {

                //Find column
                count = 0;
                do
                {
                    if (tilex >= 0 && tilex < tilewidth)
                    {
                        tilecolumn = count;
                        tempbool = true;
                    }
                    else
                    {
                        tilex -= tilewidth;
                        count++;
                    }
                } while (!tempbool);

                //Find Row
                count = 0;
                tempbool = false;
                do
                {
                    if (tiley >= 0 && tiley < tileheight)
                    {
                        tilerow = count;
                        tempbool = true;
                    }
                    else
                    {
                        tiley -= tileheight;
                        count++;
                    }
                } while (!tempbool);


                
                if (leveltilearray[tilecolumn, tilerow, 0] == numberoftiles)
                {
                    //if the number returned is the numberoftiles, this means there is an empty space, so we return transparent
                    temp = CLEAR;
                }
                else
                {
                    switch (leveltilearray[tilecolumn, tilerow, 1]) //Switch on the different spriteeffect flip the frame currently has
                    {
                        case 0:
                            return maskPixelDataArray[leveltilearray[tilecolumn, tilerow, 0], tilex, tiley]; //No Flip
                        case 1:
                            return maskPixelDataArray[leveltilearray[tilecolumn, tilerow, 0], tilewidth - 1 - tilex, tiley]; //Horizontal Flip
                        case 2:
                            return maskPixelDataArray[leveltilearray[tilecolumn, tilerow, 0], tilex, tileheight - 1 - tiley]; //Vertical Flip
                        case 3:
                            return maskPixelDataArray[leveltilearray[tilecolumn, tilerow, 0], tilewidth - 1 - tilex, tileheight - 1 - tiley]; //Horizontal and Vertical Flip
                    }
                }

            }

            //This will only return 1 if given a coordinate outside the world space
            return 1;
        }
    }
}

