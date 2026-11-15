//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.EngineClasses;

namespace Ape2D.Components.GameScreen.PlatformerComponents.LevelCharacters
{
    public class PhonoJackPlatformer : BasePlatformerCharacter
    {
        //##########################################################################################################
        //Phonojack's Platformer Class, derives from baseplatformer object
        //##########################################################################################################


        //VARIABLES
        //##################################################

        //File Paths
        string apppath;
        string configxmlpath;

        //Input Variables
        //--------------------------------------------------
        int padnumber; //the pad number of this player

        //Direction Constants
        //--------------------------------------------------
        const int LEFT = -1;
        const int RIGHT = 1;

        int directiontocheck = 0; //+1 or -1
        int wallside = -1; //-1 for left, 1 for right

        //Movement Variables (Note major position and speed found in base class)
        //--------------------------------------------------
        float runspeed; //speed at which running breaks out
        bool boolhighacc = false; //When A is held down, then acceleration is faster

        float xaccelerationhigh;
        float xaccelerationlow;
        float xaccelerationair;
        float xdeceleration; //speed that slow down when no input
        float maxxspeed;

        float jumpinstantspeed;
        float jumpacceleration;
        float walljumpxinstantspeed;

        int maxdistancetoredwall;

        int framestoconfirmjump; //Strictly animation but better here
        int framestoconfirmjumpanimation;

        int givendraworder;

        //State Variables
        //--------------------------------------------------
        //Player State Enums
        enum playerstate
        {
            STATIONARY, RUNNING, WALKING, JUMPING
        }
        enum playerdirection
        {
            LEFT, RIGHT
        }

        playerstate state;
        playerdirection direction;
        bool isjustnextoredwall = false; //check if have just touched the wall (base class has boolean for whether on wall or not)
        bool confirmjump = false;
        bool confirmjumpanimation = false;

        //Animation and Texture Variables
        //--------------------------------------------------
        
        //STANDING
        Texture2D StandingTexture;
        string StandingTextureFilename;
        int StandingCurrentFrame;
        int StandingNumberMillisecondsBetweenFrames;
        float StandingFrameCount = 0.0f;
        int StandingNumberFrames;
        int StandingFrameWidth;
        int StandingFrameHeight;

        //WALKING
        Texture2D WalkingTexture;
        string WalkingTextureFilename;
        int WalkingNumberFrames;
        bool WalkingAnimationReversable;
        int WalkingNumberMillisecondsBetweenFrames;
        int WalkingCurrentFrame;
        int WalkingFrameWidth;
        int WalkingFrameHeight;
        float WalkingFrameCount = 0.0f;
        float WalkingFrameCountFactor;// Speed in comparison to Walk/Run switch speed used as scaler to walking animation speed

        //RUNNING
        Texture2D RunningTexture;
        string RunningTextureFilename;
        bool RunningAnimationReversable;
        int RunningNumberFrames;
        int RunningNumberMillisecondsBetweenFrames;
        int RunningCurrentFrame;
        int RunningFrameWidth;
        int RunningFrameHeight;
        float RunningFrameCount = 0.0f;
        bool RunningIsSkidding = false;

        //JUMPING
        Texture2D JumpingTexture;
        string JumpingTextureFilename;
        int JumpingFrameWidth;
        int JumpingFrameHeight;
        int jumpacctimer = 0;
        int maxjumpacctime; //ms can keep holding jump for
        int confirmcount = 0;
        int confirmanimationcount = 0;
        bool reachedpeak = false;
        bool finishedarc = false;
        int JumpingNumberFrames;
        int JumpingNumberMillisecondsBetweenFrames;
        int JumpingNumberArcFrames;
        int JumpingNumberArcMillisecondsBetweenFrames;
        int currentjumpframe = 0;
        int jumpanimationdirection = 1; //As we always reverse this
        float jumptimecount;
        int currentarcframe = 0;
        float arctimecount;
        
