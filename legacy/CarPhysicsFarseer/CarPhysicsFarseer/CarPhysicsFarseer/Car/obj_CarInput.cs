using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CarPhysicsFarseer
{
    public class obj_CarInput
    {
        public float f_Acc;
        public float f_Brake;
        public float f_Steering;
        public float f_Clutch;
        public bool b_JustChangedUp = false;
        public bool b_JustChangedDown = false;
        public bool b_Reverse = false;
    }
}
