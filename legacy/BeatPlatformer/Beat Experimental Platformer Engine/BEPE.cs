using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Net;
using Microsoft.Xna.Framework.Storage;

namespace BEPE
{

    public class Game1 : Microsoft.Xna.Framework.Game
    {

        //ScreenSize
        const int SCREEN_WIDTH = 1280;
        const int SCREEN_HEIGHT = 720;

        //Frame Timing Variables (im going update everything based on Real Elapsed Time)
        float floatElapsedRealTime; //Will store what whole game time has passed now
        float floatLastFrameElapsedTime; //Will store what whole game time had passed at the last frame
        float floatFrameTime; //Difference between the two above will be the realtime passed (BETWEEN EACH UPDATE CALL) for the last frame (in Milliseconds)
        //Remember XNA does not always execute the same number of UPDATES as DRAWS. it may update faster than the gfx card can handle. the code required for
        //something like that is pretty **** special, but xna does it all for us. As they are not the same, use UPDATE time for moving objects and
        //DRAW timing to work out FPS. simples

        //FPS stuff (We Count number of frames over a second and then work out FPS from there)
        float fps; //Just stores FPS number during calc and writing to the top title bar of window
        float updateInterval = 1.0f; //Update FPS every second
        float timeSinceLastUpdate = 0.0f; //stores each individual frametime, that we sum up and see how many happened in a second
        float framecount = 0.0f;//used to count number of frames in that second interval 
        float elapsed = 0.0f;//We average the fps out over a second, so we have counter to add up the inidivudal frame timnes

        GraphicsDeviceManager graphics; //Standard XNA object, used to access graphics function,basically insane n00b friendly layers over DirectX GFX card access
        SpriteBatch spriteBatch; //SpriteBatch object, used to draw sprites to the screen

        //We will hold our sprites/images in Texture2D format
        //Environment
        Texture2D spriteSky;
        Texture2D spriteBackground;
        Texture2D spriteMiddleDistance;
        Texture2D spriteLevel;
        Texture2D spriteLevelMask;
        Texture2D spriteForeGround;

        Texture2D spritePhonoJack;
        Texture2D spriteDistortionMan;
        Texture2D spriteScratch;

        //Setting up array to hold level alpha data
        uint[] levelPixelDataLinear;
        uint[,] LevelData; //levelPixelDataTwoDimensional

        //TEST Character ------------------------------------------------------------------------------------
        //Test Character strip is 1776x335, each of the 8 cells is 220x335
        int intNumCharCells = 8; //how many frames of animation
        int intCharCellWidth = 220; //each frame width on image
        int intCharCellHeight = 355; //each frame height
        //Keeping Track of animation
        int intCharCurrentFrame = 0; //what frame currently on
        float floatCharFrameTimeCount = 0; //Counting time between frames so we know when to change
        float floatCharTimeBetweenFrames = 70.0f; //This is the time between animated frames of the character (milliseconds)
        //-------------------------------------------------------------------------------------------------------

        int distortionmanx = 1000;
        int distortionmany = 50;
        int distortionframe =0;
        int numdistortionframes = 3;
        float distortionmantimer = 0.0f;
        float distortiontimebetweenframes = 30.0f;

        //Character
        public Player PhonoJack;

        //Also in player class as a type
        const int STATIONARY = 0;
        const int WALKING = 1;

        const int LEFT = 0;
        const int RIGHT = 1;

        //Level Variables
        int intLevelWidth; //Obvious
        int intLevelHeight;
        int intLevelWidthInScreenWidth;
        int intLevelHeightInScreenHeight;

        float floatSkyScrollRate = 0.2f; //The rate the layers of the background scroll compared to the level, 0.5 = 50%
        float floatBackGroundScrollRate =0.35f;
        float floatMiddleDistanceScrollRate = 0.8f;

