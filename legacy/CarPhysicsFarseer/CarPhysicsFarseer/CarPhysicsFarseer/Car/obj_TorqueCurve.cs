using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CarPhysicsFarseer
{
    public class obj_TorqueCurve
    {
        public int i_RPM_step;
        public int i_RPM_range;

        public int i_RPM_min;
        public int i_RPM_max;

        public int i_number_Torque_Points;

        public float[] Torque_Curve;

        //Modelling Torque Curve as two partial sin waves segments
        public obj_TorqueCurve(int RPM_Step, float TorqueAtMinRPM, float maxTorque, float TorqueAtMaxRPM,
                           int minRPM, int maxTorqueRPM, int maxRPM, double radianAngleAtMinRPM)
        {
            i_RPM_step = RPM_Step;
            i_RPM_range = maxRPM - minRPM;
            i_RPM_min = minRPM;
            i_RPM_max = maxRPM;

            i_number_Torque_Points = (i_RPM_range / i_RPM_step) + 1;

            int firstRPMRange = maxTorqueRPM - minRPM;
            //System.Diagnostics.Debug.WriteLine(firstRPMRange.ToString());
            int secondRPMRange = maxRPM - maxTorqueRPM;
            //System.Diagnostics.Debug.WriteLine(secondRPMRange.ToString());

            Torque_Curve = new float[i_number_Torque_Points];

            double rads = (Math.PI / 2.0) - radianAngleAtMinRPM;
            double rad_step = rads / (1.0 * (firstRPMRange / i_RPM_step));

            float min_factor = (float)Math.Sin(radianAngleAtMinRPM);
            float max_factor = 1.0f;
            float diff_factor = max_factor - min_factor;

            float torque_change = maxTorque - TorqueAtMinRPM;

            float torque_scaler = torque_change / diff_factor;

            float base_torque = TorqueAtMinRPM - ((torque_scaler) * (float)Math.Sin(radianAngleAtMinRPM));

            //Set up the first half of the torque curve
            for (int i = 0; i < (firstRPMRange / i_RPM_step); i++)
            {
                Torque_Curve[i] = base_torque + ((torque_scaler) * ((float)Math.Sin((double)(radianAngleAtMinRPM + (i * rad_step)))));
            }

            rad_step = rads / (1.0 * (secondRPMRange / i_RPM_step));

            torque_change = maxTorque - TorqueAtMaxRPM;
            torque_scaler = torque_change / diff_factor;

            base_torque = TorqueAtMaxRPM - ((torque_scaler) * (float)Math.Sin(radianAngleAtMinRPM));

            //Set up second half of the Torque curve
            for (int i = firstRPMRange / i_RPM_step; i < (i_RPM_range / i_RPM_step) + 1; i++)
            {
                Torque_Curve[i] = base_torque + ((torque_scaler) * (float)Math.Sin((Math.PI / 2.0) - ((i - (firstRPMRange / i_RPM_step)) * rad_step)));
            }

            /*
            //Check Torque Curve by writing it to the console
            for (int i = 0; i < i_number_Torque_Points; i++)
            {
                System.Diagnostics.Debug.WriteLine(i.ToString());
            }
            System.Diagnostics.Debug.WriteLine("-----------");
            for (int i = 0; i < i_number_Torque_Points; i++)
            {
                System.Diagnostics.Debug.WriteLine(Torque_Curve[i].ToString());
            }
             */ 
        }

        //Method to return the Torque for a certain RPM, using linear interpolation between fixed pre-Calc'd Torque Points in an array
        public float Calculate_Engine_Torque(float RPM, bool return_zero_below_min_RPM, bool return_zero_above_max_RPM)
        {
            if (RPM < (1.0f * i_RPM_min))
            {
                if (return_zero_below_min_RPM) return 0.0f;
                else return Torque_Curve[0];
            }
            else if (RPM > (1.0f * i_RPM_max))
            {
                if (return_zero_above_max_RPM) return 0.0f;
                else return Torque_Curve[i_number_Torque_Points - 1];
            }
            else
            {
                float f_index = ((RPM - i_RPM_min) / (1.0f * (i_RPM_max - i_RPM_min))) * (1.0f * (i_number_Torque_Points - 1));
                int i_index_low = (int)f_index; //int rounding always chops off the decimal part of the float
                if (i_index_low == i_number_Torque_Points - 1) return Torque_Curve[i_number_Torque_Points - 1];
                else
                {
                    int i_index_high = i_index_low + 1;
                    return Torque_Curve[i_index_low] + ((f_index - (float)i_index_low) * (Torque_Curve[i_index_high] - Torque_Curve[i_index_low]));
                }
            }
        }
    }
}
