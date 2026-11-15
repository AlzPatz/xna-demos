using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CarPhysicsFarseer
{
    public class obj_FrictionSlipModel
    {
        public float slip_angular_velocity_at_max_torque;
        public float slip_angular_velocity_step;

        public int slip_angular_velocity_multiple_at_baseline_torque;

        public float torque_max;
        public float torque_baseline;

        public int number_of_divisions_to_max_torque;
        public int number_of_divisions_total;

        public float[] frictional_torque_curve;

        public obj_FrictionSlipModel(float maxTorque, float baselineTorque, float slipAtMaxTorque, int slipMultipleAtBaselineTorque, int numberDivisionsToMaxTorque)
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
                float scaled_value = 1.0f - (float)Math.Sin((j - number_of_divisions_to_max_torque) * step_decay);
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
}