        //WallSliding
        Texture2D WallSlidingTexture;
        string WallSlidingTextureFileName;
        int WallSlidingNumberFrames;
        int WallSlidingNumberMillisecondsBetweenFrames;
        int WallSlidingFrameWidth;
        int WallSlidingFrameHeight;
        int WallSlidingCurrentFrame;
        float WallSlidingFrameCount = 0.0f;
        int wallslideanimationdirection = 1; //As we always reverse this

        //Skidding
        Texture2D SkiddingTexture;
        string SkiddingTextureFileName;
        int SkiddingNumberFrames;
        int SkiddingNumberMillisecondsBetweenFrames;
        int SkiddingFrameWidth;
        int SkiddingFrameHeight;
        int SkiddingCurrentFrame;
        float SkiddingFrameCount = 0.0f;

        //##################################################
        //END VARIABLES


        //CONSTRUCTOR
        //--------------------------------------------------
        public PhonoJackPlatformer(int padn, ref int ww, ref int wh, ref int sw, ref int sh, ref float worldstartx, ref float worldstarty, ref string ap, ref string cp)
                                        : base (ref ww, ref wh, ref sw, ref sh, ref worldstartx, ref worldstarty)
        {
            //Set File Paths
            apppath = ap;
            configxmlpath = cp;

            //Load PhonoJack Configuration
            //Create XML Reader/Writer
            XmlReaderWriter xmlrw = new XmlReaderWriter();
            //Create XML Document and Load settings
            XmlDocument xmldoc = new XmlDocument();

            xmldoc.Load(apppath + configxmlpath + "/GameLevels/Platformer/PhonoJack/PhonoJack.xml");

            #region Load_PhonoJack_Settings_From_XML
             
            //Drawing
            givendraworder = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/System/Drawing/draworder", "givendraworder"));
            DrawOrder = givendraworder;

            //Movement
            runspeed = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/run", "runbreakoutspeed"));
            xaccelerationhigh = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xaccelerationhigh"));
            xaccelerationlow = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xaccelerationlow"));
            xaccelerationair = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xaccelerationair"));
            xdeceleration = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xdeceleration"));
            maxxspeed = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "maxxspeed"));
            jumpinstantspeed = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/jump", "instantyspeed"));
            jumpacceleration = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/jump", "yacceleration")); 
            walljumpxinstantspeed = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/jump", "walljumpinstantxspeed"));
            maxjumpacctime = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/jump", "maxjumpaccelerationtime"));

            //World Interaction
            maxdistancetoredwall = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Movement/WallSlide/collision", "maxdistancetoredwall"));
            framestoconfirmjump = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Movement/Jumping/confirmingjump", "framestoconfirmjump"));
            framestoconfirmjumpanimation = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Movement/Jumping/confirmingjump", "framestoconfirmjumpanimation"));  

            //Update and Animation
            StandingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Standing", "filename");
            StandingNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Standing", "msbetweenframes"));
            StandingNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Standing", "numberofframes"));
            StandingFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Standing", "framewidth"));
            StandingFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Standing", "frameheight"));

            WalkingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "filename");
            WalkingNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "numberofframes"));
            WalkingNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "msbetweenframes"));
            WalkingAnimationReversable = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "reversable"));
            WalkingFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "framewidth"));
            WalkingFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Walking", "frameheight"));

            RunningTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "filename");
            RunningNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "numberofframes"));
            RunningNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "msbetweenframes"));
            RunningAnimationReversable = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "reversable"));
            RunningFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "framewidth"));
            RunningFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "frameheight"));

            JumpingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "filename");
            JumpingNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "numberofframes"));
            JumpingNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Running", "msbetweenframes"));
            JumpingNumberArcFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "numberofarcframes"));
            JumpingNumberArcMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "msbetweenarcframes"));
            JumpingFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "framewidth"));
            JumpingFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Jumping", "frameheight"));

            WallSlidingTextureFileName = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/WallSliding", "filename");
            WallSlidingNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/WallSliding", "numberofframes"));
            WallSlidingNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/WallSliding", "msbetweenframes"));
            WallSlidingFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/WallSliding", "framewidth"));
            WallSlidingFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/WallSliding", "frameheight"));

            SkiddingTextureFileName = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Skidding", "filename");
            SkiddingNumberFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Skidding", "numberofframes"));
            SkiddingNumberMillisecondsBetweenFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Skidding", "msbetweenframes"));
            SkiddingFrameWidth = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Skidding", "framewidth"));
            SkiddingFrameHeight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/Skidding", "frameheight"));

            characterheight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/worldcollisionbox", "height"));
            lengthoffeetcheckscale  = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/collisionbase", "lengthoffeetbasescale"));
            lengthoffeetcheck = (int)(lengthoffeetcheckscale * (float)xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/worldcollisionbox", "width")));

            #endregion Load_PhonoJack_Settings_From_XML

            screentracks = true;

            padnumber = padn; //What is the pad number 0 to 3 of the player in control of this one

            //Initialise State, start facing right and stationary
            state = playerstate.STATIONARY;
            direction = playerdirection.RIGHT;

            //Intialise animation variables
            RunningCurrentFrame = 0; //o based array of frames
            WalkingCurrentFrame = 0; //o based array of frames

            originPlayerSprite = new Vector2(WalkingFrameWidth / 2, WalkingFrameHeight / 2);
            pColour = Color.White;

        }


        //LOAD
        //--------------------------------------------------
        protected override void Load()
        {
            //Load up Phonojack Sprites (Harmonise the paths with app path etc at one point)

            RunningTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + RunningTextureFilename);
            WalkingTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + WalkingTextureFilename);
            JumpingTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + JumpingTextureFilename);
            StandingTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + StandingTextureFilename);
            WallSlidingTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + WallSlidingTextureFileName);
            SkiddingTexture = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/PhonoJack/" + SkiddingTextureFileName);

            base.Load();
        }

        //UPDATE
        //--------------------------------------------------
        public override void Update(ref GameTime gameTime)
        {
            base.Update(ref gameTime);
            if (update) //Always true as is player
            {
                ProcessInput();
            }
        }

        //DRAW
        //--------------------------------------------------
        public override void Draw(ref GameTime gameTime) //Overrides, and can be overridden with additional code (virtual) from a class that inherits Sprite
        {
            if (onscreen) //Always true as is player
            {
                //Parent.Engine.SpriteBatch.Draw(RunningTexture, new Rectangle(100, 300, 950, 110), Color.White);

                //Start spritebatch
                if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);

                switch (state)
                {
                    case playerstate.STATIONARY:

                        if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.FlipHorizontally;
                        else pspriteEffects = SpriteEffects.None;

                        //Draw Stationary Character (No Animation right now)
                        Parent.Engine.SpriteBatch.Draw(StandingTexture, new Vector2(screenx, screeny),
                            new Rectangle(StandingFrameWidth * StandingCurrentFrame, 0, StandingFrameWidth, StandingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        pspriteEffects = SpriteEffects.None;

                        break;
                    case playerstate.WALKING:

                        if (!RunningIsSkidding)
                        {

                            if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.FlipHorizontally;
                            else pspriteEffects = SpriteEffects.None;

                            //Draw Walking Character 
                            Parent.Engine.SpriteBatch.Draw(WalkingTexture, new Vector2(screenx, screeny),
                                new Rectangle(WalkingCurrentFrame * WalkingFrameWidth, 0, WalkingFrameWidth, WalkingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        }
                        else
                        {
                            if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.None;
                            else pspriteEffects = SpriteEffects.FlipHorizontally;

                            //Skidding
                            Parent.Engine.SpriteBatch.Draw(SkiddingTexture, new Vector2(screenx, screeny),
                            new Rectangle(SkiddingCurrentFrame * SkiddingFrameWidth, 0, SkiddingFrameWidth, SkiddingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        }
                        pspriteEffects = SpriteEffects.None;
                        break;
                    case playerstate.RUNNING:
                       
                        if (!RunningIsSkidding)
                        {
                            if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.FlipHorizontally;
                            else pspriteEffects = SpriteEffects.None;

                            //Draw Running Character 
                            Parent.Engine.SpriteBatch.Draw(RunningTexture, new Vector2(screenx, screeny),
                                new Rectangle(RunningCurrentFrame * RunningFrameWidth, 0, RunningFrameWidth, RunningFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        }
                        else
                        {
                            if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.None;
                            else pspriteEffects = SpriteEffects.FlipHorizontally;

                            //Skidding
                            Parent.Engine.SpriteBatch.Draw(SkiddingTexture, new Vector2(screenx, screeny),
                            new Rectangle(SkiddingCurrentFrame * SkiddingFrameWidth, 0, SkiddingFrameWidth, SkiddingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        }

                        pspriteEffects = SpriteEffects.None;
                        break;
                    case playerstate.JUMPING:

                        //Make sure not next to red wall, if so then in slide mode

                        //If wall on right
                        if (isnexttostickywall)
                        {
                            if (wallside == RIGHT)
                            {
                                pspriteEffects = SpriteEffects.FlipHorizontally;
                                Parent.Engine.SpriteBatch.Draw(WallSlidingTexture, new Vector2(screenx, screeny),
                                     new Rectangle(WallSlidingCurrentFrame* WallSlidingFrameWidth, 0, WallSlidingFrameWidth, WallSlidingFrameHeight), 
                                     pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                            }
                            else
                            {
                                pspriteEffects = SpriteEffects.None;
                                Parent.Engine.SpriteBatch.Draw(WallSlidingTexture, new Vector2(screenx, screeny),
                                 new Rectangle(WallSlidingCurrentFrame * WallSlidingFrameWidth, 0, WallSlidingFrameWidth, WallSlidingFrameHeight), 
                                 pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                            }
                        }

                        else
                        {

                            if (direction == playerdirection.LEFT) pspriteEffects = SpriteEffects.FlipHorizontally;
                            else pspriteEffects = SpriteEffects.None;

                            if (!reachedpeak)
                            {
                                //Upwards
                                Parent.Engine.SpriteBatch.Draw(JumpingTexture, new Vector2(screenx, screeny),
                                new Rectangle(JumpingFrameWidth * currentjumpframe, 0, JumpingFrameWidth, JumpingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f,
                                                                                                                                                        pspriteEffects, 0.0f);
                            }
                            else
                            {
                                if (!finishedarc)
                                {
                                    //Doing Arc
                                    //Upwards
                                    Parent.Engine.SpriteBatch.Draw(JumpingTexture, new Vector2(screenx, screeny),
                                   new Rectangle((currentarcframe + 1) * JumpingFrameWidth, 0, JumpingFrameWidth, JumpingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                                }
                                else
                                {
                                    //Falling
                                    //Upwards
                                    Parent.Engine.SpriteBatch.Draw(JumpingTexture, new Vector2(screenx, screeny),
                                    new Rectangle((((2 * JumpingNumberFrames) + JumpingNumberArcFrames - 1) * JumpingFrameWidth) - (JumpingFrameWidth * currentjumpframe), 0,
                                                    JumpingFrameWidth, JumpingFrameHeight), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                                }
                            }
                        }

                        pspriteEffects = SpriteEffects.None;
                        break;
                }

                //End spritebatch 
                if (!Parent.Only2D) Parent.Engine.SpriteBatch.End();

                //Set back certain renderstates that are changed by sprite batch, which interfere with 3D rendering
                if (!Parent.Only2D) resetRenderStates();
                //Then run the component draw code - not needed as empty...
            }
            base.Draw(ref gameTime);

        }

        //UPDATE ANIMATION
        //--------------------------------------------------
        public override void UpdateAnimation()
        {
            //Update if running or walking based on xspeed
            if (grounded)
            {
                //reset confirm jump
                confirmjump = false;
                confirmjumpanimation = false;
                confirmcount = 0;
                confirmanimationcount = 0;

                if (xspeed != 0.0f)
                {
                    if (xspeed > runspeed || xspeed < -runspeed) state = playerstate.RUNNING;
                    else state = playerstate.WALKING;
                }
                else state = playerstate.STATIONARY;

                if (state == playerstate.RUNNING || state ==  playerstate.WALKING)
                {
                    RunningIsSkidding = false;
                    if (xspeed > 0.0f && direction == playerdirection.LEFT) RunningIsSkidding = true;
                    if (xspeed < 0.0f && direction == playerdirection.RIGHT) RunningIsSkidding = true;
                }
                else RunningIsSkidding = false;
            }
            else
            {
                //In air is jumping
                //But as this jump state is not triggered by the
                //player it may be the same as falling down the steps
                //wait for x frames to confirm is jump
                if (confirmjump)
                {
                    //Confirm Jump is reset whenever grounded is checked
                    confirmcount = 0;
                }
                else
                {
                    confirmcount++;
                    if (confirmcount >= framestoconfirmjump) confirmjump = true;
                }
                //Now up date the change in animation
                if (confirmjumpanimation)
                {
                    //Confirm Jump is reset whenever grounded is checked
                    state = playerstate.JUMPING;
                    confirmanimationcount = 0;
                }
                else
                {
                    confirmanimationcount++;
                    if (confirmanimationcount >= framestoconfirmjumpanimation) confirmjumpanimation = true;
                }

                base.UpdateAnimation();
            }

            switch (state)
            {
                case playerstate.STATIONARY:

                    //Update Count
                    StandingFrameCount += (float)frametime;
                    if (StandingFrameCount > StandingNumberMillisecondsBetweenFrames)
                    {
                        StandingFrameCount = 0;
                        StandingCurrentFrame += 1;
                        if (StandingCurrentFrame >= StandingNumberFrames) StandingCurrentFrame = 0;
                    }
                    break;

                case playerstate.RUNNING:
                    //Update Count
                    if (!RunningIsSkidding)
                    {
                        RunningFrameCount += (float)frametime;
                        if (RunningFrameCount > RunningNumberMillisecondsBetweenFrames)
                        {
                            RunningFrameCount = 0;
                            RunningCurrentFrame += 1;
                            if (RunningCurrentFrame >= RunningNumberFrames) RunningCurrentFrame = 0;
                        }
                    }
                    else
                    {
                        //Skidding
                        SkiddingFrameCount += (float)frametime;
                        if (SkiddingFrameCount > SkiddingNumberMillisecondsBetweenFrames)
                        {
                            SkiddingFrameCount = 0;
                            SkiddingCurrentFrame += 1;
                            if (SkiddingCurrentFrame >= SkiddingNumberFrames) SkiddingCurrentFrame = 0;
                        }
                    }
                    break;

                case playerstate.WALKING:

                    //Update Count (scaled by speed)
                    if (xspeed > 0.0f) WalkingFrameCountFactor = xspeed / runspeed;
                    else WalkingFrameCountFactor = -xspeed / runspeed;

                    WalkingFrameCount += frametime * WalkingFrameCountFactor;
                    if (WalkingFrameCount > WalkingNumberMillisecondsBetweenFrames)
                    {
                        WalkingFrameCount = 0;
                        WalkingCurrentFrame += 1;
                        if (WalkingCurrentFrame >= WalkingNumberFrames) WalkingCurrentFrame = 0;
                    }
                    break;

                case playerstate.JUMPING:
                    //If wall on right
                    if (isnexttostickywall)
                    {
                        WallSlidingFrameCount += frametime;
                        if (WallSlidingFrameCount > WallSlidingNumberMillisecondsBetweenFrames)
                        {
                            WallSlidingFrameCount = 0.0f;

                            if (wallslideanimationdirection == 1)
                            {
                                WallSlidingCurrentFrame++;
                                if (WallSlidingCurrentFrame >= WallSlidingNumberFrames)
                                {
                                    WallSlidingCurrentFrame = WallSlidingCurrentFrame - 2;
                                    wallslideanimationdirection = -1;
                                }
                            }
                            else
                            {
                                WallSlidingCurrentFrame--;
                                if (WallSlidingCurrentFrame < 0)
                                {
                                    WallSlidingCurrentFrame = WallSlidingCurrentFrame + 2;
                                    wallslideanimationdirection = +1;
                                }
                            }
                        }
                    }

                    else
                    {
                        if (reachedpeak && !finishedarc)
                        {
                            arctimecount += frametime;
                            if (arctimecount > JumpingNumberArcMillisecondsBetweenFrames)
                            {
                                arctimecount = 0;
                                currentarcframe++;
                                if (currentarcframe >= JumpingNumberArcFrames)
                                {
                                    finishedarc = true;
                                    //Reset them pointlessly
                                    currentarcframe = 0;
                                    arctimecount = 0;
                                }
                            }
                        }
                        else
                        {
                            //Normal Jumping
                            jumptimecount += frametime;
                            if (jumptimecount > JumpingNumberMillisecondsBetweenFrames)
                            {
                                jumptimecount = 0;

                                if (jumpanimationdirection == 1)
                                {
                                    currentjumpframe++;
                                    if (currentjumpframe >= JumpingNumberFrames)
                                    {
                                        currentjumpframe = currentjumpframe - 2;
                                        jumpanimationdirection = -1;
                                    }
                                }
                                else
                                {
                                    currentjumpframe--;
                                    if (currentjumpframe < 0)
                                    {
                                        currentjumpframe = currentjumpframe + 2;
                                        jumpanimationdirection = 1;
                                    }
                                }
                            }
                        }

                        //Now just check to see when we can trigger reached peak (basically when v goes +ve
                        if (!reachedpeak && !finishedarc)
                        {
                            if (yspeed > 0.0f)
                            {
                                currentarcframe = 0;
                                arctimecount = 0;
                                reachedpeak = true;
                            }
                        }
                    }
                    break;
            }

        }

        //PROCESS INPUT (Not an override, player specific)
        //--------------------------------------------------
        public void ProcessInput()
        {

            //Direction Controls
            if ((Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) != 0.0f) || Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left) || Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right))
            {
                if (grounded)
                {
                    //On floor

                    if (boolhighacc) //If button held go fast
                    {
                        //Left Stick
                        if ((Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) > 0 && xspeed > 0) || (Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) < 0 && xspeed < 0))
                            xspeed += (float)(Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) * frametime * xaccelerationhigh); //Acc in line with movement
                        else
                        {
                            //If acc against motion, give deceleration push too
                            xspeed += (float)(Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) * frametime * (xaccelerationhigh + xdeceleration)); //Acc in line with movement
                        }

                        //KeyBoard
                        if ((Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right) && xspeed > 0) || (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left) && xspeed < 0))
                        {
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) xspeed += frametime * xaccelerationhigh;
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) xspeed -= frametime * xaccelerationhigh;
                        }
                        else
                        {
                            //If acc against motion, give deceleration push too
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) xspeed += frametime * (xaccelerationhigh + xdeceleration);
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) xspeed -= frametime * (xaccelerationhigh + xdeceleration);
                        }
                    }
                    else
                    {
                        //Slow Acc
                        //Left Stick
                        if ((Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) > 0 && xspeed > 0) || (Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) < 0 && xspeed < 0))
                            xspeed += (float)(Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) * frametime * xaccelerationlow); //Acc in line with movement
                        else
                        {
                            //If acc against motion, give deceleration push too
                            xspeed += (float)(Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) * frametime * (xaccelerationlow + xdeceleration)); //Acc in line with movement
                        }


                        //KeyBoard
                        if ((Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right) && xspeed > 0) || (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left) && xspeed < 0))
                        {
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) xspeed += frametime * xaccelerationlow;
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) xspeed -= frametime * xaccelerationlow;
                        }
                        else
                        {
                            //If acc against motion, give deceleration push too
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) xspeed += frametime * (xaccelerationlow + xdeceleration);
                            if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) xspeed -= frametime * (xaccelerationlow + xdeceleration);
                        }
                    }

                }
                else
                {
                    //In Air
                    xspeed += (float)(Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) * frametime * xaccelerationair);
                    if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) xspeed += frametime * xaccelerationair;
                    if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) xspeed -= frametime * xaccelerationair;
                }

                //Check direction as left stick has been used
                if (Parent.engine.inputHandler.GetGamePadLeftStickX(padnumber) > 0.0f) direction = playerdirection.RIGHT;
                else direction = playerdirection.LEFT;
                //Keyboard
                if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Left)) direction = playerdirection.LEFT;
                if (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Right)) direction = playerdirection.RIGHT;
            }
            else
            {
                if (grounded)
                {
                    //If no Gamepad input then must decelerate player
                    if (xspeed > 0)
                    {
                        xspeed -= xdeceleration * frametime;
                        if (xspeed < 0.0f) xspeed = 0.0f;
                    }
                    else
                    {
                        xspeed += xdeceleration * frametime;
                        if (xspeed > 0.0f) xspeed = 0.0f;
                    }
                }

            }

            //Control maxspeed
            if (xspeed > 0 && xspeed > maxxspeed)
            {
                xspeed = maxxspeed;
            }
            if (xspeed < 0 && xspeed < -maxxspeed)
            {
                xspeed = -maxxspeed;
            }

            //Jump
            //Allow to check if not been off the ground for long
            if ((grounded) | (!confirmjump))
            //use this rather than grounded, so can jump if just falling down steps
            {
                if (!havejumped)
                {
                    if (Parent.engine.inputHandler.IsGamePadButtonPressed(padnumber, Buttons.B) || (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.X)))
                    {
                        //Parent.engine.soundEngineManager.musicEngine.Play();
                        //Set have jumped
                        havejumped = true;
                        //First jump start the maxjumpacctimer
                        grounded = false;
                        yspeed -= jumpinstantspeed;
                        boolstilljumping = true;
                        jumpacctimer = 0;

                        //For animation and arc
                        reachedpeak = false;
                        finishedarc = false;
                        currentarcframe = 0;
                        arctimecount = 0;
                        state = playerstate.JUMPING;
                    }
                }
            }

            else
            {
                //if we press B when we are by a red wall (within a certain distance from his middle) then we can jump away
                if (Parent.engine.inputHandler.IsGamePadButtonPressed(padnumber, Buttons.B) || (Parent.engine.inputHandler.IsKeyBoardKeyPressed(Keys.X)))
                {
                    if (isnexttostickywall)
                    {
                        //Parent.engine.soundEngineManager.SoundEngine.Play(1);
                        //Jump
                        yspeed = 0.0f;
                        reachedpeak = false;
                        finishedarc = false;
                        currentarcframe = 0;
                        arctimecount = 0;
                        state = playerstate.JUMPING;
                        xspeed = -wallside * walljumpxinstantspeed;
                        if (wallside > 0) direction = playerdirection.LEFT;
                        else direction = playerdirection.RIGHT;
                        grounded = false;
                        yspeed = -jumpinstantspeed;
                        boolstilljumping = true;
                        jumpacctimer = 0;

                        System.Diagnostics.Debug.WriteLine("x" + yspeed.ToString() + ","+frametime.ToString());
                    }
                }


                if ((Parent.engine.inputHandler.IsGamePadButtonHeldDown(padnumber, Buttons.B)) || (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.X)))
                {
                    if ((boolstilljumping) && (!isnexttostickywall))//Cant accelerate when on red wall
                    {
                        jumpacctimer += (int)frametime;
                        if (jumpacctimer < maxjumpacctime)
                        {
                            yspeed -= jumpacceleration * frametime;
                        }
                        else
                        {
                            boolstilljumping = false;
                        }
                    }
                }
                if ((Parent.engine.inputHandler.IsGamePadButtonReleased(padnumber, Buttons.B)) || (Parent.engine.inputHandler.IsKeyBoardKeyReleased(Keys.X)))
                {
                    boolstilljumping = false;
                }
            }

            //Holding A for quick run
            if (Parent.engine.inputHandler.IsGamePadButtonPressed(padnumber, Buttons.A) || (Parent.engine.inputHandler.IsKeyBoardKeyPressed(Keys.Z))) boolhighacc = true;
            if (Parent.engine.inputHandler.IsGamePadButtonHeldDown(padnumber, Buttons.A) || (Parent.engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.Z))) boolhighacc = true;
            if (Parent.engine.inputHandler.IsGamePadButtonReleased(padnumber, Buttons.A) || (Parent.engine.inputHandler.IsKeyBoardKeyReleased(Keys.Z))) boolhighacc = false;
        }

        //RETURN IF NEXT TO GREEN WALL (x1)
        //--------------------------------------------------
        private bool ReturnIfNextToGreenWall(ref int direction)
        {
            //If we are within the max distance to a red wall then we return true
            //We just draw a line out at the mid height of the player, out X past the edge of the player area looking for reds
            floattempx = worldx + (1.0f * direction * (lengthoffeetcheck / 2));
            floattempy = worldy; //Middle of body

            for (int i = 0; i < maxdistancetoredwall; i++)
            {
                if (floattempx > 0 && floattempx < worldwidth - 1 && floattempy > 0 && floattempy < worldheight - 1)
                {
                    if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) == GREEN) return true;
                }
                floattempx += 1.0f * directiontocheck;

            }

            return false;
        }

        //RETURN IF NEXT TO GREEN WALL (x2)
        //--------------------------------------------------
        private int ReturnIfNextToGreenWall(ref int direction, bool placeholder)
        {
            //If we are within the max distance to a red wall then we return true
            //We just draw a line out at the mid height of the player, out X past the edge of the player area looking for reds
            floattempx = worldx + (1.0f * direction * (lengthoffeetcheck / 2));
            floattempy = worldy; //Middle of body

            for (int i = 0; i < maxdistancetoredwall; i++)
            {
                if (floattempx > 0 && floattempx < worldwidth - 1 && floattempy > 0 && floattempy < worldheight - 1)
                {
                    if (Parent.Engine.canvasGame.collisionCalculator.ReturnCollisionPoint(ref floattempx, ref floattempy) == GREEN) return i;
                }
                floattempx += 1.0f * directiontocheck;

            }

            return 0;
        }

        //UPDATE WORLD POSITION
        //--------------------------------------------------
        public override void UpdateWorldPosition()
        {

            base.UpdateWorldPosition();

             //Red walls
            directiontocheck = 1;
            if (ReturnIfNextToGreenWall(ref directiontocheck))
            {
                //Set Gravity
                currentgravityfactor = 0.5f;

                wallside = RIGHT;
                isnexttostickywall = true;
                //We are touching red wall on the right
                if (isjustnextoredwall == false)
                {
                    //One time, stop the yspeed of the player
                    yspeed = 0.0f;
                    isjustnextoredwall = true;
                    if (xspeed > 0.0f) worldx += (float)ReturnIfNextToGreenWall(ref directiontocheck, true) - 1;
                }
                else
                {
                    isjustnextoredwall = false;
                }
            }
            else
            {
                directiontocheck = -1;
                if (ReturnIfNextToGreenWall(ref directiontocheck))
                {
                    //Set Gravity
                    currentgravityfactor = 0.5f;

                    wallside = LEFT;
                    isnexttostickywall = true;
                    //We are touching red wall on the right
                    if (isjustnextoredwall == false)
                    {
                        //One time, stop the yspeed of the player
                        yspeed = 0.0f;
                        isjustnextoredwall = true;
                        //If moving towards the red wall then do it. but if moving away then dont
                        if (xspeed < 0.0f) worldx -= ((float)ReturnIfNextToGreenWall(ref directiontocheck, true) - 1);
                    }
                    else
                    {
                        isjustnextoredwall = false;
                    }

                }
                else
                {
                    //Not next to any red walls
                    isjustnextoredwall = false;
                    isnexttostickywall = false;

                    //Reset Gravity
                    currentgravityfactor = 1.0f;
                }
            }

        }

        public int GivenDrawOrder
        { get { return givendraworder; } }
    }
}
