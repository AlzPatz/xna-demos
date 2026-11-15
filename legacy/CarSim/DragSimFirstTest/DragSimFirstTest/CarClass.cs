using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DragSimFirstTest
{
    public class CarClass
    {
        //Putting in the details of the Viper RT 10
        
        //WORLD CONSTANTS ===================
        private const float g = 9.81f;

        //CAR GENERICS ===================
        private float carmass = 1572.0f;
        private float length = 4.448f;
        private float wheelbase = 2.444f;
        private float centreofgravity = 0.506f;

        //CAR DYNAMICS ===================
        private float xvelocity = 0.0f;
        private float xacceleration;

        //ENGINE ===================
        private float currentrpm = 0.0f;
        private float[] TorqueCurve; //Stores Torque of Engine
        private float EngineBrakingTorqueFactor = 0.08f;

        //Torque Curve Calculation
        private int maxrpm = 6000; //450 bhp at 5200rpm / 664Nm at 3700 rpm
        private float maxTorque = 644.0f;
        private int maxTorqueRev = 3700;
        private float TorqueFactorAt0 = 0.6f;
        private float TorqueFactorAtMaxRpm = 0.35f;

        //FLY WHEEL ===================
        private float flywheelInertia;
        private float flywheelangularvelocity = 0.0f;
        private float flywheelradius = 0.22f; //Guess
        private float flywheelmass = 35.0f;

        //DRIVE TRAIN ===================
        private float drivetrainefficieny = 1.0f; //Power loss through gearbox
        private int numgears = 6;
        private int currentgear = 1;

        //CLUTCH
        private float maxclutchtorque = 2000.0f; //Max torque clutch can take is 800Nm
        private float clutchplateangularvelocity;
        private int maxclutchslipvelocity = 750; //Rads, roughly equal to 7000 RPM, will interpolate between points
        private float[] ClutchCurve;

        //RATIOS ===================
        private float differentialratio = 3.07f;
        private float[] gearratios = { 2.66f, 1.78f, 1.3f, 1.00f, 0.74f, 0.5f };

        //AXLE AND WHEELS ===================
        private float[] LongitudinalTireSlipCurve; //Forwards and Backwards tire slip curve
        private float tirecoefficientofkineticfriction = 1.7f; //Max Grip of Tire, same as static and at top of grip/slip curve
        private float tirecoefficientofstaticfriction = 1.9f;
        private int lengthoftireslipcurve = 501; //500% max slip before dfault max value is used

        private float axleandwheelInertia;
        private float axlemass = 2000.0f; //Guess
        private float wheelmass = 50.0f; //Guess
        private float wheelradius = 0.3448f; //((18x10.0 front, 19x13 rear)
        private float axleradius = 0.08f; //Guess

        private float frontwheelangle;
        private float rearwheelangle;

        private float rearwheelangularvelocity = 0.0f;
        private float frontwheelangularvelocity = 0.0f;

        private float rearwheelangularacceleration;

        private float frontwheelload;
        private float rearwheelload;

        //AERODYNAMICS & DRAG ===================
        private float frontalarea = 1.91f;//square metres
        private float dragcoefficient = 0.52f;//estimate (cx = 0.99)
        private float rollingresistancefactor = 1.0f; //Guess
        private float rho = 1.29f;//Air Density

        //BRAKES 
        private float brakeforce = 2000.0f;
        private float brakefrictioncoefficient = 2.5f;
        private float[] BrakeSlipCurve;

        //TIMING VARIABLES ===================
        private float frameSecs;

        //CALCULATION VARIABLES ===================
        private float clutchtoflywheelangularslip = 0.0f; //Angular slip velocities of the clutch and flywheel
        private float torquedeliveredbyclutch; //Maximum torque that clutch can deliver from flywheel
        private float torquedeliveredtorearwheels;
        private float clutchtorquedirection; //+1 for flywheel faster than clutch, -1 for other way around
        private float torquenetonwheels;
        private float rearwheelslipratio;
        private float rearwheelslipdirection;
        private float torquefromwheelfriction;
        private float forcefromwheelfriction;
        private float torquefromrollingresistance;
        private float torquefrombraking;
        private float forcefromairresistance;
        //private float clutchposition = 1.0f;

        //VARIABLES FOR IMPLEMENTING STATIC CHANGES
        private float clutchlastslipdirection = 0.0f;
        private bool boolclutchlock = false; //Are they rotating together?
        private float totalangularmomentumofdrivetrain;
        private float torquefromengine;

        //TEMPORARY VARIABLES
        private int tempInt1;
        private int tempInt2;

        private float tempFloat1;
        private float tempFloat2;

        private bool tempBool1;

        //Constructor
        public CarClass()
        {
            //Define the sizes of the curve arrays
            TorqueCurve = new float[maxrpm + 1]; //Stores Torque of Engine 0 to MaxRpm
            ClutchCurve = new float[maxclutchslipvelocity + 1];
            LongitudinalTireSlipCurve = new float[lengthoftireslipcurve]; //0% to 100%
            BrakeSlipCurve = new float[101];
            //When car object is created, create its Torque Curve
            CalculateTorqueCurve(ref TorqueCurve, ref maxTorque, ref maxTorqueRev, ref TorqueFactorAt0, ref TorqueFactorAtMaxRpm, ref maxrpm);
            CalculateClutchFrictionalTorqueFactors(ref ClutchCurve, ref maxclutchslipvelocity);
            CalculateTireSlipRatios(ref LongitudinalTireSlipCurve);
            CalculateBrakeSlipCurve(ref BrakeSlipCurve);
            CalculateComponentInertias();

        }

        private void CalculateComponentInertias()
        {
            //Inertia of a solid cylinder = (Mass * (Radius ^ 2)) / 2
            flywheelInertia = (flywheelmass * (flywheelradius * flywheelradius)) / 2.0f;
            //Inertia of two wheels and the axle
            axleandwheelInertia = (2.0f * ((wheelmass * (wheelradius * wheelradius)) / 2.0f)) + ((axlemass * (axleradius * axleradius)) / 2.0f);
            //System.Diagnostics.Debug.WriteLine("Fly Wheel Inertia : " + flywheelInertia.ToString() + " Wheel And Axle Inertia : " + axleandwheelInertia.ToString());
        }

        //Update Car State
        public void UpdateCarState(float frameSeconds, ref float throttle, ref float clutch, ref float brake, ref float boostfactor)
        {
           //Store frame seconds
            frameSecs = frameSeconds;
            //Order
            //Calculte Weight Distribution
            CalculateWeightDistribution();
            //Calculate Throttle and Engine Drive, Acceleration, Wheel Spin , etc etc 
            CalculateEngineAndDriveTrainTorque(ref throttle, ref clutch, ref brake, ref boostfactor);
        }

        private void CalculateWeightDistribution()
        {
            //Just having no acceleration effects at the moment
            frontwheelload = carmass * centreofgravity * g;
            rearwheelload = carmass * (1.0f - centreofgravity) * g;
            //System.Diagnostics.Debug.WriteLine("Load on Rear Wheel : " + rearwheelload.ToString());
        }

        private void CalculateEngineAndDriveTrainTorque(ref float throttle, ref float clutch, ref float brake, ref float boost)
        {
            //CLOCKWISE SPIN IS POSITIVE!!! ENGINE / FLYWHEEL SPINS CLOCKWISE!!!

            //Here we calculate the torque on the parts of the engine, eventually getting the torque on the wheels which 
            //we use to calculate tire slip and acceleration

            //Calculation Steps ========

            /*
             * 1. From rear wheel angular velocity calculate angular velocity of clutch plate
             * by working back through the differential and gear box
             * 2. From relative clutch plate and fly wheel velocities, work out the torques and therefore net torque applied to both (looking at the torque
             * delivered by the engine onto the fly wheel versus the frictional forces between the sliding clutch plate and fly wheel
             * 3. Considering the drive train side, work this torque back through to the rear wheels, consider net torques on wheel
             * and then calculate acceleration of wheel
             * 4. Looking at the torques on the fly wheel after considering the friction with the clutch (as per above) calculate the 
             * net flywheel acceleration and therefore the RPM increase/decrease of the engine
             * 5. Repeat
             * 6. TO ADD::: the inertial loss of the drive train, plus the static (non slip) frictional forces between clutch and fly wheel & wheels and road
            */

            // =========================


            //WORK OUT TYRE FORCES
            //Calcualte Torques which resist the wheel movement and normalise

            rearwheelslipratio = (100.0f) * (float)(((rearwheelangularvelocity * wheelradius) - xvelocity) / (Math.Abs(xvelocity) + 1.0f)); //+1 might have to be moved


            //Now we check to see if the wheel is slipping or not

            if (rearwheelslipratio > 0.0f) rearwheelslipdirection = 1.0f;
            else rearwheelslipdirection = -1.0f;

            //TORQUE GENERATED BY TIRES CALCULATED BELOW, ONCE THE TORQUE THE ENGINE PUTS ON THE WHEELS IS CALCULATED (1)

            if (Math.Abs((double)rearwheelangularvelocity) > 99.0)
            {
                torquefrombraking = -(rearwheelangularvelocity / ((float)(Math.Abs((double)rearwheelangularvelocity))))
                                                * brake * brakeforce * brakefrictioncoefficient * BrakeSlipCurve[100];
            }
            else
            {
                if ((Math.Abs((double)rearwheelangularvelocity)) > 0.0f)
                {
                    tempInt1 = (int)(Math.Abs((double)rearwheelangularvelocity));
                    tempInt2 = (int)(Math.Abs((double)rearwheelangularvelocity)) + 1;
                    torquefrombraking = -(rearwheelangularvelocity / ((float)(Math.Abs((double)rearwheelangularvelocity))))
                                                        * brake * brakeforce * brakefrictioncoefficient
                                                            * (BrakeSlipCurve[tempInt1] + ((rearwheelangularvelocity - tempInt1) * (BrakeSlipCurve[tempInt2] - BrakeSlipCurve[tempInt1])));
                }
                else torquefrombraking = 0.0f; //No Brakes if stationary
            }

            //Very simple roling resistance calculation
            torquefromrollingresistance = (float)((-1.0f) * (rollingresistancefactor * wheelradius * xvelocity));
            //torquefromrollingresistance = 0;

            //WORK OUT ENGINE FORCES

            //Work out angular velocity of the clutch plate
            //Note:: By changing gear im assuming instantenous acceleration of the gear box componenets - unrealistic but 
            //should not hurt the behaviour of the car too much
            clutchplateangularvelocity = rearwheelangularvelocity * (differentialratio * gearratios[currentgear - 1]);

            //Now work out the relative slip speed between the Clutch plate and then Flywheel
            clutchtoflywheelangularslip = flywheelangularvelocity - clutchplateangularvelocity;
            if (clutchtoflywheelangularslip >= 0.0f) clutchtorquedirection = 1.0f;
            else clutchtorquedirection = -1.0f;

            //CHECKING FOR CLUTCH LOCK
            //------------------
            //Check that we have no just gone from +ve slip to -ve slip
            //So if not 0.0f (inital state of lastslipdirection, and sign has changed and clutch is fully out OR speeds are equal (already in lock state most probably)
            if (((clutchlastslipdirection != 0.0f) && (clutchlastslipdirection != clutchtorquedirection) && (clutch == 1.0f))
                                        || ((clutchtoflywheelangularslip == 0.0f) && (clutch == 1.0f)))
            {
                //BUT....IF WE ARE ALREADY LOCKED AND SPEEDS ARE DIFFERENT MUST BE GEAR CHANGE!
                if ((clutchtoflywheelangularslip != 0.0f) && (boolclutchlock))
                {
                    boolclutchlock = false;
                }
                else
                {
                    //Then we have to 'lock' the clutch with the flywheel as the rotation speeds alligned
                    boolclutchlock = true;

                    //We must harmonise the rotations of the wheels, clutch and flywheel with each other
                    //using conservation of angular momentum (thi sis assuming we have switched through 0 rel speed but they are currently different)
                    //we could see some bumpyness if the speeds are widly different

                    //Angular momentum = Inertia * Angular velocity
                    //totalangularmomentumofdrivetrain = (flywheelInertia 

                    //WILL SOLVE THE ABOVE BUT FOR NOW WILL MAKE THE FLYWHEEL SPIN THE SPEED IT NEEDS TO TO MATCH THE REAR WHEELS
                    flywheelangularvelocity = clutchplateangularvelocity; //CHEAT!!
                    currentrpm = (60.0f * flywheelangularvelocity) / ((float)(2.0f * Math.PI));

                    //CHEAT TO STOP RPM GOING NEGATIVE
                    if (currentrpm < 0.0f) currentrpm = 0.0f;
                }
            }

            else
            {
                boolclutchlock = false;
            }

            //Save curent clutch slip direction
            clutchlastslipdirection = clutchtorquedirection;

            //------------------

            if (boolclutchlock)
            {
                //Non-SlippingClutch

                //NEED TO IMPLEMENT MAX CLUTCH POWER, SO CAN SLIP CLUTCH WITH NOS!!!!!

                //Now need torque from the engine (Assuming clutch can handle all the torque from the engine
                if (currentrpm <= maxrpm)
                {
                    torquefromengine = (((throttle * ((boost * TorqueCurve[(int)currentrpm]) + ((EngineBrakingTorqueFactor * currentrpm) + 1)))
                                        - ((EngineBrakingTorqueFactor * currentrpm) + 1)));
                }
                else
                    torquefromengine = ((((-EngineBrakingTorqueFactor * currentrpm) + 1)));

                torquedeliveredtorearwheels = torquefromengine * gearratios[currentgear - 1] * differentialratio * drivetrainefficieny;
                torquedeliveredbyclutch = torquefromengine; //For the label, 100% of engine goes through clutch
            }
            else
            {
                //Slipping Clutch

                //CALCULATE TORQUES ON THE CLUTCH AND FLYWHEEL
                //------------------------------------------------------------------------------------------------

                //Effective torque delivered through clutch due to relative plate motion
                //torquedeliveredbyclutch
                tempInt1 = (int)(clutchtorquedirection * clutchtoflywheelangularslip);
                tempInt2 = (int)(clutchtorquedirection * (clutchtoflywheelangularslip + 1.0f));


                //System.Diagnostics.Debug.WriteLine("Fly: " + flywheelangularvelocity.ToString() + " Clutch : " + clutchplateangularvelocity.ToString() + " Slip Direction : " + clutchtorquedirection.ToString());
                if ((clutchtorquedirection * clutchtoflywheelangularslip) > (maxclutchslipvelocity - 1.0f))
                {
                    //If higher slip velocity than max prgrammed into curve, jsut set as max value
                    torquedeliveredbyclutch = clutch * clutchtorquedirection * maxclutchtorque * ClutchCurve[maxclutchslipvelocity];
                    //System.Diagnostics.Debug.WriteLine("Max Slip Torque On Clutch : " + torquedeliveredbyclutch.ToString());
                }
                else
                {
                    //Take Readout from torque curve
                    //Interpolate between the two points on the clutch curve
                    torquedeliveredbyclutch = clutch * clutchtorquedirection * maxclutchtorque
                                                        * (ClutchCurve[tempInt1] + (((clutchtorquedirection * clutchtoflywheelangularslip) - tempInt1)
                                                                                                        * (ClutchCurve[tempInt2] - ClutchCurve[tempInt1])));
                    //System.Diagnostics.Debug.WriteLine("Non-Max Slip Torque On Clutch : " + torquedeliveredbyclutch.ToString());
                }

                //------------------------------------------------------------------------------------------------

                //TREATMENT OF DRIVETRAIN AND WHEELS
                //------------------------------------------------------------------------------------------------
                //We are not treasting the rotational inertia of the drivetrain from the clutch to axle (WILL HAVE TO AT SOME POINT!)
                torquedeliveredtorearwheels = torquedeliveredbyclutch * gearratios[currentgear - 1] * differentialratio * drivetrainefficieny;

                //------------------------------------------------------------------------------------------------

                //TREATMENT OF ENGINE 
                //------------------------------------------------------------------------------------------------

                //Going to Have flywheel RPM = Engine RPM (I think this is the case in real life anyway)

                if (currentrpm <= maxrpm)
                {
                    //Accerlate the Fly wheel (and engine) by applying a torque to the flywheel
                    flywheelangularvelocity += (((throttle * ((boost * TorqueCurve[(int)currentrpm]) + ((EngineBrakingTorqueFactor * currentrpm) + 1)))
                                        - ((EngineBrakingTorqueFactor * currentrpm) + 1) - (torquedeliveredbyclutch)) / flywheelInertia) * frameSecs;
                }
                else
                    flywheelangularvelocity += ((((-EngineBrakingTorqueFactor * currentrpm) + 1) - (torquedeliveredbyclutch))
                                                            / flywheelInertia) * frameSecs;

                //Make sure cant go slower than 0.0f
                if (flywheelangularvelocity < 0.0f) flywheelangularvelocity = 0.0f;

                //Recalculate the current Fly wheel / Engine RPM
                currentrpm = (60.0f * flywheelangularvelocity) / ((float)(2.0f * Math.PI));


            } //END OF NO CLUTCH SLIP

           //GOT HERE!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

            //TO DO!!! I THINK I NEED TO RETHINK THE STATIC GRIP.
            //NEED TO CALCULATE AL THE TORQUES ON THE WHEEL (DISREGARDING TIRE FRICTION), THEN USE THIS 
            //TO MAKE A FORCE< CHECK THIS AGAINST STATIC FRICTION. GIVE ACC OF FORCE OF THIS NATURE
            //AND THEN ACCELERATE THE WHEEL AUNGULARLY BASED ON THIS TORQUE - RESULTANT TORQUE FROM THE WHEEL

            //BUT (AND CHECK) ALSO ROTATE THE WHEEL AS MUCH AS THE CAR ACCELERATES - THIS KEEPS THE WHEELS IN CHECK (IF POWER IS TOO MUCH
            //THE ADDITIONAL TORQUE APPLIED TO TURN THE WHEELS WILL COMPENSATE AND START A SLIP

            //IN THIS CASE THE WHEEL WOULD NOT ROTATE UNTIL A LITTLE MORE THAN THE FORCE OF FRICTION IS 
            //APPLIED TO IT

            //I BELIEVE IT IS ALL TO DO WITH THE TREATMENT OF THE BELOW

            //ALSO NEED TO REALLIGN SLIP CURVE - IS IT GIVING REASONABLE FORCE AGAINTS SLIP RATIOS??

            //AHH ALSO NEED TO CHGECK THIS ALL FOR SIGN ISSUES!

            //TRY SETTING SOME **** TO 0 AND SEEING WHERE THE ODD FORCES ARE COMMING FROM!
            
            //ALSO WHEN SLOWDOWN ON ITS OWN< WHEEL REAR WHEEL SPINS ON ITS OWN (SOMETHING WRONG WITH FORCE DIRECTION I THINK)
            //AND IT EVENTUALLY GOES INTO REVERSE..AHHHHHHHH

            //MIX UP WITH EFFECT OF FORE FROM ROAD, IS IT IT NEGATIVE TORQUE, IS THAT RIGHT, HMMMMMMM

            //GOOD LUCK!

            //CALCUALTING TIRE FORCE
            if (rearwheelslipratio == 0.0)
            {
                System.Diagnostics.Debug.WriteLine("GOTHERE");
                if ((torquedeliveredtorearwheels / wheelradius) <= (rearwheelload * tirecoefficientofstaticfriction))
                {
                        torquefromwheelfriction = -torquedeliveredtorearwheels;
                }
                else
                {
                    //Max Force
                    if ((torquedeliveredtorearwheels + torquefromrollingresistance + torquefrombraking) >= 0.0)
                    {
                        torquefromwheelfriction = -(rearwheelload * tirecoefficientofstaticfriction);
                    }
                    else
                    {
                        torquefromwheelfriction = +(rearwheelload * tirecoefficientofstaticfriction);
                    }
                }

                forcefromwheelfriction = torquefromwheelfriction / wheelradius;
            }
            else
            {
                //TIRE SLIPPING VERSION
                //TORQUE GENERATED BY TIRES CALCULATED BELOW (HERE!), ONCE THE TORQUE THE ENGINE PUTS ON THE WHEELS IS CALCULATED (1)
                //System.Diagnostics.Debug.WriteLine("Abs of Wheel SLip Ratio : " + (Math.Abs((double)rearwheelslipratio)).ToString());
                if (((int)(Math.Abs((double)rearwheelslipratio))) > (lengthoftireslipcurve-2))
                {
                    forcefromwheelfriction = rearwheelslipdirection * rearwheelload * tirecoefficientofkineticfriction * LongitudinalTireSlipCurve[lengthoftireslipcurve-1];
                    //System.Diagnostics.Debug.WriteLine("ff" + forcefromwheelfriction.ToString());
                }
                else
                {
                    tempInt1 = (int)(Math.Abs((double)rearwheelslipratio));
                    tempInt2 = (int)(Math.Abs((double)rearwheelslipratio))+1;


                    forcefromwheelfriction = rearwheelslipdirection * rearwheelload * tirecoefficientofkineticfriction
                                                                    * (LongitudinalTireSlipCurve[tempInt1] + ((rearwheelslipratio - tempInt1) * (LongitudinalTireSlipCurve[tempInt2]-LongitudinalTireSlipCurve[tempInt1])));
                }

                torquefromwheelfriction = -forcefromwheelfriction * wheelradius; //Torque is opp direction to forward force
                //System.Diagnostics.Debug.WriteLine("Force of Wheel Friction : " + forcefromwheelfriction.ToString() + " | Torque on wheel : " + torquefromwheelfriction.ToString());

            }

            //FINAL TORQUE ON WHEEL CALCULATION
            torquenetonwheels = torquedeliveredtorearwheels + torquefromwheelfriction + torquefromrollingresistance + torquefrombraking;

            //REVERSE FORCE IS FROM THE TORQUEDELIVEREDTO REARWHEELS!

            rearwheelangularacceleration = (torquenetonwheels / (axleandwheelInertia));

            //Rear wheel acceleration
            rearwheelangularvelocity += rearwheelangularacceleration * frameSecs;
            //System.Diagnostics.Debug.WriteLine("NET TORQUE ON REAR WHEELS : " + torquenetonwheels.ToString() + "REARWHEELANGULARACC : " + rearwheelangularacceleration.ToString() + " REARWHEELANGULARV : "+rearwheelangularvelocity.ToString());

            //If lock make sure fly wheel catches up
            if (boolclutchlock) flywheelangularvelocity = rearwheelangularvelocity * (differentialratio * gearratios[currentgear - 1]);

            rearwheelangle += rearwheelangularvelocity * frameSecs;

            //Front wheel (just rolls at car speed at the moment
            frontwheelangularvelocity = xvelocity / wheelradius;
            frontwheelangle += frontwheelangularvelocity * frameSecs;

            tempBool1 = false;
            do
            {
                if (rearwheelangle > ((float)(2.0 * Math.PI)))
                {
                    rearwheelangle -= ((float)(2.0 * Math.PI));
                }
                else
                {
                    tempBool1 = true;
                }

            } while (!tempBool1);

            tempBool1 = false;
            do
            {
                if (frontwheelangle > ((float)(2.0 * Math.PI)))
                {
                    frontwheelangle -= ((float)(2.0 * Math.PI));
                }
                else
                {
                    tempBool1 = true;
                }

            } while (!tempBool1);


            //Car acceleration
            forcefromairresistance = 0.5f * dragcoefficient * frontalarea * xvelocity * (float)(Math.Abs((double)(xvelocity))) * rho;
            xacceleration = (forcefromwheelfriction - (rollingresistancefactor * xvelocity) - forcefromairresistance) / carmass;
            xvelocity += xacceleration * frameSecs;



            //------------------------------------------------------------------------------------------------   
        }
       

        private void CalculateTorqueCurve(ref float[] Curve, ref float MaxT, ref int MaxTRev, ref float Tat0, ref float TatMax, ref int maxrpm)
        {
            //Pre Calc the torque curve for speed and to make it easier to modify :: TESTED AND WORKS!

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
                    Curve[i] = MaxT; //When i = MaxTRev then Torque is maximum
                }
            }
        }

        private void CalculateClutchFrictionalTorqueFactors(ref float[] curve, ref int maxslipv)
        {
            //Calcuate the Clutch torque factors (as 0 to 1 of Max Clutch Torque)
            // = 1 - EXP(-ASlip)
            //See Excel for curve shape

            //Clutch Torque is 0 at SLipv of 0
            //Curves up to 100% of Max Clutch Torque
            
            /*DEFAULT COEFFICIENTS
             * A = 150
            
             * */

            
            //Coefficients
            float A = 0.065f; //Inverted slope
            float B = 0.0000000007f;
            float C = 0.011f;

            //WILL INTERPOLATE BETWEEN VALUES WHEN BETWEEN POINTS IN GAME

            for (int i = 0; i < (maxslipv + 1); i++)
            {
                    curve[i] = (float)(1.0f - (float)(Math.Exp((double)(-1.0f*A*i)))+((B*(1.0f*i*i))*(Math.Exp((double)(C*1.0*i)))));

            }
        }

        private void CalculateTireSlipRatios(ref float[] curve)
        {
            //This deals with SLip of Wheels up to a slip ratio of 100%, after this, i should have the percentage fall linearly down to 
            //10000% which should equal 1% grip or something

            //Almost Carbon Copy of Clutch Curve just with slightly different values of the coefficients

            //Calcuate the Tire Slip Percentages (as 0 to 1 of Coefficient of Static Friction)
            // = AExp(-B/Slipv)+(C*SlipV) - ((D*(Slipv / E)^2)
            //See Excel for curve shape

            //Tire Curve is 90% at v = 0, max is 99% at 4% slip (ish) and then fades to under 40% at 100% slip or more

            /*DEFAULT COEFFICIENTS
            * A = 0.99
            * B = 0.01
            * C = 0.0000001f
            * D = 4.0
            * E = 250.0f
            * */

            //WILL INTERPOLATE BETWEEN VALUES WHEN BETWEEN POINTS
            float zerofigure = 0.0f; //Value at zero
            //Coefficients
            float A = 1.0f; 
            float B = 0.005f; 
 

            //WILL INTERPOLATE BETWEEN VALUES WHEN BETWEEN POINTS IN GAME

            for (int i = 0; i < (501); i++)// 0% to 100%
            {
                if (i == 0) curve[i] = zerofigure;
                else
                {
                    //System.Diagnostics.Debug.WriteLine(curve[i].ToString());
                    curve[i] = (float)((1 - Math.Exp((double)(A*-1.0*i/5.0))) - (1.0*i*B/5.0));
                }
            }

            //System.Diagnostics.Debug.WriteLine("Done");
        }

        private void CalculateBrakeSlipCurve(ref float[] curve)
        {
            float A = 1.0f;

            for (int i = 0; i < 101; i++) curve[i] = 1.0f - (float)(Math.Exp((double)(-A * 1.0 * i)));

        }

        public float returntorque(int i)
        {
            return TorqueCurve[i];
        }

        //THE ACCESSIBLE VARAIBLES
        public float XSpeed
        { get { return xvelocity; } }
        public float XAcceleration
        { get { return xacceleration; } }
        public float WheelAngleFront
        { get { return frontwheelangle; } }
        public float WheelAngleRear
        { get { return rearwheelangle; } }
        public float WheelRadius
        { get { return wheelradius; } }
        public float RPM
        { get { return currentrpm; } }
        public float MaxRPM
        { get { return maxrpm; } }
        public float EngineBrakeTorqueFactor
        { get { return EngineBrakingTorqueFactor; } }
        public int GearCurrent
        { get { return currentgear; } set { currentgear = value; } }
        public int GearNumberOf
        { get { return numgears; } }
        public float TorqueThroughClutch
        { get { return torquedeliveredbyclutch; } }
        public float TorqueToRearWheels
        { get { return torquedeliveredtorearwheels; } }
        public float AngularVelocityFlyWheel
        { get { return flywheelangularvelocity; } }
        public float AngularVelocityClutch
        { get { return clutchplateangularvelocity; } }
        public float AngularVelocityRearWheel
        { get { return rearwheelangularvelocity; } }
    }
}
