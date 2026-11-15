using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using FarseerPhysics.Dynamics;
using FarseerPhysics.Factories;

namespace CarPhysicsFarseer
{
    public class Car
    {
        //Car Index
        public int i_Index;

        //Car Colour
        public Color colour;

        //Drive Type Enums
        public enum Drive_Type { FR, FF, AW };
        public enum Transmission_Type { MT, AT };

        //Current Car Drive Enum
        public Drive_Type CAR_DriveType = Drive_Type.FR;
        public Transmission_Type CAR_TransmissionType = Transmission_Type.AT;

        //Gravity
        public float g = 9.81f;

        //Farseer Body
        public Body CAR_Body;

        //Position
        public Vector2 v2_CAR_Position;

        //Velocity / Speed
        public float f_SPEED_MS = 0.0f;
        public float f_SPEED_MPH = 0.0f;
        public int i_SPEED_HUD_MaxMPH = 220; //for HUD Only
        
        //CONTROLS
        public float f_STEER;
        public float f_CLUTCH;
        public float f_BRAKE;
        public float f_THROTTLE;

        //DIMENSIONS
        public float f_CAR_Mass = 620.0f;
        public float f_CAR_CoG_Height = 0.05f;
        public float f_CAR_MassDistribution_Rear = 0.5f;

        public Vector2 v2_CAR_CofG_XY = new Vector2(0.5f, 0.5f); //Currently only used for drawing, but needs to be expanded into FS body

        //ENGINE
        public float f_ENGINE_RPM = 1000.0f;
        public int f_ENGINE_RPM_MIN = 1000;
        public float f_ENGINE_RPM_MAX = 19000;
        public int i_ENGINE_RPM_MAXTORQUE = 17000;
        public float f_ENGINE_TORQUE_MAX = 293;
        public float f_ENGINE_TORQUE_ATMAXRPM = 230;
        public float f_ENGINE_TORQUE_ATMINRPM = 200;
        public double d_TORQUECURVE_ANGLE_AT_MIN_RPM = Math.PI / 4.0; //For the shape of the Torque Curve
        public int i_TORQUECURVE_STEPS = 1; //Steps between Torque Curve
        public obj_TorqueCurve ENGINE_TorqueCurve;

        public float f_ENGINE_RollResistTorqueFactor = 0.05f;

        public obj_FrictionSlipModel CLUTCH_Frictional_Torque_Curve;

        public float f_FLYWHEEL_Mass = 18.0f;
        public float f_FLYWHEEL_Rotational_Inertia;
        public float f_FLYWHEEL_Radius = 0.15f;
            
        public float f_FLYWHEEL_AngularVelocity = 0.0f;
        public float f_FLYWHEEL_AngularAcc = 0.0f;

        //STEERING
        public float f_STEER_MaxAngle = MathHelper.Pi * 0.125f;

        //TRANSMISSION
        public int i_TRANS_Gear = 0;
        public int i_TRANS_NumGears = 7;
        public float[] f_TRANS_GearRatios = {3.23f, 2.19f, 1.71f, 1.39f, 1.16f, 0.93f, 0.80f };
        public float f_TRANS_DifferentialRatio = 7.36f;

        public float f_DRIVENWHEELANDDRIVETRAIN_Mass = 80.0f;
        public float f_DRIVENWHEELANDDRIVETRAIN_IdealisedRadius = 0.33f;
        public float f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;

        //WHEELS
        public short[] s_WHEELS_Surface = new short[4] { 0, 0, 0, 0 };
        public float[] f_WHEELS_AngularVelocity = new float[4] { 0.0f, 0.0f, 0.0f, 0.0f };
        public float[] f_WHEELS_Orientation = new float[4] { 0, 0, 0, 0 };
        public float[] f_WHEELS_Radius = new float[4] { 0.33f, 0.33f, 0.33f, 0.33f };

        public float[] f_WHEELS_Mass = new float[4] { 15.0f, 15.0f, 20.0f, 20.0f};
        public float[] f_WHEELS_Inertia = new float[4];

        public Vector2[] v2_WHEELS_Position_Relative_To_Car = new Vector2[4];
        public Vector2[] v2_WHEELS_World_Position = new Vector2[4];
        public float[] f_WHEELS_Angle_From_Car = new float[4];
        public float[] f_WHEELS_Distance_From_Car = new float[4];
        public Vector2[] v2_WHEELS_Tangent_Unit_Vector = new Vector2[4];
        public Vector2[] v2_WHEELS_Force_On_Wheel_In_Wheel_Reference = new Vector2[4];
        public Vector2[] v2_WHEELS_Impulse_On_Wheel_In_World_Reference = new Vector2[4];
        public Vector2[] v2_WHEELS_Force_On_Wheel_World_Reference = new Vector2[4];

        public float[] f_WHEEL_LOADS = new float[4] { 0.0f, 0.0f, 0.0f, 0.0f };
        
        public float[] f_WHEEL_LOAD_PERC_WEIGHT = new float[4] { 0.25f, 0.25f, 0.25f, 0.25f };
        public Vector2[] v2_WHEELS_Force_On_Wheel_In_Car_Reference = new Vector2[4];

        /*
        public obj_FrictionSlipModel f_WHEELS_Slip_Friction_Lateral;
        float f_MAX_TYRE_FORCE_LAT = 23.0f;
        float f_BASE_TYRE_FORCE_LAT = 8.0f;
        float f_TYRE_SLIP_MAX_FORCE_LAT = 20.0f;
        int i_LAT_TYRE_SLIP_MULTI_BASELINE_FORCE = 50;
        int i_LAT_TYRE_SLIP_DIVS_TO_MAX = 500;

        public obj_FrictionSlipModel f_WHEELS_Slip_Friction_Longitudinal;
        float f_MAX_TYRE_FORCE_LON = 25.0f;
        float f_BASE_TYRE_FORCE_LON = 10.0f;
        float f_TYRE_SLIP_MAX_FORCE_LON = 10.0f; 
        int i_LON_TYRE_SLIP_MULTI_BASELINE_FORCE = 50;
        int i_LON_TYRE_SLIP_DIVS_TO_MAX = 500;
        */
        
