using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace PhonoShmup
{
    public class ButtonManager
    {
        public Collection<Button> m_colButtons;
        private Vector2 m_vScreenSize = new Vector2();
        private float m_fSpeed = 0.75f;
        private float m_fSpawnTime = 100f; //100 milliseconds
        private float m_fRotation = 0.0f;
        private float m_fCurrentTime = 0.0f;

        private Texture2D[] m_Textures;

        private const int SPAWN_FACTOR = 200;

        public ButtonManager(Vector2 screenSize)
        {
            m_vScreenSize = screenSize;
            m_colButtons = new Collection<Button>();
            m_Textures = new Texture2D[4];
        }

        #region "Properties"

        public Collection<Button> Buttons
        {
            get { return m_colButtons; }
            set { m_colButtons = value; }
        }

        #endregion

        public void LoadContent(ContentManager content)
        {
            m_Textures[(int)SmushButton.Blue] = content.Load<Texture2D>(@"graphics/ButtonBlue");
            m_Textures[(int)SmushButton.Green] = content.Load<Texture2D>(@"graphics/ButtonGreen");
            m_Textures[(int)SmushButton.Red] = content.Load<Texture2D>(@"graphics/ButtonRed");
            m_Textures[(int)SmushButton.Yellow] = content.Load<Texture2D>(@"graphics/ButtonYellow");
        }

        public void Update(GameTime gameTime, float rotation)
        {
            //Update current game time;
            m_fCurrentTime += (float)gameTime.ElapsedGameTime.TotalMilliseconds;

            //Check if next spawn time is reached
            if (m_fSpawnTime < m_fCurrentTime)
            {
                m_fSpawnTime += SPAWN_FACTOR * new Random(gameTime.ElapsedGameTime.Milliseconds).Next(0, 100);
                SpawnButton(rotation);
            }
            MoveButtons(gameTime, rotation);  
        }

        public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
        {
            foreach (Button button in m_colButtons)
            {
                button.Draw(spriteBatch);
            }
        }

        public void MileStoneReached(float newRotation)
        {
            m_fRotation = newRotation;

            //Update all exisiting button to adjust trajectory;
            foreach (Button button in m_colButtons)
            {
                button.Trajectory.Y =  newRotation;
            }
        }

        private void SpawnButton(float rotation)
        {
            //Generate a random coloured button.
            int randomColor = new Random(DateTime.Now.Millisecond).Next(0, 3);
            Button button = new Button((SmushButton)randomColor,m_Textures[randomColor]);
            
            //Determine location based on world rotation
            button.Position.X = m_vScreenSize.X + 300 + button.Width;
            button.Position.Y = new Random(DateTime.Now.Millisecond).Next(LevelDirector.BORDER_TOP,LevelDirector.BORDER_BOTTOM - m_Textures[0].Height) - rotation;
            button.Trajectory = new Vector2(-5, 0);
            m_colButtons.Add(button);
        }

        private void MoveButtons(GameTime gameTime,float rotation)
        {
            for (int i =0; i < m_colButtons.Count;i++)
            {
                //Expire button that have left resolution size, for this we check for button to have completly left screensize to 
                //avoid having parts of buttons dissepearing.
                if (m_colButtons[i].Position.X < m_colButtons[i].Width * -1)
                {
                    m_colButtons.Remove(m_colButtons[i]);
                }
                //Update our button position based on trajectory and speed factor.
                if (m_colButtons.Count > 0 && m_colButtons[i] != null)
                {
                    //m_colButtons[i].Trajectory.Y = rotation * 0.5f;
                    m_colButtons[i].Update(gameTime, m_fSpeed);
                }
                //TODO check collision with Phono, if so also remove the button and display a nice particle system (kinda like explosion).

            }
        }
    }
}
