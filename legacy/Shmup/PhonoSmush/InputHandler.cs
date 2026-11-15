//Copyright (C) REMOVED, 2010. All rights reserved.
//TO DO:
//Write Code for interpreting stick left direction position into 8 way direction so can be stored
//Write User Bullet Points

using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ape2D
{
    public class InputHandler//Inherits from base component, so we can make use of the auto update calls etc
    {
        //This class is the inputhandler objects
        //The update is called once a frame to update the state of the input
        //and to save the last state so that it can be checked for 'new' button presses (stops multiple repeats)
        //Its methods can then be called to check for certain inputs

        //Directions saved in the last X property are in integer form in an integer array of the following structure
        //GAMEPADID : DIRECTION NUMBER : THEN 2D ( DIRECTIONASINTEGER, GAMETIMEPRESSED )
        /*
         *        //Saving Left Stick Directional controls
                    int[, ,] leftStickDirections;
                    int[, ,] dPadDirections;
         * 
                    //Save the 8 way directions as integers and neutral
                    public const int u = 1;
                    public const int ur = 2;
                    public const int r = 3;
                    public const int dr = 4;
                    public const int d = 5;
                    public const int dl = 6;
                    public const int l = 7;
                    public const int ul = 8;
                    public const int n = 0; //neutral is 0
         * i.e the 3rd gamepad, 4th latest direction, gametimeinms it occured is dPadDirections[2, 3, 1] (n-1, 0 based arrays remember)
         * 
         * */

        int numberofgamepads = 4; //I believe it can only hold 4 anyway
        int numberofdirectionstosave = 60; //Number of frames of direction inputs to save, used when interpretting button

        GamePadState[] lastGamePadState;
        GamePadState[] currentGamePadState;

        KeyboardState lastKeyBoardState;
        KeyboardState currentKeyBoardState;

        MouseState lastMouseState;
        MouseState currentMouseState;

        //Saving Left Stick Directional controls
        int[, ,] leftStickDirections;
        int[, ,] dPadDirections;

        //Save the 8 way directions as integers and neutral
        public const int u = 1;
        public const int ur = 2;
        public const int r = 3;
        public const int dr = 4;
        public const int d = 5;
        public const int dl = 6;
        public const int l = 7;
        public const int ul = 8;
        public const int n = 0; //neutral is 0

        static Dictionary<Keys, float> keyBoardButtonTimes = new Dictionary<Keys, float>();
        static Dictionary<Buttons, float> gamePad1ButtonTimes = new Dictionary<Buttons, float>();
        static Dictionary<Buttons, float> gamePad2ButtonTimes = new Dictionary<Buttons, float>();
        static Dictionary<Buttons, float> gamePad3ButtonTimes = new Dictionary<Buttons, float>();
        static Dictionary<Buttons, float> gamePad4ButtonTimes = new Dictionary<Buttons, float>();
        //Cant make an array of dictionaries of type <Buttons, Float>, so was going to use array of generic objects, but had a little trouble
        //and so went cut and paste. No slower, just copies of similar code needed
        
        //to hold the trigger times..
        static float[,] triggerTimes = new float[4, 2]; //Hold the left and right trigger times [0 = left in ms, 1 = right in ms]

        static List<Keys> keystoremove = new List<Keys>();
        static List<Buttons> buttonstoremove = new List<Buttons>();

        float frametime; //stores total ms since last frame
        int gametime; //stores total ms since start of game

        bool keepmouserestricted = false;
        //Constructor
        public InputHandler()
        {           
            //Gamepads
            //Set our trigger timers to zero
            for (int i = 0; i < numberofgamepads; i++)
            {
                triggerTimes[i, 0] = 0.0f;
                triggerTimes[i, 1] = 0.0f;
            }

            //Initialise the states..there are 4 controllers allowed for
            lastGamePadState = new GamePadState[numberofgamepads];
            currentGamePadState = new GamePadState[numberofgamepads];

            //Set last the state as the current one
            if (numberofgamepads > 0) lastGamePadState[0] = GamePad.GetState(PlayerIndex.One);
            if (numberofgamepads > 1) lastGamePadState[1] = GamePad.GetState(PlayerIndex.Two);
            if (numberofgamepads > 2) lastGamePadState[2] = GamePad.GetState(PlayerIndex.Three);
            if (numberofgamepads > 3) lastGamePadState[3] = GamePad.GetState(PlayerIndex.Four);

            //copy the current state to be the same as the oldstaet
            for (int i = 0; i < numberofgamepads; i++) currentGamePadState[i] = lastGamePadState[i];

            //Set up direction storage
            //Array will be Pad, DirectionofFrame, Direction in 0 then GameTime in millisecs in 1
            leftStickDirections = new int[numberofgamepads, numberofdirectionstosave, 2];
            dPadDirections = new int[numberofgamepads, numberofdirectionstosave, 2];
            
            //Set all the directions to neutral first
            for (int i = 0; i < numberofgamepads; i++)
            {
                for (int j = 0; j < numberofdirectionstosave; j++)
                {
                    //Set the left thumb stick
                    leftStickDirections[i, j, 0] = N;
                    leftStickDirections[i, j, 1] = 0; //Set at zero time
                    //Set the DPad
                    dPadDirections[i, j, 0] = N;
                    dPadDirections[i, j, 0] = 0; //Set at zero time
                }
            }

            //Keyboard
            lastKeyBoardState = Keyboard.GetState();
            currentKeyBoardState = lastKeyBoardState;

            //Mouse
            lastMouseState = Mouse.GetState();
            currentMouseState = lastMouseState;

        }

        public void Update(ref GameTime gTime)
        {
            //Store frame time. doing this in like 5 places at the mo (normally beginning of component updates...should tidy so only call once)
            frametime = (float)gTime.ElapsedRealTime.TotalMilliseconds;
            if (frametime > 50.0f) frametime = 0.0f;
            //Store gametime
            gametime = gTime.TotalGameTime.Milliseconds;

          //Gamepads

            for (int i = 0; i < numberofgamepads; i++)
            {
                //Store Last State
                lastGamePadState[i] = currentGamePadState[i];

                //Move all the direction saves down by one
                for (int j = numberofdirectionstosave -2; j >= 0; j--)
                {
                    leftStickDirections[i, j + 1, 0] = leftStickDirections[i, j, 0];
                    leftStickDirections[i, j + 1, 1] = leftStickDirections[i, j, 1];
                    dPadDirections[i, j + 1, 0] = dPadDirections[i, j, 0];
                    dPadDirections[i, j + 1, 1] = dPadDirections[i, j, 1];
                }

                //Store latest directions in the first slot of array
                leftStickDirections[i, 0, 0] = GetLeftStickDirection(ref currentGamePadState[i]);
                leftStickDirections[i, 0, 1] = gametime;
                dPadDirections[i, 0, 0] = GetDPadDirection(ref currentGamePadState[i]);
                dPadDirections[i, 0, 1] = gametime;

                switch (i)
                {
                    case 0: { currentGamePadState[i] = GamePad.GetState(PlayerIndex.One); break; }
                    case 1: { currentGamePadState[i] = GamePad.GetState(PlayerIndex.Two); break; }
                    case 2: { currentGamePadState[i] = GamePad.GetState(PlayerIndex.Three); break; }
                    case 3: { currentGamePadState[i] = GamePad.GetState(PlayerIndex.Four); break; }
                }
            }

            //Keyboard
            lastKeyBoardState = currentKeyBoardState;
            currentKeyBoardState = Keyboard.GetState();

            //Mouse
            lastMouseState = currentMouseState;
            currentMouseState = Mouse.GetState();
            if (keepmouserestricted) Mouse.SetPosition(100, 100);
            //System.Diagnostics.Debug.WriteLine("--------------------------------------");
            //for (int i = 0; i < 60; i++) System.Diagnostics.Debug.Write(dPadDirections[0, i, 0].ToString());

            //Modiy our dictionaries of key and button press times
            CalculateKeyAndButtonPressTimes(ref frametime);

        }

        private void CalculateKeyAndButtonPressTimes(ref float frametime)
        {
            //Calculate for the keyboard
            foreach (Keys k in Keyboard.GetState().GetPressedKeys())
            {
                if (keyBoardButtonTimes.ContainsKey(k))
                {
                    keyBoardButtonTimes[k] += frametime;
                }
                else
                {
                    keyBoardButtonTimes.Add(k, 0.0f);
                }

                //System.Diagnostics.Debug.WriteLine(keyBoardButtonTimes[k].ToString());
            }
            //Run through the dictionary, check those keys registered and press and make sure they are not released
            foreach (KeyValuePair<Keys, float> entry in keyBoardButtonTimes)
            {
                //If released add to list of those keys to remove (cant modify dictionary list in foreach loop)
                if (!currentKeyBoardState.IsKeyDown(entry.Key)) keystoremove.Add(entry.Key);
            }
            //Remove em from the dictionary and clear the list
            foreach (Keys k in keystoremove)
            {
                keyBoardButtonTimes.Remove(k);
            }
            keystoremove.Clear();
            
            //Calculate for the gamePad (cant seem to just cycle through buttons in for each loop...maybe you can, but would be no faster than...)
            for (int i = 0; i < numberofgamepads; i++)
            {
                //Gamepad triggers
                if (currentGamePadState[i].Triggers.Left > 0.0f)
                {
                    triggerTimes[i, 0] += frametime;
                }
                else triggerTimes[i, 0] = 0.0f;

                if (currentGamePadState[i].Triggers.Right > 0.0f)
                {
                    triggerTimes[i, 1] += frametime;
                }
                else triggerTimes[i, 1] = 0.0f;

                if (currentGamePadState[i].IsButtonDown(Buttons.A))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.A)) gamePad1ButtonTimes[Buttons.A] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.A, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.A)) gamePad2ButtonTimes[Buttons.A] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.A, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.A)) gamePad3ButtonTimes[Buttons.A] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.A, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.A)) gamePad4ButtonTimes[Buttons.A] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.A, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.B))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.B)) gamePad1ButtonTimes[Buttons.B] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.B, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.B)) gamePad2ButtonTimes[Buttons.B] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.B, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.B)) gamePad3ButtonTimes[Buttons.B] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.B, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.B)) gamePad4ButtonTimes[Buttons.B] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.B, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.Back))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.Back)) gamePad1ButtonTimes[Buttons.Back] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.Back, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.Back)) gamePad2ButtonTimes[Buttons.Back] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.Back, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.Back)) gamePad3ButtonTimes[Buttons.Back] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.Back, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.Back)) gamePad4ButtonTimes[Buttons.Back] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.Back, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.BigButton))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.BigButton)) gamePad1ButtonTimes[Buttons.BigButton] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.BigButton, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.BigButton)) gamePad2ButtonTimes[Buttons.BigButton] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.BigButton, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.BigButton)) gamePad3ButtonTimes[Buttons.BigButton] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.BigButton, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.BigButton)) gamePad4ButtonTimes[Buttons.BigButton] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.BigButton, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.LeftShoulder))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.LeftShoulder)) gamePad1ButtonTimes[Buttons.LeftShoulder] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.LeftShoulder, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.LeftShoulder)) gamePad2ButtonTimes[Buttons.LeftShoulder] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.LeftShoulder, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.LeftShoulder)) gamePad3ButtonTimes[Buttons.LeftShoulder] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.LeftShoulder, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.LeftShoulder)) gamePad4ButtonTimes[Buttons.LeftShoulder] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.LeftShoulder, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.RightShoulder))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.RightShoulder)) gamePad1ButtonTimes[Buttons.RightShoulder] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.RightShoulder, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.RightShoulder)) gamePad2ButtonTimes[Buttons.RightShoulder] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.RightShoulder, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.RightShoulder)) gamePad3ButtonTimes[Buttons.RightShoulder] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.RightShoulder, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.RightShoulder)) gamePad4ButtonTimes[Buttons.RightShoulder] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.RightShoulder, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.RightStick))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.RightStick)) gamePad1ButtonTimes[Buttons.RightStick] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.RightStick, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.RightStick)) gamePad2ButtonTimes[Buttons.RightStick] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.RightStick, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.RightStick)) gamePad3ButtonTimes[Buttons.RightStick] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.RightStick, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.RightStick)) gamePad4ButtonTimes[Buttons.RightStick] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.RightStick, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.Start))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.Start)) gamePad1ButtonTimes[Buttons.Start] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.Start, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.Start)) gamePad2ButtonTimes[Buttons.Start] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.Start, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.Start)) gamePad3ButtonTimes[Buttons.Start] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.Start, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.Start)) gamePad4ButtonTimes[Buttons.Start] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.Start, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.X))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.X)) gamePad1ButtonTimes[Buttons.X] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.X, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.X)) gamePad2ButtonTimes[Buttons.X] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.X, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.X)) gamePad3ButtonTimes[Buttons.X] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.X, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.X)) gamePad4ButtonTimes[Buttons.X] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.X, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.Y))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.Y)) gamePad1ButtonTimes[Buttons.Y] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.Y, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.Y)) gamePad2ButtonTimes[Buttons.Y] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.Y, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.Y)) gamePad3ButtonTimes[Buttons.Y] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.Y, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.Y)) gamePad4ButtonTimes[Buttons.Y] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.Y, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.DPadLeft))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.DPadLeft)) gamePad1ButtonTimes[Buttons.DPadLeft] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.DPadLeft, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.DPadLeft)) gamePad2ButtonTimes[Buttons.DPadLeft] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.DPadLeft, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.DPadLeft)) gamePad3ButtonTimes[Buttons.DPadLeft] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.DPadLeft, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.DPadLeft)) gamePad4ButtonTimes[Buttons.DPadLeft] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.DPadLeft, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.DPadRight))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.DPadRight)) gamePad1ButtonTimes[Buttons.DPadRight] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.DPadRight, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.DPadRight)) gamePad2ButtonTimes[Buttons.DPadRight] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.DPadRight, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.DPadRight)) gamePad3ButtonTimes[Buttons.DPadRight] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.DPadRight, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.DPadRight)) gamePad4ButtonTimes[Buttons.DPadRight] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.DPadRight, 0.0f);
                            break;
                    }
                }
                if (currentGamePadState[i].IsButtonDown(Buttons.DPadUp))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad1ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad2ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad3ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad4ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                    }
                }
                         if (currentGamePadState[i].IsButtonDown(Buttons.DPadUp))
                {
                    switch (i)
                    {
                        case 0:
                            if (gamePad1ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad1ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad1ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 1:
                            if (gamePad2ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad2ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad2ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 2:
                            if (gamePad3ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad3ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad3ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                        case 3:
                            if (gamePad4ButtonTimes.ContainsKey(Buttons.DPadUp)) gamePad4ButtonTimes[Buttons.DPadUp] += frametime;
                            else gamePad4ButtonTimes.Add(Buttons.DPadUp, 0.0f);
                            break;
                    }
                }
            }

            //Run through the dictionary, check those buttons registered and press and make sure they are not released
            for (int i = 0; i < numberofgamepads; i++)
            {
                switch (i)
                {
                    case 0:
                        //Run through the dictionary, check those keys/buttons registered and press and make sure they are not released
                        foreach (KeyValuePair<Buttons, float> entry in gamePad1ButtonTimes)
                        {
                            if (!currentGamePadState[i].IsButtonDown(entry.Key)) buttonstoremove.Add(entry.Key);
                        }
                        break;
                    case 1:
                        //Run through the dictionary, check those keys/buttons registered and press and make sure they are not released
                        foreach (KeyValuePair<Buttons, float> entry in gamePad2ButtonTimes)
                        {
                            if (!currentGamePadState[i].IsButtonDown(entry.Key)) buttonstoremove.Add(entry.Key);
                        }
                        break;
                    case 2:
                        //Run through the dictionary, check those keys/buttons registered and press and make sure they are not released
                        foreach (KeyValuePair<Buttons, float> entry in gamePad3ButtonTimes)
                        {
                            if (!currentGamePadState[i].IsButtonDown(entry.Key)) buttonstoremove.Add(entry.Key);
                        }
                        break;
                    case 3:
                        //Run through the dictionary, check those keys/buttons registered and press and make sure they are not released
                        foreach (KeyValuePair<Buttons, float> entry in gamePad4ButtonTimes)
                        {
                            if (!currentGamePadState[i].IsButtonDown(entry.Key)) buttonstoremove.Add(entry.Key);
                        }
                        break;
                }

                switch (i)
                {
                    case 0:
                        foreach (Buttons b in buttonstoremove)
                        {
                            gamePad1ButtonTimes.Remove(b);
                        }
                        break;
                    case 1:
                        foreach (Buttons b in buttonstoremove)
                        {
                            gamePad2ButtonTimes.Remove(b);
                        }
                        break;
                    case 2:
                        foreach (Buttons b in buttonstoremove)
                        {
                            gamePad3ButtonTimes.Remove(b);
                        }
                        break;
                    case 3:
                        foreach (Buttons b in buttonstoremove)
                        {
                            gamePad4ButtonTimes.Remove(b);
                        }
                        break;

                }
                //Clear list
                buttonstoremove.Clear();

            }

        }

        //Calculating GamePad directions
        private int GetLeftStickDirection(ref GamePadState padstate)
        {
            //NEED TO ADD CODE IN HERE FOR THE LEFT STICK
            return n;
        }
        private int GetDPadDirection(ref GamePadState padstate)
        {
            if (padstate.DPad.Up == ButtonState.Pressed)
            {
                if (padstate.DPad.Left == ButtonState.Pressed) return ul;
                else if (padstate.DPad.Right == ButtonState.Pressed) return ur;
                else return u;
            }
            else if (padstate.DPad.Down == ButtonState.Pressed)
            {
                if (padstate.DPad.Left == ButtonState.Pressed) return dl;
                else if (padstate.DPad.Right == ButtonState.Pressed) return dr;
                else return d;
            }
            else
            {
                if (padstate.DPad.Left == ButtonState.Pressed) return l;
                else if (padstate.DPad.Right == ButtonState.Pressed) return r;
                else return n;
            }
        }

        //Properties - basically shows the constants used as the Directions
        public int U { get { return u; } }
        public int UR { get { return ur; } }
        public int R { get { return r; } }
        public int DR { get { return dr; } }
        public int D { get { return d; } }
        public int DL { get { return dl; } }
        public int L { get { return l; } }
        public int UL { get { return ul; } }
        public int N { get { return n; } }  //neutral is 0

        //Input Query Methods

        //gamepad
        public bool IsGamePadButtonPressed(int padnum, Buttons button)
        {
            //Send button and index of game pad (p 1 to 4 are index 0 to 3)
            //returns true if that button has just been pressed
            if (currentGamePadState[padnum].IsButtonDown(button) && lastGamePadState[padnum].IsButtonUp(button)) return true;
            return false;
        }
        public bool IsGamePadButtonReleased(int padnum, Buttons button)
        {
            //Send button and index of game pad (p 1 to 4 are index 0 to 3)
            //returns true if that button has just been pressed
            if (currentGamePadState[padnum].IsButtonUp(button) && lastGamePadState[padnum].IsButtonDown(button)) return true;
            return false;
        }
        public bool IsGamePadButtonHeldDown(int padnum, Buttons button)
        {
            //Send button and index of game pad (p 1 to 4 are index 0 to 3)
            //returns true if that button is down and was at last check
            //This returns true the frame after the first button press
            if (currentGamePadState[padnum].IsButtonDown(button) && lastGamePadState[padnum].IsButtonDown(button)) return true;
            return false;
        }

        //Returns number of milliseconds a button has been held down, overloaded to work with sticks
        //RETURNS -1.0f if not held down
        public float ReturnGamePadButtonsMsHeldDown(int padnum, Buttons button)
        {
            switch (padnum)
            {
                case 0:
                    if (gamePad1ButtonTimes.ContainsKey(button)) return gamePad1ButtonTimes[button];
                    else return -1.0f;
                case 1:
                    if (gamePad2ButtonTimes.ContainsKey(button)) return gamePad2ButtonTimes[button];
                    else return -1.0f;
                case 2:
                    if (gamePad3ButtonTimes.ContainsKey(button)) return gamePad3ButtonTimes[button];
                    else return -1.0f;
                case 3:
                    if (gamePad4ButtonTimes.ContainsKey(button)) return gamePad4ButtonTimes[button];
                    else return -1.0f;
            }


            return 0.0f;
        }
        //Same, but overloaded to control triggers
        //RETURNS -1.0f if not held down (or is first frame (time = 0.0f))
        public float ReturnGamePadButtonsMsHeldDown(int padnum, int i)//i = 0 for left stick, 1 for right stick
        {
            //System.Diagnostics.Debug.WriteLine(triggerTimes[1, 1].ToString());
            if (triggerTimes[padnum, i] > 0.0f) return triggerTimes[padnum, i];
            else return -1.0f;
        }

        //Returns number of milliseconds a key has been held down
        //RETURNS -1.0f if not held down 
        public float ReturnKeyMsHeldDown(int padnum, Keys key)
        {
            if (keyBoardButtonTimes.ContainsKey(key)) return keyBoardButtonTimes[key];
            else return -1.0f;
        }

        //Return Thumbstick values
        public float GetGamePadLeftStickX(int padnum) { return currentGamePadState[padnum].ThumbSticks.Left.X; }
        public float GetGamePadRightStickX(int padnum) { return currentGamePadState[padnum].ThumbSticks.Right.X; }
        public float GetGamePadLeftStickY(int padnum) { return currentGamePadState[padnum].ThumbSticks.Left.Y; }
        public float GetGamePadRightStickY(int padnum) { return currentGamePadState[padnum].ThumbSticks.Right.Y; }
        //Trigger values
        public float GetGamePadLeftTrigger(int padnum) { return currentGamePadState[padnum].Triggers.Left; }
        public float GetGamePadRightTrigger(int padnum) { return currentGamePadState[padnum].Triggers.Right; }

        //Set Rumble
        public void SetGamePadRumble(int padnum, float rumblelow, float rumblehigh)
        {
            //as long as the rumbles being passed are within 0.0f to 1.0f..and padnum is within 0 and numpads-1 (0 based array)
            if (rumblelow >= 0.0f && rumblelow <= 1.0f && rumblehigh >= 0.0f && rumblehigh <= 1.0f && padnum >= 0 && padnum < numberofgamepads)
            {
                switch (padnum)
                {
                    case 0: { GamePad.SetVibration(PlayerIndex.One, rumblelow, rumblehigh); break; }
                    case 1: { GamePad.SetVibration(PlayerIndex.Two, rumblelow, rumblehigh); break; }
                    case 2: { GamePad.SetVibration(PlayerIndex.Three, rumblelow, rumblehigh); break; }
                    case 3: { GamePad.SetVibration(PlayerIndex.Four, rumblelow, rumblehigh); break; }
                }
            }
        }

        //keyboard
        //Input Query Methods
        public bool IsKeyBoardKeyPressed(Keys key)
        {
            if (currentKeyBoardState.IsKeyDown(key) && lastKeyBoardState.IsKeyUp(key))
            {
                return true;
            }

            else return false;
        }
        public bool IsKeyBoardKeyReleased(Keys key)
        {
            if (currentKeyBoardState.IsKeyUp(key) && lastKeyBoardState.IsKeyDown(key))
            {
                return true;
            }
            else return false;
        }
        public bool IsKeyBoardKeyHeldDown(Keys key)
        {
            //This returns true the frame after the first key press
            if (currentKeyBoardState.IsKeyDown(key) && lastKeyBoardState.IsKeyDown(key))
            {
                return true;
            }

            else return false;
        }

        //Mouse
        public bool IsLeftMouseButtonPressed()
        { if (currentMouseState.LeftButton == ButtonState.Pressed && lastMouseState.LeftButton == ButtonState.Released) { return true; } else return false; }
        public bool IsRightMouseButtonPressed()
        { if (currentMouseState.RightButton == ButtonState.Pressed && lastMouseState.RightButton == ButtonState.Released) { return true; } else return false; }
        public bool IsMiddleMouseButtonPressed()
        { if (currentMouseState.MiddleButton == ButtonState.Pressed && lastMouseState.MiddleButton == ButtonState.Released) { return true; } else return false; }

        public bool IsLeftMouseButtonReleased()
        { if (currentMouseState.LeftButton == ButtonState.Released && lastMouseState.LeftButton == ButtonState.Pressed) { return true; } else return false; }
        public bool IsRightMouseButtonReleased()
        { if (currentMouseState.RightButton == ButtonState.Released && lastMouseState.RightButton == ButtonState.Pressed) { return true; } else return false; }
        public bool IsMiddleMouseButtonReleased()
        { if (currentMouseState.MiddleButton == ButtonState.Released && lastMouseState.MiddleButton == ButtonState.Pressed) { return true; } else return false; }

        //Is held Down activates frame after first button press
        public bool IsLeftMouseButtonHeldDown()
        { if (currentMouseState.LeftButton == ButtonState.Pressed && lastMouseState.LeftButton == ButtonState.Pressed) { return true; } else return false; }
        public bool IsRightMouseButtoHeldDown()
        { if (currentMouseState.RightButton == ButtonState.Pressed && lastMouseState.RightButton == ButtonState.Pressed) { return true; } else return false; }
        public bool IsMiddleMouseButtonHeldDown()
        { if (currentMouseState.MiddleButton == ButtonState.Pressed && lastMouseState.MiddleButton == ButtonState.Pressed) { return true; } else return false; }

        //Returns how far the scroll wheel has been scrolled
        public int HowFarHasScrollWheelScrolled() { return currentMouseState.ScrollWheelValue - lastMouseState.ScrollWheelValue; }
        //Return how far mouse has moved
        public int HowFarHasMouseMovedX() { return currentMouseState.X - 100; }//Arbitrarily keep mouse at 100, 100
        public int HowFarHasMouseMovedY() { return currentMouseState.Y - 100; }

        //Check if the current mouse pointer intersects with rectangle 
        public bool IsMousePointerOver(Rectangle rect) { return rect.Contains(new Point(currentMouseState.X, currentMouseState.Y)); }

        //Properties are used to get current mouse x and mouse y

        public int MouseX { get { return currentMouseState.X; } }
        public int MouseY { get { return currentMouseState.Y; } }

        //Return Array of last x button presses
        public int[, ,] LeftStickDirections { get { return leftStickDirections; } }
        public int[, ,] DPadDirections { get { return dPadDirections; } }
        public int LengthOfDirectionStorage { get { return numberofdirectionstosave; } }

        //Set this whether to reset the mouse position each frame or not
        public bool RestrictMouse { set { keepmouserestricted = value; } }

    }
}

