//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Storage;
using Microsoft.Xna.Framework.GamerServices;
using Ape2D.InputClasses;
using Ape2D.EngineClasses;
using Ape2D.EngineClasses.EffectsClasses;
using Ape2D.EngineClasses.Game;
using Ape2D.EngineClasses.Game.PlatformerClasses;
using System.Xml;
using Ape2D.CoreEngine.SystemAPE;
using Ape2D.CoreEngine.FrontEnd;
using Ape2D.CoreEngine.Game;
using Ape2D.CoreEngine.Display;
using System.IO;

namespace Ape2D.CoreEngine
{
    public class Engine
    {
        //File Paths
        string apppath;
        string configxmlpath;

        //Game Base Devices & Managers
        //-----------------------------------
        APEContentManager content = null;
        GraphicsDevice graphicsDevice = null;
        SpriteBatch spriteBatch = null;
        GameServiceContainer services = null;
        GamerServicesComponent gamerservices = null;
        //Properties use in components later...Graphics adapter etc. Set in the engine constructor
        //Just passed over from the main game, means the game code will be pretty damn clean

        //Render Engine & Canvas Managers
        //-----------------------------------
        public RenderEngine renderEngine; //Draws our canvases
        public GameCanvasManager canvasGame;
        public FrontEndCanvasManager canvasFrontEnd;

        public List<BaseCanvasManager> canvasList = new List<BaseCanvasManager>();

        //Sound Engine Manager
        public SoundEngineManager soundEngineManager;

        //Core Engine Objects
        //-----------------------------------
        //Inputhandler object
        public InputHandler inputHandler;
        //FPS object
        public FPSCalculator fpsCalculator;
        //Level Loader
        public LevelLoader levelLoader;
        //XML Serialiser object
        public XmlReaderWriter xmlReaderWriter;
        //Storage Device
        //public StorageDevice engineStorageDevice;


        //Program/Engine Variables
        //-----------------------------------

        //Holds Resolution
        public int ResolutionX;
        public int ResolutionY;

        //Holds camera target positions and focus
        public Vector3 cameratargetposition;
        public Vector3 cameratargetfocus;
        //Temp one
        public Vector3 gametargetposition;
        public Vector3 gametargetfocus;

        //The next bool will be used to decide if we are trying to render in 3d or not...
        bool RenderGameIn3D;

        //Vertex Declaration (think currently using same vertexdeclaration, ie that of graphicsdevice...
        public VertexDeclaration vertexdeclaration;


        //ismousevisible (seem to need to push this right back to the game object to invoke visibleness or not...strange, need to rethink. changed originally in camera3d
        bool ismousevisible = true; //Add this to config file sometime?

        //dirt
        public bool lookatgame = false;

