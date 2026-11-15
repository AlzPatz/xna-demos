#define DEBUG

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Input;
using Ape2D;

namespace PhonoShmup
{
    public class LevelDirector : Microsoft.Xna.Framework.DrawableGameComponent
    {
        //Engin objects.
        private ButtonManager m_ButtonManager;
        private PhonoJack m_Phono;
        private BackLayer m_backLayer;
        private ForeLayer m_foreLayer;
        private SpriteBatch m_spriteBatch;
        private SpriteFont spriteFont;
        private Texture2D m_nullTexture;
        private Vector2 m_vScreenSize;
        private InputHandler m_inputHandler;
 
        //Rotation variables.
        private float m_fRotationSpan;
        private float m_fTargetRotation;
        private float m_fCurrentRotation;

        private bool m_bRotateDirection = false;
        private float m_fRotateDistance = 0.0f;
        private Random m_random;

        public const int BORDER_TOP = 60;
        public const int BORDER_BOTTOM = 660;
        
        //Constants.
        private const float ROTATION_FACTOR = 0.0025f;

        public LevelDirector(Game game,Vector2 screenSize, InputHandler inputHandler): base(game)
        {
            m_vScreenSize = screenSize;
            m_ButtonManager = new ButtonManager(screenSize);
            m_Phono = new PhonoJack();
            m_backLayer = new BackLayer();
            m_foreLayer = new ForeLayer();
            m_Phono.Position = new Vector2(200,screenSize.Y /2);
            m_random = new Random();
            m_inputHandler = inputHandler;
        }

        public PhonoJack PhonoJack
        {
            get { return m_Phono; }
            set { m_Phono = value; }
        }

        public float CurrentRotation
        {
            get { return m_fCurrentRotation; }
        }

        /// <summary>
        /// Allows the game component to perform any initialization it needs to before starting
        /// to run.  This is where it can query for any required services and load content.
        /// </summary>
        public override void Initialize()
        {
            base.Initialize();
        }

        protected override void LoadContent()
        {
            m_spriteBatch = new SpriteBatch(GraphicsDevice);
            spriteFont = base.Game.Content.Load<SpriteFont>(@"Fonts\Arial");
            m_nullTexture = base.Game.Content.Load<Texture2D>(@"Graphics\1x1");
            m_Phono.LoadContent(this.Game.Content);
            m_ButtonManager.LoadContent(this.Game.Content);
            m_backLayer.LoadContent(this.Game.Content);
            m_foreLayer.LoadContent(this.Game.Content);
        }

        public override void Update(GameTime gametime)
        {

            //PHONO MOVEMENT
            Vector2 padDirection = new Vector2(m_inputHandler.GetGamePadLeftStickX(0), m_inputHandler.GetGamePadLeftStickY(0));
            double degree = Helper.RadianToDegree(CurrentRotation);
            if (degree > -45 && degree < 45)
            {

            }
            else
            {

            }


            //For keyboard test.
            if (m_inputHandler.IsKeyBoardKeyHeldDown(Keys.Down))
            {
                PhonoJack.Trajectory = new Vector2(0, 1) * 3.5f;
            }
            else if (m_inputHandler.IsKeyBoardKeyHeldDown(Keys.Up))
            {
                PhonoJack.Trajectory = new Vector2(0, -1) * 3.5f;
            }
            else
            {
                PhonoJack.Trajectory = Vector2.Zero;
            }

            //CheckCollission
            Collission();

            //ROTATION of the level on random.
            if (m_bRotateDirection == true)
            {
                m_fRotateDistance -= m_fRotationSpan;
            }
            else
            {
                m_fRotateDistance += m_fRotationSpan;
            }

            if (m_fCurrentRotation > (2 * Math.PI) || m_fCurrentRotation < -(2 * Math.PI))
            {
                m_fCurrentRotation = 0.0001f;
            }

            //Check if milestone as been reached, if so generate a new milestone.
            if (m_fRotateDistance <= 0.0f)
            {
                SetNewDirection();
            }
            else
            {
                m_fCurrentRotation += m_fRotationSpan;
            }

            //UPDATE all child objects.
            m_backLayer.Update(gametime);
            m_foreLayer.Update(gametime);
            m_Phono.Update(gametime, m_fCurrentRotation);
            m_ButtonManager.Update(gametime, m_fCurrentRotation);
        }


        private void Collission()
        {
            //Check Phono border collission
            if (PhonoJack.Position.Y < BORDER_TOP)
            {
                PhonoJack.Position.Y = BORDER_TOP;
            }else if (PhonoJack.Position.Y > BORDER_BOTTOM - PhonoJack.Height )
            {
                PhonoJack.Position.Y = BORDER_BOTTOM - PhonoJack.Height;
            }
        }

        private void SetNewDirection()
        {
            //Get a new rotation target.
            int degrees = new Random(DateTime.Now.Millisecond).Next(-45, 45);
            m_fTargetRotation = (float)Helper.DegreeToRadian(degrees);

            //Get distance in positive;
            m_fRotateDistance = Math.Abs(m_fTargetRotation - m_fCurrentRotation);

            m_fRotationSpan = (float)(ROTATION_FACTOR * m_random.NextDouble());
            if (m_fTargetRotation - m_fCurrentRotation < 0)
            {
                m_fRotationSpan *= -1;
            }

            if (m_fTargetRotation <= m_fCurrentRotation)
            {
                m_bRotateDirection = false;
            }
            else
            {
                m_bRotateDirection = true;
            }

            m_ButtonManager.MileStoneReached(m_fRotationSpan);
        }

        public override void Draw(GameTime gameTime)
        {
            //m_spriteBatch.Begin(SpriteBlendMode.AlphaBlend);

            Camera cam = new Camera();
            cam.Pos = new Vector2(640, 360);
            cam.Rotation = m_fCurrentRotation;
            // cam.Zoom = 2.0f // Example of Zoom in
            cam.Zoom = 0.75f; // Example of Zoom out

            m_spriteBatch.Begin(SpriteBlendMode.AlphaBlend,
                                    SpriteSortMode.Immediate,
                                    SaveStateMode.SaveState,
                                    cam.get_transformation(this.Game.GraphicsDevice /*Send the variable that has your graphic device here*/));

            // Draw Everything
            // You can draw everything in their positions since the cam matrix has already done the maths for you 
            m_backLayer.Draw(m_spriteBatch);
            m_foreLayer.Draw(m_spriteBatch);
            m_ButtonManager.Draw(m_spriteBatch, gameTime);
            m_Phono.Draw(m_spriteBatch);
            m_spriteBatch.End();
#if DEBUG
            m_spriteBatch.Begin();
            //Draw rotation for debug
            m_spriteBatch.DrawString(spriteFont,"Rotation : " +  Helper.RadianToDegree( m_fCurrentRotation).ToString(), new Vector2(12, 22), Color.Black);
            m_spriteBatch.DrawString(spriteFont,"Rotation span : " +  Helper.RadianToDegree( m_fRotationSpan).ToString(), new Vector2(12, 42), Color.Purple);
            m_spriteBatch.DrawString(spriteFont,"Target : " + Helper.RadianToDegree( m_fTargetRotation).ToString(), new Vector2(12, 62), Color.Red);
            m_spriteBatch.End();
#endif
            
        }
    }
}