        //Player Variables
        //LevelCords
        float floatplayerStartX; //Where in WORLD coordinates the player starts
        float floatplayerStartY;
        //ScreenCords
        float floatPlayerScreenX;//Where player is in SCREEN coordinates
        float floatPlayerScreenY;
        //Scale Size of player
        float floatPlayerScale = 0.5f; //The scale factor of the size of the player drawn

        //Screen Drawing Variables
        int intScreenTopLeftX; //Where abouts on the LEVEL IMAGE that the top left point of the screen references
        int intScreenTopLeftY;
        
        int intSky1PositionLeftX; //Where abouts on the SCREEN the two pieces of the scrolling sky are
        int intSky2PositionLeftX;
        int intSkyTopLeftY; //Both share same here

        int intBackGround1PositionLeftX; //Where abouts on the SCREEN the two pieces of the scrolling background are
        //int intBackGround2PositionLeftX; //Not needed all from ref of first one
        int intBackGroundTopLeftY;
        bool boolTwoBackGroundsNeeded; //There are only some places where you need two images to make up the current part of scrolling background (as it wraps)
        //This is used to store whether we need to use to pieces or not (Note, the sky is done less efficiently, we alsways draw two even if one is off the screen)

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
        }


        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            base.Initialize();
        }


        protected override void LoadContent()
        {
            //SCREEN SETTINGS
            //-----------------------------------------------------------------------
            //Set Screen size and apply them changes
            graphics.PreferredBackBufferWidth = 1280;
            graphics.PreferredBackBufferHeight = 720;
            graphics.IsFullScreen = false;
            graphics.ApplyChanges();
            //-----------------------------------------------------------------------
            
            //SPRITEBATCH
            //-----------------------------------------------------------------------
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);
            //-----------------------------------------------------------------------
            //Let's loadup em them images wayne
            //-----------------------------------------------------------------------
            spriteSky = Content.Load<Texture2D>("sky");
            spriteBackground = Content.Load<Texture2D>("hills");
            //spriteMiddleDistance = Content.Load<Texture2D>("middledistance");
            spriteLevel = Content.Load<Texture2D>("level");
            //spriteLevelMask = Content.Load<Texture2D>("levelmask");
            //spriteForeGround = Content.Load<Texture2D>("foreground");
            //Character
            spritePhonoJack = Content.Load<Texture2D>("charstrip");
            spriteDistortionMan = Content.Load<Texture2D>("distortionman");
            spriteScratch = Content.Load<Texture2D>("scratch");

            //-----------------------------------------------------------------------


            //Save Level data to array
            levelPixelDataLinear = new uint[spriteLevel.Width*spriteLevel.Height];
            spriteLevel.GetData(levelPixelDataLinear, 0, spriteLevel.Width * spriteLevel.Height);
           //System.Diagnostics.Debug.WriteLine("First pixed is : " + levelPixelDataLinear[0].ToString());
            //Copy it to two dimensional array
            LevelData = new uint[spriteLevel.Width, spriteLevel.Height];
            for (int i = 0; i < spriteLevel.Width; i++)
            {
                
                for (int j = 0; j < spriteLevel.Height; j++)
                {
                    LevelData[i, j] = levelPixelDataLinear[(j * spriteLevel.Width) + i];
                }
            }


            //At the end of load content - go to GameInitialisation
            GameInitialisation();
        }


        protected override void UnloadContent()
        {
            // TODO: Unload any non ContentManager content here
        }


        private void GameInitialisation()
        {
            //Set some variables
            
            //Level - Make it 4 x 2 screens 
            intLevelWidthInScreenWidth = 4;
            intLevelHeightInScreenHeight = 2;
            intLevelWidth = intLevelWidthInScreenWidth * SCREEN_WIDTH; 
            intLevelHeight = intLevelHeightInScreenHeight * SCREEN_HEIGHT;

            //Set Player Start Positions, the first referencing how far from right wall and how high up screen, the turn into level cords
            floatplayerStartX = 150;
            floatplayerStartY = 200;
            //Declaring Player object and set inital variables
            PhonoJack = new Player(floatplayerStartX, floatplayerStartY, 0.0f, 0.0f, STATIONARY, RIGHT);
        }

        protected override void Update(GameTime gameTime)
        {
            //Update our Frame timers (I want to update my world movement based on times between the UPDATE calls. XNA is clever and will sometimes update the game faster
            //than it will draw it to the screen. Hence i calculate FPS in the DRAW function, but game movement times in the UPDATE part)
            floatLastFrameElapsedTime = floatElapsedRealTime; //Store the total milliseconds of the game from the last frame
            floatElapsedRealTime = (float)gameTime.TotalRealTime.TotalMilliseconds; //update count with how many milliseconds has passed during the game so far
            floatFrameTime = floatElapsedRealTime - floatLastFrameElapsedTime; //work out the difference and gives you the last time between update calls in milliseconds
            //System.Diagnostics.Debug.WriteLine(gameTime.TotalRealTime.TotalMilliseconds.ToString("0.000000000"));

            
            // Allows the game to exit
            if ((GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)||(Keyboard.GetState().IsKeyDown(Keys.Escape)))
                this.Exit();

            PhonoJack.ProcessInputAndMovement(ref floatPlayerScale, ref intLevelWidth, ref intLevelHeight, ref floatFrameTime, ref LevelData);
            CalculateLayerAndCharacterScreenPositions();

            base.Update(gameTime);
        }

     
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            //Draw the level
            spriteBatch.Begin();
            //DrawSky
            spriteBatch.Draw(spriteSky, new Rectangle(intSky1PositionLeftX, 0, SCREEN_WIDTH, SCREEN_HEIGHT), new Rectangle(0, intSkyTopLeftY, SCREEN_WIDTH, SCREEN_HEIGHT), Color.White);
            spriteBatch.Draw(spriteSky, new Rectangle(intSky2PositionLeftX, 0, SCREEN_WIDTH, SCREEN_HEIGHT), new Rectangle(0, intSkyTopLeftY, SCREEN_WIDTH, SCREEN_HEIGHT), Color.White);
            //Draw BackGround
            if (boolTwoBackGroundsNeeded)
            {
                //If need to draw two pieces of sky
                //Dont worry too much about the maths here, its just fumbling to get it so we draw the right RECTANGLE SAMPLES of the background image in right RECTANGLE area of the screen
                spriteBatch.Draw(spriteBackground, new Rectangle(0, 0, (2*SCREEN_WIDTH) + intBackGround1PositionLeftX, SCREEN_HEIGHT), new Rectangle(-intBackGround1PositionLeftX, intBackGroundTopLeftY, (2*SCREEN_WIDTH) + intBackGround1PositionLeftX, SCREEN_HEIGHT), Color.White);
                spriteBatch.Draw(spriteBackground, new Rectangle((2 * SCREEN_WIDTH) + intBackGround1PositionLeftX - 1, 0, -SCREEN_WIDTH - intBackGround1PositionLeftX, SCREEN_HEIGHT), new Rectangle(0, intBackGroundTopLeftY, -SCREEN_WIDTH - intBackGround1PositionLeftX, SCREEN_HEIGHT), Color.White);
            }
            else
            {
                //If just one piece will suffice
                spriteBatch.Draw(spriteBackground, new Rectangle(0, 0, SCREEN_WIDTH, SCREEN_HEIGHT), new Rectangle(-intBackGround1PositionLeftX, intBackGroundTopLeftY, SCREEN_WIDTH, SCREEN_HEIGHT), Color.White);
            }
            //Draw Level
            spriteBatch.Draw(spriteLevel, new Rectangle(0, 0, SCREEN_WIDTH, SCREEN_HEIGHT), new Rectangle(intScreenTopLeftX, intScreenTopLeftY, SCREEN_WIDTH, SCREEN_HEIGHT), Color.White);

            //Animate Distortion Man
            distortionmantimer += floatFrameTime;
            if (distortionmantimer > distortiontimebetweenframes)
            {
                distortionmantimer = 0.0f;
                distortionframe++;
                if (distortionframe >= numdistortionframes) distortionframe = 0;
            }

            spriteBatch.Draw(spriteDistortionMan, new Vector2(distortionmanx, distortionmany), 
                new Rectangle(distortionframe * 400, 0, spriteDistortionMan.Width / 3, spriteDistortionMan.Height),Color.White, 0, Vector2.Zero, 0.5f,SpriteEffects.None, 0.0f);

            spriteBatch.Draw(spriteScratch, new Vector2(850,350),
                new Rectangle(0, 0, spriteScratch.Width, spriteScratch.Height), Color.White, 0, Vector2.Zero, 0.5f, SpriteEffects.None, 0.0f);


            //Draw deem characters
            //See if need to update das frame
            floatCharFrameTimeCount += floatFrameTime;
            if ((floatCharFrameTimeCount > floatCharTimeBetweenFrames)&&((int)PhonoJack.State == WALKING))
            {
                floatCharFrameTimeCount = 0;
                intCharCurrentFrame++;
                if (intCharCurrentFrame >= intNumCharCells) intCharCurrentFrame = 0;
                //System.Diagnostics.Debug.WriteLine(intCharCurrentFrame.ToString());
            }

            //Draw him
            if ((int)PhonoJack.State == STATIONARY)
            {
                if ((int)PhonoJack.PlayerFacingDirection == LEFT)
                {
                                    spriteBatch.Draw(spritePhonoJack, new Vector2((int)floatPlayerScreenX, (int)floatPlayerScreenY),
                new Rectangle(intCharCurrentFrame * intCharCellWidth, 0, intCharCellWidth, intCharCellHeight),
                  Color.White, 0, new Vector2(intCharCellWidth / 2, intCharCellHeight - 40), floatPlayerScale, SpriteEffects.FlipHorizontally, 0);
                }

                else
                {
                    spriteBatch.Draw(spritePhonoJack, new Vector2((int)floatPlayerScreenX, (int)floatPlayerScreenY),
                  new Rectangle(intCharCurrentFrame * intCharCellWidth, 0, intCharCellWidth, intCharCellHeight),
                      Color.White, 0, new Vector2(intCharCellWidth / 2, intCharCellHeight - 40), floatPlayerScale, SpriteEffects.None, 0);

                }

            }
            if ((int)PhonoJack.State == WALKING)
            {
                if ((int)PhonoJack.PlayerFacingDirection == LEFT)
                {
                                        spriteBatch.Draw(spritePhonoJack, new Vector2((int)floatPlayerScreenX, (int)floatPlayerScreenY),
                    new Rectangle(intCharCurrentFrame * intCharCellWidth, 0, intCharCellWidth, intCharCellHeight),
                      Color.White, 0, new Vector2(intCharCellWidth / 2, intCharCellHeight - 40), floatPlayerScale, SpriteEffects.FlipHorizontally,0);
                }

                else
                {
                    spriteBatch.Draw(spritePhonoJack, new Vector2((int)floatPlayerScreenX, (int)floatPlayerScreenY),
                  new Rectangle(intCharCurrentFrame * intCharCellWidth, 0, intCharCellWidth, intCharCellHeight),
                      Color.White, 0, new Vector2(intCharCellWidth / 2, intCharCellHeight - 40), floatPlayerScale, SpriteEffects.None, 0);

                }

            }

            spriteBatch.End();

            //FPS Bull****
            //---------------------------------------
            elapsed = (float)gameTime.ElapsedRealTime.TotalSeconds; //Game time is the time from last Update Method
            framecount++;
            timeSinceLastUpdate += elapsed;

            if (timeSinceLastUpdate > updateInterval)
            {
                fps = framecount / timeSinceLastUpdate;
#if XBOX360
                        //System.Diagnostics.Debug.WriteLine(“FPS: “ + fps.ToString());
#else
                Window.Title = "Beat Experimental Platformer Engine: Running @ " + fps.ToString("0.00") + "fps";
#endif
                framecount = 0;
                timeSinceLastUpdate -= updateInterval;
            }
            //---------------------------------------

            base.Draw(gameTime);
        }




        //Calculate the positions of all the layers to draw and the character
        //=========================================================================================================================================================
        public void CalculateLayerAndCharacterScreenPositions()
        {
            //Work out the Sky image positions based on how far they scroll and work out where to draw on screen
            intSky1PositionLeftX = (int)((-PhonoJack.X) * floatSkyScrollRate); //As the sky scrolls slower, its scroller the distance the player has moved * its scroll factor

            //Why minus, well the left edge of the first sky piece will have moved left the distance of (Player distanced moved through level * Sky ScrollSpeed)
            //But of course it scrolls, so to work out where the new edge is we see how many full sizes of the image can fit into that distance off the screen to the left
            //we use an INTEGER casted division so we only get a whole number, then update the intSky1PositionLeftX by that number of image widths.
            int intTemp = (int)((PhonoJack.X * floatSkyScrollRate) / (1.0f * SCREEN_WIDTH)); //(1)
            intSky1PositionLeftX += intTemp * SCREEN_WIDTH; //(2) Note we will write over this at the very edges
            //WHY INTEGER
            /*
             * Let's say we have moved 2000 pixels to the right, this means that the sky has moved 2000 TIMES ITS SCROLL SPEED pixels to the left.
             * let's say is 1:1 at the moment, so its moved 2000 pixels
             * so if the SCREEN IS 600 pixels wide, the very left of the screen would represent 2000 - (3 x 600) = 200 pixels into the sky, 
             * so we would set the x position of our first piece of sky at -200
             * 
             * using he formula above... 2000 x 1.0 / 600 = 3.333. cast to integer = 3 [same as (1)]
             * then -2000 + (3 x 600) = -200 the position of our fist piece [same as (2)]
             * */

            //Work out the first bit background's position (SAME IDEA AS SKY BUT BACKGROUND IMAGE IS TWICE AS WIDE)
            intBackGround1PositionLeftX = (int)((-PhonoJack.X * floatBackGroundScrollRate));
            intTemp = (int)((PhonoJack.X * floatBackGroundScrollRate) / (2.0f * SCREEN_WIDTH));
            intBackGround1PositionLeftX += intTemp * 2 * SCREEN_WIDTH;



            //Now, normally character screen cordinates will be centre of the screen, but if it gets under half a screen from the beginning or the end, then he has to 
            //move towards the beginning or end of the screen
            if (PhonoJack.X < ((1.0f * SCREEN_WIDTH) / 2.0f)) //If player world position is less than half screen width
            {
                floatPlayerScreenX = PhonoJack.X; //where he is on screen is the same as where he is in the world (x)
                intScreenTopLeftX = 0; //The level will also stop scrolling, with the left edge of screen in line with beginning of level image
                intSky1PositionLeftX = (int)((-((1.0f * SCREEN_WIDTH) / 2.0f)) * floatSkyScrollRate); //The sky will be in the position that it would be if player was standing at half screen (have to effect scroll, not just x = 0)
                intBackGround1PositionLeftX = (int)((-((1.0f * SCREEN_WIDTH) / 2.0f)) * floatBackGroundScrollRate); //Same with the background
            }
            else if (PhonoJack.X > (1.0f * intLevelWidth - (((1.0f * SCREEN_WIDTH) / 2.0f)))) //if player is within end of level by half a screen
            {
                floatPlayerScreenX = SCREEN_WIDTH - ((1.0f * intLevelWidth) - PhonoJack.X); //he is as far from the right of the screen as he is from the end of the level
                intScreenTopLeftX = intLevelWidth - SCREEN_WIDTH; //the level shown is from a full screen's width from the end of the level

                // To work out how much the sky and backgrounds have scrolled and thus what part of the image is at the left of the screen we apply the formulas
                //used before, but with our position set as half a screen from end of level
                intSky1PositionLeftX = (int)((-(1.0f * intLevelWidth - ((1.0f * SCREEN_WIDTH) / 2.0f))) * floatSkyScrollRate);
                intTemp = (int)(((1.0f * intLevelWidth - ((1.0f * SCREEN_WIDTH) / 2.0f)) * floatSkyScrollRate) / (1.0f * SCREEN_WIDTH));
                intSky1PositionLeftX += intTemp * SCREEN_WIDTH;

                intBackGround1PositionLeftX = (int)((-(1.0f * intLevelWidth - ((1.0f * SCREEN_WIDTH) / 2.0f))) * floatBackGroundScrollRate);
                intTemp = (int)(((1.0f * intLevelWidth - ((1.0f * SCREEN_WIDTH) / 2.0f)) * floatBackGroundScrollRate) / (2.0f * SCREEN_WIDTH));
                intBackGround1PositionLeftX += intTemp * 2 * SCREEN_WIDTH;
            }
            else
            {
                //if not near end of screen, bang him centre
                floatPlayerScreenX = (1.0f * SCREEN_WIDTH / 2.0f);
                //left part of level you see is just half a screen back from your player position
                intScreenTopLeftX = (int)(PhonoJack.X - ((1.0f * SCREEN_WIDTH) / 2.0f));
            }

            //Below we just Treat what part we see of the Level, Background and Sky in terms of the Y direction. applying scroll. cant be ****ed to write about it
            //similar to X, except nothing wraps round as all are two screen in height
            if (PhonoJack.Y < ((1.0f * SCREEN_HEIGHT) / 2.0f))
            {
                floatPlayerScreenY = PhonoJack.Y;
                intScreenTopLeftY = 0;
                intSkyTopLeftY = 0; //The TopLeftY position of the part of the sky to draw is the same as the background
                intBackGroundTopLeftY = 0;
            }
            else if (PhonoJack.Y > (1.0f * intLevelHeight - ((1.0f * SCREEN_HEIGHT) / 2.0f)))
            {
                floatPlayerScreenY = SCREEN_HEIGHT - ((1.0f * intLevelHeight) - PhonoJack.Y);
                intScreenTopLeftY = intLevelHeight - SCREEN_HEIGHT;
                intSkyTopLeftY = (int)(1.0f * intScreenTopLeftY * floatSkyScrollRate);
                intBackGroundTopLeftY = (int)(1.0f * intScreenTopLeftY * floatBackGroundScrollRate);
            }
            else
            {
                floatPlayerScreenY = (1.0f * SCREEN_HEIGHT / 2.0f);
                intScreenTopLeftY = (int)(PhonoJack.Y - ((1.0f * SCREEN_HEIGHT) / 2.0f));
                intSkyTopLeftY = (int)(1.0f * intScreenTopLeftY * floatSkyScrollRate);
                intBackGroundTopLeftY = (int)(1.0f * intScreenTopLeftY * floatBackGroundScrollRate);
            }


            //The second image used in teh sky scroll is always a screen#s width to the right of the first piece (we calcualted earlier)
            intSky2PositionLeftX = intSky1PositionLeftX + SCREEN_WIDTH; //Always a screen width behind

            //Now we check to see whether we need two pieces for the background. being twice as wide as the screen sometimes just one image will suffice
            //System.Diagnostics.Debug.WriteLine(intBackGround1PositionLeftX.ToString());
            if (intBackGround1PositionLeftX < (int)(-SCREEN_WIDTH))
            {
                boolTwoBackGroundsNeeded = true;
            }
            else boolTwoBackGroundsNeeded = false;

            //System.Diagnostics.Debug.WriteLine("SX: " + floatPlayerScreenX.ToString() + ", SY: " + floatPlayerScreenY.ToString());
        }
        //=========================================================================================================================================================
    }//End Class
}//End NameSpace
