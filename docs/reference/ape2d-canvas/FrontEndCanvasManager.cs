//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ape2D.CoreEngine.FrontEnd;
using Microsoft.Xna.Framework.Storage;
using Microsoft.Xna.Framework.Input;
using Ape2D.EngineClasses.FrontEnd;
using Ape2D.BeatFrontEndScreens;

namespace Ape2D.CoreEngine.FrontEnd
{
    public class FrontEndCanvasManager : BaseCanvasManager
    {

        public override void Load(ref GraphicsDevice graphicsDevice)
        {
            base.Load(ref graphicsDevice);

            //STYLE
            Style.Initialize(graphicsDevice, StorageContainer.TitleLocation, Engine.Content);
            Style.LoadConfig();

            //SCREEN            
            FrontEndScreen.LoadScreens();

            //Set Draw And Updates To Default
            draw = true;
            update = true;
        }

        public override void Update(ref GameTime gameTime)
        {
            if (FrontEndScreen.ActiveScreen is ScreenGame)
            {
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Back))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.Back);
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Start))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.Start);
            }
            else
            {
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.DPadUp))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.DPadUp);
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.DPadDown))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.DPadDown);
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Back))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.Back);
                if (Engine.inputHandler.IsGamePadButtonPressed(0, Buttons.Start))
                    FrontEndScreen.ActiveScreen.InputPressed(Buttons.Start);
            }

            FrontEndScreen.ActiveScreen.Update(gameTime);

            if (FrontEndScreen.ActiveScreen is ScreenGame) FrontEndScreen.startgame = true;
            base.Update(ref gameTime);
        }

        public override void Draw(ref GameTime gameTime)
        {

            Engine.GraphicsDevice.Clear(StyleColours.Background);

            Engine.SpriteBatch.Begin();
            FrontEndScreen.ActiveScreen.Draw(gameTime, Engine.SpriteBatch);
            Engine.SpriteBatch.End();

            base.Draw(ref gameTime);
        }

        public override void SetUpEffectsAndVerticesAndIndices()
        {
            base.SetUpEffectsAndVerticesAndIndices();

            //temp vectors used to assign positions and texture positions etc
            Vector3 position;
            Vector2 texturecoords;

            float worldscalingfactor = 0.005f;

            //Top Left
            position = new Vector3(-((Engine.ResolutionX * worldscalingfactor) / 2.0f), ((Engine.ResolutionY * worldscalingfactor) / 2.0f), -6);
            texturecoords = new Vector2(0, 0);
            vertices[0] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Top Right
            position = new Vector3(((Engine.ResolutionX * worldscalingfactor) / 2.0f), ((Engine.ResolutionY * worldscalingfactor) / 2.0f), -6);
            texturecoords = new Vector2(1, 0);
            vertices[3] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Bottom Left
            position = new Vector3(-((Engine.ResolutionX * worldscalingfactor) / 2.0f), -((Engine.ResolutionY * worldscalingfactor) / 2.0f), -6);
            texturecoords = new Vector2(0, 1);
            vertices[2] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Bottom Right
            position = new Vector3(((Engine.ResolutionX * worldscalingfactor) / 2.0f), -((Engine.ResolutionY * worldscalingfactor) / 2.0f), -6);
            texturecoords = new Vector2(1, 1);
            vertices[1] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

        }

        //Not used at the moment. was an overload, have not got unload in for these yet
        public void UnloadContent()
        {
            Style.FillTexture.Dispose();
        }
    }
}
