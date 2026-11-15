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

namespace GoodOleGolf
{
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        //Off screen render target
        RenderTarget2D offscreenRenderTarget;

        //Basic effect
        BasicEffect renderBasicEffect;

        //Vertices and index bufer to use
        VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[4];
        short[] indices = new short[6];

        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        fpsCalculator fps = new fpsCalculator(1.0f);
        inputEngine input;

        int numberofLevels = 4;
        int currentlevel;

        Texture2D[] levelTextures;
        level[] levels;

        Texture2D golfBall;

        GolfBall golfball;

        Texture2D golfer_body;
        Texture2D golfer_arms;

        Texture2D pixelsquare;

        SpriteFont font;
        SpriteFont fontLarge;

        //State Variables
        GlobalVariables.ProgramState Program_State = GlobalVariables.ProgramState.SplashScreen;
        GlobalVariables.GameState Game_State = GlobalVariables.GameState.NormalSwing;

        //Swing Type
        BaseSwingControl NormalSwingControl;
        BaseSwingControl PuttingSwingControl;

        //Splash Screen Variables
        int splashscreentime = 5000;
        int splashscreencount = 0;
        Texture2D splashscreentexture;

        //Menu Variables
        Texture2D menutexture;

        //Level Variables
        bool leveljuststarted;

        //Hitting the water
        bool justhitwater = false;
        //Complete
        bool justcomplete = false;
        
        //Have we loaded level?
        bool isvertexdataloaded = false;

        //End Game
        Texture2D endscreentexture;

        //Focus Points
        Vector2 ViewFocus;

        //Golfer Position
        Vector2 GolferPosition;
        bool isGolferVisible = false;
        float golferhandangle = 0.0f;
        float golferscale = 0.8f;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft;
            graphics.PreferredBackBufferWidth = 800;
            graphics.PreferredBackBufferHeight = 480;
            IsFixedTimeStep = false;
            graphics.ApplyChanges();

