using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using System.Diagnostics;

namespace GoodOleGolf
{
    public static class GlobalVariables
    {

        public enum ProgramState { SplashScreen, Menu, Game, EndGame }
        public enum GameState { ViewingLevel, NormalSwing, PuttingSwing, BallInMotion, WaterHazard, LevelComplete }

        public enum SwingState { Setup, InSwing, Launched }
        public enum NormalControlType { PressHoldFlick }
        public enum PuttingControlType { SwipeBy } 

        public static float DistanceScaler = 40.0f; //One pixel is 1/25th of a metre

        public static Color BLACK = new Color(0, 0, 0);
        public static Color WATERBLUE = new Color(0, 0, 255);
        public static Color SANDYELLOW = new Color(255, 255, 0);
        public static Color HOLEGREEN = new Color(0, 255, 0);
        public static Color GREENGREEN = new Color(14, 71, 31);
        public static Color CLEARSPACE = new Color(0, 0, 64);
        public static Color WHITEOBJECT = new Color(255, 255, 255);

        public static float Gravity = 9.81f;
        public static float MaxWind = 1.0f;

        public static float CoefficientOfTangentialFriction = 0.4f;
        public static float VerticalDamping = 0.6f;

        public static float hit_power_scaler = 25.0f;

        public static float minimum_distance_travel = 1.0f;

        //Environment Variables
        public static Vector2 WindAcceleration = Vector2.Zero;
    }
}