        public obj_FrictionSlipModel f_WHEELS_Slip_Friction_Lateral;
        float f_MAX_TYRE_FORCE_LAT = 7.0f;
        float f_BASE_TYRE_FORCE_LAT = 5.0f;
        float f_TYRE_SLIP_MAX_FORCE_LAT =30.0f;
        int i_LAT_TYRE_SLIP_MULTI_BASELINE_FORCE = 50;
        int i_LAT_TYRE_SLIP_DIVS_TO_MAX = 250;

        public obj_FrictionSlipModel f_WHEELS_Slip_Friction_Longitudinal;
        float f_MAX_TYRE_FORCE_LON = 22.0f;
        float f_BASE_TYRE_FORCE_LON = 15.0f;
        float f_TYRE_SLIP_MAX_FORCE_LON = 50.0f; 
        int i_LON_TYRE_SLIP_MULTI_BASELINE_FORCE = 50;
        int i_LON_TYRE_SLIP_DIVS_TO_MAX = 250;
         
        //BRAKES
        public float f_BRAKE_bias_rear = 0.5f;
        public obj_FrictionSlipModel f_BRAKE_Slip_Friction;
        float f_MAX_BRAKE_FORCE =10000.0f;
        float f_BASE_BRAKE_FORCE = 8000.0f;
        float f_BRAKE_SLIP_MAX_FORCE = 10.0f;
        int i_BRAKE_SLIP_MULTI_BASELINE_FORCE = 10;
        int i_BRAKE_SLIP_DIVS_TO_MAX = 250;
        float f_BRAKE_base_force = 500.0f;
        public float f_CLUTCH_TORQUE_Max = 1200.0f;
        public float f_CLUTCH_TORQUE_Baseline = 900.0f;
        public float f_CLUTCH_SLIP_Max = 20.0f;
        public int i_CLUTCH_SLIP_Baseline = 5;
        public int i_CLUTCH_NumDivisionsToMaxTorque = 300;

        //CALCULATION - ENGINE / TRANSMISSION
        public float f_CLUTCHPLATE_AngularVelocity = 0.0f;
        public float f_CLUTCHPLATE_FLYWHEEL_SlipAngularV = 0.0f;
        public float f_CLUTCHPLATE_FLYWHEEL_AppliedTorque = 0.0f;

        public float f_ENGINE_RollingResistance = 0.01f;

        //AIR RESISTANCE
        public float f_AIRRESISTANCE_Coefficient_Front = 0.3f;
        public float f_AIRRESISTANCE_Coefficient_Side = 0.6f;
        public float f_AIRRESISTANCE_AirDensity = 10.0f;

        //CALCULATION -  TYRE CONTACTS
        public Vector2 v2_CAR_SlipRelativeGround;
                
        //Constructor
        public Car(int i_index, Vector2 v2_position, Color col_body)
        {
            i_Index = i_index;
            colour = col_body;
            v2_CAR_Position = v2_position;
            InitialiseBody();
            InitialiseCar();
        }

        //Initialise Farseer Body for Car
        void InitialiseBody()
        {
            float f_density = f_CAR_Mass / ((Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_width) * (Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_height));
            CAR_Body = BodyFactory.CreateRectangle(Config.world,Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_height, Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_width, f_density); //wrong way round to test
            CAR_Body.IsStatic = false;
            CAR_Body.IsBullet = true;
            //CAR_Body.Mass = f_CAR_Mass;
            //CAR_Body.LocalCenter = new Vector2(1.0f - f_CAR_MassDistribution_Rear, 0.5f);
            CAR_Body.Position = Config.f_pixelwidth * v2_CAR_Position;
            CAR_Body.Rotation = Config.f_car_starting_rotation;
            //body.AngularVelocity = 0.1f * i_Index;
            foreach (Fixture fixture in CAR_Body.FixtureList)
            {
                fixture.Restitution = Config.f_CAR_Restitution; ;
                fixture.Friction = Config.f_CAR_Friction;
            }
        }

        //Update Car
        public void UpdateCar(GameTime gameTime)
        {
            UpdateControls();
            CalculateSurfaceUnderTyres();
            UpdateCarPhysics(gameTime);
        }

        //Read Mask for Surface Under Tyres
        void CalculateSurfaceUnderTyres()
        {
            for (int t = 0; t < 4; t++)
            {
                Vector2 v2_offset = Vector2.Zero;
                switch (t)
                {
                    case 0:
                        //Front Left
                        v2_offset = Config.v2_offset_wheel_fl_level_pixels;
                        break;
                    case 1:
                        //Front Right
                        v2_offset = Config.v2_offset_wheel_fr_level_pixels;
                        break;
                    case 2:
                        //Back Left
                        v2_offset = Config.v2_offset_wheel_rl_level_pixels;
                        break;
                    case 3:
                        //Back Right
                        v2_offset = Config.v2_offset_wheel_rr_level_pixels;
                        break;
                }

                v2_offset = Vector2.Transform(v2_offset, Matrix.CreateRotationZ(CAR_Body.Rotation));

                Vector2 v2_position_to_test = v2_CAR_Position + v2_offset;

                int x = (int)v2_position_to_test.X;
                int y = (int)v2_position_to_test.Y;

                if (x >= 0 && x < Config.i_track_width && y >= 0 && y < Config.i_track_height)
                {
                    s_WHEELS_Surface[t] = Config.TrackMask.Mask[x, y];
                }
                else
                {
                    s_WHEELS_Surface[t] = 0;
                }
            }

            //Test
            /*
                System.Diagnostics.Debug.WriteLine("---------");
                System.Diagnostics.Debug.WriteLine("FL :" + s_WheelSurface[0].ToString());
                System.Diagnostics.Debug.WriteLine("FR :" + s_WheelSurface[1].ToString());
                System.Diagnostics.Debug.WriteLine("RK :" + s_WheelSurface[2].ToString());
                System.Diagnostics.Debug.WriteLine("RR :" + s_WheelSurface[3].ToString());
                System.Diagnostics.Debug.WriteLine("---------");
             */ 
        }

