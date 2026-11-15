using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Input;
using Ape2D.CoreEngine.FrontEnd;

namespace Ape2D.BeatFrontEndScreens
{
    class ScreenGame : FrontEndScreen
    {
        public ScreenGame()
        {
        }

      public override void InputPressed(Buttons button)
        {
            if (button == Buttons.Back)
            {
                FrontEndScreen.PopScreen(); 
            }
            base.InputPressed(button);
        }
    }
}