        //Constructor
        public Engine(GraphicsDeviceManager Graphics, bool render3d, float fpssampletime, int resx, int resy, bool bfullscreen,
                                            string ap, string cp)//Pass in the GraphicsDevice created in the XNA Game class
        {
            //Assign the File Paths
            apppath = ap;
            configxmlpath = cp;

            services = new GameServiceContainer(); //Container to hold our GameServices (changed from serivce container, think this works on xbox, whereas service container does not)
            //gamerservices = gservices;
            //The ServiceContainer keeps track of objects used by many classes at once
            //Service container makes it easy to change thigns like camera being used
            //by simply switching out the camera in the container
            services.AddService(typeof(IGraphicsDeviceService), Graphics);
            services.AddService(typeof(IGraphicsDeviceManager), Graphics);
            //services.AddService(typeof(GamerServicesComponent), gamerservices);

            //Are rendering in 3D
            RenderGameIn3D = render3d;

            this.graphicsDevice = Graphics.GraphicsDevice; //Links graphics card
            content = new APEContentManager(Services); //Updated, was...(but doesnt seem to work?)

            ResolutionX = resx;
            ResolutionY = resy;
            Graphics.PreferredBackBufferWidth = ResolutionX;
            Graphics.PreferredBackBufferHeight = ResolutionY;
            Graphics.IsFullScreen = bfullscreen;
            Graphics.ApplyChanges();

            //Intialise Core Engine Objects
            //Initialise our Inputhandler
            inputHandler = new InputHandler();
            //Initialsise the fpscalculator
            fpsCalculator = new FPSCalculator(fpssampletime);
            //Initialise Level Loader
            levelLoader = new LevelLoader(ref apppath, ref configxmlpath);
            levelLoader.onAttach(this);
            //Initialise XML reader Writer
            xmlReaderWriter = new XmlReaderWriter();
          
            //content = new ContentManager(Services); //Content Manager interacts with XNA's content pipeline to load seets the game needs
            spriteBatch = new SpriteBatch(graphicsDevice); //handles all 2D drawing, does not link to gfx card (like graphicsdevice does)

            //Setup declaration of vertices being used and sent to graphics card
            vertexdeclaration = new VertexDeclaration(graphicsDevice, VertexPositionNormalTexture.VertexElements);

            //Load camera initial position
            //Create XML Document and Load settings
            XmlDocument xmldoc = new XmlDocument();
            xmldoc.Load(apppath + configxmlpath + "/System/Camera3D.xml");
            //Drawing
            cameratargetposition = xmlReaderWriter.ParseVector3(xmlReaderWriter.ReturnNodeValue(xmldoc, "/Properties/start", "position"));
            cameratargetfocus = xmlReaderWriter.ParseVector3(xmlReaderWriter.ReturnNodeValue(xmldoc, "/Properties/start", "focus"));
            gametargetposition = xmlReaderWriter.ParseVector3(xmlReaderWriter.ReturnNodeValue(xmldoc, "/Properties/game", "position"));
            gametargetfocus = xmlReaderWriter.ParseVector3(xmlReaderWriter.ReturnNodeValue(xmldoc, "/Properties/game", "focus"));

            System.Diagnostics.Debug.WriteLine(cameratargetfocus.ToString());
            //Initialise Render Engine and Canvases
            renderEngine = new RenderEngine(); //Draws our canvases
            renderEngine.onAttach(this);
            renderEngine.Load(ref graphicsDevice);

            canvasGame = new GameCanvasManager();
            canvasGame.onAttach(this);
            canvasFrontEnd = new FrontEndCanvasManager();
            canvasFrontEnd.onAttach(this);

            //Add them to the canvas list
            canvasList.Add(canvasFrontEnd);
            canvasList.Add(canvasGame);

            //Call the load functions
            canvasFrontEnd.Load(ref graphicsDevice);
            canvasGame.Load(ref graphicsDevice);
            

            //Initalise the Sound Engine Manager
            soundEngineManager = new SoundEngineManager();

   
        }


     
        //Calling the update and draw function of all the screens and therefore their components
        //we copy the list to ensure we do not get any exceptions as if a game screen is removed in an update
        //call
        public void UpdateGameScreens(ref GameTime gameTime) //The game's gameTime is passed to the engine
        {
            //Update Sound
            soundEngineManager.Update(ref gameTime, ref inputHandler);

            if (renderEngine.camera.IsMouseVisible) inputHandler.RestrictMouse = false;
            else inputHandler.RestrictMouse = true;

            //Call update for inputhandler (only if not paused)
            inputHandler.Update(ref gameTime);
    
            //Call Canvas Updates
            if(canvasFrontEnd.IsUpdate) canvasFrontEnd.Update(ref gameTime);
            if(canvasGame.IsUpdate) canvasGame.Update(ref gameTime);

            //Call Render Engine Updates (probably not needed as render engine will not update much, just draws)
            renderEngine.Update(ref gameTime);
            fpsCalculator.UpdateUpdateFPS(ref gameTime);
        
        }
        public void Draw(ref GameTime gameTime)//The game's gameTime is passed to the engine
        {          
            //Call the render engine, this draws the canvases
            renderEngine.Draw(ref gameTime, ref graphicsDevice, ref spriteBatch);
            //System.Diagnostics.Debug.WriteLine(gameTime.ElapsedRealTime.TotalSeconds.ToString());
            //Update FPS Calculator
            fpsCalculator.UpdateDrawFPS(ref gameTime);
        }

      
        public void Unload()
        {
            //Unload our sound engine
            soundEngineManager.Unload();
        }



        //Properties use in components later...Graphics adapter etc
        public APEContentManager Content { get { return content; } }
        public GraphicsDevice GraphicsDevice { get { return graphicsDevice; } }
        public SpriteBatch SpriteBatch { get { return spriteBatch; } }
        public GameServiceContainer Services { get { return services; } }

        //To tell rest of program if 2d or not
        //public bool Only2D { get { return OnlyTwoDimensional; } }
        //To tell rest of program if rendering in 3d or not
        public bool Render3D { get { return RenderGameIn3D; } }

        public bool IsMouseVisible { get { return ismousevisible; } set { ismousevisible = value; } }

        public bool LookAtGame { get { return lookatgame; } set { lookatgame = value; } }
    }
}
