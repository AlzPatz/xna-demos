using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CarPhysicsFarseer
{
    public class obj_CarHUD
    {
        public int i_CarIndex;
        public Vector2 v2_Position;

        int i_NumberFramesForShiftLight = 10;
        int i_FramesForShiftLight = 0;
        bool b_ShiftLightUp = false;

        public void Draw(SpriteBatch spriteBatch)
        {
            //Assume spritebatch is already open
            spriteBatch.Draw(Config.CarHudTexture, v2_Position, Color.White);

            //Draw the Controls

            float f_percentage;
            Texture2D texture_to_use;

            //Car #
            spriteBatch.DrawString(Config.CarHudFont, (i_CarIndex + 1).ToString(), v2_Position + new Vector2(65, 17), new Color(0.7f, 0.7f, 0.7f, 0.7f));


            //RPM
            //#
            if( Config.Cars[i_CarIndex].f_ENGINE_RPM /  Config.Cars[i_CarIndex].f_ENGINE_RPM_MAX > 0.9f)
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[i_CarIndex].f_ENGINE_RPM.ToString("0"), v2_Position + new Vector2(23, 54), new Color(0.7f, 0, 0, 0.7f));
            else
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[i_CarIndex].f_ENGINE_RPM.ToString("0"), v2_Position + new Vector2(23, 54), new Color(0.7f, 0.7f, 0.7f, 0.7f));

            //bar
            f_percentage = Config.Cars[i_CarIndex].f_ENGINE_RPM / Config.Cars[i_CarIndex].f_ENGINE_RPM_MAX;
            if (f_percentage > 1.0f) f_percentage = 1.0f;
            if (f_percentage < 0.5f)
                texture_to_use = Config.text_Hud_Yellow;
            else if (f_percentage < 0.9f)
                texture_to_use = Config.text_Hud_Orange;
            else
                texture_to_use = Config.text_Hud_Red;
            spriteBatch.Draw(texture_to_use, new Rectangle((int)(v2_Position.X  + 30), (int)(v2_Position.Y + 74 + 30 - (f_percentage * 30.0f)), 20, (int)(f_percentage * 30.0f) + 1), Color.White);


            //GEAR
            //#
            spriteBatch.DrawString(Config.CarHudFont, (Config.Cars[i_CarIndex].i_TRANS_Gear + 1).ToString(), v2_Position + new Vector2(92, 54), new Color(0.7f, 0.7f, 0.7f, 0.7f));

            //Shift Light
            if (Config.states_input[i_CarIndex].b_JustChangedUp)
            {
                i_FramesForShiftLight = i_NumberFramesForShiftLight;
                b_ShiftLightUp = true;
            }

            if (Config.states_input[i_CarIndex].b_JustChangedDown)
            {
                i_FramesForShiftLight = i_NumberFramesForShiftLight;
                b_ShiftLightUp = false;
            }

            if (i_FramesForShiftLight > 0)
            {
                i_FramesForShiftLight--;
                if (b_ShiftLightUp)
                {
                    texture_to_use = Config.text_Shift_Up;
                }
                else
                {
                    texture_to_use = Config.text_Shift_Down;
                }

                spriteBatch.Draw(texture_to_use, new Vector2(v2_Position.X + 83, v2_Position.Y +77), Color.White);
            }




            //SPEED
            //#
            spriteBatch.DrawString(Config.CarHudFont, Config.Cars[i_CarIndex].f_SPEED_MPH.ToString("0") + " MPH", v2_Position + new Vector2(132, 54), new Color(0.7f, 0.7f, 0.7f, 0.7f));

            //bar
            f_percentage = Config.Cars[i_CarIndex].f_SPEED_MPH / (1.0f * Config.Cars[i_CarIndex].i_SPEED_HUD_MaxMPH);
            spriteBatch.Draw(Config.text_Hud_Purple, new Rectangle((int)(v2_Position.X + 150), (int)(v2_Position.Y + 74 + 30 - (f_percentage * 30.0f)), 20, (int)(f_percentage * 30.0f) + 1), Color.White);

            //STEER
            //bar
            f_percentage = Config.Cars[i_CarIndex].f_STEER;
            if(f_percentage >= 0.0f)
            spriteBatch.Draw(Config.text_Hud_LightBlue, new Rectangle((int)(v2_Position.X + 57), (int)(v2_Position.Y + 144), (int)(f_percentage * 25.0f), 30), Color.White);
            else
                spriteBatch.Draw(Config.text_Hud_LightBlue, new Rectangle((int)(v2_Position.X + 57) - (int)(-f_percentage * 25.0f), (int)(v2_Position.Y + 144), (int)(-f_percentage * 25.0f), 30), Color.White);

            //CLUTCH
            f_percentage = Config.Cars[i_CarIndex].f_CLUTCH;
            spriteBatch.Draw(Config.text_Hud_Orange, new Rectangle((int)(v2_Position.X + 92), (int)(v2_Position.Y + 144 + 30) - (int)(f_percentage * 30.0f), 20, (int)(f_percentage * 30.0f)), Color.White);

            //BRAKE
            f_percentage = Config.Cars[i_CarIndex].f_BRAKE;
            spriteBatch.Draw(Config.text_Hud_Red, new Rectangle((int)(v2_Position.X + 125), (int)(v2_Position.Y + 144 + 30) - (int)(f_percentage * 30.0f), 20, (int)(f_percentage * 30.0f)), Color.White);

            //THROTTLE
            f_percentage = Config.Cars[i_CarIndex].f_THROTTLE;
            spriteBatch.Draw(Config.text_Hud_Green, new Rectangle((int)(v2_Position.X + 158), (int)(v2_Position.Y + 144 + 30) - (int)(f_percentage * 30.0f), 20, (int)(f_percentage * 30.0f)), Color.White);

        }
    }
}
