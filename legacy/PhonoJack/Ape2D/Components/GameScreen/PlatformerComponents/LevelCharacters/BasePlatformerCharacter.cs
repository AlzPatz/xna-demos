//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine.Game;
using Ape2D.BeatGameScreens;

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelCharacters
{
    public class BasePlatformerCharacter : BaseComponent
    {
        //##########################################################################################################
        //Base class for all characters that walk on / interact with the collision map
        //##########################################################################################################


        //VARIABLES
        //##################################################

        //Universal 
        //--------------------------------------------------
        //Frame timer - Need to remove this from the calculation of each component and calculate just ONCE per frame
        public float frametime = 0.0f;

        //Constants
        //--------------------------------------------------
        //Colours on PNG
        public uint RED = 2;
        public uint BLUE = 2;
        public uint GREEN = 4278255360;
        public uint CLEAR = 16777215;

        //Grid 
        public uint NULL = 1; //Collision Returns a 1 if you have asked it to check a pixel that is not on the world grid

        //Engine and Drawing 
        //--------------------------------------------------
        //Colour and Effects
        public Color pColour;
        public SpriteEffects pspriteEffects;
        public Vector2 originPlayerSprite;

        //World Variables
        //--------------------------------------------------
        float g = 0.0035f; //Likely to move this later

        //Position, Movement and World Dimension
        //--------------------------------------------------
        //Location and Speed Variables
        public float worldx;
        public float worldy;
        public float screenx;
        public float screeny;

        public float xspeed = 0.0f;
        public float yspeed = 0.0f;

        public int worldwidth;
        public int worldheight;
        public int screenwidth;
        public int screenheight;

        //State Variables
        //--------------------------------------------------
        public bool alive = true; //Main variable for if alive or not
        public bool onscreen = false; //Do we draw
        public bool update = false; //Do we update

        public bool screentracks = false;

        public bool grounded = false;
        public bool havejumped = false;
        public bool boolstilljumping = false;

        public bool havehitwall = false; //Set every frame, whether we have hit a wall we cannot get by or not. for the AI
        public int hitwallside = 0; //-1 for left, +1 for right, so AI knows which way to change direction

        public bool boolcontact = false;
        public bool firstcontact = false;

        public bool hitstickywall = false; //Sticky wall only current applies to phonojack, but its use is intertwined with the movement updates
        public bool isnexttostickywall = false;

        //Movement Behaviour Variables
        //--------------------------------------------------
        public float currentgravityfactor = 1.0f; //Used to slow the effects of gravity
        public float wallbouncetrigger = 0.5f; //xspeed needed to induce bounce

        float headbouncefactor = 0.4f;
        float wallbouncefactor = 0.4f;

        //Collision Check Variables
        //--------------------------------------------------
        public float lengthoffeetcheckscale = 0.4f;// % of width of character the under foot check is
        float lengthofwallcheckscale = 0.7f; //how far up charcter from feet to check for walls

        public int lengthoffeetcheck; //how long in pixels the line under foot is checked
        int floorcorrection = 6; //number of pixels up from the bottom is checked
        int wallcheckdirection;

        int heightofhighestcollision;

        //Checking Character Collision Floor
        public int characterheight;

        //Non-Player object view variables
        //--------------------------------------------------
        public int distanceoffscreendrawbuffer = 100; //how far off screen until we do not draw object, can set these in derived objects too
        public int distanceoffscreenupdatebuffer = 500; //how far off screen until we do not update the object

        //Calculation Variables
        //--------------------------------------------------
        float floattemp = 0.0f;
        public float floattempx = 0.0f;
        public float floattempy = 0.0f;
        bool tempbool = false;

        //##################################################
        //END VARIABLES



        //CONSTRUCTOR
        //--------------------------------------------------
        public BasePlatformerCharacter(ref int ww, ref int wh, ref int sw, ref int sh, 
                                       ref float worldstartx, ref float worldstarty)
        {
            worldwidth = ww;
            worldheight = wh;
            screenwidth = sw;
            screenheight = sh;

            //Starting points
            worldx = worldstartx;
            worldy = worldstarty;

            //Need to set in the inheritted characters constructor
            /*
            //Set character height to that of walking frames..may need changing in the future
            characterheight = sideheight;
            lengthoffeetcheck = (int)(lengthoffeetcheckscale * (float)basewidth);
            */

            //Colour, can overwrite in derivied class tho
            pColour = Color.White;
        }



        //LOAD
        //--------------------------------------------------
        protected override void Load()
        {
           //Overridden by derived classes, which load things such as textures here
            base.Load();
        }

        //LOAD
        //--------------------------------------------------
        public override void Update(ref GameTime gameTime)
        {
            if (update) //Runs update calculations only if set to do so
            {
            //Update framtime - Eventually, pull all  of these out of components and calculate it only once each frame!
            frametime = (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            //Limit largest recorded frame gap to 50ms
            if (frametime > 50.0f) frametime = 50.0f;

                UpdateAnimation();
                UpdateWorldPosition();

            }
            CalculateScreenPosition();

            base.Update(ref gameTime);
        }

        //DRAW
        //--------------------------------------------------
        public override void Draw(ref GameTime gameTime) 
        {
            //Overriden by
            //Drawing code for each world 'character'
            base.Draw(ref gameTime);
        }
        
        //ANIMATION
        //--------------------------------------------------
        public virtual void UpdateAnimation()
        {
            //Overriden by
            //Drawing code for each world 'character'
        }

        //UPDATE WORLD POSITION
        //--------------------------------------------------
        public virtual void UpdateWorldPosition()
        {
            boolcontact = false;
            //First of all lets deal with the sideways movement. if moving side ways does not hit a wall, or the slop is under % decided
            //Then allow the move

            //If no xspeed then no need to check
            if (xspeed != 0.0f)
            {
                //Work out our moving direction and modify the wall check side switch accordingly
                if (xspeed > 0.0f) wallcheckdirection = 1;
                else wallcheckdirection = -1;

                //Assign bottom point of wall check. this must be at ground level, but account for the 
                //foot depth buffer used (i.e.) if we allow a 3 pixel sink, adjust by 3
                floattempy = worldy + (characterheight / 2) - floorcorrection;
                //Assign the x position of the check line (accounting for moving x one frame
                floattempx = worldx + (1.0f * wallcheckdirection * ((lengthoffeetcheck / 2))) + (xspeed * frametime);//edge of foot collision box

                //now reset maxheight of collision found
                heightofhighestcollision = 0;
                //reset are contact marker
                boolcontact = false;
                hitstickywall = false;

                //Now check along the wall..if we find a collision (non transparent area) then we mark its height
                for (int i = 0; i < (int)(lengthofwallcheckscale * 1.0f * characterheight); i++)
                {
                    if (floattempx > 0 && floattempx < worldwidth - 1 && floattempy > 0 && floattempy < worldheight - 1)
                    {
                        if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != NULL)
                        {
                            if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != CLEAR &&
                                Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != BLUE)
                            {
                                if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) == GREEN) hitstickywall = true;

                                heightofhighestcollision = i;
                                boolcontact = true;
                            }
                        }
                    }
                    floattempy--; //Cycle up the wall
                }

            }//End of if xspeed !=0

            //Now, if we have contact, calculate the angle and then update x if no contact or angle is small enough to traverse
            havehitwall = false;
            if (boolcontact)
            {
                floattemp = ((1.0f * heightofhighestcollision) / (1.0f * (lengthoffeetcheck / 2.0f)));
                if (floattemp <= 1.0f) { worldx += xspeed * frametime;}
                else
                {
                    //HAVE HIT A WALL...MUST WORK OUT WHAT TO DO...
                    havehitwall = true;
                    if (xspeed > 0.0f) hitwallside = +1;
                    else hitwallside = -1;

                    if ((xspeed > wallbouncetrigger || xspeed < -wallbouncetrigger) && !hitstickywall)
                    {
                        xspeed = (-1.0f * wallbouncefactor * xspeed);
                    }
                    else
                    {
                        xspeed = 0.0f;
                    }

                    worldx += xspeed * frametime;

                }
            }
            else
            {
                worldx += xspeed * frametime;
            }

            //Now we consider the up and down

            //Account for gravity (need to expand to account for a slope)
            yspeed += (float)(frametime * g * currentgravityfactor);


            //Now update the y position for real
            worldy += yspeed * frametime;
            //Now from our new y position, we must raise the character until all the pixels along the feet are in the clear
            tempbool = false;

            //Now do for moving upwards and for moving downwards (upwards will bounce off the ceiling
            if (yspeed != 0.0f)
            {
                if (yspeed > 0.0f)
                {

                    //Starting Y Position
                    floattempy = worldy + (characterheight / 2) - floorcorrection;

                    firstcontact = true; //to catch if clear on first pass (name funny, but was originally used below to ensure dont keep swapping y speeds on roof hit)

                    do
                    {
                        //Starting X Position
                        floattempx = worldx + -(lengthoffeetcheck / 2);//edge of foot collision box

                        boolcontact = false;
                        for (int i = 0; i < lengthoffeetcheck; i++)
                        {
                            if (floattempx > 0 && floattempx < worldwidth - 1 && floattempy > 0 && floattempy < worldheight - 1)
                            {
                                if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != NULL)
                                {
                                    if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != CLEAR)
                                    {
                                        boolcontact = true;
                                        isnexttostickywall = false;
                                        //Set as grounded
                                        grounded = true;
                                        havejumped = false;
                                    }
                                }
                            }

                            floattempx++;
                        }
                        if (boolcontact) //if we hit the ground
                        {
                            boolcontact = false;
                            yspeed = 0.0f;
                            floattempy--;
                        }
                        else
                        {
                            //Hit nothing, set this as new y
                            tempbool = true;
                            worldy = floattempy + floorcorrection - (characterheight / 2);
                            //if first try then we are in the air
                            if (firstcontact) grounded = false; //Note this doesnt not catch all quick taps, so we also set to false on the jump action
                        }

                        firstcontact = false;

                    } while (!tempbool);

                }
                else
                {

                    //Now check the head. if hit, then just reverse direction by the bounce factor

                    //Starting Y Position
                    floattempy = worldy - ((characterheight / 2) * lengthofwallcheckscale) + floorcorrection;

                    firstcontact = true; //so we only flip the y speed once

                    do
                    {
                        //Starting X Position
                        floattempx = worldx + -(lengthoffeetcheck / 2);//edge of foot collision box

                        boolcontact = false;
                        for (int i = 0; i < lengthoffeetcheck; i++)
                        {
                            if (floattempx > 0 && floattempx < worldwidth - 1 && floattempy > 0 && floattempy < worldheight - 1)
                            {
                                if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != NULL)
                                {
                                    if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != CLEAR &&
                                        Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) != BLUE)
                                    {
                                        boolcontact = true;
                                    }
                                }
                            }
                            floattempx++;
                        }
                        if (boolcontact) //if we hit the ceiling
                        {
                            boolcontact = false;
                            if (firstcontact)
                            {
                                boolstilljumping = false; //Turn off ability to continue high jump
                                firstcontact = false;
                                yspeed = yspeed * (1.0f * headbouncefactor);
                            }
                            floattempy++;
                        }
                        else
                        {
                            //Hit nothing, set this as new y
                            tempbool = true;
                            worldy = floattempy - floorcorrection + ((characterheight / 2) * lengthofwallcheckscale);
                        }


                    } while (!tempbool);

                }

                //Bounce off level walls
                if (worldx < 0.0f) { worldx = 0.0f; xspeed = -xspeed; }
                else if (worldx > worldwidth) { worldx = worldwidth; xspeed = -xspeed; }


                if (worldy < 0.0f) { worldy = 0.0f; yspeed = -yspeed; }
                else if (worldy > worldheight) { worldy = worldheight; yspeed = -yspeed; }

            }
        }


        //CALCULATE SCREEN POSITION
        //--------------------------------------------------
        public void CalculateScreenPosition()
        {
            if (screentracks) //this is set in the derived class, is true for the player object
            {
                //The screen tracks the player, so this is done for
                //the plyayer object
                onscreen = true;
                update = true;

                //X
                if (worldx < screenwidth / 2) screenx = worldx;
                else if (worldx > worldwidth - (screenwidth / 2)) screenx = screenwidth - (worldwidth - worldx);
                else screenx = screenwidth / 2;

                //Y
                if (worldy < screenheight / 2) screeny = worldy;
                else if (worldy > worldheight - (screenheight / 2)) screeny = screenheight - (worldheight - worldy);
                else screeny = screenheight / 2;
               
            }

            else
            {
                //Another object
                screenx = screenPlatformer.playerScreenx - (screenPlatformer.playerWorldx - worldx);
                screeny = screenPlatformer.playerScreeny - (screenPlatformer.playerWorldy - worldy);

                //Now check if we are still on the screen..if we are too far away we do not update or draw, if we are offscreen
                //but not too far away we update but dont draw, if we are onscreen (within a certain distance) we update and draw. simples
                if (screenx < -distanceoffscreenupdatebuffer || screenx > Parent.engine.ResolutionX + distanceoffscreenupdatebuffer
                        || screeny < -distanceoffscreenupdatebuffer || screeny > Parent.engine.ResolutionY + distanceoffscreenupdatebuffer)
                {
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
        }

        //RESET RENDERSTATES
        //--------------------------------------------------
        public
            void resetRenderStates()
        {
            //Sets back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
            Parent.Engine.GraphicsDevice.RenderState.DepthBufferEnable = true;
            Parent.Engine.GraphicsDevice.RenderState.AlphaBlendEnable = false;
            Parent.Engine.GraphicsDevice.RenderState.AlphaTestEnable = false;
        }


        //PUBLIC ACCESSORS
        //--------------------------------------------------
        public bool Alive
        {
            get { return alive; }
        }
        public float ScreenX
        {
            get { return screenx; }
        }
        public float ScreenY
        {
            get { return screeny; }
        }
        public float WorldX
        {
            get { return worldx; }
        }
        public float WorldY
        {
            get { return worldy; }
        }

    }
}
