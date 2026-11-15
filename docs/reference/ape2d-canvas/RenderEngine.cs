//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Linq;
using System.Text;
using Ape2D.InputClasses;

namespace Ape2D.CoreEngine.Display
{
    public class RenderEngine
    {
        //The Render Engine draws all the canvases to our screen. Whether it is in a 3D word or in 2 dimensions (one layered on the other)
        //It draws them in the order of the Engine's canvaslist so this is bottom to top (maybe add order sorting at some point, like draw order in screens)

        //RenderEngine must have access to the Engine, so use internal. Breaks some rule of OOP somewhere but who cares?
        internal Engine engine = null;

        //used to set link and de-link the engine to the RenderEngine
        public virtual void onAttach(Engine engine) { this.engine = engine; }
        public virtual void onDetach(Engine engine) { this.engine = null; }


        //Need instance of camera class
        public Camera3D camera;


        //Temp
        //colours
        float red = 0.7f;
        float green = 0.7f;
        float blue = 0.7f;
        string currentsharetechnique = "Textured";

        Color colourClear = Color.White;

        int i;
   
        public void Load(ref GraphicsDevice graphicsDevice)
        {
            //Initialise our rendering - targets etc

            //Are we trying to render the 2D screen in a 3D world
            if (Engine.Render3D)
            {
                System.Diagnostics.Debug.WriteLine(engine.cameratargetfocus.ToString());
                //Set up our 3D Camera
                camera = new Camera3D(graphicsDevice, true, engine.cameratargetposition, engine.cameratargetfocus);
            }
        }

        public void Update(ref GameTime gameTime)
        {
           //Do any updates that renderengine needs (might not be any)


        }

        public void Draw(ref GameTime gameTime, ref GraphicsDevice graphicsDevice, ref SpriteBatch spriteBatch)
        {
            //Draw our Canvases

            //Default render target is the sceen, 3D boolean can change that
            graphicsDevice.SetRenderTarget(0, null);
            //Clear once if rendering in 2D 
            graphicsDevice.Clear(colourClear);

            //Update 3D camera?
            if (Engine.Render3D)
            {
                camera.UpdateCamera(ref Engine.inputHandler, ref engine.cameratargetposition, ref engine.cameratargetfocus, ref engine.gametargetposition, ref engine.gametargetfocus, ref engine.lookatgame, ref gameTime);
                //camera.UpdateCameraFPSView(ref Engine.inputHandler); //Send the camera update a reference to our input handler class
                Engine.IsMouseVisible = camera.IsMouseVisible; //Once the camera is updated we should let the engine know if the mouse is visible
                ProcessConceptRenderInputs(); //Test code, used to change render settings
            }
            else Engine.IsMouseVisible = true; //If we are 3D then we cannot see the mouse (at the moment...will need to change...of implement own mousepointer)

            //Loop through canvases
            for (i = 0; i < Engine.canvasList.Count; i++) //We either draw each canvas to the default gfx card backbuffer or do it to our render targets
            {
                //Check if drawing this canvas
                if (Engine.canvasList[i].IsDraw)
                {
                    if (Engine.Render3D)
                    {
                        if (Engine.canvasList[i].RenderWithDistortionMap)
                        {
                            //Lets draw our distortion map
                            Engine.canvasList[i].distortionTextureHandler.UpdateAndDrawDisortionTexture(ref spriteBatch, ref graphicsDevice, Engine.canvasList[i].RenderTargetDistortion);
                        }

                        //We render to our off screen target
                        graphicsDevice.SetRenderTarget(0, Engine.canvasList[i].RenderTarget);
                        //Clear every canvas if rendering in 2D 
                        graphicsDevice.Clear(colourClear);
                    }

                    //Now Tell the Canvas Manager to gets its screens to draw
                    Engine.canvasList[i].Draw(ref gameTime);

                    //If we just draw these in 2D, then they are written to the backbuffer, however if we are rending these in 3D space
                    //We need to pull of each texture from the render targets


                    if (Engine.Render3D)
                    {
                        //Now we pull of the texture from the canvas' render target

                        //Must not have target set on device if pulling texture from it
                        graphicsDevice.SetRenderTarget(0, null);
                        Engine.canvasList[i].RenderedTexture = Engine.canvasList[i].RenderTarget.GetTexture();

                        //Reset Render States (sprite batch changes em, can use savestate so it resets after spritebatch, but heard its slow...but i dont knoe enough to comment here
                        graphicsDevice.RenderState.DepthBufferEnable = true;
                        graphicsDevice.RenderState.AlphaBlendEnable = false;
                        graphicsDevice.RenderState.AlphaTestEnable = false;

                    }
                }
            }

            //If 2D the graphics card holds our drawn scene, if not we must draw our scene in 3D
            if (Engine.Render3D) RenderSceneIn3D(ref gameTime, ref graphicsDevice);
        }