        //Update Control Input
        void UpdateControls()
        {
            switch (CAR_TransmissionType)
            {
                case Transmission_Type.MT:
                    if (Config.states_input[i_Index].b_JustChangedUp)
                    {
                        i_TRANS_Gear++;
                        if (i_TRANS_Gear >= i_TRANS_NumGears)
                        {
                            i_TRANS_Gear--;
                            Config.states_input[i_Index].b_JustChangedUp = false;
                        }
                    }

                    if (Config.states_input[i_Index].b_JustChangedDown)
                    {
                        i_TRANS_Gear--;
                        if (i_TRANS_Gear < 0)
                        {
                            i_TRANS_Gear = 0;
                            Config.states_input[i_Index].b_JustChangedDown = false;
                        }
                    }
                    break;

                case Transmission_Type.AT:
                    if (f_ENGINE_RPM > 0.95f * f_ENGINE_RPM_MAX)
                    {
                        i_TRANS_Gear++;
                        Config.states_input[i_Index].b_JustChangedDown = true;
                        if (i_TRANS_Gear >= i_TRANS_NumGears)
                        {
                            i_TRANS_Gear--;
                            Config.states_input[i_Index].b_JustChangedUp = false;
                        }
                    }
                    else
                    {
                        if (f_ENGINE_RPM < Config.f_GEARS_LowerRPMChangeLimit)
                        {
                            i_TRANS_Gear--;
                            Config.states_input[i_Index].b_JustChangedDown = true;
                            if (i_TRANS_Gear < 0)
                            {
                                i_TRANS_Gear = 0;
                                Config.states_input[i_Index].b_JustChangedDown = false;
                            }
                        }
                    }
                    break;
            }

            f_STEER = Config.states_input[i_Index].f_Steering;
            f_CLUTCH = Config.states_input[i_Index].f_Clutch;
            f_BRAKE = Config.states_input[i_Index].f_Brake;
            f_THROTTLE = Config.states_input[i_Index].f_Acc;
        }

        //Just convert Farseer Position into World Position
        public void UpdatePosition()
        {
            v2_CAR_Position = Config.f_OOpixelwidth * CAR_Body.Position;
        }



        //Set up the Car Model
        void InitialiseCar()
        {
            
            ENGINE_TorqueCurve = new obj_TorqueCurve(i_TORQUECURVE_STEPS, f_ENGINE_TORQUE_ATMINRPM, f_ENGINE_TORQUE_MAX, f_ENGINE_TORQUE_ATMAXRPM, (int)f_ENGINE_RPM_MIN, i_ENGINE_RPM_MAXTORQUE, (int)f_ENGINE_RPM_MAX, d_TORQUECURVE_ANGLE_AT_MIN_RPM);

            f_FLYWHEEL_Rotational_Inertia = 0.5f * f_FLYWHEEL_Mass * (f_FLYWHEEL_Radius * f_FLYWHEEL_Radius);
            f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia = 0.5f * f_DRIVENWHEELANDDRIVETRAIN_Mass * (f_DRIVENWHEELANDDRIVETRAIN_IdealisedRadius * f_DRIVENWHEELANDDRIVETRAIN_IdealisedRadius);
            for(int w = 0; w < 4; w++)
            f_WHEELS_Inertia[w] = 0.5f * f_WHEELS_Mass[w] * (f_WHEELS_Radius[w] * f_WHEELS_Radius[w]);

            CLUTCH_Frictional_Torque_Curve = new obj_FrictionSlipModel(f_CLUTCH_TORQUE_Max, f_CLUTCH_TORQUE_Baseline, f_CLUTCH_SLIP_Max, i_CLUTCH_SLIP_Baseline, i_CLUTCH_NumDivisionsToMaxTorque);

            f_BRAKE_Slip_Friction = new obj_FrictionSlipModel(f_MAX_BRAKE_FORCE, f_BASE_BRAKE_FORCE, f_BRAKE_SLIP_MAX_FORCE, i_BRAKE_SLIP_MULTI_BASELINE_FORCE, i_BRAKE_SLIP_DIVS_TO_MAX);

            f_WHEELS_Slip_Friction_Lateral = new obj_FrictionSlipModel(f_MAX_TYRE_FORCE_LAT, f_BASE_TYRE_FORCE_LAT, f_TYRE_SLIP_MAX_FORCE_LAT, i_LAT_TYRE_SLIP_MULTI_BASELINE_FORCE, i_LAT_TYRE_SLIP_DIVS_TO_MAX);
            f_WHEELS_Slip_Friction_Longitudinal = new obj_FrictionSlipModel(f_MAX_TYRE_FORCE_LON, f_BASE_TYRE_FORCE_LON, f_TYRE_SLIP_MAX_FORCE_LON, i_LON_TYRE_SLIP_MULTI_BASELINE_FORCE, i_LON_TYRE_SLIP_DIVS_TO_MAX);

            //WHEELS
            v2_WHEELS_Position_Relative_To_Car[0] = new Vector2(0.5f * Config.f_pixelwidth * Config.i_car_height, -0.5f * Config.f_pixelwidth * Config.i_car_width);
            v2_WHEELS_Position_Relative_To_Car[1] = new Vector2(0.5f * Config.f_pixelwidth * Config.i_car_height, 0.5f * Config.f_pixelwidth * Config.i_car_width);
            v2_WHEELS_Position_Relative_To_Car[2] = new Vector2(-0.5f * Config.f_pixelwidth * Config.i_car_height, -0.5f * Config.f_pixelwidth * Config.i_car_width);
            v2_WHEELS_Position_Relative_To_Car[3] = new Vector2(-0.5f * Config.f_pixelwidth * Config.i_car_height, 0.5f * Config.f_pixelwidth * Config.i_car_width);

            for (int i = 0; i < 4; i++) f_WHEELS_Distance_From_Car[i] = v2_WHEELS_Position_Relative_To_Car[i].Length();
        
            for (int i = 0; i < 4; i++)
            {
                switch (i)
                {
                    case 0:
                        //Front Left Wheel
                        f_WHEELS_Angle_From_Car[i] = (float)Math.Atan((float)(v2_WHEELS_Position_Relative_To_Car[i].Y / v2_WHEELS_Position_Relative_To_Car[i].X)) + (3.0f * MathHelper.PiOver2);
                        break;
                    case 1:
                        //Front Right Wheel
                        f_WHEELS_Angle_From_Car[i] = -(float)Math.Atan((float)(v2_WHEELS_Position_Relative_To_Car[i].X / v2_WHEELS_Position_Relative_To_Car[i].Y));
                        break;
                    case 2:
                        //Rear Left Wheel
                        f_WHEELS_Angle_From_Car[i] = (float)Math.Atan((float)(-v2_WHEELS_Position_Relative_To_Car[i].X / v2_WHEELS_Position_Relative_To_Car[i].Y)) + MathHelper.Pi;
                        break;
                    case 3:
                        //Rear Right Wheel
                        f_WHEELS_Angle_From_Car[i] = (float)Math.Atan((float)(v2_WHEELS_Position_Relative_To_Car[i].Y / v2_WHEELS_Position_Relative_To_Car[i].X)) + MathHelper.PiOver2;
                        break;
                }
            }
            for (int i = 0; i < 4; i++) { v2_WHEELS_Tangent_Unit_Vector[i] = new Vector2((float)Math.Cos((float)f_WHEELS_Angle_From_Car[i]), -(float)Math.Sin((float)(f_WHEELS_Angle_From_Car[i]))); }

            //Set up equal weight distribution
            float f_mg = f_CAR_Mass * g;

            //Front Left Tire
            f_WHEEL_LOADS[0] = (0.5f * (1.0f - f_CAR_MassDistribution_Rear) * f_mg);
            f_WHEEL_LOADS[1] = (0.5f * (1.0f - f_CAR_MassDistribution_Rear) * f_mg);
            f_WHEEL_LOADS[2] = (0.5f * f_CAR_MassDistribution_Rear * f_mg);
            f_WHEEL_LOADS[3] = (0.5f * f_CAR_MassDistribution_Rear * f_mg);

        }

