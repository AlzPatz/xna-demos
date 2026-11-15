//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using Ape2D.CoreEngine.Game;
using Ape2D.Components.GameScreen;

namespace Ape2D.BeatGameScreens
{
    public class screenSplash : GameScreen
    {
        Sprite spriteSplashScreen;

        bool screenFinished = false;
        bool exitgame = false;

        //Timing Variables
        int timeofscreen = 0;
        int currentime = 0;
        int lasttime = 0;
        int timecount = 0;

        public screenSplash(int time)
        {
            timeofscreen = time;
        }

        protected override void Load()
        {
            spriteSplashScreen = new Sprite(0, 0, "Content/splashscreen", false);
            AddComponent(spriteSplashScreen);
        }

        public override void UpdateComponents(ref GameTime gameTime)
        {
            lasttime = currentime;
            currentime = (int)gameTime.TotalRealTime.TotalMilliseconds;
            timecount += currentime - lasttime;
            if (timecount > timeofscreen) screenFinished = true;

            // Allows the game to exit (back button or escape on the keyboard)
            if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Back) || Engine.inputHandler.IsKeyBoardKeyPressed(Keys.Escape)) exitgame = true;
            base.UpdateComponents(ref gameTime);
        }

        public bool ScreenFinished
        { get { return screenFinished; } }
        public bool ExitGame
        { get { return exitgame; } }
    }
}
