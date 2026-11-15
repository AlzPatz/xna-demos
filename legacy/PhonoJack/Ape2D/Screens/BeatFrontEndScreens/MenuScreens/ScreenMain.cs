using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Ape2D.CoreEngine.FrontEnd;
using Ape2D.EngineClasses.FrontEnd;

namespace Ape2D.BeatFrontEndScreens
{
    public class ScreenMain : ScreenMenu
    {
        public ScreenMain()
        {
            this.ItemNames.Add("Play Game");
            this.ItemNames.Add("Level Select");
            this.ItemNames.Add("Options");
        }

        public override void InputPressed(Buttons button)
        {
            if (button == Buttons.Start)
            {
                if (this.SelectionIndex == 0)
                {
                    FrontEndScreen.PushScreen("game");
                }
                else if (this.SelectionIndex == 1)
                {
                    FrontEndScreen.PushScreen("select");
                }
                else if (this.SelectionIndex == 2)
                {
                    FrontEndScreen.PushScreen("options");
                }
            }
            if (button == Buttons.Back)
                FrontEndScreen.PopScreen();

            base.InputPressed(button);
        }

        public override void DrawMenuItem(SpriteBatch spriteBatch, int itemIndex, Color colour)
        {
            string text = this.ItemNames[itemIndex];
            Vector2 textDims = Style.FontLarge.MeasureString(text);//Find size of font
            Vector2 position = StylePositions.MainMenu; //find position of first menu item
            position.X -= textDims.X / 2;//Center the text
            position.Y += itemIndex * textDims.Y * 1.5f;//Seperate the lines with a 1.5 padding

            spriteBatch.DrawString(Style.FontLarge, text, position, colour);
        }
    }
}

