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
using Ape2D.Components;
using Ape2D.CoreEngine;
using Ape2D.BeatGameScreens;

namespace Beat
{
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        GameDirector gameDirector;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            gameDirector = new GameDirector(StorageContainer.TitleLocation);
        }


        protected override void Initialize()
        {
            gameDirector.Initialise(ref graphics);
            base.Initialize();
        }


        protected override void LoadContent()
        {
            gameDirector.LoadContent();
            base.LoadContent();
        }

        protected override void UnloadContent()
        {
            gameDirector.UnloadContent();
            base.UnloadContent();
        }


        protected override void Update(GameTime gameTime)
        {
            if (gameDirector.engine.soundEngineManager.musicEngine.ChangeCursor)
            {
                gameDirector.engine.soundEngineManager.musicEngine.SetCursor(this, gameDirector.engine.soundEngineManager.musicEngine.CCursor);
                gameDirector.engine.soundEngineManager.musicEngine.ChangeCursor = false;
            }
            gameDirector.Update(ref gameTime);
            base.Update(gameTime);
            if (gameDirector.ExitGame) this.Exit();
        }


        protected override void Draw(GameTime gameTime)
        {
            gameDirector.Draw(ref gameTime);
            //fpsampletime ToString title bar
            Window.Title = "PhonoJack Concept Build v" + gameDirector.VersionNumber.ToString() + " on Ape2D Engine: Updating @ " + gameDirector.engine.fpsCalculator.updateFPS.ToString("0.0") + "fps" + " | Drawing @ " + gameDirector.engine.fpsCalculator.drawFPS.ToString("0.0") + "fps";
            base.Draw(gameTime);
        }
    }
}

