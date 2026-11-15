using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace PhonoShmup
{
    public class PhonoJack : Entity 
    {


        public PhonoJack()
        {
            //Hard-coded quantity of frame based on texture width / frame width
            //I assume that all sprite sheet frame will always be set from left to right only on one single row.
            m_nFrameWidth = 140;
            m_nFrameDuration = 120;
            Speed = 3.5f;
        }

        #region "XNA Events"

        public void LoadContent(ContentManager content)
        {
            m_Texture = content.Load<Texture2D>(@"graphics/Phono");
            base.LoadContent();
        }

        public void Update(GameTime gameTime,float rotation)
        {
            //Only call default animation update which passed each frame one after the other.
            //Rotation = -(float)rotation;
            base.Update(gameTime);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
        }

        #endregion

    }
}
