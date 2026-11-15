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

namespace GrappleGranny
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    /// 
    public enum CameraType
    {
        Fixed, Follow
    }

    public enum ControlType
    {
        MultiTouch, ButtonToggle
    }

    public enum ToggleTouchState
    {
        None, GrappleArea, FreeFallArea, GlideArea, ParachuteArea
    }

    public class Game1 : Microsoft.Xna.Framework.Game
    {
        CameraType cameratype= CameraType.Follow;
        ControlType controltype = ControlType.ButtonToggle;
        ToggleTouchState toggletouchstate = ToggleTouchState.None;
        GlobalVariables.GrannyState beforechutestate;
        bool justtoggletouch = false;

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

        int numberofLevels = 9;
        int currentlevel = 0;

        Texture2D[] levelTextures;
        level[] levels;

        Texture2D grannyBall;

        Texture2D ropepiece;
        Texture2D glider;
        Texture2D parachute;

        //Touch Toggle Control Pads
        Texture2D touch_grapplepad;
        Texture2D touch_freefallpad;
        Texture2D touch_glideandchutepad;
        float touch_pad_alpha = 0.25f;
        Color touch_overlaycolour;
        //BasicEffect shader;

        Granny granny;

        SpriteFont font;
        SpriteFont fontLarge;

        //State Variables
        GlobalVariables.ProgramState Program_State = GlobalVariables.ProgramState.SplashScreen;
        GlobalVariables.GameState Game_State = GlobalVariables.GameState.Launch;

        //Splash Screen Variables
        int splashscreentime = 5000;
        int splashscreencount = 0;
        Texture2D splashscreentexture;

        //Menu Variables
        Texture2D menutexture;

        //Level Variables
        bool leveljuststarted;
        //Launcher
        bool launcherpressed;
        Vector2 launcherinitialposition;
        Vector2 launcherendposition;
        Vector2 launchunitvector;
        float launcherdistance;
        float maxlauncherdistance = 200.0f;
        float launchmultiple = 2.0f;
        Texture2D cross;

        //Dead
        bool justdead = false;
        //Complete
        bool justcomplete = false;

        //End Game
        Texture2D endscreentexture;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft;
            graphics.PreferredBackBufferWidth = 800;
            graphics.PreferredBackBufferHeight = 480;
            graphics.ApplyChanges();

            TargetElapsedTime = TimeSpan.FromTicks(333333);

            input = new inputEngine();
       }

        void SetUpVerticesAndIndexBuffer()
        {
            vertices[0] = new VertexPositionColorTexture(new Vector3(0, 0, -10), Color.White, new Vector2(0, 0));
            vertices[1] = new VertexPositionColorTexture(new Vector3(800, 0, -10), Color.White, new Vector2(1.0f, 0));
            vertices[2] = new VertexPositionColorTexture(new Vector3(0, 480, -10), Color.White, new Vector2(0, 1.0f));
            vertices[3] = new VertexPositionColorTexture(new Vector3(800, 480, -10), Color.White, new Vector2(1.0f, 1.0f));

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
                        levels[i] = new level(new Vector2(12, 370), 0, 1, 1, ref currentlevel);
                        break;
                    case 1:
                        levels[i] = new level(new Vector2(12, 370), 1, 1, 1, ref currentlevel);
                        break;
                    case 2:
                        levels[i] = new level(new Vector2(12, 370), 1, 0, 0, ref currentlevel);
                        break;
                    case 3:
                        levels[i] = new level(new Vector2(12, 370), 2, 2, 2, ref currentlevel);
                        break;
                    case 4:
                        levels[i] = new level(new Vector2(12, 370), 2, 2, 2, ref currentlevel);
                        break;
                    case 5:
                        levels[i] = new level(new Vector2(12, 370), 2, 2, 2, ref currentlevel);
                        break;
                    case 6:
                        levels[i] = new level(new Vector2(12, 80), 2, 2, 2, ref currentlevel);
                        break;
                    case 7:
                        levels[i] = new level(new Vector2(12, 80), 2, 2, 2, ref currentlevel);
                        break;
                    case 8:
                        levels[i] = new level(new Vector2(12, 80), 2, 2, 2, ref currentlevel);
                        break;
                }
            }

            splashscreentexture = Content.Load<Texture2D>("splashscreen");
            menutexture = Content.Load<Texture2D>("menuscreen");
            endscreentexture = Content.Load<Texture2D>("endgamescreen");

            grannyBall = Content.Load<Texture2D>("circle");
            ropepiece = Content.Load<Texture2D>("ropepiece");
            glider = Content.Load<Texture2D>("glider");
            parachute = Content.Load<Texture2D>("parachute");
            touch_overlaycolour = new Color((int)(255.0f * touch_pad_alpha), (int)(255.0f * touch_pad_alpha), (int)(255.0f * touch_pad_alpha), (int)(255.0f * touch_pad_alpha));

            cross = Content.Load<Texture2D>("cross");

            touch_grapplepad = Content.Load<Texture2D>("touch_grapplepad");
            touch_freefallpad = Content.Load<Texture2D>("touch_freefallpad");
            touch_glideandchutepad = Content.Load<Texture2D>("touch_glidandparachutepad");

            font = Content.Load<SpriteFont>("Font");
            fontLarge = Content.Load<SpriteFont>("FontLarge");

            //Set up 3D Rendering
            SetUpVerticesAndIndexBuffer();
            offscreenRenderTarget = new RenderTarget2D(graphics.GraphicsDevice, 800, 480);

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
                            controltype = ControlType.MultiTouch;
                            cameratype = CameraType.Fixed;
                            currentlevel = 0;
                            Game_State = GlobalVariables.GameState.Launch;
                            leveljuststarted = true;
                            for (int i = 0; i < numberofLevels; i++ )
                            {
                                levels[i].completiontime = 0.0f;
                                levels[i].numberoftries = 0;
                            }
                        }

                        if (input.CurrentTouchPoints[0].XPos > 577 && input.CurrentTouchPoints[0].YPos > 370 && input.CurrentTouchPoints[0].XPos < 750 && input.CurrentTouchPoints[0].YPos < 450 && input.CurrentTouchPoints[0].TimeTouched == 0.0f)
                        {
                            Program_State = GlobalVariables.ProgramState.Game;
                            controltype = ControlType.ButtonToggle;
                            cameratype = CameraType.Follow;
                            currentlevel = 0;
                            Game_State = GlobalVariables.GameState.Launch;
                            leveljuststarted = true;
                            for (int i = 0; i < numberofLevels; i++)
                            {
                                levels[i].completiontime = 0.0f;
                                levels[i].numberoftries = 0;
                            }
                        }
                    }
                    break;
                case GlobalVariables.ProgramState.Game:

                    switch (Game_State)
                    {
                        case GlobalVariables.GameState.Launch:
                            //Start of Level
                            if (leveljuststarted)
                            {
                                leveljuststarted = false;
                                launcherpressed = false;
                                justdead = false;
                                justcomplete = false;
                                granny = new Granny(levels[currentlevel].startPosition.X, levels[currentlevel].startPosition.Y);
                                granny.alive = true; //not sure if needed as is set to true when a granny object is made
                                granny.reachedendoflevel = false; //again, not sure if needed for reason above
                            }

                            if (!launcherpressed)
                            {
                                if (input.NumberOfCurrentTouchPoints > 0 && input.CurrentTouchPoints[0].TimeTouched==0.0f)
                                {
                                    launcherinitialposition = new Vector2(input.CurrentTouchPoints[0].XPos, input.CurrentTouchPoints[0].YPos);
                                    launcherendposition = new Vector2(input.CurrentTouchPoints[0].XPos, input.CurrentTouchPoints[0].YPos); //Just so something is set
                                    launchunitvector = Vector2.Zero;
                                    launcherdistance = 0.0f;
                                    launcherpressed = true;
                                }
                            }
                            else
                            {
                                if (input.NumberOfCurrentTouchPoints == 0)
                                {
                                    //Fire granny
                                    Game_State = GlobalVariables.GameState.Playing;
                                    granny.State = GlobalVariables.GrannyState.Freefall;
                                    float distance;
                                    if(launcherdistance > maxlauncherdistance) distance = maxlauncherdistance;
                                    else distance = launcherdistance;
                                    granny.velocity = launchunitvector * launchmultiple * (distance / GlobalVariables.DistanceScaler);
                                }
                                else
                                {
                                    //Update our end position
                                    launcherendposition = new Vector2(input.CurrentTouchPoints[0].XPos, input.CurrentTouchPoints[0].YPos);
                                    launchunitvector = launcherinitialposition - launcherendposition;
                                    launcherdistance = launchunitvector.Length();
                                    launchunitvector.Normalize();
                                }
                            }
                            break;
                        case GlobalVariables.GameState.Playing:
                            if (!granny.alive)
                            {
                                Game_State = GlobalVariables.GameState.Dead;
                                justdead = true;
                            }
                            else if (granny.reachedendoflevel)
                            {
                                Game_State = GlobalVariables.GameState.LevelComplete;
                                justcomplete = true;
                            }
                            else
                            {
                                levels[currentlevel].completiontime += (float)gameTime.ElapsedGameTime.TotalSeconds;

                                switch (controltype)
                                {
                                    case ControlType.MultiTouch:
                                        if (input.NumberOfCurrentTouchPoints > 0)
                                        {
                                            if (input.NumberOfCurrentTouchPoints == 1)
                                            {
                                                if (input.CurrentTouchPoints[0].TimeTouched == 0.0f && !granny.isgrappling)
                                                {
                                                    granny.State = GlobalVariables.GrannyState.Grapple;
                                                    //If just touched then this is a fresh grappling Hook

                                                    granny.isgrappling = true;
                                                    Vector2 grannymove = granny.position - granny.positionLast;
                                                    granny.grapple = new GrapplingHook(ref granny.position, ref granny.positionLast, input.CurrentTouchPoints[0], ref levels[currentlevel].levelmask, ref cameratype);
                                                    if (granny.grapple.grappleFailed)
                                                    {
                                                        granny.isgrappling = false;
                                                        granny.State = GlobalVariables.GrannyState.Freefall;
                                                    }
                                                    else
                                                    {
                                                        granny.position = granny.grapple.segments[granny.grapple.numSegments - 1].positionCurrent;
                                                        granny.positionLast = granny.position - grannymove;
                                                    }
                                                }
                                            }
                                            if (input.NumberOfCurrentTouchPoints == 2)
                                            {
                                                granny.isgrappling = false;
                                                granny.State = GlobalVariables.GrannyState.Glide;
                                            }
                                            if (input.NumberOfCurrentTouchPoints == 3)
                                            {
                                                granny.isgrappling = false;
                                                granny.State = GlobalVariables.GrannyState.Parachute;
                                            }
                                        }
                                        else
                                        {
                                            granny.isgrappling = false;
                                            granny.State = GlobalVariables.GrannyState.Freefall;
                                        }
                                        break;

                                    case ControlType.ButtonToggle:
                                        //Set up toggle touch
                                        if (input.NumberOfCurrentTouchPoints > 0)
                                        {
                                            if (input.CurrentTouchPoints[0].TimeTouched == 0) justtoggletouch = true;
                                            else justtoggletouch = false;

                                            //Now check where the toggle is 
                                            if (input.CurrentTouchPoints[0].XPos >= 0 && input.CurrentTouchPoints[0].XPos < 160 &&
                                                input.CurrentTouchPoints[0].YPos >= 0 && input.CurrentTouchPoints[0].YPos < 480)
                                            {
                                                toggletouchstate = ToggleTouchState.FreeFallArea;
                                            }
                                            else if (input.CurrentTouchPoints[0].XPos >= 640 && input.CurrentTouchPoints[0].XPos < 800 &&
                                                input.CurrentTouchPoints[0].YPos >= 0 && input.CurrentTouchPoints[0].YPos < 240)
                                            {
                                                toggletouchstate = ToggleTouchState.GlideArea;
                                            }
                                            else if (input.CurrentTouchPoints[0].XPos >= 640 && input.CurrentTouchPoints[0].XPos < 800 &&
                                                input.CurrentTouchPoints[0].YPos >= 240 && input.CurrentTouchPoints[0].YPos < 480)
                                            {
                                                toggletouchstate = ToggleTouchState.ParachuteArea;
                                            }
                                            else toggletouchstate = ToggleTouchState.GrappleArea;
                                        }
                                        else
                                        {
                                            if (toggletouchstate != ToggleTouchState.None) justtoggletouch = true;
                                            else justtoggletouch = false;
                                            toggletouchstate = ToggleTouchState.None;
                                        }

                                        switch (toggletouchstate)
                                        {
                                            case ToggleTouchState.GrappleArea:
                                                if (justtoggletouch)
                                                {

                                                    GlobalVariables.GrannyState oldstate = granny.State;

                                                    granny.State = GlobalVariables.GrannyState.Grapple;
                                                    //If just touched then this is a fresh grappling Hook

                                                    granny.isgrappling = true;
                                                    Vector2 grannymove = granny.position - granny.positionLast;
                                                    granny.grapple = new GrapplingHook(ref granny.position, ref granny.positionLast, input.CurrentTouchPoints[0], ref levels[currentlevel].levelmask, ref cameratype);
                                                    if (granny.grapple.grappleFailed)
                                                    {
                                                        granny.isgrappling = false;
                                                        granny.State = oldstate;
                                                    }
                                                    else
                                                    {
                                                        granny.position = granny.grapple.segments[granny.grapple.numSegments - 1].positionCurrent;
                                                        granny.positionLast = granny.position - grannymove;
                                                    }
                                                }
                                                break;
                                            case ToggleTouchState.GlideArea:
                                                granny.isgrappling = false;
                                                granny.State = GlobalVariables.GrannyState.Glide;
                                                break;
                                            case ToggleTouchState.ParachuteArea:
                                                if (justtoggletouch)
                                                {
                                                    beforechutestate = granny.State;
                                                }

                                                granny.isgrappling = false;
                                                granny.State = GlobalVariables.GrannyState.Parachute;
                                                break;
                                            case ToggleTouchState.FreeFallArea:
                                                if (justtoggletouch)
                                                {
                                                    granny.isgrappling = false;
                                                    granny.State = GlobalVariables.GrannyState.Freefall;
                                                }
                                                break;
                                            case ToggleTouchState.None:
                                                if (justtoggletouch)
                                                {
                                                    if (granny.State == GlobalVariables.GrannyState.Parachute)
                                                    {
                                                        if (beforechutestate != GlobalVariables.GrannyState.Grapple)
                                                        {
                                                            granny.State = beforechutestate;
                                                        }
                                                        else
                                                        {
                                                            granny.State = GlobalVariables.GrannyState.Freefall;
                                                        }

                                                        granny.isgrappling = false;
                                                    }
                                                }
                                                break;
                                        }
                                        break;
                                }

                                granny.Update(gameTime, ref levels[currentlevel].levelmask);
                            }
                            break;
                        case GlobalVariables.GameState.Dead:
                            if (justdead)
                            {
                                justdead = false;
                            }
                            if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched == 0)
                            {
                                Game_State = GlobalVariables.GameState.Launch;
                                levels[currentlevel].numberoftries++;
                                leveljuststarted = true;
                            }
                            break;
                        case GlobalVariables.GameState.LevelComplete:
                            if (justcomplete)
                            {
                                justcomplete = false;
                            }
                            if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched == 0)
                            {
                                Game_State = GlobalVariables.GameState.Launch;
                                leveljuststarted = true;
                                currentlevel++;
                                if (currentlevel == numberofLevels)
                                {
                                    Program_State = GlobalVariables.ProgramState.EndGame;
                                }
                            }
                            break;
                    }

                    break;
                case GlobalVariables.ProgramState.EndGame:
                    if (input.NumberOfCurrentTouchPoints == 3 && input.CurrentTouchPoints[2].TimeTouched==0)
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
                    spriteBatch.Draw(levelTextures[currentlevel], new Rectangle(0, 0, 800, 480), Color.White);

                    switch (Game_State)
                    {
                        case GlobalVariables.GameState.Launch:
                           
                            break;
                        case GlobalVariables.GameState.Playing:
                           
                            if (granny.State == GlobalVariables.GrannyState.Grapple)
                            {
                                for (int i = 0; i < granny.grapple.numSegments - 1; i++) //Draw all but the end one
                                {
                                    spriteBatch.Draw(ropepiece, new Vector2(granny.grapple.segments[i].positionCurrent.X - 2.0f, granny.grapple.segments[i].positionCurrent.Y - 2.0f), Color.White);
                                }
                            }

                            switch (granny.State)
                            {
                                case GlobalVariables.GrannyState.Glide:
                                    SpriteEffects sp = new SpriteEffects();
                                    if (granny.velocity.X >= 0.0f) sp = SpriteEffects.None;
                                    else sp = SpriteEffects.FlipHorizontally;
                                    spriteBatch.Draw(glider, granny.position, new Rectangle(0, 0, 25, 255), Color.White, 0.0f, new Vector2(12.5f, 12.5f), 1.3f, sp, 1.0f);
                                    break;
                                case GlobalVariables.GrannyState.Parachute:
                                    float angle = 0.0f;
                                    if (granny.velocity != Vector2.Zero)
                                    {
                                        Vector2 vec = -granny.velocity;
                                        vec.Normalize();
                                        Vector2 up = new Vector2(0, -1);
                                        if (vec.X >= 0.0f)
                                        {
                                            angle = (float)Math.Acos((double)Vector2.Dot(up, vec));
                                        }
                                        else
                                        {
                                            angle = (float)((2.0 * Math.PI) - Math.Acos((double)Vector2.Dot(up, vec)));
                                        }
                                    }
                                    spriteBatch.Draw(parachute, granny.position, new Rectangle(0, 0, 25, 255), Color.White, angle, new Vector2(12.5f, 12.5f), 1.5f, SpriteEffects.None, 1.0f);
                                    break;
                            }

                            break;
                        case GlobalVariables.GameState.Dead:
                           
                            break;
                        case GlobalVariables.GameState.LevelComplete:
                           
                            break;
                    }

                    if (granny != null)
                    {
                        spriteBatch.Draw(grannyBall, new Rectangle((int)(granny.position.X - (granny.width / 2)), (int)(granny.position.Y - (granny.height / 2)), (int)granny.width, (int)granny.height), new Rectangle(0, 0, grannyBall.Width, grannyBall.Height), Color.White);
                    }

                    break;
                case GlobalVariables.ProgramState.EndGame:
                    break;
            }
            
            spriteBatch.End();

            if (Program_State == GlobalVariables.ProgramState.Game && cameratype == CameraType.Follow&& granny != null)
            {
               renderBasicEffect.Projection = Matrix.CreateOrthographicOffCenter(granny.position.X - 400.0f, granny.position.X + 400.0f, granny.position.Y + 240.0f, granny.position.Y - 240.0f, 0, 10);
            }
            else
            {
                renderBasicEffect.Projection = Matrix.CreateOrthographicOffCenter(0,800, 480,0, 0, 10);
            }

            graphics.GraphicsDevice.SetRenderTarget(null); //Reset the render target to the normall screen backbuffer
            //graphics.GraphicsDevice.Clear(new Color(51, 204, 255));
            graphics.GraphicsDevice.Clear(new Color(255, 0, 0));
            graphics.GraphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;
            renderBasicEffect.Texture = offscreenRenderTarget;
            renderBasicEffect.CurrentTechnique.Passes[0].Apply();
            graphics.GraphicsDevice.DrawUserIndexedPrimitives<VertexPositionColorTexture>(PrimitiveType.TriangleList, vertices, 0, vertices.Length, indices, 0, indices.Length / 3);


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
                   
                    //Draw touch controls
                    if (controltype == ControlType.ButtonToggle)
                    {
                        spriteBatch.Draw(touch_freefallpad, new Rectangle(0, 0, 160, 480), touch_overlaycolour);
                        spriteBatch.Draw(touch_grapplepad, new Rectangle(160, 0, 480, 480), touch_overlaycolour);
                        spriteBatch.Draw(touch_glideandchutepad, new Rectangle(640, 0, 160, 480), touch_overlaycolour);
                    }

                    switch (Game_State)
                    {
                        case GlobalVariables.GameState.Launch:
                            if (launcherpressed)
                            {
                                //Draw the arrows representing direction and where presses were on screen
                                float distance;
                                if (launcherdistance > maxlauncherdistance) distance = maxlauncherdistance;
                                else distance = launcherdistance;
                                Vector2 ballcross = granny.position + (launchunitvector * distance);
                                if (cameratype == CameraType.Fixed)
                                {
                                    spriteBatch.Draw(cross, ballcross, new Rectangle(0, 0, 45, 45), Color.DarkRed, 0.0f, new Vector2(22.5f, 22.5f), 0.5f, SpriteEffects.None, 1.0f);
                                }
                                else
                                {
                                    spriteBatch.Draw(cross, ballcross - granny.position + new Vector2(400,240), new Rectangle(0, 0, 45, 45), Color.DarkRed, 0.0f, new Vector2(22.5f, 22.5f), 0.5f, SpriteEffects.None, 1.0f);
                                }
                                spriteBatch.Draw(cross, launcherinitialposition, new Rectangle(0, 0, 45, 45), Color.DarkRed, 0.0f, new Vector2(22.5f, 22.5f), 1.0f, SpriteEffects.None, 1.0f);
                                spriteBatch.Draw(cross, launcherendposition, new Rectangle(0, 0, 45, 45), Color.DarkRed, 0.0f, new Vector2(22.5f, 22.5f), 1.0f, SpriteEffects.None, 1.0f);
                            }
                           break;
                       

                        case GlobalVariables.GameState.Playing:
                            break;
                        case GlobalVariables.GameState.Dead:
                            spriteBatch.DrawString(fontLarge, "Granny is down!", new Vector2(200, 200), Color.Black);
                            spriteBatch.DrawString(font, "Touch the screen in 3 places to restart", new Vector2(175, 260), Color.Black);
                            break;
                        case GlobalVariables.GameState.LevelComplete:
                            spriteBatch.DrawString(fontLarge, "Level Complete in " + levels[currentlevel].completiontime.ToString("0.0") + "s", new Vector2(110, 200), Color.Black);
                            spriteBatch.DrawString(font, "Touch the screen in 3 places to continue", new Vector2(175, 260), Color.Black);
                            break;
                    }
                            spriteBatch.DrawString(font, "Level :" + (currentlevel + 1).ToString() + ", Attempt :" + levels[currentlevel].numberoftries.ToString("0") + ", Time :" + levels[currentlevel].completiontime.ToString("0.00") + "s", new Vector2(0, 0), Color.Black);
                    break;
                case GlobalVariables.ProgramState.EndGame:
                    spriteBatch.Draw(endscreentexture, new Rectangle(0, 0, 800, 480), Color.White);
                    float time = 0.0f;
                    int tries = 0;
                    for (int i = 0; i < numberofLevels; i++)
                    {
                        time += levels[i].completiontime;
                        tries += levels[i].numberoftries;
                    }
                    spriteBatch.DrawString(fontLarge, "Total Time : " + time.ToString("0.00") + " seconds", new Vector2(55, 235), Color.Red);
                    spriteBatch.DrawString(font, tries.ToString() + " attempts for " + numberofLevels.ToString() + " levels", new Vector2(275, 300), Color.White);
                    break;
            }
                spriteBatch.DrawString(font, "FPS:D-" + fps.DrawFPS.ToString("0") + ",U-" + fps.UpdateFPS.ToString("0"), new Vector2(640, 0), Color.White);
          
            spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
