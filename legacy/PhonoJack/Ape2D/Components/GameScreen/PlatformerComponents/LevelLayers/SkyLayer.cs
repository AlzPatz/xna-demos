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
    public class SkyLayer : BaseComponent
    {
        //temp
        bool tempbool;
 
        //Level variables
        int worldwidth;
        int worldheight;
        int screenwidth;
        int screenheight;

        string[] filename;

        //Used by scroller, need to replace or combine with those used for level layer
        int framewidth;
        int frameheight;
        int numofframes;

        //Scrolling backgrounds and sky
        float scrollspeedx;
        float scrollspeedy;
        bool scrolloncevertically;
        float skyleftx1;
        float skyleft1width;
        float skyleftx2OnTexture;
        float skyleft2width;
        float skytopy;
       
        //Playervariables
        float playerworldpositionx;
        float playerworldpositiony;
        float playerscreenpositionx;
        float playerscreenpositiony;

        //What point on world the centre of the screen corresponds to
        float centrescreenworldx;
        float centrescreenworldy;

        Texture2D[] LayerTextures; //Will hold all the levels in a 2d array
      
        //Sky layer
        public SkyLayer(ref bool scroll, ref int ww, ref int wh, ref string fname, ref int framew, ref int frameh,
                                    ref bool scrolloncevert, ref float scrollspdy, ref float scrollspdx, ref int screenw, ref int screenh)
        {
            worldwidth = ww;
            worldheight = wh;
            filename = new string[1]; //Length of one, only one file, might as well use same name
            filename[0] = fname;
            framewidth = framew;
            frameheight = frameh;
            screenwidth = screenw;
            screenheight = screenh;
            scrollspeedx = scrollspdx;
            scrollspeedy = scrollspdy;
            scrolloncevertically = scrolloncevert;
            numofframes = 1; //will always be one
        }

        //Load
        protected override void Load()
        {
            //Used by the sky level, leave for now.....
            LayerTextures = new Texture2D[numofframes];

            for (int i = 0; i < numofframes; i++)
            {
                //need to pull out the levelone bit with paths etc
                LayerTextures[i] = Parent.Engine.Content.Load<Texture2D>("Content/LevelOne/" + filename[i]);
            }
        }


        public override void Update(ref GameTime gameTime)
        {
            UpdateWorldAndScreenPositionVariables();
            CalculateFocalPointOfView(); //Find the centre of the screen
            CalculateFrameEdgesAndPortionsToDraw();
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
       
        private void CalculateFrameEdgesAndPortionsToDraw()
        {
            //Calculate x positions of frames
            tempbool = false;
            skyleftx1 = -(scrollspeedx * (centrescreenworldx - (screenwidth / 2)));
            do
            {
                if (skyleftx1 >= 0.0f && skyleftx1 < screenwidth) tempbool = true;
                else skyleftx1 += screenwidth;

            } while (!tempbool);

            skyleft1width = screenwidth - skyleftx1;
            skyleftx2OnTexture = framewidth - (screenwidth - skyleft1width);
            skyleft2width = skyleftx1;

            //Calculate y position to draw from on texture
            if (scrolloncevertically)
            {
                skytopy = (frameheight - screenheight) * ((centrescreenworldy - (screenheight / 2)) / (worldheight - screenheight));
            }
            else
            {
                skytopy = scrollspeedy * (centrescreenworldy - (screenheight / 2));
            }
        }

        public override void Draw(ref GameTime gameTime)
        {
            //Start spritebatch
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);

            //Check for if dont need two at some point ie leftx1 = 0 (// i change the width of 2 to where 1 is so it doesnt integer round and give white lines
            Parent.Engine.SpriteBatch.Draw(LayerTextures[0], new Vector2(0, 0), new Rectangle((int)skyleftx2OnTexture, (int)skytopy, (int)skyleftx1, screenheight),
            Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);
            Parent.Engine.SpriteBatch.Draw(LayerTextures[0], new Vector2((int)skyleftx1, 0), new Rectangle(0, (int)skytopy, (int)skyleft1width, screenheight),
            Color.White, 0.0f, new Vector2(0, 0), 1.0f, SpriteEffects.None, 1.0f);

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
    }
}
