//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Storage;
using Microsoft.Xna.Framework.GamerServices;
using System.Linq;
using System.Text;
using Ape2D.EngineClasses.EffectsClasses;

namespace Ape2D.CoreEngine
{
    public class BaseCanvasManager
    {
        public bool exitgame = false;

        //All Canvases must have access to the Engine, so use internal. Breaks some rule of OOP somewhere but who cares?
        internal Engine engine = null;

        bool OnlyTwoDimensional = false; //If true, then only call one spritebatch begin per gamescreen, draw all the components then end. If 3D, we call
        //begin() and end() for every components draw function, might give a performance hit, but supposedly stops messing with 3D and 2D on same screen (which we dont at moment!)
        //however, if we restrict 3D to another screen then i don't think it matters at all...only time will tell
        //So at the moment, the only2d flag really just sets whether we start and stop srpite batches
        public bool draw = true;
        public bool update = true;

        bool renderWithDistortionMap = true;

        //RenderTarget objects
        //-----------------------------------
        //If we want to do any fancy 3d effects, then we have to allow for 3D....this means drawing our 2D to a texture
        //and then displaying it in a 3D world....this is done by drawing to a render target...which must have the same properties as our current 'screen' render target
        //The render target to draw to (default render target is normally screen)
        RenderTarget2D renderTarget;
        //RenderTarget2D to draw distortion map to
        RenderTarget2D renderTargetDistortion;

        //Distortion texture renderer
        public DistortionTextureHandler distortionTextureHandler;

        //The Canvas' texture
        Texture2D renderedTexture;
        //The Distortion texture for the canvas
        Texture2D distortionTexture;

        //Effects File
        Effect shaderEffect;
        //Current Shader Technique
        string activeShaderTechnique = "Textured";

        public VertexPositionNormalTexture[] vertices; //Holds the vertices for the polygons we draw to (2 triangles)
        short[] indices; //our indices, to draw a rectangle from two triangles you can use for points...

        public BaseCanvasManager()
        {

        }

        public virtual void Load(ref GraphicsDevice graphicsDevice)
        {
            if (renderWithDistortionMap)
            {
                distortionTexture = Engine.Content.Load<Texture2D>("Content/Random/distortiontest4");
                //Allows the window to be loaded and initialised
                distortionTextureHandler = new DistortionTextureHandler(ref Engine.ResolutionX, ref Engine.ResolutionY, ref graphicsDevice, ref distortionTexture, ref Engine.ResolutionX);
            }

            SetUpEffectsAndVerticesAndIndices();

            //We need the new off screen render target to have the same 'properties' as the screen
            PresentationParameters PresParams = graphicsDevice.PresentationParameters;
            //Now initialise our new render target, link it our graphics device, make it certain size, deal with mip map layers (? something to do with when scaling texture) etc

            if (Engine.Render3D)
            {
                renderTarget = new RenderTarget2D(graphicsDevice, PresParams.BackBufferWidth, PresParams.BackBufferHeight, 1, graphicsDevice.DisplayMode.Format);

                renderTargetDistortion = new RenderTarget2D(graphicsDevice, PresParams.BackBufferWidth, PresParams.BackBufferHeight, 1, graphicsDevice.DisplayMode.Format);
            }
        }

        public virtual void SetUpEffectsAndVerticesAndIndices()
        {
            //test Effect
            shaderEffect = Engine.Content.Load<Effect>("Content\\ShaderFiles\\shaderEffect");
            //Intialise vertices and assign their positions
            vertices = new VertexPositionNormalTexture[4];
          
            //IMPORTANT - EACH DERIVED CANVAS MANAGER MUST SET UP ITS VERTICES

            //Now set up indices (holds the 6 point used to draw the two triangles from the 4 points above
            indices = new short[6];

            indices[0] = 0; //triangle one
            indices[1] = 1;
            indices[2] = 2;
            indices[3] = 0; //triangle two
            indices[4] = 3;
            indices[5] = 1;

        }


        //Add Update virtual function (derived classes will override)
        public virtual void Update(ref GameTime gameTime)
        {
            //The window will use this to run their respective update code
        }

        //Add Draw virtual function (dervided classes will override)
        public virtual void Draw(ref GameTime gameTime)
        {
            //The window will use this to run their respective update code
        }

        //used to set link and de-link the engine to the canvas
        public virtual void onAttach(Engine engine) { this.engine = engine; }
        public virtual void onDetach(Engine engine) { this.engine = null; }

        //Public Accessors
        public bool onlyTwoDimensional
        { get { return OnlyTwoDimensional; } set { OnlyTwoDimensional = value; } }
        public bool RenderWithDistortionMap
        { get { return renderWithDistortionMap; } set { renderWithDistortionMap = value; } }

        public Texture2D RenderedTexture
        { get { return renderedTexture; } set { renderedTexture = value; } }
        public Texture2D DistortionTexture
        { get { return distortionTexture; } set { distortionTexture = value; } }

        public RenderTarget2D RenderTarget
        { get { return renderTarget; } set { renderTarget = value; } }
        public RenderTarget2D RenderTargetDistortion
        { get { return renderTargetDistortion; } set { renderTargetDistortion = value; } }

        public Effect ShaderEffect { get { return shaderEffect; } }
        public string ActiveShaderTechnique { get { return activeShaderTechnique; } set { activeShaderTechnique = value; } }

        public VertexPositionNormalTexture[] Vertices { get { return vertices; } set { vertices = value; } }

        public short[] Indices { get { return indices; } set { indices = value; } }

        public bool IsDraw
        { get { return draw; } set { draw = value; } }
        public bool IsUpdate
        { get { return update; } set { update = value; } }
        public bool ExitGame
        { get { return exitgame; } set { exitgame = value; } }

        public Engine Engine
        {
            get { return engine; }
        }
    }
}