        public void RenderSceneIn3D(ref GameTime gameTime, ref GraphicsDevice graphicsDevice)
        {
            //Clear gfx device (will already be set to the graphics card default rendertarget
            graphicsDevice.Clear(Color.White);

            //Loop through canvases
            for (i = 0; i < Engine.canvasList.Count; i++) //We either draw each canvas to the default gfx card backbuffer or do it to our render targets
            {
                //Check if drawing this canvas
                if (Engine.canvasList[i].IsDraw)
                {
                    Engine.canvasList[i].ShaderEffect.CurrentTechnique = Engine.canvasList[i].ShaderEffect.Techniques[Engine.canvasList[i].ActiveShaderTechnique];
                    Engine.canvasList[i].ShaderEffect.Parameters["xWorldViewProjection"].SetValue(camera.MatrixWorld * camera.MatrixView * camera.MatrixProjection);
                    Engine.canvasList[i].ShaderEffect.Parameters["xColoredTexture"].SetValue(Engine.canvasList[i].RenderedTexture);
                    Engine.canvasList[i].ShaderEffect.Parameters["xDistortionTexture"].SetValue(Engine.canvasList[i].distortionTextureHandler.DistortionTexture);
                    Engine.canvasList[i].ShaderEffect.Parameters["timer"].SetValue((float)gameTime.TotalGameTime.TotalMilliseconds);
                    Engine.canvasList[i].ShaderEffect.Parameters["mousex"].SetValue((float)((1.0f * Engine.inputHandler.MouseX) / (1.0f * Engine.ResolutionX)));
                    Engine.canvasList[i].ShaderEffect.Parameters["mousey"].SetValue((float)((1.0f * Engine.inputHandler.MouseY) / (1.0f * Engine.ResolutionY)));
                    //begin the effects then cycle through passes and draw
                    Engine.canvasList[i].ShaderEffect.Begin();
                    foreach (EffectPass epass in Engine.canvasList[i].ShaderEffect.CurrentTechnique.Passes)
                    {
                        epass.Begin();
                        //Ensure gfx card knows getting this type of vertex
                        graphicsDevice.VertexDeclaration = Engine.vertexdeclaration;
                        //Draw triangle
                        graphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, Engine.canvasList[i].Vertices, 0, Engine.canvasList[i].Vertices.Length, 
                                                                Engine.canvasList[i].Indices, 0, Engine.canvasList[i].Indices.Length / 3);
                        epass.End();
                    }
                    Engine.canvasList[i].ShaderEffect.End();
                }
            }
        }

        private void ProcessConceptRenderInputs()
        {
            //Check if changing light levels, if som, do it
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad7)) red += 0.005f;
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad4)) red -= 0.005f;
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad8)) green += 0.005f;
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad5)) green -= 0.005f;
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad9)) blue += 0.005f;
            if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad6)) blue -= 0.005f;

            if (red > 1.0f) red = 1.0f;
            if (red < 0.0f) red = 0.0f;
            if (green > 1.0f) green = 1.0f;
            if (green < 0.0f) green = 0.0f;
            if (blue > 1.0f) blue = 1.0f;
            if (blue < 0.0f) blue = 0.0f;

            //These changing effects only affect the game screen at the moment (Engine.canvasList[1]) at the moment

            //Set up the share currently using
            if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadLeft) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.S))
            {
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.X) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.N)) Engine.canvasList[1].ActiveShaderTechnique = "Negative";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.Y) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.B)) Engine.canvasList[1].ActiveShaderTechnique = "Blurred";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.B) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.G)) Engine.canvasList[1].ActiveShaderTechnique = "GrayScale";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.LeftShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.O)) Engine.canvasList[1].ActiveShaderTechnique = "ShiftColoursOnce";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.RightShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.P)) Engine.canvasList[1].ActiveShaderTechnique = "ShiftColoursTwice";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.A) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.A)) Engine.canvasList[1].ActiveShaderTechnique = "Textured";



            }

            if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadRight) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.D))
            {
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.X) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.N)) Engine.canvasList[1].ActiveShaderTechnique = "SharpenImage";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.Y) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.B)) Engine.canvasList[1].ActiveShaderTechnique = "Embossed";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.B) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.G)) Engine.canvasList[1].ActiveShaderTechnique = "Chalk";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.LeftShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.O)) Engine.canvasList[1].ActiveShaderTechnique = "MovingWavy";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.RightShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.P)) Engine.canvasList[1].ActiveShaderTechnique = "MovingWavyXandY";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.A) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.A)) Engine.canvasList[1].ActiveShaderTechnique = "SimpleWavy";

            }

            if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.DPadDown) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.F))
            {
                if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.X) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.N)) Engine.canvasList[1].ActiveShaderTechnique = "SpotLight";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.Y) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.B)) Engine.canvasList[1].ActiveShaderTechnique = "GravityWarp1D";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.B) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.G)) Engine.canvasList[1].ActiveShaderTechnique = "CurvedWallWarp";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.LeftShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.O)) Engine.canvasList[1].ActiveShaderTechnique = "SpotLight";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.RightShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.P)) Engine.canvasList[1].ActiveShaderTechnique = "SpotLight";
                else if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.A) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.A)) Engine.canvasList[1].ActiveShaderTechnique = "Test";



            }

            if (Engine.inputHandler.IsGamePadButtonHeldDown(0, Buttons.RightShoulder) || Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.E))
            {
                if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad4)) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed -= 0.1f;
                if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad6)) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed += 0.1f;
                Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed += Engine.inputHandler.GetGamePadRightStickX(0) * 0.15f;
                if (Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed < -200) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed = -200;
                if (Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed > 200) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed = 200;

                if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad8)) Engine.canvasList[1].distortionTextureHandler.DistortWidth += 2.0f;
                if (Engine.inputHandler.IsKeyBoardKeyHeldDown(Keys.NumPad5)) Engine.canvasList[1].distortionTextureHandler.DistortWidth -= 2.0f;
                Engine.canvasList[1].distortionTextureHandler.DistortWidth += Engine.inputHandler.GetGamePadRightStickY(0) * 3.0f;
                if (Engine.canvasList[1].distortionTextureHandler.DistortWidth < 1) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed = 1;
                if (Engine.canvasList[1].distortionTextureHandler.DistortWidth > Engine.ResolutionX) Engine.canvasList[1].distortionTextureHandler.DistortSpeedxspeed = Engine.ResolutionX;
            }
        }

        public Engine Engine
        {
            get { return engine; }
        }
    }
}
