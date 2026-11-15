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
using FarseerPhysics.Dynamics;
using FarseerPhysics.Common;
using FarseerPhysics.Factories;
using System.Xml.Linq;

namespace CarPhysicsFarseer
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class Game1 : Microsoft.Xna.Framework.Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;

        Texture2D textureTrack;
        Texture2D textureTrackMask;
        Texture2D textureCar;
        Texture2D textureWheelRear;
        Texture2D textureWheelFront;
        Texture2D textureCircle;

        Vector2 v2_rear_wheel_texture_origin;
        Vector2 v2_front_wheel_texture_origin;

        Vector2 v2_Camera_World_Focus = new Vector2(0, 0);

        GamePadState[] states_last;
        GamePadState[] states_current;

        obj_CarHUD[] CarHuds;

        SoundEffect SFX_Engine;
        SoundEffectInstance[] SFXi_Engines;

        bool b_draw_wheel_load_circles = true;
        bool b_draw_wheel_load_text = false;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            Config.f_zoom = Config.f_initial_zoom;
            Config.f_OOzoom = 1.0f / Config.f_zoom;

            graphics.IsFullScreen = true;
            graphics.PreferredBackBufferWidth = Config.i_resolution_x;
            graphics.PreferredBackBufferHeight = Config.i_resolution_y;
            graphics.ApplyChanges();
            Config.f_half_screen_width = 0.5f * Config.i_resolution_x;
            Config.f_half_screen_height = 0.5f * Config.i_resolution_y;

            states_last = new GamePadState[Config.i_num_players];
            states_current = new GamePadState[Config.i_num_players];
            Config.states_input = new obj_CarInput[Config.i_num_players];
            SFXi_Engines = new SoundEffectInstance[Config.i_num_players];
            for(int p = 0; p < Config.i_num_players; p++)
            {
                Config.states_input[p] = new obj_CarInput();
            }
            CarHuds = new obj_CarHUD[Config.i_num_players];
            Config.CarDiagnosticHuds = new obj_CarDiagnostics_HUD[Config.i_num_players];
            for (int p = 0; p < Config.i_num_players; p++)
            {
                CarHuds[p] = new obj_CarHUD();
                CarHuds[p].i_CarIndex = p;
                float f_HudWidth = 200.0f;
                float f_HudHeight = 200.0f;
                float f_boarder= 20.0f;

                Config.CarDiagnosticHuds[p] = new obj_CarDiagnostics_HUD();

                switch (p)
                {
                    case 0:
                        CarHuds[p].v2_Position = new Vector2(f_boarder, f_boarder);
                        Config.CarDiagnosticHuds[p].v2_Position = new Vector2(f_boarder + 200, f_boarder);
                        break;

                    case 1:
                        CarHuds[p].v2_Position = new Vector2(graphics.PreferredBackBufferWidth - f_boarder - f_HudWidth, f_boarder);
                        Config.CarDiagnosticHuds[p].v2_Position = new Vector2(graphics.PreferredBackBufferWidth - f_boarder - f_HudWidth - 200 - Config.CarDiagnosticHuds[p].v2_Dimensions.X, f_boarder);
                        break;
                    case 2:

                        CarHuds[p].v2_Position = new Vector2(f_boarder, graphics.PreferredBackBufferHeight - f_boarder - f_HudHeight);
                        Config.CarDiagnosticHuds[p].v2_Position = new Vector2(f_boarder + 200, graphics.PreferredBackBufferHeight - f_boarder - f_HudHeight);
                        break;
                    case 3:

                        CarHuds[p].v2_Position = new Vector2(graphics.PreferredBackBufferWidth - f_boarder - f_HudWidth, graphics.PreferredBackBufferHeight - f_boarder - f_HudHeight);
                        Config.CarDiagnosticHuds[p].v2_Position = new Vector2(graphics.PreferredBackBufferWidth - f_boarder - f_HudWidth - 200 - Config.CarDiagnosticHuds[p].v2_Dimensions.X, graphics.PreferredBackBufferHeight - f_boarder - f_HudHeight);
                        break;
                }
            }
        }

        protected override void Initialize()
        {
            //Config.world = new World(Vector2.UnitY * 9.81f);
            Config.world = new World(Vector2.Zero);

            base.Initialize();
        }

        protected override void LoadContent()
        {
            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            textureTrack = Content.Load<Texture2D>("track_texture_texture");
            textureTrackMask = Content.Load<Texture2D>("track_texture_flat");
            Config.i_track_width = textureTrack.Width;
            Config.i_track_height = textureTrack.Height;

            Config.CarHudTexture = Content.Load<Texture2D>("HUD_flat");

            textureCar = Content.Load<Texture2D>("F1_90x240");
            Config.i_car_height = (int)(textureCar.Width * Config.f_car_texture_scale);
            Config.i_car_width = (int)(textureCar.Height * Config.f_car_texture_scale);

            textureWheelRear = Content.Load<Texture2D>("BlackWheel");
            textureWheelFront = Content.Load<Texture2D>("FrontWheel");

            textureCircle = Content.Load<Texture2D>("circle");

            Config.v2_offset_wheel_rl_texture_pixels = new Vector2(33.5f, 9.5f) - new Vector2(0.5f * textureCar.Width, 0.5f * textureCar.Height);
            Config.v2_offset_wheel_rr_texture_pixels = new Vector2(33.5f, 80.5f) - new Vector2(0.5f * textureCar.Width, 0.5f * textureCar.Height);
            Config.v2_offset_wheel_fl_texture_pixels = new Vector2(186.5f, 9.5f) - new Vector2(0.5f * textureCar.Width, 0.5f * textureCar.Height);
            Config.v2_offset_wheel_fr_texture_pixels = new Vector2(186.5f, 80.5f) - new Vector2(0.5f * textureCar.Width, 0.5f * textureCar.Height);

            Config.v2_offset_wheel_fr_level_pixels = Config.v2_offset_wheel_fr_texture_pixels * Config.f_car_texture_scale;
            Config.v2_offset_wheel_fl_level_pixels = Config.v2_offset_wheel_fl_texture_pixels * Config.f_car_texture_scale;
            Config.v2_offset_wheel_rr_level_pixels = Config.v2_offset_wheel_rr_texture_pixels * Config.f_car_texture_scale;
            Config.v2_offset_wheel_rl_level_pixels = Config.v2_offset_wheel_rl_texture_pixels * Config.f_car_texture_scale;

            v2_rear_wheel_texture_origin = new Vector2(0.5f * textureWheelRear.Width, 0.5f * textureWheelRear.Height);
            v2_front_wheel_texture_origin = new Vector2(0.5f * textureWheelFront.Width, 0.5f * textureWheelFront.Height);

            //v2_rear_wheel_texture_origin = new Vector2(0.5f, 0.5f);
            //v2_front_wheel_texture_origin = new Vector2(0.5f, 0.5f);

            Config.f_pixelwidth = 1.0f / (Config.i_car_width / 1.8f);//1.8m is width of f1 car
            Config.f_OOpixelwidth = 1.0f / Config.f_pixelwidth;

            Config.Cars = new Car[Config.i_num_players];
            for (int c = 0; c < Config.i_num_players; c++)
                Config.Cars[c] = new Car(c, ReturnCarStartPosition(c), ReturnCarColour(c));
            Config.world.ProcessChanges();

            Config.CarHudFont = Content.Load<SpriteFont>("CarHud");

            Config.text_Shift_Down = Content.Load<Texture2D>("Shift_Down");
            Config.text_Shift_Up = Content.Load<Texture2D>("Shift_Up");
            //Add Track Boundary

            Vector2[] vectors = new Vector2[4];
            vectors[0] = new Vector2(0.0f * Config.f_pixelwidth, 0.0f * Config.f_pixelwidth);
            vectors[1] = new Vector2(Config.i_track_width * Config.f_pixelwidth, 0.0f * Config.f_pixelwidth);
            vectors[2] = new Vector2(Config.i_track_width * Config.f_pixelwidth, Config.i_track_height * Config.f_pixelwidth);
            vectors[3] = new Vector2(0.0f * Config.f_pixelwidth, Config.i_track_height * Config.f_pixelwidth);
            Vertices verts = new Vertices(vectors);
            Body loopEdge = BodyFactory.CreateLoopShape(Config.world, verts);
            loopEdge.IsStatic = true;
            Config.world.ProcessChanges();

            //Add Track Collision
            AddTrackCollisionObjects();

            //Add Track Ground Collision Mask
            AddTrackCollisionGroundMask();

            //Set up the single pixel colour textures for the HUD
            Color[] cols = new Color[1];

            cols[0] = Config.col_Hud_Red;
            Config.text_Hud_Red = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_Red.SetData<Color>(cols);

            cols[0] = Config.col_Hud_Orange;
            Config.text_Hud_Orange = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_Orange.SetData<Color>(cols);

            cols[0] = Config.col_Hud_Yellow;
            Config.text_Hud_Yellow = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_Yellow.SetData<Color>(cols);

            cols[0] = Config.col_Hud_Greeb;
            Config.text_Hud_Green = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_Green.SetData<Color>(cols);

            cols[0] = Config.col_Hud_Purple;
            Config.text_Hud_Purple = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_Purple.SetData<Color>(cols);

            cols[0] = Config.col_Hud_LightBlue;
            Config.text_Hud_LightBlue = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Hud_LightBlue.SetData<Color>(cols);

            cols[0] = Color.DimGray;
            Config.text_Wheel_WhiteDot = new Texture2D(GraphicsDevice, 1, 1);
            Config.text_Wheel_WhiteDot.SetData<Color>(cols);

            //Sounds
            SFX_Engine = Content.Load<SoundEffect>("engine");
            for (int c = 0; c < Config.i_num_players; c++)
            {
                SFXi_Engines[c] = SFX_Engine.CreateInstance();
                SFXi_Engines[c].IsLooped = true;
                SFXi_Engines[c].Pitch = -1.0f;
                SFXi_Engines[c].Play();
            }
        }

        void AddTrackCollisionGroundMask()
        {
            Texture2D t_mask = Content.Load<Texture2D>("track_texture_flat");
            Config.TrackMask = new obj_TrackMask(t_mask);
        }

        void AddTrackCollisionObjects()
        {
            List<obj_StaticBody_Level> Bodies_Static;
            Bodies_Static = LoadPhysicsBodies_StaticLevel("Content//track_collision_quarter_size.xml", Config.f_pixelwidth * 4.0f); //divide by 4.0 as using texture for collision that is one quarter size

            int i_num_bodies = Bodies_Static.Count;
            for (int b = 0; b < i_num_bodies; b++)
            {
                Vertices verts = new Vertices(Bodies_Static[b].Vectors);
                verts.ForceCounterClockWise();
                Body body = BodyFactory.CreatePolygon(Config.world, verts, 1.0f);
                body.IsStatic = true;
                body.Position = Bodies_Static[b].v2_Position;
                foreach (Fixture fixture in body.FixtureList)
                {
                    fixture.Restitution = Config.f_WALL_Restitution;
                    fixture.Friction = Config.f_WALL_Friction;
                }
            }

            Config.world.ProcessChanges();
        }

        public static List<obj_StaticBody_Level> LoadPhysicsBodies_StaticLevel(string s_path, float f_pixel_scale)
        {
            List<obj_StaticBody_Level> Bodies = new List<obj_StaticBody_Level>();

            //PARSE XML
            XDocument data = XDocument.Load(s_path);
            IEnumerable<XElement> elems = data.Descendants();
            IEnumerable<XElement> elem_list = from elem in elems select elem;

            foreach (XElement element in elem_list)
                switch (element.Name.ToString())
                {
                    case "ArraySize":
                        break;
                    case "Polygons":
                        break;
                    case "polygon":
                        int i_number_vertices = Convert.ToInt32(element.Attribute("num_vertices").Value);
                        Vector2[] v2_vectors = new Vector2[i_number_vertices];
                        Vector2 v2_centre = Vector2.Zero;
                        for (int v = 0; v < i_number_vertices; v++)
                        {
                            v2_vectors[v].X = (float)Convert.ToDouble(element.Attribute("x" + v.ToString()).Value);
                            v2_vectors[v].Y = (float)Convert.ToDouble(element.Attribute("y" + v.ToString()).Value);

                            //Translate to world space
                            v2_vectors[v] *= f_pixel_scale;
                            v2_centre += v2_vectors[v];
                        }
                        v2_centre /= (1.0f * i_number_vertices);
                        for (int v = 0; v < i_number_vertices; v++)
                        {
                            v2_vectors[v] -= v2_centre;
                        }
                        obj_StaticBody_Level body = new obj_StaticBody_Level();
                        body.Vectors = v2_vectors;
                        body.v2_Position = v2_centre;
                        Bodies.Add(body);
                        break;
                }
            return Bodies;
        }

        protected override void Update(GameTime gameTime)
        {
            UpdateInput();

            for (int c = 0; c < Config.i_num_players; c++)
            {
                Config.Cars[c].UpdateCar(gameTime);
            }

            Config.world.Step(Math.Min((float)gameTime.ElapsedGameTime.TotalMilliseconds * 0.001f, (1f / 30f)));

            for (int c = 0; c < Config.i_num_players; c++)
            {
                Config.Cars[c].UpdatePosition();
                float f = 2.0f * ((Config.Cars[c].f_ENGINE_RPM - Config.Cars[c].f_ENGINE_RPM_MIN) / (Config.Cars[c].f_ENGINE_RPM_MAX));
                if (f > 2.0f) f = 2.0f;
                SFXi_Engines[c].Pitch = -1.0f + f;
            }

            UpdateCameraView();

            //Test
            /*
            short s = Config.TrackMask.Mask[(int)Config.Cars[0].v2_Position.X, (int)Config.Cars[0].v2_Position.Y];
            switch(s)
            {
                case 0:
                    System.Diagnostics.Debug.WriteLine("Nothing " + DateTime.Now.ToString());
                    break;
                case 1:
                    System.Diagnostics.Debug.WriteLine("Track " + DateTime.Now.ToString());
                    break;
                case 2:
                    System.Diagnostics.Debug.WriteLine("Grass " + DateTime.Now.ToString());
                    break;
                case 3:
                    System.Diagnostics.Debug.WriteLine("Gravel " + DateTime.Now.ToString());
                    break;
            }
            */
            base.Update(gameTime);
        }

        void UpdateCameraView()
        {
            if (Config.i_num_players == 1)
            {
                v2_Camera_World_Focus = Config.Cars[0].v2_CAR_Position;
            }
            else
            {
                Vector2 v2_centre_position = Vector2.Zero;
                for (int p = 0; p < Config.i_num_players; p++)
                {
                    v2_centre_position += Config.Cars[p].v2_CAR_Position;
                }
                v2_centre_position /= 1.0f * Config.i_num_players;
                v2_Camera_World_Focus = v2_centre_position;
                float f_max_distance = 0.0f;
                for (int p = 0; p < Config.i_num_players; p++)
                {
                    float f_distance = (v2_centre_position - Config.Cars[p].v2_CAR_Position).Length();
                    if (f_distance > f_max_distance)
                        f_max_distance = f_distance;
                }

                float f_double_dis = 3.0f * f_max_distance;

                float f_required_zoom = (1.0f * Config.i_resolution_y) / f_double_dis;

                if (f_required_zoom > Config.f_initial_zoom)
                    f_required_zoom = Config.f_initial_zoom;

                Config.f_zoom = f_required_zoom;
                Config.f_OOzoom = 1.0f / f_required_zoom;
            }
        }

        Vector2 ReturnCarStartPosition(int i_index)
        {
            switch (i_index)
            {
                case 0:
                    return new Vector2(230, 800);
                case 1:
                    return new Vector2(300, 800);
                case 2:
                    return new Vector2(230, 930);
                case 3:
                    return new Vector2(300,930);
                default:
                    return new Vector2(250, 800);

            }
        }

        Color ReturnCarColour(int i_index)
        {
            switch (i_index)
            {
                case 0:
                    return new Color(255, 0,0);
                case 1:
                    return new Color(0, 0, 255);
                case 2:
                    return new Color(0,255, 0);
                case 3:
                    return new Color(0, 255, 255);
                default:
                    return new Color(255, 0, 0);

            }
        }

        void UpdateInput()
        {
            for (int p = 0; p < Config.i_num_players; p++)
            {
                if (states_current[p] == null)
                {
                    switch (p)
                    {
                        case 0:
                            states_current[p] = GamePad.GetState(PlayerIndex.One);
                            break;
                        case 1:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                        case 2:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                        case 3:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                    }
                }
                else
                {
                    states_last[p] = states_current[p];
                    switch (p)
                    {
                        case 0:
                            states_current[p] = GamePad.GetState(PlayerIndex.One);
                            break;
                        case 1:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                        case 2:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                        case 3:
                            states_current[p] = GamePad.GetState(PlayerIndex.Two);
                            break;
                    }

                    //Process Input Here
                    //--------------------------------------

                    Config.states_input[p].f_Acc = states_current[p].Triggers.Right;
                    Config.states_input[p].f_Brake = states_current[p].Triggers.Left;
                    Config.states_input[p].f_Clutch = states_current[p].ThumbSticks.Right.Y;
                    Config.states_input[p].b_Reverse = (states_current[p].Buttons.Start == ButtonState.Pressed);
                    if (Config.states_input[p].f_Clutch < 0.0f) Config.states_input[p].f_Clutch = 0.0f;
                    if (states_current[p].Buttons.LeftStick == ButtonState.Pressed)
                        Config.states_input[p].f_Clutch = 1.0f;
                    Config.states_input[p].f_Clutch = 1.0f -Config.states_input[p].f_Clutch;
                    if (states_current[p].Buttons.B == ButtonState.Pressed && states_last[p].Buttons.B != ButtonState.Pressed)
                        Config.states_input[p].b_JustChangedUp = true;
                    else
                        Config.states_input[p].b_JustChangedUp = false;
                    if (states_current[p].Buttons.A == ButtonState.Pressed && states_last[p].Buttons.A != ButtonState.Pressed)
                        Config.states_input[p].b_JustChangedDown = true;
                    else
                        Config.states_input[p].b_JustChangedDown = false;
                    Config.states_input[p].f_Steering = states_current[p].ThumbSticks.Left.X;

                    //Test
                    if (p == 0)
                    {
                        if (states_current[p].DPad.Left == ButtonState.Pressed)
                            v2_Camera_World_Focus -= Vector2.UnitX * 10;
                        if (states_current[p].DPad.Right == ButtonState.Pressed)
                            v2_Camera_World_Focus += Vector2.UnitX * 10;
                        if (states_current[p].DPad.Up == ButtonState.Pressed)
                            v2_Camera_World_Focus -= Vector2.UnitY * 10;
                        if (states_current[p].DPad.Down == ButtonState.Pressed)
                            v2_Camera_World_Focus += Vector2.UnitY * 10;

                        if (states_current[p].Buttons.Y == ButtonState.Pressed)
                        {
                            Config.f_zoom += 0.03f;
                            if (Config.f_zoom > 5.0f) Config.f_zoom = 5.0f;
                            Config.f_OOzoom = 1.0f / Config.f_zoom;
                        }

                        if (states_current[p].Buttons.X == ButtonState.Pressed)
                        {
                            Config.f_zoom -= 0.03f;
                            if (Config.f_zoom < 0.5f) Config.f_zoom = 0.5f;
                            Config.f_OOzoom = 1.0f / Config.f_zoom;
                        }

                        if (states_current[p].Buttons.Back == ButtonState.Pressed) this.Exit();
                    }


                    //--------------------------------------
                }
            }
        }

        /// <summary>
        /// This is called when the game should draw itself.
        /// </summary>
        /// <param name="gameTime">Provides a snapshot of timing values.</param>
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(new Color(78, 78, 78));

            spriteBatch.Begin();

            //Draw Track;
            Vector2 v2_position_to_draw = new Vector2(-(Config.f_zoom * (v2_Camera_World_Focus.X - (Config.f_OOzoom * Config.f_half_screen_width))),
                                                        -(Config.f_zoom * (v2_Camera_World_Focus.Y - (Config.f_OOzoom * Config.f_half_screen_height))));
            spriteBatch.Draw(textureTrack, new Rectangle((int)v2_position_to_draw.X, (int)v2_position_to_draw.Y, (int)(Config.f_zoom * Config.i_track_width), (int)(Config.f_zoom * Config.i_track_height)), Color.White);

            //Draw Each Car;
            Vector2 v2_origin;
            Vector2 v2_position_world_topleft = v2_Camera_World_Focus - (Config.f_OOzoom * new Vector2(Config.f_half_screen_width, Config.f_half_screen_height));
            float f_scale;
            float f_100pc_max_load = 6000.0f;
            for (int c = 0; c < Config.i_num_players; c++)
            {
                v2_position_to_draw = Config.f_zoom * (Config.Cars[c].v2_CAR_Position - v2_position_world_topleft);
                v2_origin = new Vector2(Config.Cars[c].v2_CAR_CofG_XY.X * textureCar.Width, Config.Cars[c].v2_CAR_CofG_XY.Y * textureCar.Height);
                spriteBatch.Draw(textureCar, v2_position_to_draw, new Rectangle(0, 0, textureCar.Width, textureCar.Height), Config.Cars[c].colour, Config.Cars[c].CAR_Body.Rotation, v2_origin, Config.f_zoom * Config.f_car_texture_scale, SpriteEffects.None, 1.0f);

                //Wheels
                Vector2 v2_offset;
                Vector2 v2_wheel; //for drawing text loads
                //Rear Left
                v2_offset = Config.v2_offset_wheel_rl_texture_pixels * Config.f_car_texture_scale;
                v2_offset = Vector2.Transform(v2_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_offset;
                v2_position_to_draw *= Config.f_zoom;

                if (b_draw_wheel_load_circles)
                {
                    f_scale = Config.Cars[c].f_WHEEL_LOADS[2] / f_100pc_max_load;
                    f_scale *= Config.f_zoom;
                    if (f_scale >= 0.0f)
                    {
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Red, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                    else
                    {
                        f_scale = -f_scale;
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Blue, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                }

                v2_wheel = v2_position_to_draw;

                spriteBatch.Draw(textureWheelRear, v2_position_to_draw, new Rectangle(0, 0, 33, 19), Color.White, Config.Cars[c].CAR_Body.Rotation, v2_rear_wheel_texture_origin, Config.f_zoom * Config.f_car_texture_scale, SpriteEffects.None, 1.0f);
                //Dot
                if ((Config.Cars[c].f_WHEELS_Orientation[2] >= 0.0f && Config.Cars[c].f_WHEELS_Orientation[2] < MathHelper.PiOver2) || (Config.Cars[c].f_WHEELS_Orientation[2] >= 1.5f * MathHelper.Pi && Config.Cars[c].f_WHEELS_Orientation[2] < MathHelper.TwoPi))
                {
                    Vector2 v2_dot_offset = new Vector2((float)Math.Sin(Config.Cars[c].f_WHEELS_Orientation[2]) * 15f * Config.f_car_texture_scale, 0.0f);
                    v2_dot_offset += Config.v2_offset_wheel_rl_texture_pixels * Config.f_car_texture_scale;
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                    v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_dot_offset;
                    v2_position_to_draw *= Config.f_zoom;
                    spriteBatch.Draw(Config.text_Wheel_WhiteDot, v2_position_to_draw, new Rectangle(0, 0, 1, 1), Color.White, Config.Cars[c].CAR_Body.Rotation, new Vector2(0.5f, 0.5f), Config.f_zoom, SpriteEffects.None, 1.0f);
                }
                if(b_draw_wheel_load_text)
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[c].f_WHEEL_LOADS[2].ToString("0"), v2_wheel - new Vector2(10, 0), Color.White);


                //Rear Right
                v2_offset = Config.v2_offset_wheel_rr_texture_pixels * Config.f_car_texture_scale;
                v2_offset = Vector2.Transform(v2_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_offset;
                v2_position_to_draw *= Config.f_zoom;

                if (b_draw_wheel_load_circles)
                {
                    f_scale = Config.Cars[c].f_WHEEL_LOADS[3] / f_100pc_max_load;
                    f_scale *= Config.f_zoom;
                    if (f_scale >= 0.0f)
                    {
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Red, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                    else
                    {
                        f_scale = -f_scale;
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Blue, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                }
                v2_wheel = v2_position_to_draw;
                
                spriteBatch.Draw(textureWheelRear, v2_position_to_draw, new Rectangle(0, 0, 33, 19), Color.White, Config.Cars[c].CAR_Body.Rotation, v2_rear_wheel_texture_origin, Config.f_zoom * Config.f_car_texture_scale, SpriteEffects.None, 1.0f);
                //Dot
                if ((Config.Cars[c].f_WHEELS_Orientation[3] >= 0.0f && Config.Cars[c].f_WHEELS_Orientation[3] < MathHelper.PiOver2) || (Config.Cars[c].f_WHEELS_Orientation[3] >= 1.5f * MathHelper.Pi && Config.Cars[c].f_WHEELS_Orientation[3] < MathHelper.TwoPi))
                {
                    Vector2 v2_dot_offset = new Vector2((float)Math.Sin(Config.Cars[c].f_WHEELS_Orientation[3]) * 15f * Config.f_car_texture_scale, 0.0f);
                    v2_dot_offset += Config.v2_offset_wheel_rr_texture_pixels * Config.f_car_texture_scale;
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                    v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_dot_offset;
                    v2_position_to_draw *= Config.f_zoom;
                    spriteBatch.Draw(Config.text_Wheel_WhiteDot, v2_position_to_draw, new Rectangle(0, 0, 1, 1), Color.White, Config.Cars[c].CAR_Body.Rotation, new Vector2(0.5f, 0.5f), Config.f_zoom, SpriteEffects.None, 1.0f);
                }
                if(b_draw_wheel_load_text)
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[c].f_WHEEL_LOADS[3].ToString("0"), v2_wheel - new Vector2(10, 0), Color.White);

                //Front Left
                v2_offset = Config.v2_offset_wheel_fl_texture_pixels * Config.f_car_texture_scale;
                v2_offset = Vector2.Transform(v2_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_offset;
                v2_position_to_draw *= Config.f_zoom;
                if (b_draw_wheel_load_circles)
                {
                    f_scale = Config.Cars[c].f_WHEEL_LOADS[0] / f_100pc_max_load;
                    f_scale *= Config.f_zoom;
                    if (f_scale >= 0.0f)
                    {
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Red, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                    else
                    {
                        f_scale = -f_scale;
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Blue, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                }
                v2_wheel = v2_position_to_draw;

                spriteBatch.Draw(textureWheelRear, v2_position_to_draw, new Rectangle(0, 0, 33, 19), Color.White, Config.Cars[c].CAR_Body.Rotation + (Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle), v2_rear_wheel_texture_origin, Config.f_zoom * Config.f_car_texture_scale, SpriteEffects.None, 1.0f);
                //Dot
                if ((Config.Cars[c].f_WHEELS_Orientation[0] >= 0.0f && Config.Cars[c].f_WHEELS_Orientation[0] < MathHelper.PiOver2) || (Config.Cars[c].f_WHEELS_Orientation[0] >= 1.5f * MathHelper.Pi && Config.Cars[c].f_WHEELS_Orientation[0] < MathHelper.TwoPi))
                {
                    Vector2 v2_dot_offset = new Vector2((float)Math.Sin(Config.Cars[c].f_WHEELS_Orientation[0]) * 14f * Config.f_car_texture_scale, 0.0f);
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle));
                    v2_dot_offset += Config.v2_offset_wheel_fl_texture_pixels * Config.f_car_texture_scale;
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                    v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_dot_offset;
                    v2_position_to_draw *= Config.f_zoom;
                    spriteBatch.Draw(Config.text_Wheel_WhiteDot, v2_position_to_draw, new Rectangle(0, 0, 1, 1), Color.White, Config.Cars[c].CAR_Body.Rotation + (Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle), new Vector2(0.5f, 0.5f), Config.f_zoom, SpriteEffects.None, 1.0f);
                }
                if(b_draw_wheel_load_text)
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[c].f_WHEEL_LOADS[0].ToString("0"), v2_wheel - new Vector2(10, 0), Color.White);

                //Front Right
                v2_offset = Config.v2_offset_wheel_fr_texture_pixels * Config.f_car_texture_scale;
                v2_offset = Vector2.Transform(v2_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_offset;
                v2_position_to_draw *= Config.f_zoom;
                if (b_draw_wheel_load_circles)
                {
                    f_scale = Config.Cars[c].f_WHEEL_LOADS[1] / f_100pc_max_load;
                    f_scale *= Config.f_zoom;
                    if (f_scale >= 0.0f)
                    {
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Red, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                    else
                    {
                        f_scale = -f_scale;
                        spriteBatch.Draw(textureCircle, v2_position_to_draw, new Rectangle(0, 0, 50, 50), Color.Blue, 0.0f, new Vector2(25, 25), f_scale, SpriteEffects.None, 1.0f);
                    }
                }
                
                spriteBatch.Draw(textureWheelRear, v2_position_to_draw, new Rectangle(0, 0, 33, 19), Color.White, Config.Cars[c].CAR_Body.Rotation + (Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle), v2_rear_wheel_texture_origin, Config.f_zoom * Config.f_car_texture_scale, SpriteEffects.None, 1.0f);

                v2_wheel = v2_position_to_draw;

                                //Dot
                if ((Config.Cars[c].f_WHEELS_Orientation[1] >= 0.0f && Config.Cars[c].f_WHEELS_Orientation[1] < MathHelper.PiOver2) || (Config.Cars[c].f_WHEELS_Orientation[1] >= 1.5f * MathHelper.Pi && Config.Cars[c].f_WHEELS_Orientation[1] < MathHelper.TwoPi))
                {
                    Vector2 v2_dot_offset = new Vector2((float)Math.Sin(Config.Cars[c].f_WHEELS_Orientation[1]) * 14f * Config.f_car_texture_scale, 0.0f);
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle));
                    v2_dot_offset += Config.v2_offset_wheel_fr_texture_pixels * Config.f_car_texture_scale;
                    v2_dot_offset = Vector2.Transform(v2_dot_offset, Matrix.CreateRotationZ(Config.Cars[c].CAR_Body.Rotation));
                    v2_position_to_draw = Config.Cars[c].v2_CAR_Position - v2_position_world_topleft + v2_dot_offset;
                    v2_position_to_draw *= Config.f_zoom;
                    spriteBatch.Draw(Config.text_Wheel_WhiteDot, v2_position_to_draw, new Rectangle(0, 0, 1, 1), Color.White, Config.Cars[c].CAR_Body.Rotation + (Config.states_input[c].f_Steering * Config.Cars[c].f_STEER_MaxAngle), new Vector2(0.5f, 0.5f), Config.f_zoom, SpriteEffects.None, 1.0f);

                }
                if(b_draw_wheel_load_text)
                spriteBatch.DrawString(Config.CarHudFont, Config.Cars[c].f_WHEEL_LOADS[1].ToString("0"), v2_wheel - new Vector2(10, 0), Color.White);
            }

            //Draw Car Huds
            for (int c = 0; c < Config.i_num_players; c++)
            {
                CarHuds[c].Draw(spriteBatch);
                Config.CarDiagnosticHuds[c].Draw(spriteBatch);
            }

            spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
