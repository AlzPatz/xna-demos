//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine.Game;

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelObjects
{
    //At the moment just holds the blimp..needs tidying (i.e. extracting the blimp to a derived class and leaving the core)
    public class BaseBackgroundObject: BaseComponent
    {
        //bool to store if on screen or not
        bool onscreen = true;

        //The Onscreen position of the sprite as a vector. The dervied classes will 
        //handle translating from world coordinates to screen coords
        Vector2 screenposition = Vector2.Zero; //screen position
        Vector2 origin = Vector2.Zero; //Origin of sprite, normally set to the centre in the constructor
        float oX = 0.5f; //The scale through one frame width that the origin of the drawn sprite is., default, half way
        float oY = 0.5f;
        float scale = 1.0f; //Scale Value
        float rotation = 0.0f; //Rotation value

        float xspeed = 0;
        float yspeed = 0;

        float worldx;
        float worldy;
        int worldwidth;
        int worldheight;

        int screenwidth;
        int screenheight;

        Color spriteColour;
        Texture2D spriteTexture;
        SpriteEffects spriteEffects;

        string fname;

        int numframes;
        int mssecondsbetweenframes;
        int mscount = 0;
        int currentframe = 0;
        int framewidth;
        int frameheight;
        int frametime;
        int maxspeed = 20;
        int minspeed = 3;
        float speedscale = 0.01f;
        float centrescreenworldx;
        float centrescreenworldy;

        float blimpverticalscale = 0.065f;
        float blimphorizontalscale = 0.35f;

        bool isAlive = true;
        bool draw = false;
        //Constructors
        //---------------------------------------------
        //Extended
        public BaseBackgroundObject(float screenx, float screeny,int worldw, int worldh, int scrw, int scrh,float spritescale, float spriterotation, string filename, int numberofframes, 
            float originx, float originy, int millisecondsbetweenframes, Color colour, SpriteEffects spreff)
        {
            screenwidth = scrw;
            screenheight = scrh;

            worldwidth = worldw;
            worldheight = worldh;

            screenposition = new Vector2(screenx, screeny);
            scale = spritescale;
            rotation = spriterotation;
            numframes = numberofframes;
            mssecondsbetweenframes = millisecondsbetweenframes;
            fname = filename; //Must texure load in the Load override!
            //the percentage width/height of one frame (not whole texture) that serves as the sprites origin when drawing
            oX = originx;
            oY = originy;
            spriteColour = colour;
            spriteEffects = spreff;
        }
     
        //Load
        protected override void Load()
        {
            spriteTexture = Parent.Engine.Content.Load<Texture2D>(fname);
            //This stuff has to go here as it references the loaded texture to get sizes
            framewidth = spriteTexture.Width / numframes;
            frameheight = spriteTexture.Height; //X by 1 character strips at the moment
            origin = new Vector2(oX * framewidth, oY * frameheight); //Origin x and y are between 0 and 1 and represent

            //For the blimp, need to move this out
            Random rnd = new Random();

            worldx = (worldwidth*blimphorizontalscale) + (framewidth / 2) + 200;
            worldy = rnd.Next(0, (int)(blimpverticalscale *  worldheight));
            xspeed = -speedscale * rnd.Next(minspeed, maxspeed);
            yspeed = 0;
        }

        //Draw
        public override void Draw(ref GameTime gameTime) //Overrides, and can be overridden with additional code (virtual) from a class that inherits Sprite
        {
            //Start spritebatch
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);
            if (draw)
            {
                //Draw texture
                Parent.Engine.SpriteBatch.Draw(spriteTexture, screenposition, new Rectangle((int)(currentframe * framewidth), 0, framewidth, frameheight)
                    , spriteColour, rotation, origin, scale, spriteEffects, 0);
            }
            //End spritebatch 
            if (!Parent.Only2D) Parent.Engine.SpriteBatch.End();

            //Set back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
            if (!Parent.Only2D) resetRenderStates();
            //Then run the component draw code - not needed as empty...
            base.Draw(ref gameTime);
        }

        //Draw
        public override void Update(ref GameTime gameTime) //Overrides, and can be overridden with additional code (virtual) from a class that inherits Sprite
        {
            frametime = gameTime.ElapsedGameTime.Milliseconds;
            mscount += frametime;
            if (mscount > mssecondsbetweenframes)
            {
                currentframe++;
                mscount = 0;
                if (currentframe >= numframes) currentframe = 0;
            }

            //movement
            worldx += xspeed * frametime;
            worldy += yspeed * frametime;

            CalculateScreenPosition();

            if (worldx < -framewidth || worldx > (worldwidth * blimphorizontalscale) + framewidth + 300 || worldy < -frameheight || worldy > (worldheight*blimpverticalscale) + frameheight) isAlive = false;

            base.Update(ref gameTime);
        }

        public virtual void CalculateScreenPosition()
        {
            //X
            screenposition.X = worldx - (blimphorizontalscale *  (centrescreenworldx - (screenwidth / 2)));
            //Y 
            screenposition.Y = (worldy) - (blimpverticalscale * (centrescreenworldy - (screenheight / 2)));

            if (screenposition.X < -framewidth || screenposition.X > screenwidth + framewidth || screenposition.Y < -frameheight || screenposition.Y > screenheight + frameheight) draw = false;
            else draw = true;
        }

        //Sets back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
        private void resetRenderStates()
        {
            Parent.Engine.GraphicsDevice.RenderState.DepthBufferEnable = true;
            Parent.Engine.GraphicsDevice.RenderState.AlphaBlendEnable = false;
            Parent.Engine.GraphicsDevice.RenderState.AlphaTestEnable = false;
        }

        //Property Accessors
        //---------------------------------------------
        public float ScreenX
        {
            get { return screenposition.X; }
            set { screenposition.X = value; }
        }
        public float ScreenY
        {
            get { return screenposition.Y; }
            set { screenposition.Y = value; }
        }

        public float CentreScreenWorldX
        {
            set { centrescreenworldx = value; }
        }
        public float CentreScreenWorldY
        {
            set { centrescreenworldy = value; }
        }

        public float WorldX
        {
            get { return worldx; }
            set { worldx = value; }
        }
        public float WorldY
        {
            get { return worldy; }
            set { worldy = value; }
        }

        public int WorldWidth
        {
            get { return worldwidth; }
            set { worldwidth = value; }
        }
        public int WorldHeight
        {
            get { return worldheight; }
            set { worldheight = value; }
        }

        public float XSpeed
        {
            get { return xspeed; }
            set { xspeed = value; }
        }
        public float YSpeed
        {
            get { return yspeed; }
            set { yspeed = value; }
        }
        public float Scale
        {
            get { return scale; }
            set { scale = value; }
        }
        public float Rotation
        {
            get { return rotation; }
            set { rotation = value; }
        }
        public Color Colour
        {
            get { return spriteColour; }
            set { spriteColour = value; }
        }
        public bool IsAlive
        {
            get { return isAlive; }
            set { isAlive = value; }
        }
        public bool isDraw
        {
            get { return draw; }
            set { draw = value; }
        }

        //Width in pixels of the texture
        public int TextureWidth { get { return spriteTexture.Width; } }
        public int TextureHeight { get { return spriteTexture.Width; } }
        //Whether the sprite is onscreen (being drawn)
        public bool BeingDrawn { get { return onscreen; } }
        //---------------------------------------------
        
    }
}
