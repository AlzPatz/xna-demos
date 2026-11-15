using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace Verlet_Integration_Test___Rope
{
    //Basic Frames per second calculator. It calculates two FPR calculations
    //1: Update Calls Persecond
    //2: Draw Calls Persecond

    //Place the UpdateUpdateFPS() and UpdateDrawFPS() methods in the engine's Update and Draw code
    public class fpsCalculator
    {
        //Variables UpdateFPS
        float timecountu;
        float lasttimeu;
        float currentimeu;
        int framecountu;
        float fpsu;
        float sampletimeu;

        //Variables DrawFPS
        float timecountd;
        float lasttimed;
        float currentimed;
        int framecountd;
        float fpsd;
        float sampletimed;

        //Constructor
        public fpsCalculator(float stime)
        {
            //Intialise Variables
            sampletimeu = stime;
            timecountu = 0.0f;
            framecountu = 0;
            fpsu = 0.0f;

            sampletimed = stime;
            timecountd = 0.0f;
            framecountd = 0;
            fpsd = 0.0f;
        }

        //This method is called in UPDATE
        public void UpdateUpdateFPS(GameTime gtime)
        {
            lasttimeu = currentimeu;
            currentimeu = (float)(1.0f * gtime.TotalGameTime.TotalSeconds);
            timecountu += currentimeu - lasttimeu;
            framecountu++;
            if (timecountu > sampletimeu)
            {
                fpsu = (1.0f * framecountu) / (1.0f * timecountu);
                framecountu = 0;
                timecountu = 0.0f;
            }
        }

        //This method is called in DRAW
        public void UpdateDrawFPS(GameTime gtime)
        {
            lasttimed = currentimed;
            currentimed = (float)(1.0f * gtime.TotalGameTime.TotalSeconds);
            timecountd += currentimed - lasttimed;
            framecountd++;
            if (timecountd > sampletimed)
            {
                fpsd = (1.0f * framecountd) / (1.0f * timecountd);
                framecountd = 0;
                timecountd = 0.0f;
            }
        }

        //The Visible Properties access through Engine.
        public float UpdateFPS { get { return fpsu; } }
        public float DrawFPS { get { return fpsd; } }
    }
}