            input = new inputEngine();
        }

        void SetUpVerticesAndIndexBuffer(int width, int height)
        {
            vertices[0] = new VertexPositionColorTexture(new Vector3(0, 0, -10), Color.White, new Vector2(0, 0));
            vertices[1] = new VertexPositionColorTexture(new Vector3(width, 0, -10), Color.White, new Vector2(1.0f, 0));
            vertices[2] = new VertexPositionColorTexture(new Vector3(0, height, -10), Color.White, new Vector2(0, 1.0f));
            vertices[3] = new VertexPositionColorTexture(new Vector3(width, height, -10), Color.White, new Vector2(1.0f, 1.0f));

            indices[0] = 0;
            indices[1] = 1;
            indices[2] = 2;
            indices[3] = 2;
            indices[4] = 1;
            indices[5] = 3;
        }

        protected override void Initialize()
        {
            base.Initialize();
        }

        protected override void LoadContent()
        {
            spriteBatch = new SpriteBatch(GraphicsDevice);

            levelTextures = new Texture2D[numberofLevels];
            levels = new level[numberofLevels];

            for (int i = 0; i < numberofLevels; i++)
            {
                levelTextures[i] = Content.Load<Texture2D>("Levels\\level" + i.ToString());
                Texture2D currentlevel = levelTextures[i];
                switch (i)
                {
                    case 0:
                        levels[i] = new level(new Vector2(44, 431), 1600, 480, ref currentlevel);
                        break;
                    case 1:
                        levels[i] = new level(new Vector2(44, 431), 1600, 480, ref currentlevel);
                        break;
                    case 2:
                        levels[i] = new level(new Vector2(44, 431), 1600, 480, ref currentlevel);
                        break;
                    case 3:
                        levels[i] = new level(new Vector2(44, 431), 1600, 480, ref currentlevel);
                        break;
                }
            }

            splashscreentexture = Content.Load<Texture2D>("splashscreen");
            menutexture = Content.Load<Texture2D>("menuscreen");
            endscreentexture = Content.Load<Texture2D>("endgamescreen");

            golfBall = Content.Load<Texture2D>("ball");

            golfer_arms = Content.Load<Texture2D>("golfer_armsandstick");
            golfer_body = Content.Load<Texture2D>("golfer_body");

            pixelsquare = Content.Load<Texture2D>("pixel");

            font = Content.Load<SpriteFont>("Font");
            fontLarge = Content.Load<SpriteFont>("FontLarge");

            //Set up 3D Rendering
            isvertexdataloaded = false;

            //Set up basic effect render
            renderBasicEffect = new BasicEffect(graphics.GraphicsDevice);
            renderBasicEffect.TextureEnabled = true;
            //renderBasicEffect.Projection = Matrix.CreateOrthographicOffCenter(-400, 400, 240, -240, 0, 10);
            renderBasicEffect.View = renderBasicEffect.World = Matrix.Identity;
        }

        protected override void UnloadContent()
        {

        }

        protected override void Update(GameTime gameTime)
        {
            fps.UpdateUpdateFPS(gameTime);
            input.UpdateInput(gameTime);

            switch (Program_State)
            {
                case GlobalVariables.ProgramState.SplashScreen:
                    splashscreencount += gameTime.ElapsedGameTime.Milliseconds;
                    bool cont = false;
                    if (input.NumberOfCurrentTouchPoints > 0 && input.CurrentTouchPoints[0].TimeTouched == 0.0f) cont = true;
                    if (splashscreencount > splashscreentime) cont = true;
                    if (cont)
                    {
                        Program_State = GlobalVariables.ProgramState.Menu;
                        splashscreencount = 0; //reset incase we loop back around
                    }
                    break;
                case GlobalVariables.ProgramState.Menu:
                    if (input.NumberOfCurrentTouchPoints > 0)
                    {
                        if (input.CurrentTouchPoints[0].XPos > 577 && input.CurrentTouchPoints[0].YPos > 199 && input.CurrentTouchPoints[0].XPos < 750 && input.CurrentTouchPoints[0].YPos < 354 && input.CurrentTouchPoints[0].TimeTouched == 0.0f)
                        {
                            Program_State = GlobalVariables.ProgramState.Game;
                            isvertexdataloaded = false;
                            currentlevel = 0;
                            Game_State = GlobalVariables.GameState.ViewingLevel;
                            leveljuststarted = true;
                            for (int i = 0; i < numberofLevels; i++)
                            {
                                levels[i].numberofshots = 0;
                            }

                            //Set up the control types
                            NormalSwing_PressHoldFlick phf = new NormalSwing_PressHoldFlick(pixelsquare);
                            NormalSwingControl = (BaseSwingControl)phf;

                            PuttingSwing_SwipeBy pss = new PuttingSwing_SwipeBy(pixelsquare);
                            PuttingSwingControl = (BaseSwingControl)pss;
                        }
                    }
                    break;
                case GlobalVariables.ProgramState.Game:

                    switch (Game_State)
                    {
                        case GlobalVariables.GameState.ViewingLevel:
                            //Start of Level
                            if (leveljuststarted)
                            {
                                isGolferVisible = false;
                                leveljuststarted = false;
                                justhitwater = false;
                                justcomplete = false;
                                golfball = new GolfBall(levels[currentlevel].startPosition.X, levels[currentlevel].startPosition.Y, levels[currentlevel].Width, levels[currentlevel].Height);
                                golfball.reachedendoflevel = false;

                                ViewFocus = golfball.position;
                                //Set up level rendering
                                //Set up 3D Rendering
                                SetUpVerticesAndIndexBuffer(levels[currentlevel].Width, levels[currentlevel].Height); //Size needed for menus
                                isvertexdataloaded = true;
                                offscreenRenderTarget = new RenderTarget2D(graphics.GraphicsDevice, levels[currentlevel].Width, levels[currentlevel].Height);

                                //Wind
                                Random random = new Random();
                                GlobalVariables.WindAcceleration = new Vector2((float)(random.NextDouble() - 0.5) * 2.0f * GlobalVariables.MaxWind, 0.0f);
                            }

                            if (input.NumberOfCurrentTouchPoints > 1 && input.CurrentTouchPoints[1].TimeTouched == 0.0f)
                            {
                                Game_State = GlobalVariables.GameState.NormalSwing;
                                NormalSwingControl.boolSwingJustStarted = true;
                            }
                            else if (input.NumberOfCurrentTouchPoints > 0)
                            {
                                ViewFocus -= new Vector2(input.CurrentTouchPoints[0].XMove, input.CurrentTouchPoints[0].YMove);
                                if (ViewFocus.X < 0) ViewFocus.X = 0;
                                if (ViewFocus.X > levels[currentlevel].Width - 1) ViewFocus.X = levels[currentlevel].Width - 1;
                                if (ViewFocus.Y < 0) ViewFocus.Y = 0;
                                if (ViewFocus.Y > levels[currentlevel].Height - 1) ViewFocus.Y = levels[currentlevel].Height - 1;
                            }

                            break;

                        case GlobalVariables.GameState.NormalSwing:

                            if (NormalSwingControl.boolSwingJustStarted)
                            {
                                NormalSwingControl.boolSwingJustStarted = false;
                                NormalSwingControl.boolHasInitialSwingFinished = false;
                                NormalSwingControl.Reset();
                                golferhandangle = 0.0f;
                                //Swing just started so set up variables here
                                golfball.hitwaterhazard = false;
                                golfball.velocity = Vector2.Zero;

                                isGolferVisible = true;
                                GolferPosition = golfball.position - new Vector2(0, ((golfer_body.Height * golferscale) / 2.0f) - golfball.radius);
                            }
                            else
                            {
                                golferhandangle = NormalSwingControl.arm_angle;
                            }

                            if (!NormalSwingControl.boolHasInitialSwingFinished)
                            {
                                NormalSwingControl.Update(gameTime, input);
                            }
                            else
                            {
                                //Now swing has finished we need to launch the golf ball up in the air
                                //Fire golfball
                                Game_State = GlobalVariables.GameState.BallInMotion;
                                golfball.hascometorest = false;
                                golfball.velocity = NormalSwingControl.ballLaunchVelocity;
                                levels[currentlevel].numberofshots++;
                                NormalSwingControl.Update(gameTime, input);
                            }
                            break;

                        case GlobalVariables.GameState.PuttingSwing:
                            if (PuttingSwingControl.boolSwingJustStarted)
                            {
                                PuttingSwingControl.boolSwingJustStarted = false;
                                PuttingSwingControl.boolHasInitialSwingFinished = false;
                                //Swing just started so set up variables here
                                golfball.hitwaterhazard = false;
                                golfball.velocity = Vector2.Zero;
                                PuttingSwingControl.Reset();
                                golferhandangle = 0.0f;
                            }
                            else
                            {
                                golferhandangle = PuttingSwingControl.arm_angle;
                            }

                            if (!PuttingSwingControl.boolHasInitialSwingFinished)
                            {
                                PuttingSwingControl.Update(gameTime, input);
                            }
                            else
                            {
                                //Now swing has finished we need to launch the golf ball up in the air
                                //Fire golfball
                                Game_State = GlobalVariables.GameState.BallInMotion;
                                golfball.hascometorest = false;
                                golfball.velocity = PuttingSwingControl.ballLaunchVelocity;
                                levels[currentlevel].numberofshots++;
                            }
                            break;
                        case GlobalVariables.GameState.BallInMotion:
                            if (golfball.reachedendoflevel)
                            {
                                Game_State = GlobalVariables.GameState.LevelComplete;
                                justcomplete = true;
                            }
                            else if (golfball.hitwaterhazard)
                            {
                                justhitwater = true;
                                Game_State = GlobalVariables.GameState.WaterHazard;
                            }
                            else if (golfball.hascometorest)
                            {
                                golfball.velocity = Vector2.Zero;
                                if (golfball.isongreen)
                                {
                                    Game_State = GlobalVariables.GameState.PuttingSwing;
                                    PuttingSwingControl.ballLaunchVelocity = Vector2.Zero;
                                    PuttingSwingControl.boolSwingJustStarted = true;
                                }
                                else
                                {
                                    Game_State = GlobalVariables.GameState.NormalSwing;
                                    NormalSwingControl.ballLaunchVelocity = Vector2.Zero;
                                    NormalSwingControl.boolSwingJustStarted = true;
                                }
                            }
                            else
                            {
                                golfball.Update(gameTime, ref levels[currentlevel].levelmask);
                            }

                            if (Game_State != GlobalVariables.GameState.ViewingLevel)
                            {
                                //If still updating swing do so
                                if (NormalSwingControl.boolStillFinishingSwing)
                                {
                                    NormalSwingControl.Update(gameTime, input);
                                    golferhandangle = NormalSwingControl.arm_angle;
                                }
                                if (PuttingSwingControl.boolStillFinishingSwing)
                                {
                                    PuttingSwingControl.Update(gameTime, input);
                                    golferhandangle = PuttingSwingControl.arm_angle;
                                }
                            }

                            break;
                        case GlobalVariables.GameState.WaterHazard:
                            if (justhitwater)
                            {
                                justhitwater = false;
                            }
                            if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched == 0)
                            {
                                isvertexdataloaded = false;
                                Game_State = GlobalVariables.GameState.ViewingLevel;
                                leveljuststarted = true;
                                levels[currentlevel].numberofshots++; // Drop a shot here?
                            }
                            break;
                        case GlobalVariables.GameState.LevelComplete:
                            if (justcomplete)
                            {
                                justcomplete = false;
                            }
                            if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched == 0)
                            {
                                isvertexdataloaded = false;
                                Game_State = GlobalVariables.GameState.ViewingLevel;
                                leveljuststarted = true;
                                currentlevel++;
                                if (currentlevel == numberofLevels)
                                {
                                    isvertexdataloaded = false;
                                    Program_State = GlobalVariables.ProgramState.EndGame;
                                }
                            }
                            break;
                    }

                    break;
                case GlobalVariables.ProgramState.EndGame:
                    if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched == 0)
                    {
                        Program_State = GlobalVariables.ProgramState.SplashScreen;
                    }
                    break;
            }
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            fps.UpdateDrawFPS(gameTime);

            if (isvertexdataloaded)
            {
                graphics.GraphicsDevice.SetRenderTarget(offscreenRenderTarget);
                GraphicsDevice.Clear(Color.Black);

                spriteBatch.Begin();

                switch (Program_State)
                {
                    case GlobalVariables.ProgramState.SplashScreen:
                        break;
                    case GlobalVariables.ProgramState.Menu:
                        break;
                    case GlobalVariables.ProgramState.Game:
                        //Draw the level
                        spriteBatch.Draw(levelTextures[currentlevel], new Rectangle(0, 0, levels[currentlevel].Width, levels[currentlevel].Height), Color.White);

                        if (isGolferVisible)
                        {
                            spriteBatch.Draw(golfer_body, GolferPosition, new Rectangle(0, 0, golfer_body.Width, golfer_body.Height), Color.White, 0.0f, new Vector2(golfer_body.Width / 2, golfer_body.Height / 2), golferscale, SpriteEffects.None, 1.0f);
                            spriteBatch.Draw(golfer_arms, GolferPosition + new Vector2(0, ((golfer_body.Height /2.0f) * golferscale) - ((golfer_arms.Height / 2.0f) * golferscale)), new Rectangle(0, 0, golfer_arms.Width, golfer_arms.Height), Color.White, golferhandangle, new Vector2(golfer_arms.Width / 2, golfer_arms.Height / 2), golferscale, SpriteEffects.None, 1.0f);
                        }

                        if (Game_State != GlobalVariables.GameState.ViewingLevel)
                        {
                            ViewFocus = golfball.position;
                        }

                        switch (Game_State)
                        {
                            case GlobalVariables.GameState.ViewingLevel:
                                break;
                            case GlobalVariables.GameState.NormalSwing:
                                break;
                            case GlobalVariables.GameState.PuttingSwing:
                                break;
                            case GlobalVariables.GameState.BallInMotion:
                                break;
                            case GlobalVariables.GameState.WaterHazard:
                                break;
                            case GlobalVariables.GameState.LevelComplete:
                                break;
                        }

                        if (golfball != null)
                        {
                            spriteBatch.Draw(golfBall, new Rectangle((int)(golfball.position.X - (golfball.width / 2)), (int)(golfball.position.Y - (golfball.height / 2)), (int)golfball.width, (int)golfball.height), new Rectangle(0, 0, golfBall.Width, golfBall.Height), Color.White);
                        }

                        break;
                    case GlobalVariables.ProgramState.EndGame:
                        break;
                }

                spriteBatch.End();

                renderBasicEffect.Projection = Matrix.CreateOrthographicOffCenter(ViewFocus.X - 400.0f, ViewFocus.X + 400.0f, ViewFocus.Y + 240.0f, ViewFocus.Y - 240.0f, 0, 10);
                //renderBasicEffect.Projection = Matrix.CreateOrthographicOffCenter(0, 800, 480, 0, 0, 10);

                graphics.GraphicsDevice.SetRenderTarget(null); //Reset the render target to the normall screen backbuffer
                //graphics.GraphicsDevice.Clear(new Color(51, 204, 255));
                graphics.GraphicsDevice.Clear(new Color(0, 0, 0));
                graphics.GraphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
                renderBasicEffect.Texture = offscreenRenderTarget;
                renderBasicEffect.CurrentTechnique.Passes[0].Apply();
                graphics.GraphicsDevice.DrawUserIndexedPrimitives<VertexPositionColorTexture>(PrimitiveType.TriangleList, vertices, 0, vertices.Length, indices, 0, indices.Length / 3);

            }
            else
            {
                graphics.GraphicsDevice.SetRenderTarget(null); //Reset the render target to the normall screen backbuffer
            }

            spriteBatch.Begin();
            switch (Program_State)
            {
                case GlobalVariables.ProgramState.SplashScreen:
                    spriteBatch.Draw(splashscreentexture, new Vector2(0.0f, 0.0f), Color.White);
                    break;
                case GlobalVariables.ProgramState.Menu:
                    spriteBatch.Draw(menutexture, new Vector2(0.0f, 0.0f), Color.White);
                    break;
                case GlobalVariables.ProgramState.Game:
                    //Drawing all the controls and interface

                    NormalSwingControl.Draw(gameTime, spriteBatch);
                    PuttingSwingControl.Draw(gameTime, spriteBatch);

                switch (Game_State)
                    {
                        case GlobalVariables.GameState.ViewingLevel:
                            spriteBatch.DrawString(fontLarge, "View the Level", new Vector2(220, 200), Color.DarkBlue);
                            spriteBatch.DrawString(font, "Touch the screen in 2 places to tee off", new Vector2(180, 260), Color.White);
                            break;
                        case GlobalVariables.GameState.NormalSwing:
                            break;
                        case GlobalVariables.GameState.PuttingSwing:
                            break;
                        case GlobalVariables.GameState.WaterHazard:
                            spriteBatch.DrawString(fontLarge, "Water Hazard!", new Vector2(200, 200), Color.DarkBlue);
                            spriteBatch.DrawString(font, "Touch the screen in 3 places to tee off again", new Vector2(175, 260), Color.White);
                            break;
                        case GlobalVariables.GameState.LevelComplete:
                            spriteBatch.DrawString(fontLarge, "Hole Complete in " + levels[currentlevel].numberofshots.ToString("0") + " shots", new Vector2(110, 200), Color.Red);
                            spriteBatch.DrawString(font, "Touch the screen in 3 places to continue", new Vector2(175, 260), Color.White);
                            break;
                    }
                    spriteBatch.DrawString(font, "Hole :" + (currentlevel + 1).ToString() + ", Shots :" + (levels[currentlevel].numberofshots).ToString("0"), new Vector2(0, 0), Color.White);


                    if (GlobalVariables.WindAcceleration.X >= 0.0f)
                    {
                        spriteBatch.Draw(pixelsquare, new Rectangle(600, 40, (int)(GlobalVariables.WindAcceleration.X * 40.0f), 20), Color.Yellow);
                    }
                    else
                    {
                        spriteBatch.Draw(pixelsquare, new Rectangle(600 + (int)(GlobalVariables.WindAcceleration.X * 40.0f), 40, (int)(-GlobalVariables.WindAcceleration.X * 40.0f), 20), Color.Yellow);
                    }
                    spriteBatch.Draw(pixelsquare, new Rectangle(598, 30, 4, 40), Color.WhiteSmoke);

                    break;

                case GlobalVariables.ProgramState.EndGame:
                    spriteBatch.Draw(endscreentexture, new Rectangle(0, 0, 800, 480), Color.White);
                    int shots = 0;
                    for (int i = 0; i < numberofLevels; i++)
                    {
                        shots += levels[i].numberofshots;
                    }
                    spriteBatch.DrawString(font, shots.ToString() + " shots for " + numberofLevels.ToString() + " holes", new Vector2(275, 250), Color.White);
                    break;
            }
            spriteBatch.DrawString(font, "FPS:D-" + fps.DrawFPS.ToString("0") + ",U-" + fps.UpdateFPS.ToString("0"), new Vector2(640, 0), Color.White);

            spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
