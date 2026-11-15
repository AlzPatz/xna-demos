//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine.Game;
using Ape2D.BeatGameScreens;

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelObjects 
{
   
    public class Projectile : BaseComponent
    {
        public uint CLEAR = 16777215;
        public uint NULL = 1;

        //Position and Speed Variables
        bool alive = true; //Public accessor, can be used to check form gamescreen if its time for the projectile to be removed
        bool active = true; //Can hurt when active

        int type; //Projectile Type, given by projectile manager and references the texture to use to draw

        float screenx; //x position on screen
        float screeny; //y position on screen
        float worldx; //world x position, this is what you update
        float worldy; //world y position, this is what you update

        float xspeed; //Speeds
        float yspeed;

        static int distanceoffscreenupdatebuffer = 500; //How far away in pixels the component needs to be offscreen before we
        static int distanceoffscreendrawbuffer = 100; //stop updating and drawing

        bool update = false; //do we update
        bool onscreen = false; //do we draw

        static SpriteEffects speffects; // sprite effects for flipping. We assign this in the draw code, so static it so all use the same 
        //There are a lot more small optimisations like this that can be made throughout the program)

        Vector2 origin;

        float frametime; //holds time since last frame in ms. Each component currently calculates its own. This needs to be 
        //pulled out and calculated once..i am saving this until we start tidying the engine with relation to music timing etc...

        enum projectiledirection
        {
            LEFT, RIGHT
        }

        projectiledirection dir;

        //Animation stuff
        int numframes;
        int currentframe;
        int msbetweenframes;
        int numoffinalframes;
        int repeatablesequencestartframe;
        int lengthofrepeatablesequence;
        int framewidth;
        int frameheight;

        float animationframecount = 0.0f; //Counter

        float rotation = 0.0f; //Angle in radians to rotate the image

        //Collision Variables
        int hitleft; //As the fireball animation frame is not similar to hits hit box properties. 
        int hitright;//these gives the distance from the origin that each of the four corners
        int hittop; //of the hit boxes are topmiddle, left middle, rightmiddle, bottom middle etc
        int hitbottom; //like N S E W on a compass we check these four points for collisions

        //Calculation Variables
        float tempx;
        float tempy;

        public Projectile(float wx, float wy, ref float sx, ref float sy, ref int t, ref int numfr, ref int msfr, ref int frwidth, ref int frheight, 
                            ref int repeatsequencestart, ref int lengthrepeatsequence, ref int numdieframes, ref int hitl, ref int hitr, ref int hitt, ref int hitb, 
                            ref int xoff, ref int yoff)
        {
            worldx = wx + xoff;
            worldy = wy + yoff;
            xspeed = sx;
            yspeed = sy;

            type = t;

            numframes = numfr;
            msbetweenframes = msfr;

            repeatablesequencestartframe = repeatsequencestart;
            lengthofrepeatablesequence = lengthrepeatsequence;
            numoffinalframes = lengthrepeatsequence;
                 
            framewidth = frwidth;
            frameheight = frheight;

            currentframe = 0;

            origin = new Vector2(framewidth / 2, frameheight / 2);

            hitleft = hitl;
            hitright = hitr;
            hittop = hitt;
            hitbottom = hitb;
        }

        protected override void Load()
        {
            //Nothing to load as the projectileLoader class keeps all the textures
        }

        public override void Draw(ref GameTime gameTime) 
        {
            if (onscreen)
            {
                //#################
                //Draw code in here
                //#################

                if (dir == projectiledirection.LEFT) speffects = SpriteEffects.FlipHorizontally;
                else speffects = SpriteEffects.None;

                //Start spritebatch
                if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);
                      
                //Draw projectile frame based on type
                Parent.Engine.SpriteBatch.Draw(Parent.Engine.canvasGame.projectileLoader.Textures[type], new Vector2(screenx, screeny),
                            new Rectangle(currentframe * framewidth, 0, framewidth, frameheight), Color.White, rotation, origin, 1.0f, speffects, 0.0f);
                
                //End spritebatch 
                if (!Parent.Only2D) Parent.Engine.SpriteBatch.End();

                //Set back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
                if (!Parent.Only2D) resetRenderStates();
                //Then run the component draw code - not needed as empty...
            }
            base.Draw(ref gameTime);
        }

        public override void Update(ref GameTime gameTime)
        {
           
            if (update)
            {
                //Update framtime - Eventually, pull all  of these out of components and calculate it only once each frame!
                frametime = (float)gameTime.ElapsedGameTime.TotalMilliseconds;
                //Limit largest recorded frame gap to 50ms
                if (frametime > 50.0f) frametime = 50.0f;

                //What direction are we heading?
                if (active)
                {
                    if (xspeed > 0.0f) dir = projectiledirection.RIGHT;
                    else if (xspeed < 0.0f) dir = projectiledirection.LEFT;
                }

                //#################
                //Update code in here
                //#################

                worldx += xspeed * frametime;
                worldy += yspeed * frametime;

                CheckforCollision();
                UpdateAnimation();
            }

            CalculateScreenPosition();
            base.Update(ref gameTime);
        }

        //CHECK FOR COLLISION
        //--------------------------------------------------
        private void CheckforCollision()
        {
            //Check four points (up down left and right) for world collision
            //Sorry about the horrible nesting...tired and mind cant think
            //at the moment

            if (active)
            {
                tempx = worldx + hitleft;
                tempy = worldy;

                if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != NULL &&
                    Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != CLEAR)
                {
                    //We have hit on the left
                    dir = projectiledirection.LEFT;
                    rotation = 0.0f;
                    xspeed = 0.0f;
                    yspeed = 0.0f;
                    active = false;
                    currentframe = numframes - numoffinalframes;
                    animationframecount = 0.0f;

                }
                else
                {
                    tempx = worldx + hitright;
                    tempy = worldy;

                    if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != NULL &&
                        Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != CLEAR)
                    {
                        //We have hit on the left
                        dir = projectiledirection.RIGHT;
                        rotation = 0.0f;
                        xspeed = 0.0f;
                        yspeed = 0.0f;
                        active = false;
                        currentframe = numframes - numoffinalframes;
                        animationframecount = 0.0f;

                    }
                    else
                    {
                        tempx = worldx;
                        tempy = worldy + hittop;

                        if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != NULL &&
                            Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != CLEAR)
                        {
                            //We have hit on the left
                            dir = projectiledirection.RIGHT; //makes no odds
                            rotation = -(float)(Math.PI / 2.0);
                            xspeed = 0.0f;
                            yspeed = 0.0f;
                            active = false;
                            currentframe = numframes - numoffinalframes;
                            animationframecount = 0.0f;

                        }
                        else
                        {
                            tempx = worldx;
                            tempy = worldy + hitbottom;

                            if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != NULL &&
                                Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref tempx, ref tempy) != CLEAR)
                            {
                                //We have hit on the left
                                dir = projectiledirection.RIGHT; //makes no odds
                                rotation = +(float)(Math.PI / 2.0);
                                xspeed = 0.0f;
                                yspeed = 0.0f;
                                active = false;
                                currentframe = numframes - numoffinalframes;
                                animationframecount = 0.0f;

                            }

                        }

                    }
                }
            }

        }

        //UPDATE ANIMATION
        //--------------------------------------------------
        private void UpdateAnimation()
        {
            if (active)
            {
                animationframecount += frametime;
                if (animationframecount > msbetweenframes)
                {
                    animationframecount = 0.0f;
                    currentframe++;
                    if (currentframe >= numframes - numoffinalframes - 1)
                    {
                        currentframe = repeatablesequencestartframe;
                    }
                }
            }
            else
            {
                animationframecount += frametime;
                if (animationframecount > msbetweenframes)
                {
                    animationframecount = 0.0f;
                    currentframe++;

                    if (currentframe >= numframes)
                    {
                        currentframe--; //just in case draw before die
                        alive = false; //Destroy projectile for good
                    }
                }
            }
        }

        //CALCULATE SCREEN POSITION
        //--------------------------------------------------
        public void CalculateScreenPosition()
        {
                //Another object
                screenx = screenPlatformer.playerScreenx - (screenPlatformer.playerWorldx - worldx);
                screeny = screenPlatformer.playerScreeny - (screenPlatformer.playerWorldy - worldy);

                //Now check if we are still on the screen..if we are too far away we do not update or draw, if we are offscreen
                //but not too far away we update but dont draw, if we are onscreen (within a certain distance) we update and draw. simples
                if (screenx < -distanceoffscreenupdatebuffer || screenx > Parent.engine.ResolutionX + distanceoffscreenupdatebuffer
                        || screeny < -distanceoffscreenupdatebuffer || screeny > Parent.engine.ResolutionY + distanceoffscreenupdatebuffer)
                {
                    //if we get too far away, we cannot let the projectile hang around. must destroy it
                    alive = false;
                    onscreen = false;
                    update = false;
                }
                else if (screenx < -distanceoffscreendrawbuffer || screenx > Parent.engine.ResolutionX + distanceoffscreendrawbuffer
                        || screeny < -distanceoffscreendrawbuffer || screeny > Parent.engine.ResolutionY + distanceoffscreendrawbuffer)
                {
                    onscreen = false;
                    update = true;
                }
                else { onscreen = true; update = true; }

        }

        //Sets back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
        private void resetRenderStates()
        {
            Parent.Engine.GraphicsDevice.RenderState.DepthBufferEnable = true;
            Parent.Engine.GraphicsDevice.RenderState.AlphaBlendEnable = false;
            Parent.Engine.GraphicsDevice.RenderState.AlphaTestEnable = false;
        }

        public bool Alive { get { return alive; } set { alive = value; } }
        public bool Active { get { return active; } set { active = value; } }
    }
}
