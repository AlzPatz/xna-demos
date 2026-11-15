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


namespace APLibrary
{

    /// This is a game component that implements IUpdateable.

    //Give it an interface so we can add it as a game service
    public interface IFrameTime { } ;

    //Override the Update, Count how long it all takes, bish bash bosh got your Updates Per Second

    //PLEASE NOTE THIS MEASURES THE UPDATES PER SECOND..NOT THE DRAWS PER SECOND (MAY BE SLIGHTLY HIGHER)
    public class FrameTime : Microsoft.Xna.Framework.GameComponent, IFrameTime
    {
        private float updateInterval = 1.0f;
        private float timeSinceLastUpdate = 0.0f;
        private float framecount = 0;
        private float fps = 0;

        private float elasped = 0.0f;

        //Allow the game to get the FPS value
        public float FPS
        {
            get { return fps; }
        }

        public float frameSeconds
        {
            get { return elasped; }
        }

        public FrameTime(Game game)
            : base(game)
        {
            //Contructor
            //Adding this game component to the game services
            game.Services.AddService(typeof(IFrameTime), this);
        }

        /// <summary>
        /// Allows the game component to update itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        public override void Update(GameTime gameTime)
        {
            elasped = (float)gameTime.ElapsedRealTime.TotalSeconds; //This is the time since the last update
            framecount++; //Add one to the frame count
            timeSinceLastUpdate += elasped;

            if (timeSinceLastUpdate > updateInterval) //We need to wait a second (or the update interval we choose)
            {
                fps = framecount / timeSinceLastUpdate;
                framecount = 0;
                timeSinceLastUpdate -= updateInterval; //Pretty call ensure we dont mis out that time we ran over the time interval!
                //Gives a more realistic FPS number

                //Let the Game run the normal update code
                base.Update(gameTime);
            }

            //Set this back to game time
            elasped = (float)gameTime.ElapsedGameTime.TotalSeconds;
        }
    }
}