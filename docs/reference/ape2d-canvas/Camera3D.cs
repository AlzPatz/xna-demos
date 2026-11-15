//Copyright (C) AlzPatz, 2010. All rights reserved.
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;

namespace Ape2D.InputClasses
{
    public class Camera3D
    {
        //LOTS OF DIRT IN THIS ONE =--- TOOOOO DOOOO
        //This camera class will create our camera. could have made an xna gamecomponent and then some interfaces so can switch out camera,
        //but keeping inline with the inputhandler. which is its own class, and the fact that i want the input to be
        //accesible at the engine level and not as a (our custom) component of a gamescreen, gonna just make it as a class and
        //call its update manually from the gameengine each frame...passing it reference to our inputhandler object

        //Camera
        Matrix projectionmatrix;
        Matrix viewmatrix;
        Matrix worldmatrix;
        //holds screen aspect ratio
        float aspectratio;
        //Field of view angle (45degrees is standard)
        float viewangle = MathHelper.PiOver4;
        //Near and far clipping planes
        float nearplane = 0.0001f;
        float farplane = 1000.0f;

        //Position Vectors
        Vector3 cameraposition; //Where camera is
        Vector3 cameratarget; //Point the camera is looking at
        Vector3 cameraupvector; //which way is up!?!

        //For the quantarion stuff..store our original up and targets
        Vector3 cameratargetoriginal;
        Vector3 cameraupvectororiginal;
        Vector3 camerarotatedtarget;
        Vector3 camerafinaltarget;
        Vector3 camerarotatedupvector;

        //CameraRotation
        Quaternion camerarotation;
        Quaternion additionalrotation;

        GraphicsDevice graphicsDevice;

        bool isfixedcamera;
        bool isjustfixed = true;


        //Calculation variables, used to store the rotations to make
        float verticalrotation; //Look up and down
        float horizontalrotation; //Barrel roll
        float rotationspeed = 0.005f; //how fast we rotate
        float movespeed = 0.02f;

        Vector3 rotatedVector;

        bool ismousevisible = true;

        bool justchangedfocus = true;
        Vector3 moveviewvector;
        Vector3 movefocusvector;
        float timecount = -MathHelper.PiOver2;
        float scalecount;
        float speedscaler = 0.2f;
        float waitcount = 0.0f;
        float totalwait = 1.0f;

        public Camera3D(GraphicsDevice GraphicsDevice, bool isfixed, Vector3 position, Vector3 focus)
        {
            isfixedcamera = isfixed;

            graphicsDevice = GraphicsDevice;

            aspectratio = (float)graphicsDevice.Viewport.Width / (float)graphicsDevice.Viewport.Height;
            //Set up our projection matrix (we can see from 0.0001 to 1000.0f distance)
            Matrix.CreatePerspectiveFieldOfView(viewangle, aspectratio, nearplane, farplane, out projectionmatrix);

            //Set up camera position and view
            cameraposition = position;
            cameratarget = focus;
            cameratargetoriginal = cameratarget; //store
            cameraupvector = Vector3.Up;
            cameraupvectororiginal = cameraupvector; //store
            //Create a quaternion of that rotation
         
            Matrix.CreateLookAt(ref cameraposition, ref cameratarget, ref cameraupvector, out viewmatrix);

            //Set camera rotation to identity (no rotation on any axis)
            camerarotation = Quaternion.Identity;
        }

        public void UpdateCamera(ref InputHandler inputhandler, ref Vector3 targetposition, ref Vector3 targetfocus, ref Vector3 tp, ref Vector3 tf, ref bool lg, ref GameTime gametime)
        {

            if (lg)
            {
                if (justchangedfocus)
                {
                    moveviewvector = tp - targetposition;
                    movefocusvector = tf - targetfocus;

                    waitcount += (float)(gametime.ElapsedRealTime.TotalSeconds);
                    if (waitcount > totalwait)
                    {
                        justchangedfocus = false;
                        waitcount = 0;
                    }
                }
                else if (cameraposition != tp)
                {
                    timecount += (float)(gametime.ElapsedRealTime.TotalSeconds / speedscaler);
                    if (timecount >= MathHelper.PiOver2) timecount = MathHelper.PiOver2;

                    scalecount = (float)((Math.Sin(timecount) + 1.0f) / 2.0f);
                    cameraposition = targetposition + new Vector3(scalecount * moveviewvector.X, scalecount * moveviewvector.Y, scalecount * moveviewvector.Z);
                    cameratarget = targetfocus + new Vector3(scalecount * movefocusvector.X, scalecount * movefocusvector.Y, scalecount * movefocusvector.Z);
                }
            }
            else
            {
                cameraposition = targetposition; 
                cameratarget = targetfocus;
            }

            camerarotation = Quaternion.Identity;
            cameraupvector = Vector3.Up;
            //Reset view matrix
            Matrix.CreateLookAt(ref cameraposition, ref cameratarget, ref cameraupvector, out viewmatrix);
            worldmatrix = Matrix.Identity;
              
        }

      

        public Matrix MatrixProjection { get { return projectionmatrix; } }
        public Matrix MatrixView { get { return viewmatrix; } }
        public Matrix MatrixWorld { get { return worldmatrix; } }
        public bool IsMouseVisible { get { return ismousevisible; } }
    }
}
