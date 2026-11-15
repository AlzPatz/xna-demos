using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace Car_Physics_Test
{
    public class Car
    {
        //Drive Type
        public enum Drive_Type { FR, FF, AW };
        public enum Transmission_Type { MT, AT };

        public Drive_Type car_driveType = Drive_Type.FR;
        public Transmission_Type car_transmissionType = Transmission_Type.MT;

        //Slip and Torque Curves

        //Engine and Fly Wheel
        public TorqueCurve torque_curve;

        //Clutch, Gearbox, Crankshaft and Differential
        public Frictional_Slip_Model clutch_torque_curve;

        //Driven Wheels
        public Frictional_Slip_Model drivenwheels_slip_frictional_force_curve;

        //Brakes
        public Frictional_Slip_Model brake_slip_frictional_force_curve;

        //Useful Maths
        /*
         * Torque = Inertia * AngularAcceleration
         * Inertia of a Cylinder = (Mass * radius ^ 2) / 2
         * 
         */

        //Engine
        public float engine_RPM;
        public int engine_RPM_Min = 1000;
        public int engine_RPM_Max = 8000;
        public float engine_InternalResistanceTorqueFactor = 0.05f; //Multiplied by RPM to give engine resistance

        //flywheel
        public float flywheel_mass = 10.0f;
        public float flywheel_radius = 0.10f;
        public float flywheel_inertia;
        public float flywheel_angularvelocity = 0.0f;

        public float flywheel_currentAppliedTorque;

        //drivetrain : gearbox, differential and driven wheels
        public int gears_current = 0;
        public int gears_numberof = 6;
        public float[] gears_ratios = { 2.66f, 1.78f, 1.30f, 1.0f, 0.74f, 0.50f };
        public float gears_differential_ratio = 3.42f;

        public float drivetrain_mass = 50.0f;
        public float drivetrain_theoreticalradius = 0.15f; //We are treating inertia of the wheels, gearbox etc as a solid cylinder for inertia calculations
        public float drivetrain_inertia;
        public float drivetrain_clutchplateangularvelocity = 0.0f;
        public float drivetrain_drivenwheelsangularvelocity = 0.0f;

        public float drivetrain_clutchplate_currentappliedtorque;

        //Wheels
        public float[] wheels_angularvelocity = new float[4] {0.0f, 0.0f, 0.0f, 0.0f}; // 0, 1 , 2 , 3 = FL, FR, BL, BR
        public float[] wheels_currentappliedrotationaltorque = new float[4];
        public Vector2[] wheels_roadslipvelocity = new Vector2[4];
        public Vector2[] wheels_roadslipforcevector = new Vector2[4];
        public float wheels_mass = 15.0f;
        public float wheels_inertia; //Individual wheel mass and inertia used when calculated rotation of non-driven wheels
        public float wheels_radius = 0.25f;
        public Vector2[] wheels_position_relative_to_car_point_position = new Vector2[4];

        public float[] wheels_distance_from_car_point_position = new float[4];
        public float[] wheels_angular_transform_for_carbody_torque_calculation = new float[4];

        //Car Control Variables
        public float car_throttle = 0.0f;
        public float car_steering = 0.0f;
        public float car_steering_maxturnangle = (float)Math.PI / 4.0f;
        public float car_clutch = 1.0f;
        public float car_braking = 0.0f;

        //Car Dynamic and Dimensions Variables
        public float car_mass = 1500.0f;
        public float car_idealised_radius_for_inertia_calculation = 2.4f;
        public float car_inertia;
        public Vector2 car_velocity = Vector2.Zero;
        public Vector2 car_position = new Vector2(400.0f, 240f);
        public float car_angularvelocity = 0.0f;
        public float car_direction = 0.0f;

        //Car speed variables
        public float car_speed;
        public float car_speed_in_MPH;
        public float car_speed_of_driven_wheels_in_MPH;

        //Constructor
        public Car()
        {
            //Set Starting RPM
            engine_RPM = engine_RPM_Min * 2;

            //Define Torque Curve for Engine
            torque_curve = new TorqueCurve(10, 400.0f, 1000.0f, 800.0f, engine_RPM_Min, 6000, engine_RPM_Max, Math.PI / 4.0);

            //Define Frictional Torque Curve for Flywheel -> Clutch
            clutch_torque_curve = new Frictional_Slip_Model(500.0f, 250.0f, 50.0f, 2, 100);

            //Define Frictional Force Curve for wheels
            drivenwheels_slip_frictional_force_curve = new Frictional_Slip_Model(1000.0f, 500.0f, 50.0f, 2, 100);

            //Define Frictional Force Curve for Brakes
            brake_slip_frictional_force_curve = new Frictional_Slip_Model(80.0f, 50.0f, 25.0f, 2, 50);

            //Calculate Inertia Values
            flywheel_inertia = (flywheel_mass * (flywheel_radius * flywheel_radius)) / 2.0f;
            drivetrain_inertia = (drivetrain_mass * (drivetrain_theoreticalradius * drivetrain_theoreticalradius)) / 2.0f; //Treat whole drive train and driven wheel as theoretical cylinder for inertia calculations
            car_inertia = (car_mass * (car_idealised_radius_for_inertia_calculation * car_idealised_radius_for_inertia_calculation)) / 2.0f;
            wheels_inertia = (wheels_mass * (wheels_radius * wheels_radius)) / 2.0f;

            //Calculate initial flywheel angular velocity from RPM
            flywheel_angularvelocity = angularvelocity_from_RPM(engine_RPM);

            //Assign the Vectors that describe the location of the wheels relative to the point position of the car. Also assume to be the centre of mass
            wheels_position_relative_to_car_point_position[0] = new Vector2(-0.9f, -1.8f);
            wheels_position_relative_to_car_point_position[1] = new Vector2(+0.9f, -1.8f);
            wheels_position_relative_to_car_point_position[2] = new Vector2(-0.9f, +1.8f);
            wheels_position_relative_to_car_point_position[3] = new Vector2(+0.9f, +1.8f);

            //Calculate values required for calculating torque induced by force on car tires. For front wheels we add an additional wheel turning angle in calculation later
            for(int i = 0; i < 4; i++)
            {
                wheels_distance_from_car_point_position[i] = wheels_position_relative_to_car_point_position[i].Length();
                switch (i)
                {
                    case 0:
                        //Front Left Wheel
                        wheels_angular_transform_for_carbody_torque_calculation[i] = -(float)(Math.Atan(wheels_position_relative_to_car_point_position[i].Y / wheels_position_relative_to_car_point_position[i].X) + (Math.PI / 2.0));
                        break;
                    case 1:
                        //Front Right Wheel
                        wheels_angular_transform_for_carbody_torque_calculation[i] = +(float)(Math.Atan(wheels_position_relative_to_car_point_position[i].Y / wheels_position_relative_to_car_point_position[i].X) + (Math.PI / 2.0));
                        break;
                    case 2:
                        //Rear Left Wheel
                        wheels_angular_transform_for_carbody_torque_calculation[i] = -(float)(Math.Atan(wheels_position_relative_to_car_point_position[i].X / wheels_position_relative_to_car_point_position[i].Y));
                        break;
                    case 3:
                        //Rear Right Wheel
                        wheels_angular_transform_for_carbody_torque_calculation[i] = +(float)(Math.Atan(wheels_position_relative_to_car_point_position[i].X / wheels_position_relative_to_car_point_position[i].Y));
                        break;
                }
            }
        }

        //Update
        public void Update(GameTime gameTime)
        {
            //Engine, Flywheel
            //-------------------------------------------------------------------------------------------

            //TO DO have to include idle control in here somewhere

            //Calculate Torque on Flywheel (from engine torque/resistance and from clutch slip)
            flywheel_currentAppliedTorque = 0.0f;
            
            //Calculating Torque from the Engine
            car_braking = 0.0f;
            if (car_throttle == 0.0f)
            {
                //Apply deceleration force due to engine retardation or whatever its called
                flywheel_currentAppliedTorque -= engine_RPM * engine_InternalResistanceTorqueFactor;
            }
            else if (car_throttle > 0.0f)
            {
                float torque_from_engine = torque_curve.Calculate_Engine_Torque(engine_RPM, true, true);
                if (torque_from_engine != 0.0f)
                    flywheel_currentAppliedTorque += car_throttle * torque_curve.Calculate_Engine_Torque(engine_RPM, true, true);
                else
                    flywheel_currentAppliedTorque -= engine_RPM * engine_InternalResistanceTorqueFactor;
            }
            else //In the negative, this is braking 
            {
                car_braking = -car_throttle;
            }

            //Calculating Torque from Clutch plate slip
            float clutchplate_slip = flywheel_angularvelocity - drivetrain_clutchplateangularvelocity;
            flywheel_currentAppliedTorque -= car_clutch * clutch_torque_curve.Calculate_Slip_Value(clutchplate_slip);

            //Update angular velocity of flywheel
            float flywheel_acc = (flywheel_currentAppliedTorque / flywheel_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
            flywheel_angularvelocity += flywheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
            
            //Update RPM number
            //Temporary Limit on low rpm, i.e. do not drop below zero
            //if (flywheel_angularvelocity < 0.0f) flywheel_angularvelocity = 0.0f;
            //engine_RPM = RPM_from_angularvelocity(flywheel_angularvelocity);


            if (flywheel_angularvelocity < (float)(Math.PI * 2.0 * 1000.0 / 60.0)) flywheel_angularvelocity = (float)(Math.PI * 2.0 * 1000.0 / 60.0);
            engine_RPM = RPM_from_angularvelocity(flywheel_angularvelocity);

            //Clutch, Gearbox and Driven Wheels
            //-------------------------------------------------------------------------------------------

            //With the new angular velocity of the flywheel against the clutch plate, let's work out the acceleration load on the drive train

            //FOR NOW: Continue to use the original slip/torque between the clutch plate and the flywheel
            //clutchplate_slip = flywheel_angularvelocity - drivetrain_clutchplateangularvelocity;
            drivetrain_clutchplate_currentappliedtorque = car_clutch * clutch_torque_curve.Calculate_Slip_Value(clutchplate_slip);

            Vector2 car_relative_slip = car_velocity; //Car relative slip is the velocity of the centre point of the car relative to its own reference frame
            car_relative_slip = Vector2.Transform(car_relative_slip, Matrix.CreateRotationZ(-car_direction)); //hence we rotate the car_velocity vector by car direction

            //Calculate the slip velocity vectors for each wheel, taking into account the angle of the car and the angle of the steerin (front) wheels
            //Vector to tanslate the rotation of the wheels into a cartesian motion
            Vector2 wheel_relative_slip; //Holds the relative slip of the wheels in the reference frame of the car centre point
            Vector2 rotational_wheel_slip; //Used to calculate the rotational portion of the wheel slip
            float wheel_tangential_speed; //Used in the above calculation as the tangential speed of the wheel as the car rotates
            //Eventually, wheels_roadslipvelocity holds the relative road slip vector in the reference frame of each wheel, accounting for steering angle
            for (int i = 0; i < 4; i++)
            {
                switch (i)
                {
                    case 0: //Front Left
                        wheel_tangential_speed = car_angularvelocity * wheels_distance_from_car_point_position[0];
                        rotational_wheel_slip = new Vector2(-(float)Math.Sin(car_direction), (float)Math.Cos(car_direction)) * wheel_tangential_speed;
                        wheel_relative_slip = rotational_wheel_slip + car_relative_slip;
                        wheels_roadslipvelocity[0] = -Vector2.Transform(wheel_relative_slip, Matrix.CreateRotationZ(-(car_steering * car_steering_maxturnangle)));
                        wheels_roadslipvelocity[0] += new Vector2(0, wheels_angularvelocity[0] * wheels_radius);
                        break;
                    case 1: //Front Right
                        wheel_tangential_speed = car_angularvelocity * wheels_distance_from_car_point_position[1];
                        rotational_wheel_slip = new Vector2(-(float)Math.Sin(car_direction), (float)Math.Cos(car_direction)) * wheel_tangential_speed;
                        wheel_relative_slip = rotational_wheel_slip + car_relative_slip;
                        wheels_roadslipvelocity[1] = -Vector2.Transform(wheel_relative_slip, Matrix.CreateRotationZ(-(car_steering * car_steering_maxturnangle)));
                        wheels_roadslipvelocity[1] += new Vector2(0, wheels_angularvelocity[1] * wheels_radius);
                        break;
                    case 2: //Back Left
                        wheel_tangential_speed = car_angularvelocity * wheels_distance_from_car_point_position[2];
                        rotational_wheel_slip = new Vector2(-(float)Math.Sin(car_direction), (float)Math.Cos(car_direction)) * wheel_tangential_speed;
                        wheel_relative_slip = rotational_wheel_slip + car_relative_slip;
                        wheels_roadslipvelocity[2] = -wheel_relative_slip + new Vector2(0, wheels_angularvelocity[2] * wheels_radius);
                        break;
                    case 3: //Back Right
                        wheel_tangential_speed = car_angularvelocity * wheels_distance_from_car_point_position[3];
                        rotational_wheel_slip = new Vector2(-(float)Math.Sin(car_direction), (float)Math.Cos(car_direction)) * wheel_tangential_speed;
                        wheel_relative_slip = rotational_wheel_slip + car_relative_slip;
                        wheels_roadslipvelocity[3] = -car_relative_slip + new Vector2(0, wheels_angularvelocity[3] * wheels_radius);
                        break;
                }
            }

            //Calculate the force vectors due to wheel slip for each wheel
            Vector2 unit_vector = new Vector2();
            for (int i = 0; i < 4; i++)
            {
                unit_vector = wheels_roadslipvelocity[i];
                if(unit_vector != Vector2.Zero) unit_vector.Normalize();
                wheels_roadslipforcevector[i] = unit_vector * drivenwheels_slip_frictional_force_curve.Calculate_Slip_Value(wheels_roadslipvelocity[i].Length());
                wheels_currentappliedrotationaltorque[i] = wheels_roadslipforcevector[i].Y * wheels_radius;
                //Apply the torque from the brakes
                wheels_currentappliedrotationaltorque[i] -= car_braking * (brake_slip_frictional_force_curve.Calculate_Slip_Value(wheels_angularvelocity[i] * wheels_radius) * wheels_radius);
            }


            switch (car_driveType)
            {
                case Drive_Type.AW:
                    for (int i = 0; i < 4; i++)
                    {
                        drivetrain_clutchplate_currentappliedtorque -= wheels_currentappliedrotationaltorque[i] / (gears_ratios[gears_current] * gears_differential_ratio);
                    }
                    break;

                case Drive_Type.FF:
                    for (int i = 0; i <2; i++)
                    {
                        drivetrain_clutchplate_currentappliedtorque -= wheels_currentappliedrotationaltorque[i] / (gears_ratios[gears_current] * gears_differential_ratio);
                    }
                    break;

                case Drive_Type.FR:
                    for (int i =2; i < 4; i++)
                    {
                        drivetrain_clutchplate_currentappliedtorque -= wheels_currentappliedrotationaltorque[i] / (gears_ratios[gears_current] * gears_differential_ratio);
                    }
                    break;
            }

            //Update the rotational speed of the drivetrain at the clutch end
            float drivetrain_acc = (drivetrain_clutchplate_currentappliedtorque / drivetrain_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
            drivetrain_clutchplateangularvelocity += drivetrain_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
            drivetrain_drivenwheelsangularvelocity = drivetrain_clutchplateangularvelocity / (gears_ratios[gears_current] * gears_differential_ratio);


            //Update the rotational angular velocity of the wheels
            float wheel_acc;
            switch (car_driveType)
            {
                case Drive_Type.AW:
                    for (int i = 0; i < 4; i++)
                    {
                        wheels_angularvelocity[i] = drivetrain_drivenwheelsangularvelocity;
                    }
                    break;

                case Drive_Type.FF:
                    for (int i = 0; i < 2; i++)
                    {
                        wheels_angularvelocity[i] = drivetrain_drivenwheelsangularvelocity;
                    }

                    //Rear Wheels
                    wheel_acc = (-wheels_currentappliedrotationaltorque[2] / wheels_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheels_angularvelocity[2] += wheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheel_acc = (-wheels_currentappliedrotationaltorque[3] / wheels_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheels_angularvelocity[3] += wheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    break;

                case Drive_Type.FR:
                    for (int i = 2; i < 4; i++)
                    {
                        wheels_angularvelocity[i] = drivetrain_drivenwheelsangularvelocity;
                    }

                    //Front Wheels
                    wheel_acc = (-wheels_currentappliedrotationaltorque[0] / wheels_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheels_angularvelocity[0] += wheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheel_acc = (-wheels_currentappliedrotationaltorque[1] / wheels_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    wheels_angularvelocity[1] += wheel_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
                    break;
            }

            //Calculate the overall forces on the car, including the rotational forces

            //Forces, acceleration and velocity
            Vector2 car_acc;
            car_acc = ((Vector2.Transform(wheels_roadslipforcevector[0], Matrix.CreateRotationZ(car_direction + (car_steering * car_steering_maxturnangle)))
                + Vector2.Transform(wheels_roadslipforcevector[1], Matrix.CreateRotationZ(car_direction + (car_steering * car_steering_maxturnangle)))
                + Vector2.Transform(wheels_roadslipforcevector[2], Matrix.CreateRotationZ(car_direction))
                + Vector2.Transform(wheels_roadslipforcevector[3], Matrix.CreateRotationZ(car_direction))) / car_mass) * (float)gameTime.ElapsedGameTime.TotalSeconds;
            car_velocity += car_acc * (float)gameTime.ElapsedGameTime.TotalSeconds;
            car_position += car_velocity * (float)gameTime.ElapsedGameTime.TotalSeconds;
              
 
           /*
            //Rotational forces
            float rotational_torque_on_car;
            rotational_torque_on_car =
                      (-(Vector2.Transform(wheels_roadslipforcevector[0], Matrix.CreateRotationZ(wheels_angular_transform_for_carbody_torque_calculation[0] + (car_steering * car_steering_maxturnangle))).X * wheels_distance_from_car_point_position[0]))
                    + (-(Vector2.Transform(wheels_roadslipforcevector[1], Matrix.CreateRotationZ(wheels_angular_transform_for_carbody_torque_calculation[1] + (car_steering * car_steering_maxturnangle))).X * wheels_distance_from_car_point_position[1]))
                    + (-(Vector2.Transform(wheels_roadslipforcevector[2], Matrix.CreateRotationZ(wheels_angular_transform_for_carbody_torque_calculation[2])).X * wheels_distance_from_car_point_position[2]))
                    + (-(Vector2.Transform(wheels_roadslipforcevector[3], Matrix.CreateRotationZ(wheels_angular_transform_for_carbody_torque_calculation[3])).X * wheels_distance_from_car_point_position[3]));

            car_angularvelocity += (rotational_torque_on_car /car_inertia) * (float)gameTime.ElapsedGameTime.TotalSeconds;
            car_direction += car_angularvelocity * (float)gameTime.ElapsedGameTime.TotalSeconds;
            */

            //Keep car direction with in the 0 to 2PI 0 to 360 degrees range
            if(car_direction > (float)Math.PI * 2.0f) car_direction -= (float)Math.PI * 2.0f;
            if (car_direction < 0.0f) car_direction += (float)Math.PI * 2.0f;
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
    }
    
    //CLASS : FRICTIONAL SLIP MODEL - Used to model torque/force from slipping of Clutch plates and Tyre slip
    public class Frictional_Slip_Model
    {
        public float slip_angular_velocity_at_max_torque;
        public float slip_angular_velocity_step;

        public int slip_angular_velocity_multiple_at_baseline_torque;

        public float torque_max;
        public float torque_baseline;

        public int number_of_divisions_to_max_torque;
        public int number_of_divisions_total;

        public float[] frictional_torque_curve;

        public Frictional_Slip_Model(float maxTorque, float baselineTorque, float slipAtMaxTorque, int slipMultipleAtBaselineTorque, int numberDivisionsToMaxTorque)
        {
            slip_angular_velocity_at_max_torque = slipAtMaxTorque;
            slip_angular_velocity_multiple_at_baseline_torque = slipMultipleAtBaselineTorque;
            torque_max = maxTorque;
            torque_baseline = baselineTorque;
            number_of_divisions_to_max_torque = numberDivisionsToMaxTorque;
            number_of_divisions_total = number_of_divisions_to_max_torque * slip_angular_velocity_multiple_at_baseline_torque;

            frictional_torque_curve = new float[number_of_divisions_total];

            //Calculation of Torque up until maximum torque
            float step_ex = 1.0f / (1.0f * number_of_divisions_to_max_torque);
            for (int i = 0; i < number_of_divisions_to_max_torque; i++)
            {
                float scaled_value = ((float)Math.Exp((double)(i * step_ex)) - 1.0f) / ((float)Math.Exp(1.0) - 1.0f);
                frictional_torque_curve[i] = torque_max * scaled_value;
            }

            int number_divisions_in_decay = number_of_divisions_total - number_of_divisions_to_max_torque;
            float step_decay = ((float)Math.PI / 2.0f) / (1.0f * number_divisions_in_decay);
            for (int j = number_of_divisions_to_max_torque; j < number_of_divisions_total; j++)
            {
                float scaled_value = 1.0f - (float)Math.Sin((j-number_of_divisions_to_max_torque) * step_decay);
                frictional_torque_curve[j] = torque_baseline + (scaled_value * (torque_max - torque_baseline));
            }

            slip_angular_velocity_step = slip_angular_velocity_at_max_torque / (1.0f * number_of_divisions_to_max_torque);

            /*
            for (int i = 0; i < number_of_divisions_total; i++)
            {
                System.Diagnostics.Debug.WriteLine(frictional_torque_curve[i].ToString());
            }
             */ 
        }

        public float Calculate_Slip_Value(float slip_velocity)
        {
            bool negative_slip;
            if (slip_velocity >= 0.0f) negative_slip = false;
            else negative_slip = true;

            float slip_to_use;
            if (negative_slip) slip_to_use = slip_velocity * -1.0f;
            else slip_to_use = slip_velocity;

            float array_point = slip_to_use / slip_angular_velocity_step;
            int min_point = (int)array_point;
            int max_point = (int)array_point + 1;

            if (min_point > number_of_divisions_total - 2)
            {
                if (negative_slip)
                    return -torque_baseline;
                else return torque_baseline;
            }
            else
            {
                if (negative_slip)
                    return -(frictional_torque_curve[min_point] + ((frictional_torque_curve[max_point] - frictional_torque_curve[min_point]) * (array_point - min_point)));
                else return frictional_torque_curve[min_point] + ((frictional_torque_curve[max_point] - frictional_torque_curve[min_point]) * (array_point - min_point));
            }
        }
    }

    //CLASS : TORQUE CURVE
    public class TorqueCurve
    {
        public int RPM_step;
        public int RPM_range;

        public int RPM_min;
        public int RPM_max;

        public int number_Torque_Points;

        public float[] Torque_Curve;

        //Modelling Torque Curve as two partial sin waves segments
        public TorqueCurve(int RPM_Step, float TorqueAtMinRPM, float maxTorque, float TorqueAtMaxRPM,
                           int minRPM, int maxTorqueRPM, int maxRPM, double radianAngleAtMinRPM)
        {
            RPM_step = RPM_Step;
            RPM_range = maxRPM - minRPM;
            RPM_min = minRPM;
            RPM_max = maxRPM;

            number_Torque_Points = (RPM_range / RPM_step) + 1;

            int firstRPMRange = maxTorqueRPM - minRPM;
            //System.Diagnostics.Debug.WriteLine(firstRPMRange.ToString());
            int secondRPMRange = maxRPM - maxTorqueRPM;
            //System.Diagnostics.Debug.WriteLine(secondRPMRange.ToString());

            Torque_Curve = new float[number_Torque_Points];

            double rads = (Math.PI / 2.0) - radianAngleAtMinRPM;
            double rad_step = rads / (1.0 * (firstRPMRange / RPM_step));

            float min_factor = (float)Math.Sin(radianAngleAtMinRPM);
            float max_factor = 1.0f;
            float diff_factor = max_factor - min_factor;

            float torque_change = maxTorque - TorqueAtMinRPM;

            float torque_scaler = torque_change / diff_factor;

            float base_torque = TorqueAtMinRPM - ((torque_scaler) * (float)Math.Sin(radianAngleAtMinRPM));

            //Set up the first half of the torque curve
            for (int i = 0; i < (firstRPMRange / RPM_step); i++)
            {
                Torque_Curve[i] = base_torque + ((torque_scaler) * ((float)Math.Sin((double)(radianAngleAtMinRPM + (i * rad_step)))));
            }

            rad_step = rads / (1.0 * (secondRPMRange / RPM_step));

            torque_change = maxTorque - TorqueAtMaxRPM;
            torque_scaler = torque_change / diff_factor;

            base_torque = TorqueAtMaxRPM - ((torque_scaler) * (float)Math.Sin(radianAngleAtMinRPM));

            //Set up second half of the Torque curve
            for (int i = firstRPMRange / RPM_step; i < (RPM_range / RPM_step)+1; i++)
            {
                Torque_Curve[i] = base_torque + ((torque_scaler) * (float)Math.Sin((Math.PI / 2.0) - ((i - (firstRPMRange / RPM_step)) * rad_step)));
            }

            /*
            //Check Torque Curve by writing it to the console
            for (int i = 0; i < number_Torque_Points; i++)
            {
                System.Diagnostics.Debug.WriteLine("Torque at point: " + i.ToString() + ", RPM: " + (minRPM + (i * RPM_step)).ToString() + " = " + Torque_Curve[i].ToString()); ;
            }

            //Check Torque interpolation
            System.Diagnostics.Debug.WriteLine("Torque at 999.99 = " + Calculate_Engine_Torque(999.99f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 1000.0 = " + Calculate_Engine_Torque(1000.00f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 8000.01 = " + Calculate_Engine_Torque(8000.01f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 8000.00 = " + Calculate_Engine_Torque(8000.00f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 3033.21 = " + Calculate_Engine_Torque(3033.21f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 6005.34 = " + Calculate_Engine_Torque(6005.34f, true, true).ToString());
            System.Diagnostics.Debug.WriteLine("Torque at 7998.75 = " + Calculate_Engine_Torque(7998.75f, true, true).ToString());
            */
        }

        //Method to return the Torque for a certain RPM, using linear interpolation between fixed pre-Calc'd Torque Points in an array
        public float Calculate_Engine_Torque(float RPM, bool return_zero_below_min_RPM, bool return_zero_above_max_RPM)
        {
            if (RPM < (1.0f * RPM_min))
            {
                if (return_zero_below_min_RPM) return 0.0f;
                else return Torque_Curve[0];
            }
            else if (RPM > (1.0f * RPM_max))
            {
                if (return_zero_above_max_RPM) return 0.0f;
                else return Torque_Curve[number_Torque_Points - 1];
            }
            else
            {
                float f_index = ((RPM - RPM_min) / (1.0f * (RPM_max - RPM_min))) * (1.0f * (number_Torque_Points-1));
                int i_index_low = (int)f_index; //int rounding always chops off the decimal part of the float
                if (i_index_low == number_Torque_Points - 1) return Torque_Curve[number_Torque_Points - 1];
                else
                {
                    int i_index_high = i_index_low + 1;
                    return Torque_Curve[i_index_low] + ((f_index - (float)i_index_low) * (Torque_Curve[i_index_high] - Torque_Curve[i_index_low])); 
                }
            }
        }
    }
}