        //Calculation Functions
        public float RPM_from_angularvelocity(float angular_velocity)
        {
            return (angular_velocity * 60.0f) / (2.0f * (float)Math.PI);
        }

        public float angularvelocity_from_RPM(float rpm)
        {
            return (rpm * (float)Math.PI * 2.0f) / 60.0f;
        }

        //SIMULATION UPDATE
        void UpdateCarPhysics(GameTime gameTime)
        {
            
            //Slow down with airresistance
            Vector2 v2_car_direction = CAR_Body.LinearVelocity;
            float f_car_speed = CAR_Body.LinearVelocity.Length();
            if (v2_car_direction != Vector2.Zero)
                v2_car_direction.Normalize();

            Vector2 v2_car_facing = new Vector2(1,0);
            v2_car_facing = Vector2.Transform(v2_car_facing, Matrix.CreateRotationZ(CAR_Body.Rotation));

            float f_coefficient = Vector2.Dot(v2_car_facing, v2_car_direction);
            f_coefficient = Math.Abs(f_coefficient);
            f_coefficient = 1.0f - f_coefficient;

            f_coefficient = f_AIRRESISTANCE_Coefficient_Front + (f_coefficient * (f_AIRRESISTANCE_Coefficient_Side - f_AIRRESISTANCE_Coefficient_Front));

            float f_air_force = 0.5f * f_coefficient * f_AIRRESISTANCE_AirDensity * (f_car_speed * f_car_speed);

            CAR_Body.ApplyLinearImpulse(-v2_car_direction * f_air_force * (float)gameTime.ElapsedGameTime.TotalSeconds);

            //Calculate Current Angular Velocity of Clutch Plate
            switch (CAR_DriveType)
            {
                case Drive_Type.FR:
                    f_CLUTCHPLATE_AngularVelocity = f_WHEELS_AngularVelocity[3] * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio); //+ve if system driving forwards
                    break;
            }


            if (f_BRAKE > 0.0f && f_ENGINE_RPM == f_ENGINE_RPM_MIN) f_CLUTCH = 0.0f;

            //Check for Throttle. If so, then engine is producing torque. No rolling resistance. Update flywheel speed (store old) and then add resistance forces
            f_CLUTCHPLATE_FLYWHEEL_SlipAngularV = f_FLYWHEEL_AngularVelocity - f_CLUTCHPLATE_AngularVelocity;
            bool b_apply_addition_torques = true;
            float f_additional_torques = 0.0f;
            float f_flywheel_acceleration = 0.0f;
            if (f_THROTTLE > 0.0f)
            {
                float f_torque_from_engine = ENGINE_TorqueCurve.Calculate_Engine_Torque(f_ENGINE_RPM, true, true);
                
                int i_init_dir = 1;
                if (f_CLUTCHPLATE_FLYWHEEL_SlipAngularV < 0.0f) i_init_dir = -1;

                f_flywheel_acceleration = f_torque_from_engine / f_FLYWHEEL_Rotational_Inertia;
                f_FLYWHEEL_AngularVelocity += f_flywheel_acceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;

                float f_new_delta = f_FLYWHEEL_AngularVelocity - f_CLUTCHPLATE_AngularVelocity;
                if ((i_init_dir == 1 && f_new_delta < 0.0f) || (i_init_dir == -1 && f_new_delta > 0.0f))
                    b_apply_addition_torques = false;

            }
            else
            {
                //No throttle will give rolling resistance
                f_ENGINE_RollingResistance = f_ENGINE_RollResistTorqueFactor * f_ENGINE_RPM;
                f_additional_torques -= f_ENGINE_RollingResistance;
            }

