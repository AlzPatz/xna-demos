using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Net;
using Microsoft.Xna.Framework.Storage;
//Using my library
using APLibrary;

namespace DragSimFirstTest
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class Game1 : Microsoft.Xna.Framework.Game
    {

        //Library componets
        private FrameTime frameTime;
        //=================

        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        Texture2D textureViper;
        Texture2D textureWheel;

        Texture2D textureRevs;
        Texture2D textureNeedle;
        Texture2D textureSpeedo;

        Texture2D textureRoad;


        //Fonts stuff
        //----------------
        private SpriteFont fontFPS;
        private SpriteFont fontReadOut;
        //----------------


        double viperScale = 1.6;
        double wheelscale = 2.7;

        int viperx = 300;
        int vipery = 400;

        int bitmapwidth = 948;
        int bitmapheight = 213;

        int frontwheelx = 777;
        int rearwheelx = 225;
        int frontwheely = 152;
        int rearwheely = 152;


        //bool boolloopBreak = false; //Generic boolean to use for loop breaks

        float road1x = 0.0f;
        float road2x = -838.0f;

        float WorldScaler;

        //The Viper Class
        public CarClass Viper;

        //Angle of the Needle on the Rev counter
        float needleangle = 0.0f;


        //Input Variables
        float ThrottlePosition = 0.0f;
        float ClutchPosition = 0.0f;
        float BrakePosition = 0.0f;

        //Input Booleans
        private bool ButtonAPressed = false;
        private bool ButtonBPressed = false;
        
        //Smoothing out rev counter!
        private bool CheatAndHideShakyRevs = true;
        private int revstorecount = 0;
        private int numberrevs = 0;
        private static int numrevstostore = 4;
        private static float[] storedrevs = new float[numrevstostore];
        private static float RPMTOSHOW;

        //Temp
        private float tempfloat1;
        private float tempfloat2;
        private bool tempBool1;
        private float boost = 3.0f;
        private float boostfactor = 1.0f;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            //Add the FrameTime Components
            frameTime = new FrameTime(this);
            Components.Add(frameTime);
        }

        /// <summary>
        /// Allows the game to perform any initialization it needs to before starting to run.
        /// This is where it can query for any required services and load any non-graphic
        /// related content.  Calling base.Initialize will enumerate through any components
        /// and initialize them as well.
        /// </summary>
        protected override void Initialize()
        {
           base.Initialize();

           Viper = new CarClass();

            //Set up the world scaler (as the car class using SI units, have to relate
           WorldScaler = (float)(((1.0f * textureWheel.Width) / (1.0f * wheelscale * viperScale)) / (2.0f * Viper.WheelRadius));
        }

        /// <summary>
        /// LoadContent will be called once per game and is the place to load
        /// all of your content.
        /// </summary>
        protected override void LoadContent()
        {
            //Load Font
            fontFPS = Content.Load<SpriteFont>("BasicText");
            fontReadOut = Content.Load<SpriteFont>("ReadOutText");

            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            // TODO: use this.Content to load your game content here

            //Textures
            textureViper = Content.Load<Texture2D>(@"Images\vipercutGreen");
            textureWheel = Content.Load<Texture2D>(@"Images\wheelcutGreen");

            textureRevs = Content.Load<Texture2D>(@"Images\RevCounter");
            textureNeedle = Content.Load<Texture2D>(@"Images\Needle");
            textureSpeedo = Content.Load<Texture2D>(@"Images\Speedometer");
            textureRoad = Content.Load<Texture2D>(@"Images\Road");

            
        }

        /// <summary>
        /// UnloadContent will be called once per game and is the place to unload
        /// all content.
        /// </summary>
        protected override void UnloadContent()
        {
            // TODO: Unload any non ContentManager content here
        }


        protected override void Update(GameTime gameTime)
        {
            //Process Input
            GameInput();
            //Game Logic
            Viper.UpdateCarState(frameTime.frameSeconds, ref ThrottlePosition, ref ClutchPosition, ref BrakePosition, ref boostfactor);

            base.Update(gameTime);
        }


        private void GameInput()
        {
            //Temp Boost thing for fun
            if (GamePad.GetState(PlayerIndex.One).Buttons.LeftShoulder == ButtonState.Pressed) boostfactor = boost;
            else boostfactor = 1.0f;
            // Allows the game to exit
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                this.Exit();

            //Save the inputs as variables to pass to carclass
            ThrottlePosition = GamePad.GetState(PlayerIndex.One).Triggers.Right;
            if (GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y >= 0.0f)
            {
                ClutchPosition = 1.0f - GamePad.GetState(PlayerIndex.One).ThumbSticks.Left.Y;
            }
            else ClutchPosition = 1.0f;

            //BRAKE CONTROL
            BrakePosition = GamePad.GetState(PlayerIndex.One).Triggers.Left;

            //Change Gear
            if (GamePad.GetState(PlayerIndex.One).Buttons.B == ButtonState.Pressed)
            {
                if (!ButtonBPressed)
                {
                    if (Viper.GearCurrent < Viper.GearNumberOf) Viper.GearCurrent++;
                    ButtonBPressed = true;
                }
            }
            if (GamePad.GetState(PlayerIndex.One).Buttons.A == ButtonState.Pressed)
            {
                if (!ButtonAPressed)
                {
                    if (Viper.GearCurrent > 1) Viper.GearCurrent--;
                    ButtonAPressed = true;
                }
            }
            //Reset ability to change gear once button unpressed
            if (GamePad.GetState(PlayerIndex.One).Buttons.B == ButtonState.Released) ButtonBPressed = false;
            if (GamePad.GetState(PlayerIndex.One).Buttons.A == ButtonState.Released) ButtonAPressed = false;

        }

        /// <summary>
        /// This is called when the game should draw itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            //UPdate the road
            road1x -= Viper.XSpeed * WorldScaler*frameTime.frameSeconds;
            road2x -= Viper.XSpeed * WorldScaler*frameTime.frameSeconds;
            tempBool1 = false;
            do
            {
                if (road1x < -838.0f) road1x += (2.0f * 838.0f);
                else tempBool1 = true;

            } while (!tempBool1);
            tempBool1 = false;
            do
            {
                if (road2x < -838.0f) road2x += (2.0f * 838.0f);
                else tempBool1 = true;

            } while (!tempBool1);
            tempBool1 = false;
            do
            {
                if (road1x > 838.0f) road1x -= (2.0f * 838.0f);
                else tempBool1 = true;

            } while (!tempBool1);
            tempBool1 = false;
            do
            {
                if (road2x > 838.0f) road2x -= (2.0f * 838.0f);
                else tempBool1 = true;

            } while (!tempBool1);


            spriteBatch.Begin();
            spriteBatch.Draw(textureRoad, new Rectangle((int)road1x, 470, 838, 130), null, Color.White, 0.0f, new Vector2(0.0f), SpriteEffects.None, 1.0f);
            spriteBatch.Draw(textureRoad, new Rectangle((int)road2x, 470, 838, 130), null, Color.White, 0.0f, new Vector2(0.0f), SpriteEffects.None, 1.0f);
            

            //spriteBatch.Draw(textureWheel, new Rectangle(100, 100, 150, 150), null, Color.White, testangle, new Vector2((float)(textureWheel.Height / 2.0), (float)(textureWheel.Height / 2.0)), SpriteEffects.None, 0.0f);

            spriteBatch.Draw(textureWheel, new Rectangle((int)((1.0 * viperx) - ((1.0 * textureViper.Width / (1.0 * viperScale)) / 2) + (1.0 * frontwheelx / (1.0 * viperScale)) ), (int)((1.0 * vipery) - (((1.0 * textureViper.Height) / (1.0 * viperScale)) / 2.0) + (1.0 * frontwheely / (1.0 * viperScale)) ), (int)(((1.0 * textureWheel.Width) / (1.0 * wheelscale * viperScale))), (int)(((1.0 * textureWheel.Height) / (1.0 * wheelscale * viperScale)))), null, Color.White, Viper.WheelAngleFront, new Vector2((float)(textureWheel.Height / 2.0), (float)(textureWheel.Height / 2.0)), SpriteEffects.None, 0.0f);
            spriteBatch.Draw(textureWheel, new Rectangle((int)((1.0 * viperx) - ((1.0 * textureViper.Width / (1.0 * viperScale)) / 2) + (1.0 * rearwheelx / (1.0 * viperScale)) ), (int)((1.0 * vipery) - (((1.0 * textureViper.Height) / (1.0 * viperScale)) / 2.0) + (1.0 * rearwheely / (1.0 * viperScale)) ), (int)(((1.0 * textureWheel.Width) / (1.0 * wheelscale * viperScale))), (int)(((1.0 * textureWheel.Height) / (1.0 * wheelscale * viperScale)))), null, Color.White, Viper.WheelAngleRear, new Vector2((float)(textureWheel.Height / 2.0), (float)(textureWheel.Height / 2.0)), SpriteEffects.None, 0.0f);

            spriteBatch.Draw(textureViper, new Rectangle((int)(viperx-((textureViper.Width/viperScale)/2)),(int)(vipery-((textureViper.Height/viperScale)/2)), (int)(textureViper.Width/viperScale), (int)(textureViper.Height/viperScale)), Color.White);
           //Drawing the Speedometer
            spriteBatch.Draw(textureSpeedo, new Rectangle((int)(graphics.GraphicsDevice.Viewport.Width - 275 - (0.80 * textureSpeedo.Width)), 62, (int)(0.80 * textureSpeedo.Width), (int)(0.80 * textureSpeedo.Height)),
                null, Color.White, 0.0f, Vector2.Zero, SpriteEffects.None, 1);
            needleangle = (float)((Math.PI / 3) + (((Viper.XSpeed * 2.2369362920544f) / 240.0f) * ((4.0 * Math.PI) / 3.0)));
            //Needle 
            spriteBatch.Draw(textureNeedle, new Rectangle((int)(graphics.GraphicsDevice.Viewport.Width - 275 - (0.40 * textureSpeedo.Width)), (int)(62 + (0.40 * textureSpeedo.Height)), (int)((0.40 * textureNeedle.Width)), (int)((0.40 * textureNeedle.Height))), null, Color.White, needleangle, new Vector2(21.5f, 21.5f), SpriteEffects.None, 1);

            //Drawing the Needle and Rev Counter
            //Rev Counter
            spriteBatch.Draw(textureRevs, new Rectangle((int)(graphics.GraphicsDevice.Viewport.Width - 10 - (0.66*textureRevs.Width)), 10, (int)(0.66 * textureRevs.Width), (int)(0.66*textureRevs.Height)),
                null, Color.White, 0.0f, Vector2.Zero, SpriteEffects.None, 1);
            
          
            //Choose RPM
            if (CheatAndHideShakyRevs)
            {
                if (numberrevs < numrevstostore)
                {
                    storedrevs[numberrevs] = Viper.RPM;
                    numberrevs++;
                    revstorecount = 0; //Ensure we replace number 0 when do fill up
                }
                else
                {
                    storedrevs[revstorecount] = Viper.RPM;
                    revstorecount++;
                    if (revstorecount > (numrevstostore - 1)) revstorecount = 0;
                }

                //Work out average
                tempfloat2 = 0.0f;
                for (int i = 0; i < numberrevs; i++) tempfloat2 += storedrevs[i]; //Sum what we have
                tempfloat2 = tempfloat2 / (1.0f * numberrevs); //Average

                RPMTOSHOW = tempfloat2;
            }
            else
            {
                RPMTOSHOW = Viper.RPM;
            }
            //Needle Angle
            if (RPMTOSHOW < 1000) needleangle = (((float)(Math.PI / 9.0) / 1000.0f) * RPMTOSHOW);
            else needleangle = (float)((Math.PI / 9.0) + (((RPMTOSHOW - 1000.0f) / 1000.0f) * (Math.PI / 4.5f)));
            
            //Needle 
            spriteBatch.Draw(textureNeedle, new Rectangle((int)(graphics.GraphicsDevice.Viewport.Width - 10 - (0.33 * textureRevs.Width)), (int)(10 + (0.33* textureRevs.Height)), (int)((0.66*textureNeedle.Width)), (int)((0.66*textureNeedle.Height))), null, Color.White, needleangle, new Vector2(21.5f, 21.5f), SpriteEffects.None, 1); 
            //Revs
            spriteBatch.DrawString(fontReadOut, "RPM : " + Viper.RPM.ToString("0"), new Vector2(graphics.GraphicsDevice.Viewport.Width - 100, 320), Color.White);


            //ReadOuts on Screen
            if (Viper.RPM <= Viper.MaxRPM)
            {
                spriteBatch.DrawString(fontReadOut, "Max Avaliable Torque : " + Viper.returntorque((int)Viper.RPM).ToString("0.0") + "Nm", new Vector2(10, 40), Color.Red);
                spriteBatch.DrawString(fontReadOut, "Torque On FlyWheel : " + ((ThrottlePosition * Viper.returntorque((int)Viper.RPM)) - ((1.0f - ThrottlePosition) * Viper.EngineBrakeTorqueFactor * Viper.RPM)).ToString("0.0") + "Nm", new Vector2(10, 60), Color.Red);
            }
            else
            {
                spriteBatch.DrawString(fontReadOut, "Max Avaliable Torque : n/a" , new Vector2(10, 40), Color.Red);
                spriteBatch.DrawString(fontReadOut, "Torque On FlyWheel : n/a" , new Vector2(10, 60), Color.Red);
            }

            spriteBatch.DrawString(fontReadOut, "Torque Through Clutch : " + Viper.TorqueThroughClutch.ToString("0.0") + "Nm", new Vector2(10, 80), Color.Red);
            spriteBatch.DrawString(fontReadOut, "Torque Through Rear Wheels : " + Viper.TorqueToRearWheels.ToString("0.0") + "Nm", new Vector2(10, 100), Color.Red);
            spriteBatch.DrawString(fontReadOut, "FlyWheel Angular Velocity : " + Viper.AngularVelocityFlyWheel.ToString("0.0") + "Rad/s", new Vector2(10, 120), Color.Red);
            spriteBatch.DrawString(fontReadOut, "Clutch Angular Velocity : " + Viper.AngularVelocityClutch.ToString("0.0") + "Rad/s", new Vector2(10, 140), Color.Red);


            tempfloat1 = Viper.AngularVelocityRearWheel * 0.34f * 2.2369362920544f;
            spriteBatch.DrawString(fontReadOut, "Rear Wheel Rotating Speed : " + tempfloat1.ToString("0.0") + "mph", new Vector2(10, 160), Color.Red);
            spriteBatch.DrawString(fontReadOut, "Clutch : " + ClutchPosition.ToString("0.0"), new Vector2(10, 180), Color.Red);
            spriteBatch.DrawString(fontReadOut, "Brake : " + BrakePosition.ToString("0.0"), new Vector2(10, 200), Color.Red);

            spriteBatch.DrawString(fontReadOut, "XSpeed : " + (Viper.XSpeed * 2.2369362920544f).ToString("0.0")+"mph", new Vector2(10, 220), Color.Red);
            spriteBatch.DrawString(fontReadOut, "XAcceleration : " + (Viper.XAcceleration*2.2369362920544f).ToString("0.0")+"mph/2", new Vector2(10, 240), Color.Red);

            //Draw FPS to screen
            //Note this is just the number of UPdates a second not Draws (which is better)
            spriteBatch.DrawString(fontFPS, frameTime.FPS.ToString("0.0"), new Vector2(10, 10), Color.White);

            spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
