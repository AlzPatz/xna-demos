//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using Ape2D.CoreEngine;
using Ape2D.CoreEngine.Game;
using Ape2D.Components.GameScreen;

namespace Ape2D.BeatGameScreens
{
    public class screenMainMenu : GameScreen
    {
        Sprite spriteMainMenu;

        bool screenFinished = false;
        bool exitgame = false;


        protected override void Load()
        {
            spriteMainMenu = new Sprite(0, 0, "Content/mainmenu", false);
            AddComponent(spriteMainMenu);
        }

        public override void UpdateComponents(ref GameTime gameTime)
        {
           
            // Allows the game to exit (back button or escape on the keyboard)
            if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.B) || Engine.inputHandler.IsKeyBoardKeyPressed(Keys.B)) exitgame = true;
            if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.A) || Engine.inputHandler.IsKeyBoardKeyPressed(Keys.A)) screenFinished = true;
            base.UpdateComponents(ref gameTime);
        }

        public bool ScreenFinished
        { get { return screenFinished; } }
        public bool ExitGame
        { get { return exitgame; } }
    }
}
