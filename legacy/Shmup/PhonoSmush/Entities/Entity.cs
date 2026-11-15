using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PhonoShmup
{
    public abstract class Entity
    {
        public Vector2 Position = Vector2.Zero;
        public Vector2 Trajectory = Vector2.Zero;
        public float Speed = 0.0f;
        public float Rotation;
        protected Texture2D m_Texture;
        protected float frame = 0f;
        protected int m_nFrameWidth;
        protected int m_nFrameCount;
        protected int m_nAnimationFrame = 0;
        protected int m_nFrameDuration = 300; //Default if 300 milliseconds

         Vector2 center = new Vector2();

        public void LoadContent()
        {
           //Get the number of frames we have.
           if(m_Texture != null)
           {
               m_nFrameCount = m_Texture.Width / m_nFrameWidth;
           }
        }

        #region Properties

        public int Width
        {
            get { return m_nFrameWidth; }
        }

        public int Height
        {
            get { return m_Texture.Height; }
        }

        public Vector2 Center
        {
            get { return center + Position; }
        }

        #endregion

        public void Update(GameTime gameTime)
        {

            //Update the animation
            frame += (float)gameTime.ElapsedGameTime.TotalMilliseconds;

            if (frame > m_nFrameDuration)
            {
                int pframe = m_nAnimationFrame;

                frame -= (float)m_nFrameDuration;

                if (m_nAnimationFrame == pframe) m_nAnimationFrame++;

                if (m_nAnimationFrame >= m_nFrameCount)
                    m_nAnimationFrame = 0;
            }

            //Update position
            Position += Trajectory;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            //center.X = m_nFrameWidth / 2;
            //center.Y = m_Texture.Height/2;
            spriteBatch.Draw(m_Texture, Position, new Rectangle(m_nFrameWidth * m_nAnimationFrame, 0, m_nFrameWidth, m_Texture.Height), Color.White,0.0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
        }
    }
}
