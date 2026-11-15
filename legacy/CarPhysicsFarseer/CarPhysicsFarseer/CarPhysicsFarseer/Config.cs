using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using FarseerPhysics.Dynamics;
using Microsoft.Xna.Framework.Graphics;

namespace CarPhysicsFarseer
{
    public static class Config
    {
        public static float f_CAR_Restitution = 0.7f;
        public static float f_CAR_Friction = 0.4f;

        public static float f_WALL_Restitution = 0.7f;
        public static float f_WALL_Friction = 0.5f;

        public static float f_GEARS_LowerRPMChangeLimit = 14000.0f;
        public static float f_ReverseForce = 400.0f;

        public static float f_SAND_impulse = 8.0f;
        public static float f_GRASS_Slippery = 0.4f;
        public static float f_SAND_Slippery = 0.6f;

        public static World world;
        public static Car[] Cars;
        public static int i_num_players = 1;
        //public static int i_resolution_x = 1280;
        //public static int i_resolution_y = 720;
        public static int i_resolution_x = 1600;
        public static int i_resolution_y = 900;
        public static float f_half_screen_width;
        public static float f_half_screen_height;
        public static float f_car_texture_scale = 0.22f;
        public static float f_car_collision_size_factor = 0.95f;
        public static float f_car_starting_rotation = -MathHelper.PiOver2;

        public static int i_car_width;
        public static int i_car_height;

        public static float f_initial_zoom = 1.2f;

        public static float f_pixelwidth;
        public static float f_OOpixelwidth;
        public static float f_zoom;
        public static float f_OOzoom;

        public static int i_track_width;
        public static int i_track_height;

        public static Texture2D CarHudTexture;
        public static SpriteFont CarHudFont;
        public static float f_car_hud_opacity = 0.7f;

        public static Color col_Hud_Red = new Color((int)(f_car_hud_opacity * 255), (int)(f_car_hud_opacity * 0), (int)(f_car_hud_opacity * 0));
        public static Color col_Hud_Orange = new Color((int)(f_car_hud_opacity * 255), (int)(f_car_hud_opacity * 127), (int)(f_car_hud_opacity * 39));
        public static Color col_Hud_Yellow = new Color((int)(f_car_hud_opacity * 255), (int)(f_car_hud_opacity * 255), (int)(f_car_hud_opacity * 0));
        public static Color col_Hud_Greeb = new Color((int)(f_car_hud_opacity * 0), (int)(f_car_hud_opacity * 255), (int)(f_car_hud_opacity * 0));
        public static Color col_Hud_Purple = new Color((int)(f_car_hud_opacity * 32), (int)(f_car_hud_opacity * 0), (int)(f_car_hud_opacity * 250));
        public static Color col_Hud_LightBlue = new Color((int)(f_car_hud_opacity * 5), (int)(f_car_hud_opacity * 170), (int)(f_car_hud_opacity * 0));

        public static Texture2D text_Hud_Red;
        public static Texture2D text_Hud_Orange;
        public static Texture2D text_Hud_Yellow;
        public static Texture2D text_Hud_Green;
        public static Texture2D text_Hud_Purple;
        public static Texture2D text_Hud_LightBlue;

        public static Texture2D text_Wheel_WhiteDot;

        public static Texture2D text_Shift_Up;
        public static Texture2D text_Shift_Down;

        public static obj_CarInput[] states_input;

        public static obj_TrackMask TrackMask;

        public static Vector2 v2_offset_wheel_fr_texture_pixels;
        public static Vector2 v2_offset_wheel_fl_texture_pixels;
        public static Vector2 v2_offset_wheel_rr_texture_pixels;
        public static Vector2 v2_offset_wheel_rl_texture_pixels;

        public static Vector2 v2_offset_wheel_fr_level_pixels;
        public static Vector2 v2_offset_wheel_fl_level_pixels;
        public static Vector2 v2_offset_wheel_rr_level_pixels;
        public static Vector2 v2_offset_wheel_rl_level_pixels;

        public static obj_CarDiagnostics_HUD[] CarDiagnosticHuds;
    }
}
