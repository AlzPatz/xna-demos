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
    public class ScreenSplash : FrontEndScreen
    {
        int timer;

        public override void Update(GameTime gameTime)
        {
            timer = gameTime.TotalGameTime.Seconds;
            if (timer > 1)
                FrontEndScreen.PushScreen("front");
            
            base.Update(gameTime);
        }

        public override void InputPressed(Buttons button)
        {
            if (button == Buttons.Start)
                FrontEndScreen.PushScreen("front");

            base.InputPressed(button);
        }

        public override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            base.Draw(gameTime, spriteBatch);

            string text = "SPLASH SCREEN";
            Vector2 textDims = Style.FontLarge.MeasureString(text);//Find size of font
            Vector2 position = StylePositions.Middle; //find position of first menu item
            position.X -= textDims.X / 2;//Center the text
            position.Y -= textDims.Y / 2;//Center the text

            spriteBatch.DrawString(Style.FontLarge, text, position, Color.CornflowerBlue);
        }
    }
}
