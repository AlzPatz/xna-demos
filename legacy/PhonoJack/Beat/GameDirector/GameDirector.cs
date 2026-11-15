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
using Ape2D.Components;
using Ape2D.CoreEngine;
using Ape2D.CoreEngine.FrontEnd;
using Ape2D.EngineClasses;
using Ape2D.BeatGameScreens;
using System.IO;
using System.Xml;
using Config;
using EngineEnums;

namespace Beat
{
    public class GameDirector
    {
        //Dirty code
        bool juststartgame = false;
        int waitcount = 0;
        int waitlength = 100;

        //This class controls the running of the game, by triggering the Engine
        bool exitgame = false;

        //Version Number
        string versionnumber;

        //Game Engine
        public Engine engine;

        //Global System Variables
        bool renderin3D;
        string apppath;
        string contentpath;

        //Global Game State Booleans
        bool endgame = false;
        bool fullscreen = false;

        //Global Property Variables
        int resolutionx;
        int resolutiony;

        //FPS Counter
        int fpssamepletime;

        //xml path for all config xml files
        string configxmlpath = "\\Content\\ConfigFiles";

        //State Enum
        FrontEndState frontEndState;

        public GameDirector(string gamelocation)
        {
            //Constructor
            //Set location
            apppath = gamelocation;

            //Load Game Variables from xml
            XmlReaderWriter xml = new XmlReaderWriter();
            if (LoadDirectorConfiguration(ref xml))
            {
                //Success
            }
            else
            {
                //Failed load of Director Configuration
                System.Diagnostics.Debug.WriteLine("Failed to Load Director Configuration");
                endgame = true;
            }
            //Not IDisposable, so null and wait for garbage collector :(
            xml = null;
        }

        private bool LoadDirectorConfiguration(ref XmlReaderWriter xml)
        {
            XmlDocument xmldoc = new XmlDocument();

            xmldoc.Load(apppath + configxmlpath + "/GameDirector/gameDirectorConfig.xml");

            versionnumber = xml.ReturnNodeValue(xmldoc, "/System/Version/versioncode");
            contentpath = xml.ReturnNodeValue(xmldoc, "/System/Pathnames/contentpath");

            renderin3D = xml.ParseBool(xml.ReturnNodeValue(xmldoc, "/System/Display/renderin3D"));
            fullscreen = xml.ParseBool(xml.ReturnNodeValue(xmldoc, "/System/Display/fullscreen"));

            resolutionx = xml.ParseInteger(xml.ReturnNodeValue(xmldoc, "/System/Display/resolutionx"));
            resolutiony = xml.ParseInteger(xml.ReturnNodeValue(xmldoc, "/System/Display/resolutiony"));

            fpssamepletime = xml.ParseInteger(xml.ReturnNodeValue(xmldoc, "/System/FPS/fpssampletime"));

            xmldoc = null;
            return true;
        }

        public void Initialise(ref GraphicsDeviceManager graphics)
        {
            //Create Engine (At the moment, the Front End is run on its own)
            engine = new Engine(graphics, renderin3D, fpssamepletime, resolutionx, resolutiony, fullscreen, apppath, configxmlpath);

            //Start on the menu
            frontEndState = FrontEndState.MENU;

            //Push Screens
            screenLogo logoscreen = new screenLogo();
            engine.canvasGame.PushGameScreen(logoscreen);
        }

        public void LoadContent()
        {

        }

        public void UnloadContent()
        {

        }

        public void Update(ref GameTime gameTime)
        {
            switch (frontEndState)
            {
                case FrontEndState.MENU:
                    engine.canvasFrontEnd.IsUpdate = true;
                    engine.canvasFrontEnd.IsDraw = true;
                    engine.canvasGame.IsUpdate = true;
                    engine.canvasGame.IsDraw = true;

                    if (FrontEndScreen.startgame)
                    {
                        frontEndState = FrontEndState.GAME;

                        //Initialise first level of game
                        //Pop current Logo Screen
                        engine.canvasGame.PopGameScreen();

                        XmlDocument xmllevel = new XmlDocument();
                        xmllevel.Load(apppath + configxmlpath + "/GameLevels/Platformer/LevelData/SimpleLevelConfig.xml");
                        engine.levelLoader.LoadAndPushLevel(ref xmllevel, LevelType.PLATFORMER);
                        xmllevel = null;

                        engine.lookatgame = true;
                        juststartgame = true;
                    }
                    break;

                case FrontEndState.GAME:
                    if (juststartgame)
                    {
                        //Horrible Dirt
                        waitcount++;
                        if (waitcount > waitlength)
                        {
                            juststartgame = false;
                            engine.soundEngineManager.musicEngine.Play(4, "menu", 0, 16);
                            waitcount = 0;
                        }
                    }
                    engine.canvasFrontEnd.IsUpdate = false;
                    engine.canvasFrontEnd.IsDraw = false;
                    engine.canvasGame.IsUpdate = true;
                    engine.canvasGame.IsDraw = true;

                    if (engine.canvasGame.ExitGame) exitgame = true;
                    break;
            }
            //Update Game Screen and Front End Screen if required to
            engine.UpdateGameScreens(ref gameTime);
        }

        public void Draw(ref GameTime gameTime)
        {
            //Draw Game Screen and Front End Screen if visible
            engine.Draw(ref gameTime);
        }

        public bool ExitGame
        { get { return exitgame; } set { exitgame = value; } }

        public string VersionNumber
        { get { return versionnumber; } }
    }
}
