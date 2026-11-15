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

namespace Verlet_Integration_Test___Rope
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        Texture2D ropepiece;
        Texture2D mass;

        Rope rope;

        fpsCalculator fps = new fpsCalculator(1.0f);
        SpriteFont font;
        input inputengine;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";

            // Frame rate is 30 fps by default for Windows Phone.
            TargetElapsedTime = TimeSpan.FromTicks(333333);

            graphics.SupportedOrientations = DisplayOrientation.Portrait;
            graphics.PreferredBackBufferWidth = 480;
            graphics.PreferredBackBufferHeight = 800;
            graphics.ApplyChanges();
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
        }

        /// <summary>
        /// LoadContent will be called once per game and is the place to load
        /// all of your content.
        /// </summary>
        protected override void LoadContent()
        {
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            ropepiece = Content.Load<Texture2D>("ropepiece");
            mass = Content.Load<Texture2D>("circle");
            font = Content.Load<SpriteFont>("Font");

            inputengine = new input();

            rope = new Rope();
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
            inputengine.UpdateInput(gameTime);
            fps.UpdateUpdateFPS(gameTime);

            //Move ball
            if (inputengine.NumberOfCurrentTouchPoints > 0)
            {
                rope.segments[rope.numSegments - 1].xCurrent = inputengine.CurrentTouchPoints[0].XPos;
                rope.segments[rope.numSegments - 1].yCurrent = inputengine.CurrentTouchPoints[0].YPos;
            }

            for (int j = 0; j < rope.numVerletSteps; j++)
            {
                //Update our Rope
                rope.VerletIntegrationStep(gameTime);
                rope.SatisfyConstraints();
            }
            base.Update(gameTime);
        }

        /// <summary>
        /// This is called when the game should draw itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            fps.UpdateDrawFPS(gameTime);

            GraphicsDevice.Clear(Color.CornflowerBlue);
            
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);

            //Draw a rope piece on all the segments, except the end, which is a circle
            for (int i = 0; i < rope.numSegments - 1; i++)
            {
                spriteBatch.Draw(ropepiece, new Vector2(rope.segments[i].xCurrent - 2.0f, rope.segments[i].yCurrent - 2.0f), Color.White);
            }
            spriteBatch.Draw(mass, new Vector2(rope.segments[rope.numSegments - 1].xCurrent -12.5f, rope.segments[rope.numSegments - 1].yCurrent-12.5f), Color.White);
            spriteBatch.DrawString(font, "FPS:D-" + fps.DrawFPS.ToString("0") + ",U-" + fps.UpdateFPS.ToString("0"), new Vector2(0, 0), Color.Black);
            spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
