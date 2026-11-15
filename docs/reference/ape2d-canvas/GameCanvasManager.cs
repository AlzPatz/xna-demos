//Copyright (C) AlzPatz, 2010. All rights reserved.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Storage;
using Microsoft.Xna.Framework.GamerServices;
using Ape2D.CoreEngine;
using Ape2D.InputClasses;
using Ape2D.EngineClasses;
using Ape2D.EngineClasses.EffectsClasses;
using Ape2D.EngineClasses.Game;
using Ape2D.EngineClasses.Game.PlatformerClasses;

namespace Ape2D.CoreEngine.Game
{
    public class GameCanvasManager : BaseCanvasManager
    {
        /* The GameManager class keeps track of the game screen stack and utility classes
        * It is the starting point for updating and drawing the gamescreens and all components
        
        * HOW THE STACK WORKS
        * Gamescreens are layered in a stack, you can either put a new screen on top (pushing)
        * or take one from the top (popping)
        * For example you may have the main menu, layered on top would be the level
        * which would stop the menu from being drawn, then you might layer on the HUD
        * then the pause menu when the game is paused
        * When drawing, we draw from the bottom to the top of the stack, layering the stuff up
        */
        List<GameScreen> gameScreens = new List<GameScreen>();


        //Engine Game Classes
        //-----------------------------------
        //Collision Handling object (Platformer)
        public WorldCollisionCalculator CollisionCalculator;
        //Projectile Handling object (Platformer)
        public ProjectileLoader projectileLoader;


        public override void Load(ref GraphicsDevice graphicsDevice)
        {
            base.Load(ref graphicsDevice);

            //Initialise collision calcualtor (doesnt really do much as load level from screen)
            collisionCalculator = new WorldCollisionCalculator();
            //Initialise our projectile Loader (platformer)
            projectileLoader = new ProjectileLoader();

        }

        public override void Update(ref GameTime gameTime)
        {
            //we then make a list of gamescreens
            List<GameScreen> copy = new List<GameScreen>();
            //add each gamescreen to the copy list
            foreach (GameScreen screen in gameScreens) { copy.Add(screen); if (screen.ExitGame) exitgame = true; }
            //call update component methods for each gamescreen
            foreach (GameScreen screen in copy) screen.UpdateComponents(ref gameTime); 

            base.Update(ref gameTime);
        }

        public override void Draw(ref GameTime gameTime)
        {
            base.Draw(ref gameTime);
            //Make it start the draw functions of the components etc
            foreach (GameScreen screen in gameScreens) screen.DrawComponents(ref gameTime); //we dont need to copy the list as the draw methods
        }

        //Adding a game screen...just pops it on the top of the stack
        public void PushGameScreen(GameScreen GameScreen)
        {
            //If the gamescreen is associated with another engine, then cant obviously add this screen to the stack for this engine
            if (GameScreen.Engine != null) throw new Exception("This GameScreen already exists on the stack of another Engine instance");

            //If the Gamescreen is not on the stack, then add it to the top
            if (!gameScreens.Contains(GameScreen))
            {
                gameScreens.Add(GameScreen);
                //GameScreen.engine = this;
                GameScreen.onAttach(this.Engine);
                GameScreen.LoadGameScreen(); //Get the Gamescreen to load the content
            }
        }
        //Removing a game screen from the stack, just pop off the top one, stops people adding and removing out of order
        public GameScreen PopGameScreen() //still need to find out how this removes the game screen from the list associated with the engine
        {
            //If the list has no screens in, then return a null, no screen to remove
            if (gameScreens.Count == 0) return null;
            GameScreen screen = gameScreens[gameScreens.Count - 1]; //obviously if there is 1 game screen its at array location 0
            //before removing the screen unlink the engine, not sure if would do much anyway, but tidier
            //screen.engine = null;
            screen.onDetach(this.Engine);
            //Remove the screen from the top of the stack
            gameScreens.Remove(screen); //removes the highest number of the list
            return screen; //not sure we have to return the screen..might see why later
        }

        public override void SetUpEffectsAndVerticesAndIndices()
        {
            base.SetUpEffectsAndVerticesAndIndices();

            //temp vectors used to assign positions and texture positions etc
            Vector3 position;
            Vector2 texturecoords;

            float worldscalingfactor = 0.001454f;

            //Top Left
            position = new Vector3((-((Engine.ResolutionX * worldscalingfactor) / 2.0f)) + 0.7f, ((Engine.ResolutionY * worldscalingfactor) / 2.0f) + 0.7f, -4.2f);
            texturecoords = new Vector2(0, 0);
            vertices[0] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Top Right
            position = new Vector3(((Engine.ResolutionX * worldscalingfactor) / 2.0f) + 0.7f, ((Engine.ResolutionY * worldscalingfactor) / 2.0f) + 0.7f, -4);
            texturecoords = new Vector2(1, 0);
            vertices[3] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Bottom Left
            position = new Vector3((-((Engine.ResolutionX * worldscalingfactor) / 2.0f)) + 0.7f, (-((Engine.ResolutionY * worldscalingfactor) / 2.0f)) + 0.7f, -4.2f);
            texturecoords = new Vector2(0, 1);
            vertices[2] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

            //Bottom Right
            position = new Vector3(((Engine.ResolutionX * worldscalingfactor) / 2.0f) + 0.7f, (-((Engine.ResolutionY * worldscalingfactor) / 2.0f)) + 0.7f, -4);
            texturecoords = new Vector2(1, 1);
            vertices[1] = new VertexPositionNormalTexture(position, Vector3.Forward, texturecoords);

        }

        //Public Acessors
        public WorldCollisionCalculator collisionCalculator
        { get { return CollisionCalculator; } set { CollisionCalculator = value; } }
        public ProjectileLoader ProjectileLoader
        { get { return projectileLoader; } set { projectileLoader = value; } }

    }
}