            if (b_apply_addition_torques)
            {
                f_CLUTCHPLATE_FLYWHEEL_AppliedTorque = f_CLUTCH * -CLUTCH_Frictional_Torque_Curve.Calculate_Slip_Value(f_CLUTCHPLATE_FLYWHEEL_SlipAngularV);
                f_additional_torques += f_CLUTCHPLATE_FLYWHEEL_AppliedTorque;

                //Apply the torque 
                if (f_additional_torques >= 0.0f)
                {
                    if (f_CLUTCHPLATE_FLYWHEEL_SlipAngularV >= 0.0f)
                    {
                        //Just add them
                        f_flywheel_acceleration = f_additional_torques / f_FLYWHEEL_Rotational_Inertia;
                        f_FLYWHEEL_AngularVelocity += f_flywheel_acceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        f_flywheel_acceleration = f_additional_torques / f_FLYWHEEL_Rotational_Inertia;
                        float f_angular_v = f_flywheel_acceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        if (f_angular_v > -f_CLUTCHPLATE_FLYWHEEL_SlipAngularV) f_angular_v = -f_CLUTCHPLATE_FLYWHEEL_SlipAngularV;
                        f_FLYWHEEL_AngularVelocity += f_angular_v;
                    }
                }
                else
                {
                    if (f_CLUTCHPLATE_FLYWHEEL_SlipAngularV <= 0.0f)
                    {
                        //Just add them
                        f_flywheel_acceleration = f_additional_torques / f_FLYWHEEL_Rotational_Inertia;
                        f_FLYWHEEL_AngularVelocity += f_flywheel_acceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        f_flywheel_acceleration = f_additional_torques / f_FLYWHEEL_Rotational_Inertia;
                        float f_angular_v = f_flywheel_acceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        if (-f_angular_v > f_CLUTCHPLATE_FLYWHEEL_SlipAngularV) f_angular_v = -f_CLUTCHPLATE_FLYWHEEL_SlipAngularV;
                        f_FLYWHEEL_AngularVelocity += f_angular_v;
                    }
                }
            }
                  
            f_ENGINE_RPM = RPM_from_angularvelocity(f_FLYWHEEL_AngularVelocity);

            //Limit RPM Drop
            if (f_ENGINE_RPM < f_ENGINE_RPM_MIN)
            {
                f_ENGINE_RPM = f_ENGINE_RPM_MIN;
                f_FLYWHEEL_AngularVelocity = angularvelocity_from_RPM(f_ENGINE_RPM);
            }

