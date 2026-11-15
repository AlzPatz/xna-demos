using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Net;
using Microsoft.Xna.Framework.Storage;

namespace BEPE
{
    public class Player
    {
        //Constants
        public float gravity = 0.008f;

        //temps
        public int intTemp = 0;
        public uint uintTemp = 0;
        public float floatTemp = 0.0f;
        public bool boolTemp = false;

        //Position
        public float x;
        public float y;
        public float xspeed;
        public float tempxspeed; //1 is added to it if its too small for movement calculation
        public float yspeed;

        public float maxxspeed = 1.0f;

        public float xdeceleration = 0.0025f;

        public enum playerstate
        {
            STATIONARY, WALKING
        }

        public bool grounded = false;

        public playerstate state;
        
        public enum playerdirection
        {
            LEFT, RIGHT
        }

        public playerdirection direction;


        //Constructor
        //======================================================================================================================================================
        public Player(float px,float py, float sx,float sy, int pstate, int pdir)
        {
            //Set the objects initial variables to those passed to constructor
            x = px;
            y = py;
            xspeed = sx;
            yspeed = sy;
            state = (playerstate)pstate;
            direction = (playerdirection)pdir;
        }

        //Dealing with Input
        //======================================================================================================================================================
        public void ProcessInputAndMovement(ref float pscale, ref int levelwidth, ref int levelheight, ref float frametime, ref uint[,] leveldata)
        {   
            //Button Movement Simple
            xspeed += GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X * 0.04f;

            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X != 0.0f)
            {
                if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X > 0.0f) direction = playerdirection.RIGHT;
                else direction = playerdirection.LEFT;
            }

            if (Keyboard.GetState().IsKeyDown(Keys.Right))
            {
                direction = playerdirection.RIGHT;
                xspeed += 0.1f;
            }
            else
            {
                if (Keyboard.GetState().IsKeyDown(Keys.Left))
                {
                    direction = playerdirection.LEFT;
                    xspeed -= 0.1f;
                }
            }

            /*
            if ((grounded)&&(GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y > 0.6))
            {
                if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y > 0) yspeed -= GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y * 2.0f;
                grounded = false;
            }
             */

            if (grounded)
            {
                if ((GamePad.GetState(PlayerIndex.One).Buttons.A == ButtonState.Pressed)||(Keyboard.GetState().IsKeyDown(Keys.Space))) yspeed -= 2.5f;
                grounded = false;
            }

