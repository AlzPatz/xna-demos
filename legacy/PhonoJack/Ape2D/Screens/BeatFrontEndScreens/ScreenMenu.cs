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
    public class ScreenMenu : FrontEndScreen
    {
        protected int SelectionIndex;
        protected List<string> ItemNames = new List<string>();

        protected override void ProcessShow() //Reset the selection index, make sure anytime a menu comes into view it resets its selection
        {
            this.SelectionIndex = 0;
        }

        public override void InputPressed(Buttons button)
        {
            if (button == Buttons.DPadUp)
            {
                this.SelectionIndex--;
                if (this.SelectionIndex < 0)
                    this.SelectionIndex = ItemNames.Count - 1;
            }
            else if (button == Buttons.DPadDown)
            {
                this.SelectionIndex++;
                this.SelectionIndex %= ItemNames.Count;
            }
        }

        public virtual void DrawMenuItem(SpriteBatch spriteBatch, int itemIndex, Color colour) { } //Loop through the items and draw any items for the screens

        public override void Draw(GameTime gameTime, SpriteBatch spriteBatch) //Draw the items to screen
        {
            base.Draw(gameTime, spriteBatch);

            for (int i = 0; i < this.ItemNames.Count; i++)
            {
                Color colour = StyleColours.TextNormal;
                if (this.SelectionIndex == i)
                    colour = StyleColours.TextSelected;

                DrawMenuItem(spriteBatch, i, colour);
            }
        }
    }
}
