using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TestTorque
{
    class Program
    {
        static void Main(string[] args)
        {
            CarClass C = new CarClass();

            for (int i = 0; i < 6001; i++)
            {
                System.Diagnostics.Debug.WriteLine(C.returntorque(i));
            }
        }
    }

    public class CarClass
    {
        //Putting in the details of the Viper RT 10
        private const float g = 9.81f;

        private float mass = 1572.0f;
        private float flywheelmass = 10.0f;
        private float axlemass = 100.0f; //Guess
        private float wheelmass = 25.0f; //Guess

        private float flywheelInertia;
        private float axleandwheelInertia;

        private float flywheelradius = 0.25f; //Guess
        private float wheelradius = 0.3448f; //((18x10.0 front, 19x13 rear)

        private float length = 4.448f;
        private float wheelbase = 2.444f;
        private float centreofgravity = 0.506f;

        private float clutchposition = 1.0f;



        private float differentialratio = 3.07f;

        private int numgears = 6;
        private int currentgear;
        private float drivetrainefficieny = 0.7f; //Power loss through gearbox

        private float[] gearratios = { 2.66f, 1.78f, 1.3f, 1.00f, 0.74f };

        private float frontalarea = 1.91f;//square metres
        private float dragcoefficient = 0.52f;//estimate (cx = 0.99)

        private float rollingresistancefactor = 10.0f; //Guess


        private float xvelocity;
        private float currentrpm;

        private float rearwheelangularvelocity;
        private float frontwheelangularvelocity;

        private float frontwheelload;
        private float rearwheelload;


        private float[] TorqueCurve = new float[6001]; //Stores Torque of Engine

        //Torque Curve Calculation
        private int maxrpm = 6000; //450 bhp at 5200rpm / 664Nm at 3700 rpm
        private float maxTorque = 644.0f;
        private int maxTorqueRev = 3700;
        private float TorqueFactorAt0 = 0.6f;
        private float TorqueFactorAtMaxRpm = 0.35f;


        //Constructor
        public CarClass()
        {
            //When car object is created, create its Torque Curve
            CalculateTorqueCurve(ref TorqueCurve, ref maxTorque, ref maxTorqueRev, ref TorqueFactorAt0, ref TorqueFactorAtMaxRpm, ref maxrpm);

        }


        private void CalculateTorqueCurve(ref float[] Curve, ref float MaxT, ref int MaxTRev, ref float Tat0, ref float TatMax, ref int maxrpm)
        {
            //Pre Calc the torque curve for speed and to make it easier to modify

            //Torque curve follows two 1 - x^2 curves, first from min torque at rpm = 0 to max torque at rev of max torque. then the other falls to torque at
            //max rpm

            //points to move between on 1 - x^2 line
            float powerfactoratzero = (float)Math.Sqrt((double)(1.0 - Tat0));
            float powerfactoratmax = (float)Math.Sqrt((double)(1.0 - TatMax));

            for (int i = 0; i < maxrpm + 1; i++)
            {
                //Go through each integer Rev calculating the Torque
                if (i < MaxTRev) //0 to max torque rev
                {
                    Curve[i] = MaxT * (1.0f - ((powerfactoratzero * (((1.0f * MaxTRev) - (1.0f * i)) / (1.0f * MaxTRev))) * (powerfactoratzero * (((1.0f * MaxTRev) - (1.0f * i)) / ((1.0f * MaxTRev))))));
                }
                else if (i > MaxTRev) //from max torque rev to the end
                {
                    Curve[i] = MaxT * (1.0f - ((powerfactoratmax * (((1.0f * i) - (1.0f * MaxTRev)) / ((1.0f * maxrpm) - (1.0f * MaxTRev)))) * (powerfactoratmax * (((1.0f * i) - (1.0f * MaxTRev)) / ((1.0f * maxrpm) - (1.0f * MaxTRev))))));
                }
                else
                {
                    Curve[i] = MaxT;
                }

            }
        }

        public float returntorque(int i)
        {
            return TorqueCurve[i];
        }

        public float CalculateEngineRpm(float throttle)
        {

            return 0.0f;
        }



    }
}
