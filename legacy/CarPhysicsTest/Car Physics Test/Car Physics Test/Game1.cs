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

namespace Car_Physics_Test
{
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        //XNA Objects
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        //Fonts
        SpriteFont font1;
        SpriteFont font2small;

        //Objects
        inputEngine input = new inputEngine();

        //Track
        Texture2D texture_track;
        Texture2D texture_trackmask;
        Color[,] mask_track;

        //Car
        Texture2D texture_car;
        Texture2D texture_wheel;
        Texture2D texture_wheelbar;

        //Input
        Texture2D texture_steeringcontrol;
        Texture2D texture_throttlecontrol;
        Texture2D texture_gearchangearrow;

        bool bool_gearuppressed = false;
        bool bool_geardownpressed = false;

        //HUD
        Texture2D texture_dial;
        Texture2D texture_needle;

        //Car Object
        Car car;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft;
            graphics.PreferredBackBufferWidth = 800;
            graphics.PreferredBackBufferHeight = 480;
            graphics.ApplyChanges();

            // Frame rate is 30 fps by default for Windows Phone.
            TargetElapsedTime = TimeSpan.FromTicks(333333);
        }

        protected override void Initialize()
        {
            car = new Car();

            base.Initialize();
        }

        protected override void LoadContent()
        {
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            font1 = Content.Load<SpriteFont>("font1");
            font2small = Content.Load<SpriteFont>("font2small");

            texture_car = Content.Load<Texture2D>("car");
            texture_wheel = Content.Load<Texture2D>("wheel");
            texture_wheelbar = Content.Load<Texture2D>("wheelbar");

            texture_track = Content.Load<Texture2D>("track");
            texture_trackmask = Content.Load<Texture2D>("trackmask");

            texture_throttlecontrol = Content.Load<Texture2D>("throttle_control");
            texture_steeringcontrol = Content.Load<Texture2D>("steering_control");

            texture_gearchangearrow = Content.Load<Texture2D>("arrow");

            texture_dial = Content.Load<Texture2D>("dial");
            texture_needle = Content.Load<Texture2D>("needle");

            //Strip the mask data out of the track mask image into an colour array
            mask_track = new Color[800, 480];
            Color[] mask1d = new Color[800 * 480];
            texture_trackmask.GetData<Color>(mask1d);
            for (int j = 0; j < 480; j++)
            {
                for (int i = 0; i < 800; i++)
                {
                    mask_track[i, j] = mask1d[(j * 800) + i];
                }
            }
        }

        protected override void UnloadContent()
        {
            // TODO: Unload any non ContentManager content here
        }

        protected override void Update(GameTime gameTime)
        {
            //Update input
            input.UpdateInput(gameTime);

            //Check controls
            car.car_steering = 0.0f;
            car.car_throttle = 0.0f;

            if (input.NumberOfCurrentTouchPoints > 0)
            {
                foreach (touchpoint touch in input.CurrentTouchPoints)
                {
                    //Check if it is within one of the controls and work out what it means

                    //Steering
                    if (touch.XPos >= 10.0f && touch.XPos < 390.0f && touch.YPos >= 320.0f && touch.YPos < 470.0f)
                    {
                        //are we in one of the end zones
                        if (touch.XPos <= 90.0f)
                        {
                            car.car_steering = -1.0f;
                        }
                        else if (touch.XPos >= 310.0f)
                        {
                            car.car_steering = 1.0f;
                        }
                        else
                        {
                            if (touch.XPos < 200.0f)
                            {
                                car.car_steering = -((200.0f - touch.XPos) / 110.0f);
                            }
                            else if (touch.XPos > 200.0f)
                            {
                                car.car_steering = (touch.XPos - 200.0f) / 110.0f;
                            }
                            else car.car_steering = 0.0f;
                        }
                    }

                    //Throttle
                    if (touch.XPos >= 640.0f && touch.XPos < 790.0f && touch.YPos >= 90.0f && touch.YPos < 470.0f)
                    {
                        if (touch.YPos < 180.0f)
                        {
                            car.car_throttle = 1.0f;
                        }
                        else if (touch.YPos > 370.0f)
                        {
                            car.car_throttle = -1.0f;
                        }
                        else
                        {
                            car.car_throttle = 1.0f - ((touch.YPos - 180.0f) / 190.0f);
                        }
                    }

                    //Gear change
                    if (car.car_transmissionType == Car.Transmission_Type.MT)
                    {
                        //Up
                        if (touch.XPos >= 480.0f && touch.XPos < 620.0f && touch.YPos >= 90.0f && touch.YPos < 230.0f)
                        {
                            if (!bool_gearuppressed)
                            {
                                bool_gearuppressed = true;
                                car.gears_current += 1;
                                if (car.gears_current > car.gears_numberof - 1) car.gears_current = car.gears_numberof - 1;
                            }
                        }
                        else bool_gearuppressed = false;

                        //Down
                        if (touch.XPos >= 480.0f && touch.XPos < 620.0f && touch.YPos >= 330.0f && touch.YPos < 470.0f)
                        {
                            if (!bool_geardownpressed)
                            {
                                bool_geardownpressed = true;
                                car.gears_current -= 1;
                                if (car.gears_current < 0) car.gears_current = 0;
                            }
                        }
                        else bool_geardownpressed = false;
                    }
                }
            }
            else
            {
                bool_gearuppressed = false;
                bool_geardownpressed = false;
            }

            //Run car update
            car.Update(gameTime);
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            spriteBatch.Begin();

            //Draw the track
            spriteBatch.Draw(texture_track, new Rectangle(0, 0, 800, 480), Color.White);

            //Draw the car
            spriteBatch.Draw(texture_wheel, car.car_position + Vector2.Transform(new Vector2(-11, -13), Matrix.CreateRotationZ(car.car_direction)), new Rectangle(0, 0, texture_wheel.Width, texture_wheel.Height), Color.White, car.car_direction + (car.car_steering * car.car_steering_maxturnangle), new Vector2(texture_wheel.Width / 2, texture_wheel.Height / 2), 1.0f, SpriteEffects.None, 1.0f);
            spriteBatch.Draw(texture_wheel, car.car_position + Vector2.Transform(new Vector2(10, -13), Matrix.CreateRotationZ(car.car_direction)), new Rectangle(0, 0, texture_wheel.Width, texture_wheel.Height), Color.White, car.car_direction + (car.car_steering * car.car_steering_maxturnangle), new Vector2(texture_wheel.Width / 2, texture_wheel.Height / 2), 1.0f, SpriteEffects.None, 1.0f);
            spriteBatch.Draw(texture_wheel, car.car_position + Vector2.Transform(new Vector2(-11, 15), Matrix.CreateRotationZ(car.car_direction)), new Rectangle(0, 0, texture_wheel.Width, texture_wheel.Height), Color.White, car.car_direction, new Vector2(texture_wheel.Width / 2, texture_wheel.Height / 2), 1.0f, SpriteEffects.None, 1.0f);
            spriteBatch.Draw(texture_wheel, car.car_position + Vector2.Transform(new Vector2(10, 15), Matrix.CreateRotationZ(car.car_direction)), new Rectangle(0, 0, texture_wheel.Width, texture_wheel.Height), Color.White, car.car_direction, new Vector2(texture_wheel.Width / 2, texture_wheel.Height / 2), 1.0f, SpriteEffects.None, 1.0f);
            spriteBatch.Draw(texture_car, car.car_position, new Rectangle(0, 0, texture_car.Width, texture_car.Height), Color.White, car.car_direction, new Vector2(texture_car.Width / 2, texture_car.Height / 2),1.0f,  SpriteEffects.None, 1.0f);

            //Draw the Steering Control
            spriteBatch.Draw(texture_steeringcontrol, new Vector2(10, 320), new Color(50, 50, 50, 50));

            //Draw the Throttle Control
            spriteBatch.Draw(texture_throttlecontrol, new Vector2(640, 90), new Color(50, 50, 50, 50));

            //Draw gear change controls
            if (car.car_transmissionType == Car.Transmission_Type.MT)
            {
                spriteBatch.Draw(texture_gearchangearrow, new Rectangle(480, 90, 140, 140), new Rectangle(0, 0, texture_gearchangearrow.Width, texture_gearchangearrow.Height), new Color(50, 50, 50, 50), 0.0f, Vector2.Zero, SpriteEffects.None, 1.0f);
                spriteBatch.Draw(texture_gearchangearrow, new Rectangle(480, 330, 140, 140), new Rectangle(0, 0, texture_gearchangearrow.Width, texture_gearchangearrow.Height), new Color(50, 50, 50, 50), 0.0f, Vector2.Zero, SpriteEffects.FlipVertically, 1.0f);
            }

            //Draw the dials and information
            spriteBatch.Draw(texture_dial, new Vector2(580, 10), new Color(50, 50, 50, 50));
            float angle = (float)Math.PI * (car.engine_RPM / (1.0f * car.engine_RPM_Max));
            spriteBatch.Draw(texture_needle, new Vector2(630, 59), new Rectangle(0, 0, texture_needle.Width, texture_needle.Height), new Color(200, 50, 50, 50), angle, new Vector2(50, 2), 1.0f, SpriteEffects.None, 1.0f); 


            spriteBatch.Draw(texture_dial, new Vector2(690, 10), new Color(50, 50, 50, 50));
            angle = (float)Math.PI * (car.car_speed_in_MPH / (1.0f * 240.0f));
            spriteBatch.Draw(texture_needle, new Vector2(740, 59), new Rectangle(0, 0, texture_needle.Width, texture_needle.Height), new Color(200, 50, 50, 50), angle, new Vector2(50, 2), 1.0f, SpriteEffects.None, 1.0f);
            angle = (float)Math.PI * (car.car_speed_of_driven_wheels_in_MPH / (1.0f * 240.0f));
            spriteBatch.Draw(texture_needle, new Vector2(740, 59), new Rectangle(0, 0, texture_needle.Width, texture_needle.Height), new Color(200, 200, 50, 50), angle, new Vector2(50, 2), 1.0f, SpriteEffects.None, 1.0f);

            //Draw Information
            spriteBatch.DrawString(font1, "PIXEL PEASANT : CAR PHYSICS TEST", new Vector2(5, 5), Color.Red);
            spriteBatch.DrawString(font1, "Steering : " + car.car_steering.ToString("0.00"), new Vector2(5, 23), Color.Red);
            spriteBatch.DrawString(font1, "Throttle : " + car.car_throttle.ToString("0.00"), new Vector2(5, 40), Color.Red);

            spriteBatch.DrawString(font1, "GEAR: " + car.gears_current.ToString("0") + " RPM: " + car.engine_RPM.ToString("0") + " : GROUND_SPEED: " + car.car_speed_in_MPH.ToString("0") + " : WHEEL_SPEED: " + car.car_speed_of_driven_wheels_in_MPH.ToString("0"), new Vector2(5, 59), Color.Green);
            
            spriteBatch.DrawString(font2small, "flywheel_v: " + car.flywheel_angularvelocity.ToString("0.0"), new Vector2(5, 85), Color.White);
            spriteBatch.DrawString(font2small, "clutchplate_v: " + car.drivetrain_clutchplateangularvelocity.ToString("0.0"), new Vector2(5, 95), Color.White);
            spriteBatch.DrawString(font2small, "wheel_v: " + car.wheels_angularvelocity[0].ToString("0.0") + "," + car.wheels_angularvelocity[1].ToString("0.0") + "," + car.wheels_angularvelocity[2].ToString("0.0") + "," + car.wheels_angularvelocity[3].ToString("0.0"), new Vector2(5, 105), Color.White);

            spriteBatch.End();
            base.Draw(gameTime);
        }
    }
}