            //if not using left of right
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X == 0.0f)
            {
                if (xspeed > 0)
                {
                    xspeed -= xdeceleration * frametime;
                    if (xspeed < 0.0f) xspeed = 0.0f;
                }
                else
                {
                    xspeed += xdeceleration * frametime;
                    if (xspeed > 0.0f) xspeed = 0.0f;
                }
                
            }
            //CHARACTER MOVEMENT SIMPLE MODE

            //Treating Y Movement
            //Apply Gravity 
            yspeed = yspeed + (gravity * frametime);

            //Checking movement
            if (((int)(y + (yspeed * frametime)) < levelheight - 1)&&((int)(y + (yspeed * frametime))>0))
            {
                if (leveldata[(uint)x, (uint)(y + (yspeed * frametime))] == 16777215)//Number for transparency
                {
                    //Nothing in the way so update y
                    y += yspeed * frametime;
                    //System.Diagnostics.Debug.WriteLine("Got Here"+frametime.ToString());
                }
                else
                {
                    //System.Diagnostics.Debug.WriteLine("No, Here" + frametime.ToString()+"X: "+x.ToString()+" y: "+y.ToString()+" Y speed : "+yspeed.ToString()+" at grid : "+leveldata[(uint)x, (uint)(y + (yspeed * frametime))].ToString());
                    //Start at distance and work back to clear square
                    uintTemp = (uint)(y + (yspeed * frametime));
                    boolTemp = false;

                    do
                    {
                        if (yspeed > 0)
                        {
                            uintTemp--;
                            if (leveldata[(uint)x, uintTemp] == 16777215)
                            {
                                y = (float)uintTemp;
                                boolTemp = true;
                                grounded = true;
                            }
                        }
                        else
                        {
                            uintTemp++;
                            if (leveldata[(uint)x, uintTemp] == 16777215)
                            {
                                y = (float)uintTemp;
                                boolTemp = true;
                            }
                        }
                    } while (!boolTemp);

                    //If floor then stop y speed, if ceiling just reverse for now
                    if (yspeed > 0)
                    {
                        yspeed = 0;
                    }
                    else yspeed = -yspeed;
                }

               

            }
            else
            {
               yspeed = 0.0f;
            }

            tempxspeed = xspeed;
            if (xspeed > 0.0f)
            { if (xspeed < 2.0f) tempxspeed = 2.0f; }
            if (xspeed < 0.0f)
            { if (xspeed > -2.0f) tempxspeed = -2.0f; }



            if (((int)(x + (tempxspeed * frametime)) < levelwidth - 1) && (int)(x + (tempxspeed * frametime)) > 0)
            {
                //Treating X Movement
                if (leveldata[(uint)(x + (tempxspeed * frametime)), (uint)y] == 16777215)//Number for transparency
                {
                    //Nothing in the way so update y
                    x += xspeed * frametime;
                }
                else
                {
                    intTemp = 0;
                    boolTemp = false;
                    do
                    {
                        if (leveldata[(uint)(x + (tempxspeed * frametime)), (uint)(y - intTemp)] == 16777215)
                        {
                            //Check if is within height range
                            if (intTemp < (int)Math.Abs((decimal)(tempxspeed * frametime)))
                            {
                                //Ok we move there
                                x += xspeed * frametime;
                                y = (float)(y - intTemp);
                                boolTemp = true;
                            }
                            else
                            {
                                boolTemp = true;
                                xspeed = xspeed * -1;
                            } 

                        }

                        intTemp++;

                    } while (!boolTemp);
                }
            }
            else
            {
                xspeed = 0.0f;
            }

            //Make sure not off screen THE TENS ARE BUFFERS TO STOP CHECKING PIXELS OUT OF RANGE< NEED TO CLEAN UP
            if (x < 0.0f) x = 0.0f;
            if (x > (float)(levelwidth - 1)) x = (float)(levelwidth - 1);
            if (y < 0.0f) y = 0.0f;
            if (y > (float)(levelheight - 1)) y = (float)(levelheight - 1);

          
            //Make sure speed is not too max
            if (xspeed >= 0)
            {
                if (xspeed > maxxspeed) xspeed = maxxspeed;
            }
            else
            {
                if (xspeed < -maxxspeed) xspeed = -maxxspeed;
            }

            //UPDATE PLAYER STATES
            if (xspeed == 0.0f) state = playerstate.STATIONARY;
            
            else state = playerstate.WALKING;



            //Do this based on gamepad input
            //if (xspeed > 0.0f) direction = playerdirection.RIGHT;
           // if (xspeed < 0.0f) direction = playerdirection.LEFT;

            //============================================
            /* OLD MOVEMENT
             * 
            //Move player on gamepad input, check the left stick, then move position scaled to the amount the stick is moved. Note this is Level Position, not screen
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X < 0) x += 25.0f * GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X;
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X > 0) x += 25.0f * GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X;
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y < 0) y -= 25.0f * GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y;
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y > 0) y -= 25.0f * GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y;

            //Make sure we dont roll over the edge (of the level, not screen)
            if (x < 0) x = 0;
            if (x > levelwidth - 1) x = levelwidth - 1;
            if (y < 0) y = 0;
            if (y > levelheight - 1) y = levelheight - 1;

            //Let's use the right stick up and down to scale the ****
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Right.Y != 0) //if Y of right stick is not neutral (should have used above would cut down 2 lines)
            {
                pscale += 0.01f * GamePad.GetState(PlayerIndex.One).ThumbSticks.Right.Y; //add to the scaling by the sright stick Y position (up is +ve, down is -ve) times by an arbitary factor to slow it down
            }

            //Dans scale with buttons
            if (GamePad.GetState(PlayerIndex.One).Buttons.LeftShoulder == ButtonState.Pressed) pscale -= 0.02f;
            if (GamePad.GetState(PlayerIndex.One).Buttons.RightShoulder == ButtonState.Pressed) pscale += 0.02f;

            if (pscale < 0.1f) pscale = 0.1f; //make sure scale factor does not get to big or too small
            if (pscale > 2.2f) pscale = 2.2f;

            //Just writing Left Stick X and Y and Level Coords to debug window for testy mc test
            //System.Diagnostics.Debug.WriteLine(GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.X.ToString()+","+GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y.ToString());
            //System.Diagnostics.Debug.WriteLine("PX: " + PhonoJack.X.ToString() + ", PY: " + PhonoJack.Y.ToString());
             * */
            //============================================

        }

        //Returning Values to other code that queries the object
        //======================================================================================================================================================
        public float X
        {
            get { return x; }
            set { x = value; }
        }
        public float Y
        {
            get { return y; }
            set { y = value; }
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
        public playerstate State
        {
            get { return state; }
            set { state = value; }
        }
        public playerdirection PlayerFacingDirection
        {
            get { return direction; }
            set { direction = value; }
        }
        //======================================================================================================================================================
        
    } //End of Class
}// End of Namespace
