using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;

namespace GrappleGranny
{
    //"SUB"-CLASSES FOR USE WITH INPUT ENGINE
    public class touchpoint
    {
        private float X; //Stores position of touch point
        private float Y;
        private float xMove = 0.0f; //Stores distance moved since last touch
        private float yMove = 0.0f;
        private float timetouched = 0.0f; //Stores the length of time a point has been touched
        private string touchOwner = null;

        public touchpoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float XPos { get { return X; } set { X = value; } }
        public float YPos { get { return Y; } set { Y = value; } }
        public float XMove { get { return xMove; } set { xMove = value; } }
        public float YMove { get { return yMove; } set { yMove = value; } }
        public float TimeTouched { get { return timetouched; } set { timetouched = value; } }
        public string TouchOwner { get { return touchOwner; } set { touchOwner = value; } }
    }

  
    //INPUT ENGINE CLASS
    public class inputEngine
    {
        //Calculating Touch Points
        TouchCollection lasttouches;
        TouchCollection currenttouches;

        //List of touch points
        IList<touchpoint> touches = new List<touchpoint>(); //store our gravity touch points

        //Store how many touch points there were last update
        int numberoftouchpointslastupdate = 0;
        touchpoint lasttouchpointreleasedlastframe;

        public event EventHandler BackButtonEvent;

        public inputEngine()
        {
        }

        //QUERY METHODS
        //Check if just touched
        public bool WasScreenJustTouched() //Basic Version which returns a boolean
        {
            if (touches.Count > 0 && numberoftouchpointslastupdate == 0) return true;
            else return false;
        }
        public bool WasScreenJustTouched(ref touchpoint touchp) //Version which returns the first (well first in index of first touch frame) point touch
        {
            if (touches.Count > 0 && numberoftouchpointslastupdate == 0) 
            {
                //Return the first touch point in the list..as we know that its most likely the first (as there were no touches before)
                touchp.XPos = currenttouches[0].Position.X;
                touchp.YPos = currenttouches[0].Position.Y;
                touchp.XMove = 0; //As just touched, we havent moved anywere yet
                touchp.YMove = 0; 
                return true;
            }
            else return false;
        }
        public bool WasScreenJustReleased() //Basic Version which returns a boolean
        {
            if (touches.Count == 0 && numberoftouchpointslastupdate > 0) return true;
            else return false;
        }
        public bool WasScreenJustReleased(ref touchpoint touchp) //Version that returns last point touched data (or atleast the first in the list at the point of release)
        {
            if (touches.Count == 0 && numberoftouchpointslastupdate > 0)
            {
                touchp = lasttouchpointreleasedlastframe;
                return true;
            }
            else return false;
        }

        //UPDATING METHODS
        //Update
        public void UpdateInput(GameTime gameTime)
        {
            //Handle the back button with an event
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
            {
                EventHandler handler = BackButtonEvent;
                if (handler != null)                
                    handler(this, EventArgs.Empty);                
            }
            
            //Update current touch point data - A list of position and movement since last position
            CalculateCurrentTouchPointPositionsAndMovement(ref gameTime);            
        }

        //Update touches list
        public int CalculateCurrentTouchPointPositionsAndMovement(ref GameTime gameTime)
        {
            //Store number of touch points last frame
            numberoftouchpointslastupdate = currenttouches.Count;

            //Update our touch lits (a list of all the current places the screen has been touched and if moved, how far it has moved)
            lasttouches = currenttouches;
            currenttouches = TouchPanel.GetState();

            //Calculate our current touch points. Accounting for movement
            foreach (TouchLocation location in currenttouches)
            {
                switch (location.State)
                {
                    case TouchLocationState.Pressed:
                        bool allfalse = true;
                        foreach (touchpoint point in touches)
                        {
                            if (point.XPos == location.Position.X && point.YPos == location.Position.Y) allfalse = false;
                            //Update how long we have been pressing for
                            point.TimeTouched += (float)gameTime.ElapsedGameTime.TotalSeconds;                            
                        }
                        if (allfalse)
                        {
                            touches.Add(new touchpoint(location.Position.X, location.Position.Y));
                        }
                        break;
                    case TouchLocationState.Released:
                        touchpoint temppoint = new touchpoint(0.0f, 0.0f);
                        bool remove = false;
                        foreach (touchpoint point in touches)
                        {
                            if (point.XPos == location.Position.X && point.YPos == location.Position.Y)
                            {
                                temppoint = point;
                                remove = true;
                            }
                        }
                        if (remove)
                        {
                            lasttouchpointreleasedlastframe = temppoint; //Store removed point
                            touches.Remove(temppoint);
                        }
                        break;
                    case TouchLocationState.Moved:

                        int ID = location.Id;
                        foreach (touchpoint point in touches)
                        {
                            TouchLocation temploc;
                            TouchLocation temploclast;
                            if (currenttouches.FindById(ID, out temploc))
                            {
                                if (temploc.TryGetPreviousLocation(out temploclast))
                                {
                                    if (point.XPos == temploclast.Position.X && point.YPos == temploclast.Position.Y)
                                    {
                                        //Update how far have moved
                                        point.XMove = temploc.Position.X - point.XPos;
                                        point.YMove = temploc.Position.Y - point.YPos;
                                        //Update how long we have been pressing for
                                        point.TimeTouched +=(float)gameTime.ElapsedGameTime.TotalSeconds;
                                        //System.Diagnostics.Debug.WriteLine("TOUCHED " + point.TimeTouched.ToString() + "s");
                                        //Update new position of point
                                        point.XPos = temploc.Position.X;
                                        point.YPos = temploc.Position.Y;
                                        //System.Diagnostics.Debug.WriteLine("Moved :  " + point.XMove.ToString() + "," + point.YMove.ToString());
                                    }
                                }
                            }
                        }
                        break;
                }
            }

            return touches.Count;
        }

        //Exposure touch points to the outside world
        public IList<touchpoint> CurrentTouchPoints { get { return touches; } set { touches = value; } }
        public int NumberOfCurrentTouchPoints { get { return touches.Count; } }
    }

    
}

