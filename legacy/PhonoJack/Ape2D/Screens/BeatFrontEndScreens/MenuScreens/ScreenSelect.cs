using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Ape2D.CoreEngine.FrontEnd;

namespace Ape2D.BeatFrontEndScreens
{
    public class ScreenSelect : ScreenMenu
    {
        public override void InputPressed(Buttons button)
        {
            if (button == Buttons.Back)
            {
                FrontEndScreen.PopScreen(); //This will knock this screen off the stack, a back button
            }
            else if (button == Buttons.Start)
            {
                FrontEndScreen.PushScreen("game"); //Go to the game
                FrontEndScreen.ActiveScreen.Reset();
            }
            base.InputPressed(button);
        }
    }
}
