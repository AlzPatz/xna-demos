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
    public class FlamerPlatormer : BasePlatformerCharacter
    {
        //##########################################################################################################
        //Flamer's Platformer Class, derives from baseplatformer object
        //##########################################################################################################


        //VARIABLES
        //##################################################
        
        //File Paths
        string apppath;
        string configxmlpath;

        //Drawing 
        int givendraworder;

        //Textures
        //--------------------------------------------------
        Texture2D textureWalking;
        Texture2D textureShooting;
        Texture2D textureHurting;

        string WalkingTextureFilename;
        string ShootingTextureFilename;
        string HurtingTextureFilename;

        //State Variables
        //--------------------------------------------------
        enum flamerstate
        {
            STATIONARY, WALKING, SHOOTING, HURTING
        }
        enum flamerdirection
        {
            LEFT, RIGHT
        }

        flamerstate state;
        flamerdirection direction;

        bool targetingshoot = false; //Set the true when shot is decided. stops 
        //firing animation until have slowed to a stop
        int projectiletype = 0; //set the projectile type of the flamer to 0
        
        //Random Object
        //--------------------------------------------------
        Random rnd = new Random();

        //Movement Variables
        //--------------------------------------------------
        float targetxspeed;
        float xacceleration;
        float xdecceleration;

        int changedirectiontimer; //how often 
        int moveaftershootingtimer; //how soon moves after firing
        int shootingtimer; //how often fires when at max speed

        //Animation Variables
        //--------------------------------------------------

        //GENERIC
        int animationDirection = 1; //Holds direction of animation, used when reversable
        int framesbeforeshooting; //how many frames of firing before bullet appears
        int shootwaitframecount = 0;

        //WALKING
        int numframesWalking; //Number of frames in animation
        int currentframeWalking = 0; //Frame counter
        float framecountWalking = 0.0f; //counter for time..float for more accuracey
        bool revframesWalking; //bool, true if animation frames should loop reversable
        int framewidthWalking; //width of frame
        int frameheightWalking; //height of frame
        int msbetweenWalkingFrames; //ms between frames (to change to variable)
        //float animationfactorWalking; //Can use to scale animation speed based on xspeed

        //SHOOTING
        int numframesShooting; //Number of frames in animation
        int currentframeShooting; //Frame counter
        float framecountShooting; //counter for time..float for more accuracey
        bool revframesShooting; //bool, true if animation frames should loop reversable
        int framewidthShooting; //width of frame
        int frameheightShooting; //height of frame
        int msbetweenShootingFrames; //ms between frames (to change to variable)

        //HURTING
        int numframesHurting; //Number of frames in animation
        int currentframeHurting = 0; //Frame counter
        float framecountHurting = 0.0f; //counter for time..float for more accuracey
        bool revframesHurting; //bool, true if animation frames should loop reversable
        int framewidthHurting; //width of frame
        int frameheightHurting; //height of frame
        int msbetweenHurtingFrames; //ms between frames (to change to variable)

        //STATIONARY FRAME IS CURRENTLY THE FIRST OF THE SHOOTING FRAMES

        //##################################################
        //END VARIABLES


        //CONSTRUCTOR
        //--------------------------------------------------
        public FlamerPlatormer(ref int ww, ref int wh, ref int sw, ref int sh, ref float worldstartx, ref float worldstarty, ref string ap, ref string cp)

            : base(ref ww, ref wh, ref sw, ref sh, ref worldstartx, ref worldstarty)
        {
            apppath = ap;
            configxmlpath = cp;

            //Load PhonoJack Configuration
            //Create XML Reader/Writer
            XmlReaderWriter xmlrw = new XmlReaderWriter();
            //Create XML Document and Load settings
            XmlDocument xmldoc = new XmlDocument();

            xmldoc.Load(apppath + configxmlpath + "/GameLevels/Platformer/Enemies/Flamer.xml");

            #region Load_Flamer_Settings_From_XML

            givendraworder = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/System/Drawing/draworder", "givendraworder"));
            DrawOrder = givendraworder;

            distanceoffscreendrawbuffer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/updateanddraw", "distanceoffscreendrawbuffer"));
            distanceoffscreenupdatebuffer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/updateanddraw", "distanceoffscreenupdatebuffer"));

            WalkingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "filename");
            ShootingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "filename");
            HurtingTextureFilename = xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "filename");

            numframesWalking = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "numberofframes"));
            msbetweenWalkingFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "msbetweenframes"));
            framewidthWalking = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "framewidth"));
            frameheightWalking = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "frameheight"));
            revframesWalking = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/walking", "reversable"));

            numframesShooting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "numberofframes"));
            msbetweenShootingFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "msbetweenframes"));
            framewidthShooting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "framewidth"));
            frameheightShooting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "frameheight"));
            revframesShooting = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/shooting", "reversable"));

            numframesHurting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "numberofframes"));
            msbetweenHurtingFrames = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "msbetweenframes"));
            framewidthHurting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "framewidth"));
            frameheightHurting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "frameheight"));
            revframesHurting = xmlrw.ParseBool(xmlrw.ReturnNodeValue(xmldoc, "/Properties/UpdateAndAnimation/hurting", "reversable"));

            projectiletype = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Projectile/projectile", "type"));

            targetxspeed = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "targetxspeed"));
            xacceleration = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xacceleration"));
            xdecceleration = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/speed", "xdeceleration"));

            changedirectiontimer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/ai", "changedirectiontime"));
            moveaftershootingtimer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/ai", "moveaftershootingtimer"));
            shootingtimer = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Movement/ai", "shootingtimer"));
            framesbeforeshooting = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/Shooting/ai", "framesbeforeshooting"));

            characterheight = xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/worldcollisionbox", "height"));
            lengthoffeetcheckscale = xmlrw.ParseFloat(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/collisionbase", "lengthoffeetbasescale"));
            lengthoffeetcheck = (int)(lengthoffeetcheckscale * (float)xmlrw.ParseInteger(xmlrw.ReturnNodeValue(xmldoc, "/Properties/WorldInteraction/Collision/worldcollisionbox", "width")));
            
            #endregion Load_Flamer_Settings_From_XML

            screentracks = false; //not the player object, so the screen does not track/move with this object

            worldx = worldstartx;
            worldy = worldstarty;

            originPlayerSprite = new Vector2(framewidthWalking / 2, frameheightWalking / 2);
            pColour = Color.White;

            //Set initial direction and state
            direction = flamerdirection.RIGHT;
            state = flamerstate.STATIONARY;
        }


        //LOAD
        //--------------------------------------------------
        protected override void Load()
        {
            //Load up Flamer Sprites
            textureWalking = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/Flamer/" + WalkingTextureFilename);
            textureShooting = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/Flamer/" + ShootingTextureFilename);
            textureHurting = Parent.Engine.Content.Load<Texture2D>("Content/CharacterSprites/Flamer/" + HurtingTextureFilename);

            base.Load();
        }

        //UPDATE
        //--------------------------------------------------
        public override void Update(ref GameTime gameTime)
        {
            base.Update(ref gameTime);
            if (update)
            {
                CalculateAI();
            }
        }

        //DRAW
        //--------------------------------------------------
        public override void Draw(ref GameTime gameTime) //Overrides, and can be overridden with additional code (virtual) from a class that inherits Sprite
        {
            if (onscreen)//Only draw if on screen
            {
                //Start spritebatch
                if (!Parent.Only2D) Parent.Engine.SpriteBatch.Begin(SpriteBlendMode.AlphaBlend, SpriteSortMode.Deferred, SaveStateMode.None);

                if (direction == flamerdirection.LEFT) pspriteEffects = SpriteEffects.FlipHorizontally;
                else pspriteEffects = SpriteEffects.None;

                pColour = Color.White;

                switch (state)
                {
                    case flamerstate.STATIONARY: //Display first frame of shooting for stationary 
                        Parent.Engine.SpriteBatch.Draw(textureShooting, new Vector2(screenx, screeny),
                                new Rectangle(0, 0, framewidthShooting, frameheightShooting), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        break;
                    case flamerstate.WALKING:
                        Parent.Engine.SpriteBatch.Draw(textureWalking, new Vector2(screenx, screeny),
                                new Rectangle(framewidthWalking * currentframeWalking, 0, framewidthWalking, frameheightWalking), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        break;
                    case flamerstate.SHOOTING:
                        Parent.Engine.SpriteBatch.Draw(textureShooting, new Vector2(screenx, screeny),
                               new Rectangle(framewidthShooting * currentframeShooting, 0, framewidthShooting, frameheightShooting), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
                        break;
                    case flamerstate.HURTING:
                        pColour = Color.Red; //Simple effect, turn red on hurt
                        Parent.Engine.SpriteBatch.Draw(textureHurting, new Vector2(screenx, screeny),
                               new Rectangle(framewidthHurting * currentframeHurting, 0, framewidthHurting, frameheightHurting), pColour, 0.0f, originPlayerSprite, 1.0f, pspriteEffects, 0.0f);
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
           
            //Update animation frames
            switch(state)
            {
                case flamerstate.STATIONARY: //Display first frame of shooting for stationary 
                   
                    //Do Nothing when Stationary at the moment

                    break;
                case flamerstate.WALKING:

                    framecountWalking += frametime;
                    if (framecountWalking > msbetweenWalkingFrames)
                    {
                        framecountWalking = 0.0f; //Reset Timer

                        currentframeWalking += animationDirection;

                        if (revframesWalking)
                        {
                            if (animationDirection == 1)
                            {
                                if (currentframeWalking >= numframesWalking - 1) animationDirection = -1;
                            }
                            else
                            {
                                if (currentframeWalking <= 0) animationDirection = 1;
                            }
                        }
                        else
                        {
                            if (currentframeWalking >= numframesWalking)
                            {
                                currentframeWalking = 0; //Set to Zero
                            }
                        }
                    }

                    break;
                case flamerstate.SHOOTING:

                    framecountShooting += frametime;
                    if (framecountShooting > msbetweenShootingFrames)
                    {
                        framecountShooting = 0.0f; //Reset Timer

                        currentframeShooting += animationDirection;

                        if (revframesShooting)
                        {
                            if (animationDirection == 1)
                            {
                                if (currentframeShooting >= numframesShooting - 1) animationDirection = -1;
                            }
                            else
                            {
                                if (currentframeShooting <= 0)
                                {
                                    //We end once we have loop through the sequence once
                                    state = flamerstate.STATIONARY;
                                    animationDirection = 1;
                                }
                            }
                        }
                        else
                        {
                            if (currentframeShooting >= numframesShooting)
                            {
                                //Switch to standing (only once through this loop)
                                state = flamerstate.STATIONARY;
                                currentframeShooting = 0; //Set to Zero
                            }
                        }
                    }

                    
                    break;
                case flamerstate.HURTING:
                    
                    framecountHurting += frametime;
                    if (framecountHurting > msbetweenHurtingFrames)
                    {
                        framecountHurting = 0.0f; //Reset Timer

                        currentframeHurting += animationDirection;

                        if (revframesShooting)
                        {
                            if (animationDirection == 1)
                            {
                                if (currentframeHurting >= numframesHurting - 1) animationDirection = -1;
                            }
                            else
                            {
                                if (currentframeHurting <= 0)
                                {
                                    //We end once we have loop through the sequence once, also as when being hurt
                                    //could be on move, need to check if reset to stationary or walking. walking needs 
                                    //other resets (animation counters etc)
                                    if (xspeed == 0.0f) state = flamerstate.STATIONARY;
                                    else { state = flamerstate.WALKING; framecountWalking = 0.0f; currentframeWalking = 0; }
                                    animationDirection = 1;
                                }
                            }
                        }
                        else
                        {
                            if (currentframeHurting >= numframesHurting)
                            {
                                //We end once we have loop through the sequence once, also as when being hurt
                                //could be on move, need to check if reset to stationary or walking. walking needs 
                                //other resets (animation counters etc)
                                if (xspeed == 0.0f) state = flamerstate.STATIONARY;
                                else { state = flamerstate.WALKING; framecountWalking = 0.0f; currentframeWalking = 0; }
                                currentframeHurting = 0; //Set to Zero
                            }
                        }
                    }
                    break;
            }


        }

        //CALCULATE AI
        //--------------------------------------------------
        private void CalculateAI()
        {
            //Firstly, if we hit a wall, we want to stop our speed, flip our direction (if speed is in correct direction)
            //and cancel any shooting that might be going on

            if (havehitwall)
            {
                if (targetingshoot) targetingshoot = false; //Cancel any shooting attempt
                if (hitwallside == 1)//If going Right when hit wall
                {
                    direction = flamerdirection.LEFT; //set direction to left
                }
                else //If going Left when hit wall (remember xspeed will already have been switched by base code)
                    //PERHAPS PULL ALL THE WALL HANDLING BACK TO THIS DERIVED CLASSES< BE CAREFUL OR WORLDX UPDATES
                    //THO..prob not worth it
                {
                    direction = flamerdirection.RIGHT; //set direction to RIGHT
                }
            }

            //Very Simple AI
            switch (state)
            {
                case flamerstate.STATIONARY:
                    //When not doing anything, randomly start moving
                    if (grounded) //Only do if on the floor
                    {
                        if (rnd.Next(moveaftershootingtimer) < 1)
                        {
                            //Start Moving
                            state = flamerstate.WALKING;
                            if (rnd.Next(2) == 0) direction = flamerdirection.RIGHT;
                            else direction = flamerdirection.LEFT;
                        }
                    }
                    break;
                case flamerstate.WALKING:
                    //If at max speed, randomly shoot
                    if ((grounded) && (!targetingshoot))
                    {
                        if (direction == flamerdirection.LEFT)
                        {
                            if (xspeed == -targetxspeed)
                            {
                                //either try and shoot or try and change direction
                                if (rnd.Next(shootingtimer) < 1) targetingshoot = true;
                            }
                            else if (rnd.Next(changedirectiontimer) < 1)
                            {
                                xspeed += 0.00001f; //just offseting xspeed so dont get a quick direction flip when 
                                //object is not grounded too well
                                direction = flamerdirection.RIGHT;
                            }
                        }
                        else
                        {
                            if (direction == flamerdirection.RIGHT)
                            {
                                if (xspeed == targetxspeed)
                                {
                                    //either try and shoot or try and change direction
                                    if (rnd.Next(shootingtimer) < 1) { targetingshoot = true; }
                                    else if (rnd.Next(changedirectiontimer) < 1)
                                    {
                                        xspeed -= 0.00001f; //just offseting xspeed so dont get a quick direction flip when 
                                        //object is not grounded too well
                                        direction = flamerdirection.LEFT;
                                    }
                                }
                            }
                        }
                    }
                    break;
                case flamerstate.SHOOTING:
                    //Do nothing AI based while shooting
                    break;
                case flamerstate.HURTING:
                    //Do nothing AI based while hurting
                    break;
            }
        }

        //UPDATE WORLD POSITION
        //--------------------------------------------------
        public override void UpdateWorldPosition()
        {
            //Update speed based on current AI state
            //Very Simple AI
            switch (state)
            {
                case flamerstate.STATIONARY:
                    //No speed updates needed when stationary
                    break;
                case flamerstate.WALKING:
                    //Either accelerate to target speed based 
                    //on current direction or slow down to shoot
                    if (grounded)
                    {
                        if (targetingshoot)
                        {
                            if (direction == flamerdirection.LEFT)
                            {
                                //Slow us down, if we reach 0 speed, then activate shooting for real
                                //Note 'targetingshoot' will not be reset until shooting, as first 
                                //frame shot activation marker
                                xspeed += xdecceleration * frametime;
                                if (xspeed >= 0.0f) { xspeed = 0.0f; state = flamerstate.SHOOTING; }
                            }
                            else if (direction == flamerdirection.RIGHT)
                            {
                                //Slow us down, if we reach 0 speed, then activate shooting for real
                                //Note 'targetingshoot' will not be reset until shooting, as first 
                                //frame shot activation marker
                                xspeed -= xdecceleration * frametime;
                                if (xspeed <= 0.0f) { xspeed = 0.0f; state = flamerstate.SHOOTING; }
                            }
                        }
                        else
                        {
                            //If not targeting shoot, we are trying to reach our target max speed
                            if (direction == flamerdirection.LEFT)
                            {
                                if (xspeed > -targetxspeed) xspeed -= xacceleration * frametime;
                                if (xspeed < -targetxspeed) xspeed = -targetxspeed;
                            }
                            else if (direction == flamerdirection.RIGHT)
                            {
                                if (xspeed < targetxspeed) xspeed += xacceleration * frametime;
                                if (xspeed > targetxspeed) xspeed = targetxspeed;
                            }
                        }

                    }
                    break;
                case flamerstate.SHOOTING:
                    
                    //We must wait until a certain number of game frames have passed before we let the bullet go
                    if (targetingshoot)
                    {
                        shootwaitframecount = 1;
                        targetingshoot = false;
                    }

                    if (shootwaitframecount > 0)
                    {

                        shootwaitframecount++;

                        if (shootwaitframecount > framesbeforeshooting)
                        {
                            shootwaitframecount = 0;
                            int d = 1;
                            if (direction == flamerdirection.LEFT) d = -1;
                            Parent.Engine.canvasGame.projectileLoader.AddProjectile(ref worldx, ref worldy, ref d, ref projectiletype);
                            //Trigger Fire Here
                        }
                    }



                    break;
                case flamerstate.HURTING:
                    //Do nothing while hurting
                    break;
            }
            base.UpdateWorldPosition();

            //World Update Code
        }

        public int GivenDrawOrder
        { get { return givendraworder; } }

    }
}
