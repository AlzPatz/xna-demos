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

namespace DEMO_Dash
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        Texture2D spriteMan;
        Texture2D spriteTarget;

        MouseState oldMouse;
        MouseState currentMouse;

        KeyboardState oldKeyboard;
        KeyboardState currentKeyboard;

        float[,] dashlocations;

        float[,] tails;
        int numtails = 20;
        bool booltails = true;

        const int CURVE = 0;
        const int DASH = 1;

        int movementtype = 0; //0 = CURVE

        int numpoints =20;
        int numpointsstored = 0;

        int currentpoint = 0;

        bool currentlymoving = false; //used to check if currently in an animation

        //man stuff
        float manX;
        float manY;

        //count stuff
        float x;//linear 0 to 1
        float t; //acceleration and decelleration scaling of 0 to 1

        int intNumberOfJumps;
        int intCurrentJump;

        float jumpspeed = 0.04f;


        float A;
        float B;
        float C;

        float BezierX;
        float BezierY;

        float bezlength = 300.0f;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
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

            base.Initialize();

            oldMouse = Mouse.GetState(); //store old state on start up
            currentMouse = Mouse.GetState();//Just initalse it with something

            oldKeyboard = Keyboard.GetState();
            currentKeyboard = Keyboard.GetState();

            tails = new float[numtails,2];
            for (int i = 0; i < numtails; i++) { tails[i, 0] = 0; tails[i, 1] = 0; } //set to 0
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
            spriteMan = Content.Load<Texture2D>("man");
            spriteTarget = Content.Load<Texture2D>("target");

            dashlocations = new float[numpoints,2];

            this.IsMouseVisible = true;
            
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
            // Allows the game to exit
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                this.Exit();
            
            //store old mouse + keyboard state
            oldMouse = currentMouse;
            currentMouse = Mouse.GetState();
            oldKeyboard = currentKeyboard;
            currentKeyboard = Keyboard.GetState();

            if ((!currentlymoving)&&(currentMouse.LeftButton == ButtonState.Pressed)&&(oldMouse.LeftButton!=ButtonState.Pressed))
            {
                dashlocations[currentpoint, 0] = currentMouse.X;
                dashlocations[currentpoint, 1] = currentMouse.Y;
                currentpoint++;
                if (currentpoint >= numpoints) currentpoint = 0;
                numpointsstored++;
                if (numpointsstored > numpoints) numpointsstored = numpoints;
            }

            if ((!currentlymoving) && (currentMouse.RightButton == ButtonState.Pressed) && (oldMouse.RightButton != ButtonState.Pressed))
            {
                numpointsstored = 0;
                currentpoint = 0;
            }

            if ((!currentlymoving) && (currentKeyboard.IsKeyDown(Keys.Space)) && (!oldKeyboard.IsKeyDown(Keys.Space)))
            {
                if (booltails) { booltails = false; } else { booltails = true; }
            }
            if ((!currentlymoving) && (currentKeyboard.IsKeyDown(Keys.Enter)) && (!oldKeyboard.IsKeyDown(Keys.Enter)))
            {
                if (movementtype == DASH) { movementtype = CURVE; } else { movementtype = DASH; }
            }

            if ((!currentlymoving) && (currentMouse.MiddleButton == ButtonState.Pressed) && (oldMouse.MiddleButton != ButtonState.Pressed)&&(numpointsstored >1))
            {
                currentlymoving = true;
                intNumberOfJumps = numpointsstored - 1;
                intCurrentJump = 1;
                x = 0.0f;
                t = 0.0f;

                //set first bezel
                A = dashlocations[intCurrentJump, 0] - dashlocations[intCurrentJump - 1, 0];
                B = dashlocations[intCurrentJump, 1] - dashlocations[intCurrentJump - 1, 1];
                C = (float)Math.Sqrt((double)((A * A) + (B * B)));

                BezierX = dashlocations[intCurrentJump - 1, 0] + (A / 2.0f) - (bezlength * (B / C));
                BezierY = dashlocations[intCurrentJump - 1, 1] + (B / 2.0f) + (bezlength * (A / C));

                //set up the tails
                for (int i = 0; i < numtails; i++)
                {
                    tails[i, 0] = dashlocations[intCurrentJump - 1, 0];
                    tails[i, 1] = dashlocations[intCurrentJump - 1, 1];
                }
            }

            if (currentlymoving)
            {
                //If Curve
                if (movementtype == CURVE)
                {
                    //Do stuff
                    t = (float)(Math.Sin((double)((-Math.PI / 2.0f) + (x * Math.PI))) + 1.0f) / 2.0f;

                    manX = (((1.0f - t) * (1.0f - t)) * dashlocations[intCurrentJump - 1, 0]) + //(1 - t)^2 * Point0x
                                +(2.0f * (1.0f - t) * t * BezierX) + //2(1 - t)t*Point1x
                                +((t * t) * dashlocations[intCurrentJump, 0]); //t^2Point2X

                    manY = (((1.0f - t) * (1.0f - t)) * dashlocations[intCurrentJump - 1, 1]) + //(1 - t)^2 * Point0x
                      +(2.0f * (1.0f - t) * t * BezierY) + //2(1 - t)t*Point1x
                      +((t * t) * dashlocations[intCurrentJump, 1]); //t^2Point2X
                }
                else if (movementtype == DASH)
                {
                    t = (float)(Math.Cos((-Math.PI /2.0f) + ((Math.PI/2.0f)* x)));
                    manX = dashlocations[intCurrentJump - 1, 0] + ((A * t));
                    manY = dashlocations[intCurrentJump - 1, 1] + ((B * t));
                }
                //Update Counters
                x += jumpspeed;
                if (x > 1.0f)
                {
                    x = 0.0f;
                    t = 0.0f;
                    intCurrentJump++;
                    if (intCurrentJump > intNumberOfJumps)
                    {
                        intCurrentJump = 0;
                        intNumberOfJumps = 0;
                        currentlymoving = false;
                    }
                    else
                    {
                        //set first bezel
                        A = dashlocations[intCurrentJump, 0] - dashlocations[intCurrentJump - 1, 0];
                        B = dashlocations[intCurrentJump, 1] - dashlocations[intCurrentJump - 1, 1];
                        C = (float)Math.Sqrt((double)((A * A) + (B * B)));

                        BezierX = dashlocations[intCurrentJump - 1, 0] + (A / 2.0f) - (bezlength * (B / C));
                        BezierY = dashlocations[intCurrentJump - 1, 1] + (B / 2.0f) + (bezlength * (A / C));
                    }
                }


                for (int i = 0; i < numtails-1; i++) 
                {
                    tails[numtails - 1 - i, 0] = tails[numtails - 2 - i, 0];
                    tails[numtails - 1 - i, 1] = tails[numtails - 2 - i, 1];
                }
                tails[0, 0] = manX;
                tails[0, 1] = manY;

            }

            base.Update(gameTime);
        }

        /// <summary>
        /// This is called when the game should draw itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            // TODO: Add your drawing code here
            spriteBatch.Begin();
            for (int i = 0; i < numpointsstored; i++)
            {
                spriteBatch.Draw(spriteTarget, new Vector2(dashlocations[i, 0], dashlocations[i, 1]), Color.White);
            }

            if((booltails)&&(currentlymoving))
            {
                for(int i = 9; i >= 0; i--)
                    if (currentlymoving)spriteBatch.Draw(spriteMan, new Vector2(tails[i,0], tails[i,1]), new Rectangle(0, 0, spriteMan.Width, spriteMan.Height)
                                                                , Color.White, 0.0f, new Vector2(spriteMan.Width / 2.0f, spriteMan.Height / 2.0f),0.5f, SpriteEffects.None, 1.0f);
            }

            if (currentlymoving)spriteBatch.Draw(spriteMan, new Vector2(manX, manY), new Rectangle(0, 0, spriteMan.Width, spriteMan.Height)
                                                                , Color.White, 0.0f, new Vector2(spriteMan.Width / 2.0f, spriteMan.Height / 2.0f),0.5f, SpriteEffects.None, 1.0f);


            //spriteBatch.Draw(texture, new Vector2(graphics.PreferredBackBufferWidth / 2, graphics.PreferredBackBufferHeight / 2), new Rectangle(0, 0, texture.Width, texture.Height), Color.White, 0.0f, new Vector2(texture.Width / 2.0f, texture.Height / 2.0f), 1.0f, SpriteEffects.None, 1.0f);
            spriteBatch.End();
           

            base.Draw(gameTime);
        }
    }
}
