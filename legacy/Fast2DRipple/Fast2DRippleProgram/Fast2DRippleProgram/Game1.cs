using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;

namespace Fast2DRippleProgram
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        public Texture2D textureWater;

        Color[] pixelArray1d;
        
        rippleSim ripple;

        TouchCollection lasttouches;
        TouchCollection currenttouches;

        //Store how many touch points there were last update
        int numberoftouchpointslastupdate = 0;
        touchpoint lasttouchpointreleasedlastframe;

        //List of touch points
        IList<touchpoint> touches = new List<touchpoint>(); //store our gravity touch point

        public int width = 240;
        public int height = 136;

        //public int width = 80;
        //public int height = 48;

        /*
        public int drawx = 0; //Where we draw the ripple
        public int drawy = 0;

        float baseHeight = -0.0f; //Must be zero
        float touchHeight = 0.3f;

        float maxHeight = 4.5f;
        float minHeight = -0.3f;
        */
        public int drawx = 0; //Where we draw the ripple
        public int drawy = 0;
       
        float baseHeight = 0.0f; //Must be zero
        float touchHeight = 0.9f;

        float maxHeight = 1.5f;
        float minHeight = -1.0f;

        Random rnd = new Random();

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            // Frame rate is 30 fps by default for Windows Phone.
            TargetElapsedTime = TimeSpan.FromTicks(333333);
        }

        /// <summary>
        /// Allows the game to perform any initialization it needs to before starting to run.
        /// This is where it can query for any required services and load any non-graphic
        /// related content.  Calling base.Initialize will enumerate through any components
        /// and initialize them as well.
        /// </summary>
        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft;
            graphics.PreferredBackBufferWidth = 800;
            graphics.PreferredBackBufferHeight = 480;

            ripple = new rippleSim(width, height, baseHeight);

            textureWater = new Texture2D(graphics.GraphicsDevice, width, height);
            pixelArray1d = new Color[width * height];

            for(int i = 0 ; i < width * height; i++)
            {
                pixelArray1d[i] = new Color(255,0,0);
            }

            textureWater.SetData<Color>(pixelArray1d);

            base.Initialize();
        }

        /// <summary>
        /// LoadContent will be called once per game and is the place to load
        /// all of your content.
        /// </summary>
        protected override void LoadContent()
        {
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            // TODO: use this.Content to load your game content here
        }

        /// <summary>
        /// UnloadContent will be called once per game and is the place to unload
        /// all content.
        /// </summary>
        protected override void UnloadContent()
        {
            // TODO: Unload any non ContentManager content here
        }

        /// <summary>
        /// Allows the game to run logic such as updating the world,
        /// checking for collisions, gathering input, and playing audio.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Update(GameTime gameTime)
        {
            CalculateCurrentTouchPointPositionsAndMovement(ref gameTime);

            ripple.UpdateRipple();
      
            //Random Rain
            if (rnd.Next(100) < 40)
            {
                int a = rnd.Next(width);
                int b = rnd.Next(height);

                if (a > 2 && a < width - 3 && b > 2 && b < height - 3)
                {
                    ripple.bufferframe1[(b * width) + a] = (float)(0.2f + (1.5f * rnd.NextDouble()));
                }

            }

            //check our touches
            foreach (touchpoint touch in touches)
            {
                if (touch.TimeTouched == 0 || Math.Abs(touch.XMove) > 0.0f || Math.Abs(touch.YMove)>0.0f)
                {
                    /*

                    if (touch.XPos > drawx+1  && touch.YPos < drawx + width -1 && touch.YPos > drawy+1 && touch.YPos < drawy + height - 1)
                    {
                        //System.Diagnostics.Debug.WriteLine(touch.XPos.ToString() + "," + touch.YPos.ToString());
                        //ripple.bufferframe1[(int)(touch.XPos - drawx + ((touch.YPos-drawy) * width))] = 10;

                        int x;
                        int y;
                        x = (int)(touch.XPos - drawx);
                        y = (int)(touch.YPos - drawy);

                        ripple.bufferframe1[(y*width)+x] = 1;
                        ripple.bufferframe1[(y * width) + x+1] = 1;
                        ripple.bufferframe1[(y * width) + x-1] = 1;
                        ripple.bufferframe1[((y+1) * width) + x] = 1;
                        ripple.bufferframe1[((y-1) * width) + x] = 1;
                    }
                    */

                    

                    int x;
                    int y;
                    x = (int)((touch.XPos / 800.0f)*width);
                    y = (int)((touch.YPos / 480.0f)*height);

                    if (x > 2 && x < width - 3 && y > 2 && y < height - 3)
                    {
                        /*
                        for (int i = -20; i < 20; i++)
                        {
                            for (int j = -20; j < 20; j++)
                            {
                                int x1;
                                int y1;

                                x1 = x + i;
                                y1 = y + j;

                                if (x1 > 0 && x1 < width - 1 && y1 > 0 && y1 < height - 1) ;

                                ripple.bufferframe1[(y1 * width) + x1] = touchHeight;

                            }

                        }
                        */
                        
                        ripple.bufferframe1[(y * width) + x] = touchHeight;
                        ripple.bufferframe1[(y * width) + x + 1] = touchHeight;
                        ripple.bufferframe1[(y * width) + x - 1] = touchHeight;
                        ripple.bufferframe1[((y + 1) * width) + x] = touchHeight;
                        ripple.bufferframe1[((y - 1) * width) + x] = touchHeight;

                        ripple.bufferframe1[((y - 2) * width) + x] = touchHeight;
                        ripple.bufferframe1[((y - 1) * width) + x - 1] = touchHeight;
                        ripple.bufferframe1[((y - 1) * width) + x + 1] = touchHeight;
                        ripple.bufferframe1[(y * width) + x + 2] = touchHeight;
                        ripple.bufferframe1[(y * width) + x + 2] = touchHeight;
                        ripple.bufferframe1[((y + 1) * width) + x - 1] = touchHeight;
                        ripple.bufferframe1[((y + 1) * width) + x + 1] = touchHeight;
                        ripple.bufferframe1[((y + 2) * width) + x] = touchHeight;
                        
                    }
                }
            }
            //if (touches.Count > 0) System.Diagnostics.Debug.WriteLine("here");
            // TODO: Add your update logic here

            base.Update(gameTime);
        }

        /// <summary>
        /// This is called when the game should draw itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            //Let's make our color array
            for (int i = 0; i < width * height; i++)
            {
                pixelArray1d[i] = ripple.ConvertNumberToRGB(ripple.bufferframe1[i], maxHeight, minHeight);
            }
            textureWater.GraphicsDevice.Textures[0] = null;
            textureWater.SetData<Color>(pixelArray1d);

          
            GraphicsDevice.Clear(Color.CornflowerBlue);

            spriteBatch.Begin();
            spriteBatch.Draw(textureWater, new Rectangle(0, 0,800, 480), Color.White);
            spriteBatch.End();

            // TODO: Add your drawing code here

            base.Draw(gameTime);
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
                                        point.TimeTouched += (float)gameTime.ElapsedGameTime.TotalSeconds;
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
    }

    public class rippleSim
    {
        public float[] bufferframe1;
        float[] bufferframe2;
        float[] tempbuffer;

        int width;
        int height;

        public rippleSim(int w, int h, float baseHeight)
        {
            width = w;
            height = h;

            bufferframe1 = new float[width * height];
            bufferframe2 = new float[width * height];
            tempbuffer = new float[width * height];

            for (int i = 0; i < width * height; i++)
            {
                bufferframe1[i] = baseHeight;
                bufferframe2[i] = baseHeight;
            }
        }

        public void UpdateRipple()
        {
            //for each non edge element
            for (int j = 1; j < height-1; j++)
            {
                for (int i = 1; i < width-1; i++)
                {
                    bufferframe2[(j * width) + i] = ((bufferframe1[(j * width) + i - 1]
                                                    + bufferframe1[(j * width) + i + 1]
                                                    + bufferframe1[((j - 1) * width) + i]
                                                    + bufferframe1[((j + 1) * width) + i]) / 2.0f) - bufferframe2[(j * width) + i];

                    bufferframe2[(j * width) + i] -= bufferframe2[(j * width) + i] / 64.0f;
                }
            }

            //Flip buffers
            tempbuffer = bufferframe2;
            bufferframe2 = bufferframe1;
            bufferframe1 = tempbuffer;

            //Now we should view bufferframe1
        }

        public Color ConvertNumberToRGB(float number, float max, float min)
        {
            /*
            if (number < min) return new Color(0, 0, 255);
            if (number > max) return new Color(255, 0, 0);

            int scalednumber = (int)(((number - min)/(max-min)) * 1023);

            for (int i = 0; i < 4; i++)
            {
               
                if (scalednumber >= i * 266 && scalednumber < (i + 1) * 266)
                {
                    switch (i)
                    {
                        case 0:
                            //(0,0,255) -> (0,255,255) from scalednumber = (0 to 255)
                            return new Color(0, scalednumber, 255);
                        case 1:
                            //(0,255,255) -> (0,255,0) from scalednumber = (256 to 511)
                            return new Color(0, 255, 255 - (scalednumber - 256));
                        case 2:
                            //(0,255,0) -> (255,255,0) from scalednumber = (512 to 767)
                            return new Color(scalednumber - 512, 255, 0);
                        case 3:
                            //(255,255,0) -> (255,0,0) from scalednumber = (768 to 1023)
                            return new Color(255, 255 - ((scalednumber - 768)), 0);
                        default:
                            return new Color(0, 0, 0);
                    }
                }
            }
            //Never get here
            return new Color(255, 255, 255);
             */

            if (number < min) return new Color(0, 0, 255);
            if (number > max) return new Color(255, 255, 255);

            int scalednumber = (int)(((number - min) / (max - min)) * 200);

            return new Color(0, scalednumber, 255);
        }
    }

    //"SUB"-CLASSES FOR USE WITH INPUT 
    public class touchpoint
    {
        private float X; //Stores position of touch point
        private float Y;
        private float xMove = 0.0f; //Stores distance moved since last touch
        private float yMove = 0.0f;
        private float timetouched = 0.0f; //Stores the length of time a point has been touched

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
    }


}
