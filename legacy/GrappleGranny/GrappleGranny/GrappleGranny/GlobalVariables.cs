using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using System.Diagnostics;

namespace GrappleGranny
{
    public static class GlobalVariables
    {
        public enum ProgramState { SplashScreen, Menu, Game, EndGame }
        public enum GameState { Launch, Playing, LevelComplete, Dead }

        public enum GrannyState { Freefall, Grapple, Glide, Parachute }

        public static float DistanceScaler = 25.0f; //One pixel is 1/25th of a metre

        public static Color BLUE = new Color(0, 0, 255);
        public static Color RED = new Color(255, 0, 0);
        public static Color YELLOW = new Color(255, 255, 0);
        public static Color GREEN = new Color(0, 255, 0);
        public static Color GREY = new Color(128, 128, 128);
        public static Color CLEARSPACE = new Color(51, 204, 255);

        public static float Gravity = 9.81f;

        public static float CoefficientOfTangentialFriction = 0.1f;
    }
}
