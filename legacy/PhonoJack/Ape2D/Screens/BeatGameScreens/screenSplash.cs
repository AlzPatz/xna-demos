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
    public class screenLogo : GameScreen
    {
        Sprite SpriteLogoScreen;

        bool screenFinished = false;
        bool exitgame = false;

        //Timing Variables
        int timeofscreen = 0;
        int currentime = 0;
        int lasttime = 0;
        int timecount = 0;

        public screenLogo()
        {

        }

        protected override void Load()
        {
            SpriteLogoScreen = new Sprite(0, 0, "Content/logoscreen", false);
            AddComponent(SpriteLogoScreen);
        }

        public override void UpdateComponents(ref GameTime gameTime)
        {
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
