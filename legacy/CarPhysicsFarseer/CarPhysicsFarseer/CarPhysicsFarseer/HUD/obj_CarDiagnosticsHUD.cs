using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;

namespace CarPhysicsFarseer
{
    public class obj_CarDiagnostics_HUD
    {
        public List<string[]> Messages;

        public Vector2 v2_Position;

        public Vector2 v2_Dimensions = new Vector2(300,200);

        Vector2 v2_TextOrigin_Left = new Vector2(20, 20);
        Vector2 v2_TextOrigin_Right = new Vector2(150, 20);
        Vector2 v2_TextLineSpace = new Vector2(0, 10);

        Vector2 v2_CurrentPosition_Left;
        Vector2 v2_CurrentPosition_Right;

        public obj_CarDiagnostics_HUD()
        {
            Messages = new List<string[]>();
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            /*
            v2_CurrentPosition_Left = v2_TextOrigin_Left;
            v2_CurrentPosition_Right = v2_TextOrigin_Right;
            int i_count = Messages.Count;
            for (int m = 0; m < i_count; m++)
            {
                spriteBatch.DrawString(Config.CarHudFont, Messages[m][0], v2_Position + v2_CurrentPosition_Left, Color.White);
                spriteBatch.DrawString(Config.CarHudFont, Messages[m][1], v2_Position + v2_CurrentPosition_Right, Color.White);

                v2_CurrentPosition_Left += v2_TextLineSpace;
                v2_CurrentPosition_Right += v2_TextLineSpace;
            }
             */ 
            Messages.Clear();
        }
    }
}