            //Add the rotation of the Clutch torque (divided the inertia by the gear ratio)
            //f_CLUTCHPLATE_AngularVelocity -= (f_CLUTCHPLATE_FLYWHEEL_AppliedTorque / (f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia / f_TRANS_GearRatios[i_TRANS_Gear])) * (float)gameTime.ElapsedGameTime.TotalSeconds;
            //Set Speed of driven wheels
            switch (CAR_DriveType)
            {
                case Drive_Type.FR:
                    float f_rear_wheel_rotational_speed = f_WHEELS_AngularVelocity[2];
                    float f_rear_wheel_acc = (-f_CLUTCHPLATE_FLYWHEEL_AppliedTorque * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio)) / f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;
                    f_rear_wheel_rotational_speed += f_rear_wheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    //Set the Rear Wheels
                    f_WHEELS_AngularVelocity[2] = f_rear_wheel_rotational_speed;
                    f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];
                    f_CLUTCHPLATE_AngularVelocity = f_rear_wheel_rotational_speed * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);
                    break;
            }
            
            //TYRE CONTACTS
            v2_CAR_SlipRelativeGround = -CAR_Body.LinearVelocity;
            v2_CAR_SlipRelativeGround = Vector2.Transform(v2_CAR_SlipRelativeGround, Matrix.CreateRotationZ(-CAR_Body.Rotation));

            //BROKEN FROM HERE::::::::

            Vector2[] v2_WHEELS_SlipVelocity = new Vector2[4];
            //Each Wheel
            for (int w = 0; w < 4; w++)
            {
                v2_WHEELS_World_Position[w] = Vector2.Zero;
                v2_WHEELS_World_Position[w] += v2_WHEELS_Position_Relative_To_Car[w];
                v2_WHEELS_World_Position[w] = Vector2.Transform(v2_WHEELS_World_Position[w], Matrix.CreateRotationZ(CAR_Body.Rotation));
                v2_WHEELS_World_Position[w] += CAR_Body.Position;

                v2_WHEELS_SlipVelocity[w] = v2_CAR_SlipRelativeGround;
                v2_WHEELS_SlipVelocity[w] -= v2_WHEELS_Tangent_Unit_Vector[w] * (f_WHEELS_Distance_From_Car[w] * CAR_Body.AngularVelocity);
                //Rotate Front Wheels Further
                if(w == 0 || w==1)
                    v2_WHEELS_SlipVelocity[w] = Vector2.Transform(v2_WHEELS_SlipVelocity[w], Matrix.CreateRotationZ(-f_STEER * f_STEER_MaxAngle));
                //Add the slip of the wheel rotation
                v2_WHEELS_SlipVelocity[w].X += f_WHEELS_AngularVelocity[w] * f_WHEELS_Radius[w];

                //v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w].X = (f_WHEEL_LOAD_PERC_WEIGHT[w] * f_CAR_Mass * g) * f_WHEELS_Slip_Friction_Longitudinal.Calculate_Slip_Value(v2_WHEELS_SlipVelocity[w].X);
                //v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w].Y = (f_WHEEL_LOAD_PERC_WEIGHT[w] * f_CAR_Mass * g) * f_WHEELS_Slip_Friction_Lateral.Calculate_Slip_Value(v2_WHEELS_SlipVelocity[w].Y);

                if (f_WHEEL_LOADS[w] > 0.0f)
                {
                    v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w].X = f_WHEEL_LOADS[w] * f_WHEELS_Slip_Friction_Longitudinal.Calculate_Slip_Value(v2_WHEELS_SlipVelocity[w].X);
                    v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w].Y = f_WHEEL_LOADS[w] * f_WHEELS_Slip_Friction_Lateral.Calculate_Slip_Value(v2_WHEELS_SlipVelocity[w].Y);

                    //Check for Sand and Grass
                    switch (s_WHEELS_Surface[w])
                    {
                        case (short)2:
                            v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w] *= Config.f_GRASS_Slippery;
                            break;
                        case (short)3:
                            v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w] *= Config.f_SAND_Slippery;
                            break;
                    }
                }

                v2_WHEELS_Force_On_Wheel_In_Car_Reference[w] = v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[w];
                if (w == 0 || w == 1)
                {
                    v2_WHEELS_Force_On_Wheel_In_Car_Reference[w] = Vector2.Transform(v2_WHEELS_Force_On_Wheel_In_Car_Reference[w], Matrix.CreateRotationZ(f_STEER * f_STEER_MaxAngle));
                }
                v2_WHEELS_Force_On_Wheel_World_Reference[w] = v2_WHEELS_Force_On_Wheel_In_Car_Reference[w];
                v2_WHEELS_Force_On_Wheel_World_Reference[w] = Vector2.Transform(v2_WHEELS_Force_On_Wheel_World_Reference[w], Matrix.CreateRotationZ(CAR_Body.Rotation));


                v2_WHEELS_Impulse_On_Wheel_In_World_Reference[w]  = v2_WHEELS_Force_On_Wheel_World_Reference[w] * (float)gameTime.ElapsedGameTime.TotalSeconds;

                //Check Sand
                if (s_WHEELS_Surface[w] == 3)
                {
                    v2_WHEELS_Impulse_On_Wheel_In_World_Reference[w] += -CAR_Body.LinearVelocity * Config.f_SAND_impulse;
                }

                //Apply Impulse To Car
                CAR_Body.ApplyLinearImpulse(v2_WHEELS_Impulse_On_Wheel_In_World_Reference[w], v2_WHEELS_World_Position[w]);
                //CAR_Body.ApplyLinearImpulse(v2_WHEELS_Impulse_On_Wheel_In_World_Reference[w]);
            }


            //Calculate Weight Distribution

            float f_rot_torque_longitudinal = 0.0f;
            float f_rot_torque_lateral = 0.0f;

            for (int w = 0; w < 4; w++)
            {
                f_rot_torque_longitudinal = v2_WHEELS_Force_On_Wheel_In_Car_Reference[w].X * f_CAR_CoG_Height;
                f_rot_torque_lateral = v2_WHEELS_Force_On_Wheel_In_Car_Reference[w].Y * f_CAR_CoG_Height;
            }
            float f_mg = f_CAR_Mass *g;
            float f_wheelbase = Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_height;
            float f_halfcarwidth = 0.5f * Config.f_car_collision_size_factor * Config.f_pixelwidth * Config.i_car_width;
       
            f_WHEEL_LOADS[0] = (0.5f * (1.0f - f_CAR_MassDistribution_Rear) * f_mg) - (f_rot_torque_longitudinal / (f_wheelbase * f_CAR_MassDistribution_Rear)) + (f_rot_torque_lateral / f_halfcarwidth);
            f_WHEEL_LOADS[1] = (0.5f * (1.0f - f_CAR_MassDistribution_Rear) * f_mg) - (f_rot_torque_longitudinal / (f_wheelbase * f_CAR_MassDistribution_Rear)) - (f_rot_torque_lateral / f_halfcarwidth);
            f_WHEEL_LOADS[2] = (0.5f * f_CAR_MassDistribution_Rear * f_mg) + (f_rot_torque_longitudinal / (f_wheelbase * (1.0f -f_CAR_MassDistribution_Rear))) + (f_rot_torque_lateral / f_halfcarwidth);
            f_WHEEL_LOADS[3] = (0.5f * f_CAR_MassDistribution_Rear * f_mg) + (f_rot_torque_longitudinal / (f_wheelbase * (1.0f - f_CAR_MassDistribution_Rear))) - (f_rot_torque_lateral / f_halfcarwidth);

            //Calculate The Rotation of the Wheels
            switch (CAR_DriveType)
            {
                case Drive_Type.FR:

                    //ROAD TORQUE : FRONT
                    //---------------------------------------------------------------------------------

                    //Front Wheels - Torque from road must act on the wheel, but not change the sign of the velocity direction (slip versus road). Brakes must then slow the absolute rotation speed of the wheel
                    float f_torque_on_front_wheels = 0.0f;
                    f_torque_on_front_wheels -= v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[0].X * f_WHEELS_Radius[0];
                    f_torque_on_front_wheels -= v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[1].X * f_WHEELS_Radius[1];

                    float f_front_wheel_rotation_speed = f_WHEELS_AngularVelocity[0];
                    if ((f_torque_on_front_wheels >= 0.0f && v2_WHEELS_SlipVelocity[0].X >= 0.0f) || (f_torque_on_front_wheels < 0.0f && v2_WHEELS_SlipVelocity[0].X < 0.0f))
                    {
                        //Add the rotation force as in same direction
                        float f_acc_wheels = f_torque_on_front_wheels / (f_WHEELS_Inertia[0] + f_WHEELS_Inertia[1]);
                        f_front_wheel_rotation_speed += f_acc_wheels * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        float f_acc_wheels = f_torque_on_front_wheels / (f_WHEELS_Inertia[0] + f_WHEELS_Inertia[1]);
                        float f_acc_frame = f_acc_wheels * (float)gameTime.ElapsedGameTime.TotalSeconds;

                        if (v2_WHEELS_SlipVelocity[0].X < 0.0f)
                        {
                            if (f_acc_frame >= 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[0].X + f_acc_frame > 0.0f) f_acc_frame = -v2_WHEELS_SlipVelocity[0].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }
                        else
                        {
                            if (f_acc_frame < 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[0].X + f_acc_frame < 0.0f) f_acc_frame = -v2_WHEELS_SlipVelocity[0].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }

                        f_front_wheel_rotation_speed += f_acc_frame;
                    }

                    //ROAD TORQUE : REAR
                    //---------------------------------------------------------------------------------

                    //Driven Wheels - Torque from road must act on wheel, but not change the sign of the velocity direction (slip versus road). Brakes must then slow the absolute rotational speed of the wheel
                    float f_torque_on_drive_wheels = 0.0f;
                    f_torque_on_drive_wheels -= v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[2].X * f_WHEELS_Radius[2];
                    f_torque_on_drive_wheels -= v2_WHEELS_Force_On_Wheel_In_Wheel_Reference[3].X * f_WHEELS_Radius[3];

                    if ((f_torque_on_drive_wheels >= 0.0f && v2_WHEELS_SlipVelocity[2].X >= 0.0f) || (f_torque_on_drive_wheels < 0.0f && v2_WHEELS_SlipVelocity[2].X < 0.0f))
                    {
                        float f_rear_wheel_v = f_WHEELS_AngularVelocity[2];
                        float f_acc_rear_wheels = f_torque_on_drive_wheels / f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;
                        f_rear_wheel_v += f_acc_rear_wheels * (float)gameTime.ElapsedGameTime.TotalSeconds;

                        f_WHEELS_AngularVelocity[2] = f_rear_wheel_v;
                        f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];
                        f_CLUTCHPLATE_AngularVelocity = f_rear_wheel_v * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);

                        /*
                        //Add the rotation force as in same direction
                        float f_acc_clutch = (f_torque_on_drive_wheels / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio)) / (2.0f * f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia);
                        float f_acc_frame = f_acc_clutch * (float)gameTime.ElapsedGameTime.TotalSeconds;

                        f_CLUTCHPLATE_AngularVelocity += f_acc_frame;
                         */ 
                    }
                    else
                    {
                        float f_rear_wheel_v = f_WHEELS_AngularVelocity[2];
                        float f_acc_rear_wheels = f_torque_on_drive_wheels / f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;
                        float f_acc_wheel_frame = f_acc_rear_wheels * (float)gameTime.ElapsedGameTime.TotalSeconds;

                        if (v2_WHEELS_SlipVelocity[2].X < 0.0f)
                        {
                            if (f_acc_wheel_frame >= 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[2].X + f_acc_wheel_frame > 0.0f) f_acc_wheel_frame = -v2_WHEELS_SlipVelocity[2].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }
                        else
                        {
                            if (f_acc_wheel_frame < 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[2].X + f_acc_wheel_frame < 0.0f) f_acc_wheel_frame = -v2_WHEELS_SlipVelocity[2].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }

                        f_rear_wheel_v += f_acc_rear_wheels * (float)gameTime.ElapsedGameTime.TotalSeconds;

                        f_WHEELS_AngularVelocity[2] = f_rear_wheel_v;
                        f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];
                        f_CLUTCHPLATE_AngularVelocity = f_rear_wheel_v * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);

                        
                        /*
                        float f_acc_clutch = (f_torque_on_drive_wheels / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio)) / (2.0f * f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia);
                        float f_acc_frame = f_acc_clutch * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        float f_acc_wheel_frame = f_acc_frame * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);
                        if (v2_WHEELS_SlipVelocity[2].X < 0.0f)
                        {
                            if (f_acc_frame >= 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[2].X + f_acc_frame > 0.0f) f_acc_frame = -v2_WHEELS_SlipVelocity[2].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }
                        else
                        {
                            if (f_acc_frame < 0.0f)
                            {
                                if (v2_WHEELS_SlipVelocity[2].X + f_acc_frame < 0.0f) f_acc_frame = -v2_WHEELS_SlipVelocity[2].X;
                            }
                            else
                            {
                                //Shouldn't get here
                                float a;
                            }
                        }

                        f_CLUTCHPLATE_AngularVelocity += f_acc_frame;
                        */
                    }

                    //Apply the brakes in a similar fashion

                    //BRAKE TORQUE : FRONT
                    //---------------------------------------------------------------------------------

                    //Update Driven Wheel Speed
                    f_WHEELS_AngularVelocity[0] = f_front_wheel_rotation_speed;
                    f_WHEELS_AngularVelocity[1] = f_WHEELS_AngularVelocity[0];

                    float f_direction_wheel = f_front_wheel_rotation_speed / Math.Abs(f_front_wheel_rotation_speed);

                    //Can model as one wheel, as two wheel would be double inertia, double force. as linear can divide by two
                    float brake_force = (f_BRAKE * (1.0f - f_BRAKE_bias_rear)) * (f_BRAKE_base_force + f_BRAKE_Slip_Friction.Calculate_Slip_Value(Math.Abs(f_front_wheel_rotation_speed)));
                    float brake_acc = (brake_force * f_WHEELS_Radius[0]) / (f_WHEELS_Inertia[0] + f_WHEELS_Inertia[1]);
                    float wheel_delta_v = brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;

                    if (wheel_delta_v > Math.Abs(f_front_wheel_rotation_speed))
                    {
                        //Stop the wheels!
                        f_WHEELS_AngularVelocity[0] = 0.0f;
                        f_WHEELS_AngularVelocity[1] = f_WHEELS_AngularVelocity[0];
                    }
                    else
                    {
                        //Add the force
                        if (f_front_wheel_rotation_speed >= 0.0f)
                        {
                            f_front_wheel_rotation_speed -= wheel_delta_v;
                        }
                        else
                        {
                            f_front_wheel_rotation_speed += wheel_delta_v;
                        }
                    }

                    //Update Driven Wheel Speed
                    f_WHEELS_AngularVelocity[0] = f_front_wheel_rotation_speed;
                    f_WHEELS_AngularVelocity[1] = f_WHEELS_AngularVelocity[0];


                    //BRAKE TORQUE : REAR
                    //---------------------------------------------------------------------------------

                    //Update Driven Wheel Speed
                    //f_WHEELS_AngularVelocity[2] = f_CLUTCHPLATE_AngularVelocity / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);
                    //f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];

                    float f_rear_wheel_rotation_speed = f_WHEELS_AngularVelocity[2]; //Should be the same as 3

                    f_direction_wheel = f_rear_wheel_rotation_speed / Math.Abs(f_rear_wheel_rotation_speed);

                    //Can model as one wheel, as two wheel would be double inertia, double force. as linear can divide by two
                    brake_force = (f_BRAKE * f_BRAKE_bias_rear) * (f_BRAKE_base_force + f_BRAKE_Slip_Friction.Calculate_Slip_Value(Math.Abs(f_rear_wheel_rotation_speed)));
                    brake_acc = (brake_force * f_WHEELS_Radius[2]) / f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;
                    wheel_delta_v = brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;

                    //brake_force = (f_BRAKE * f_BRAKE_bias_rear) * f_BRAKE_Slip_Friction.Calculate_Slip_Value(Math.Abs(f_rear_wheel_rotation_speed));
                    //brake_acc = ((brake_force * f_WHEELS_Radius[2]) / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio)) / f_DRIVENWHEELANDDRIVETRAIN_RotationalInertia;
                    //wheel_delta_v = (brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds) / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);


                    if (wheel_delta_v > Math.Abs(f_rear_wheel_rotation_speed))
                    {
                        //Stop the wheels!
                        f_rear_wheel_rotation_speed = 0.0f;
                        //f_CLUTCHPLATE_AngularVelocity = 0.0f;
                    }
                    else
                    {
                        //Add the force
                        if (f_rear_wheel_rotation_speed >= 0.0f)
                        {
                            //f_CLUTCHPLATE_AngularVelocity -= brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                            f_rear_wheel_rotation_speed -= brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        }
                        else
                        {
                            //f_CLUTCHPLATE_AngularVelocity += brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                            f_rear_wheel_rotation_speed += brake_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        }
                    }

                    //Update Driven Wheel Speed
                    //f_WHEELS_AngularVelocity[2] = f_CLUTCHPLATE_AngularVelocity / (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);
                    //f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];

                    f_WHEELS_AngularVelocity[2] = f_rear_wheel_rotation_speed;
                        f_WHEELS_AngularVelocity[3] = f_WHEELS_AngularVelocity[2];
                        f_CLUTCHPLATE_AngularVelocity = f_rear_wheel_rotation_speed * (f_TRANS_GearRatios[i_TRANS_Gear] * f_TRANS_DifferentialRatio);

                    break; //END OF FR
            }

            //Update Wheel Orientation
            for (int w = 0; w < 4; w++)
            {
                f_WHEELS_Orientation[w] += f_WHEELS_AngularVelocity[w] * (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (f_WHEELS_Orientation[w] >= MathHelper.TwoPi)
                {
                    bool b_pass = false;
                    while (!b_pass)
                    {
                        f_WHEELS_Orientation[w] -= MathHelper.TwoPi;
                        if (f_WHEELS_Orientation[w] < MathHelper.TwoPi)
                            b_pass = true;
                    }
                }

                if (f_WHEELS_Orientation[w] < 0.0f)
                {
                    bool b_pass = false;
                    while (!b_pass)
                    {
                        f_WHEELS_Orientation[w] += MathHelper.TwoPi;
                        if (f_WHEELS_Orientation[w] >= 0.0f)
                            b_pass = true;
                    }
                }
            }

            //Broken Reverse
            if (Config.states_input[i_Index].b_Reverse)
            {
                Vector2 v2_impulse = -Vector2.UnitX * Config.f_ReverseForce;
                v2_impulse = Vector2.Transform(v2_impulse, Matrix.CreateRotationZ(CAR_Body.Rotation));
                CAR_Body.ApplyLinearImpulse(v2_impulse);
            }
            //Update Actual speed indications
            CalculateSpeed();

            //Draw some messages
            Config.CarDiagnosticHuds[i_Index].Messages.Add(new string[] { "Wheel Angular V :", f_WHEELS_AngularVelocity[0].ToString("0.0") + " " + f_WHEELS_AngularVelocity[1].ToString("0.0") + " " + f_WHEELS_AngularVelocity[2].ToString("0.0") + " " + f_WHEELS_AngularVelocity[3].ToString("0.0")  });
        }

        void CalculateSpeed()
        {
            //Speed of car, not wheels
            f_SPEED_MS = CAR_Body.LinearVelocity.Length();
            f_SPEED_MPH = (f_SPEED_MS * 3600.0f) / 1609.33f ;
        }
    }


}
