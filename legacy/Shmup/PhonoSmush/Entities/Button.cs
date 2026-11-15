using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace PhonoShmup
{
    public enum SmushButton
    {
        Blue,
        Red,
        Green,
        Yellow
    }

    public class Button : Entity
    {
        SmushButton m_Color;

        public Button(SmushButton color,Texture2D texture)
        {
            //Hard-coded quantity of frame based on texture width / frame width
            //I assume that all sprite sheet frame will always be set from left to right only on one single row.
            m_nFrameWidth = 50;
            m_nFrameCount = texture.Width / m_nFrameWidth;
            m_Texture = texture;
            m_nFrameDuration = 150;
            m_Color = color;
        }

        #region "XNA Events"

        public void LoadContent(ContentManager content)
        {
            switch (m_Color)
            {
                case SmushButton.Blue:
                    m_Texture = content.Load<Texture2D>(@"graphics/ButtonBlue");
                    break;
                case SmushButton.Red:
                    m_Texture = content.Load<Texture2D>(@"graphics/ButtonRed");
                    break;
                case SmushButton.Green:
                    m_Texture = content.Load<Texture2D>(@"graphics/ButtonGreen");
                    break;
                case SmushButton.Yellow:
                    m_Texture = content.Load<Texture2D>(@"graphics/ButtonYellow");
                    break;
            }
            
            
            //Always loadContent after because it assign quantity of frame based on texture width.
            base.LoadContent();
        }

        public void Update(GameTime gameTime, float speed)
        {
            //Update our position
            Position += Trajectory * speed;

            //Only call default animation update which passed each frame one after the other.
            base.Update(gameTime);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
        }

        #endregion
    }
}
