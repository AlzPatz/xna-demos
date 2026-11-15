using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using System.Diagnostics;

namespace GrappleGranny
{
    public class Granny
    {
        public GlobalVariables.GrannyState State = GlobalVariables.GrannyState.Freefall;

        //Position and Velocity Variables
        public Vector2 position;
        public Vector2 positionLast;
        public Vector2 positionTemp;

        public Vector2 velocity;


        //Collision Variables
        public Vector2[] edgePointVectors;
        public int numEdgePieces = 360;
        public float[] angleRadians;

        //Dimensions and Speed Constraints
        public float radius;

        public float width;
        public float height;

        public float maxspeed = 50.0f;

        //Grappling Hook / Verlet Integration
        public GrapplingHook grapple;

        public bool isgrappling = false;

        public bool alive = true;
        public bool reachedendoflevel = false;

        public Granny(float startx, float starty)
        {
            position.X = startx;
            position.Y = starty;

            velocity.X = 0.0f;
            velocity.Y = 0.0f;

            radius = 9.0f;

            width = 2.0f * (radius + 1.0f);
            height = 2.0f * (radius + 1.0f);

            //Calculate Vectors Required for edge pieces
            angleRadians = new float[numEdgePieces];
            edgePointVectors = new Vector2[numEdgePieces];
            for (int i = 0; i < numEdgePieces; i++)
            {
                angleRadians[i] = (((2.0f * (float)Math.PI) / (1.0f * numEdgePieces)) * i);
                edgePointVectors[i] = new Vector2((float)(Math.Cos(angleRadians[i]) * radius), (float)(Math.Sin(angleRadians[i]) * radius));
            }
        }

        public void Update(GameTime gameTime, ref Color[,] levelmask)
        {
            positionTemp = position;
            //Check the State, as different physics methods used for either
            //Freefall, Grapple, Glide, Parachute. Only Grapple uses the Verlet Integration Method

            if (State == GlobalVariables.GrannyState.Grapple)
            {
                
                //Check if we are pulling the grappling rope in at all
                if (grapple.pullsin)
                {
                    grapple.PullIn(gameTime);
                }
                //Verlet Integration of Grappling Hook
                grapple.VerletIntegrationStep(gameTime);
                //Check if granny has hit a wall, update last segment position

                //Now we know that we have reversed until there is atleast one clear space pixel
                //We work out our collision vectors
                Vector2 collisionvector = Vector2.Zero;
                Vector2 collisionvectoryellow = Vector2.Zero;

                //Loop around the edge of the circle checking for collision
                for (int i = 0; i < numEdgePieces; i++)
                {
                    Vector2 pos;
                    pos = grapple.segments[grapple.numSegments - 1].positionCurrent + edgePointVectors[i];
                    int x = (int)(pos.X);
                    int y = (int)(pos.Y);

                    if (x < 0 || y < 0 || x > 799 || y > 479)
                    {
                        //Off Screen
                        //collisionvector += edgePointVectors[i];
                        //Dead
                        alive = false;
                    }
                    else
                    {
                        Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];

                        if (colour == GlobalVariables.GREY)
                        {
                            collisionvector += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.YELLOW)
                        {
                            collisionvector += edgePointVectors[i];
                            collisionvectoryellow += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.BLUE)
                        {
                            collisionvector += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.GREEN)
                        {
                            //Level Complete
                            reachedendoflevel = true;
                        }
                        else if (colour == GlobalVariables.RED)
                        {
                            //Dead
                            alive = false;
                        }
                        else
                        {
                            //Do Nothign
                            //Debug.WriteLine("Did not hit anything");
                        }
                    }
                }

                //If collision, do a bounce
                if (collisionvector != Vector2.Zero)
                {
                    collisionvector.Normalize();
                    Vector2 v = (grapple.segments[grapple.numSegments - 1].positionCurrent - grapple.segments[grapple.numSegments - 1].positionLast);
                    grapple.segments[grapple.numSegments - 1].positionCurrent = grapple.segments[grapple.numSegments - 1].positionLast - (collisionvector * (0.7f * Vector2.Dot(collisionvector, v)));
                    if (collisionvectoryellow != Vector2.Zero)
                    {
                        collisionvectoryellow.Normalize();
                        grapple.segments[grapple.numSegments - 1].positionCurrent -= 0.7f * collisionvectoryellow * (Vector2.Dot(collisionvectoryellow, v));
                    }

                    collisionvector = Vector2.Zero;
                    collisionvectoryellow = Vector2.Zero;

                    //Now we have bounced, to ensure we dont stick to a wall, do another colision check, move ball and last position, so as to limit implied effect on speed v1 = vlast - v whatever
                    //Loop around the edge of the circle checking for collision
                    for (int i = 0; i < numEdgePieces; i++)
                    {
                        Vector2 pos;
                        pos = grapple.segments[grapple.numSegments - 1].positionCurrent + edgePointVectors[i];
                        int x = (int)(pos.X);
                        int y = (int)(pos.Y);

                        if (x < 0 || y < 0 || x > 799 || y > 479)
                        {
                            //Off Screen
                            //collisionvector += edgePointVectors[i];
                            //Dead
                            alive = false;
                        }
                        else
                        {
                            Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];

                            if (colour == GlobalVariables.GREY)
                            {
                                collisionvector += edgePointVectors[i];
                            }
                            else if (colour == GlobalVariables.YELLOW)
                            {
                                collisionvector += edgePointVectors[i];
                                collisionvectoryellow += edgePointVectors[i];
                            }
                            else if (colour == GlobalVariables.BLUE)
                            {
                                collisionvector += edgePointVectors[i];
                            }
                            else if (colour == GlobalVariables.GREEN)
                            {
                                //Level Complete
                                reachedendoflevel = true;
                            }
                            else if (colour == GlobalVariables.RED)
                            {
                                //Dead
                                alive = false;
                            }
                            else
                            {
                                //Do Nothign
                                //Debug.WriteLine("Did not hit anything");
                            }
                        }
                    }

                    if (collisionvector != Vector2.Zero)
                    {
                        collisionvector.Normalize();
                        bool escape;
                        do
                        {
                            escape = true;
                            Vector2 pos;
                            for (int i = 0; i < numEdgePieces; i++)
                            {
                                pos = grapple.segments[grapple.numSegments - 1].positionCurrent + edgePointVectors[i];
                                int x = (int)(pos.X);
                                int y = (int)(pos.Y);
                                if (x < 0 || y < 0 || x > 799 || y > 479)
                                {
                                    escape = false;
                                }
                                else
                                {
                                    Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];
                                    if (colour != GlobalVariables.CLEARSPACE) escape = false;
                                }
                            }
                            //Not completely encased so can back up in line with the negative of the collision vector
                            if (!escape) { 
                                grapple.segments[grapple.numSegments - 1].positionCurrent -= collisionvector;
                                grapple.segments[grapple.numSegments - 1].positionLast -= collisionvector;
                            }

                        } while (!escape);
                    }

                }

                grapple.SatisfyConstraints(ref levelmask);

                //Update Grannies Position and Velocity, just in case we break to normal physics calculation
                position = grapple.segments[grapple.numSegments - 1].positionCurrent;
                velocity = (grapple.segments[grapple.numSegments - 1].positionCurrent - grapple.segments[grapple.numSegments - 1].positionLast) / ((float)gameTime.ElapsedGameTime.TotalSeconds * GlobalVariables.DistanceScaler);
            }
            else
            {
                //Normal F=MA physisc handling


                //Apply Gravity and update our position with our velocity

                //Store the length of the velocity
                float speed = velocity.Length();

                if (speed > maxspeed)
                {
                    float highspeed = speed;
                    speed = maxspeed;
                    velocity = velocity * (speed / highspeed);
                }

                switch (State)
                {
                    case GlobalVariables.GrannyState.Freefall:
                        //Apply Gravity 
                        velocity.Y += GlobalVariables.Gravity * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        break;
                    case GlobalVariables.GrannyState.Glide:
                        //Apply Gravity 
                        velocity.Y -= 0.1f * velocity.Y;
                        velocity.Y += 0.2f * GlobalVariables.Gravity * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        break;
                    case GlobalVariables.GrannyState.Parachute:
                        velocity -= 0.1f * velocity;
                        velocity.Y += 0.2f*GlobalVariables.Gravity * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        break;
                }


                //Store our initial velocity
                Vector2 initalvelocity = velocity;

                if (speed <= 2.0f * radius)
                {
                    position += velocity * GlobalVariables.DistanceScaler * (float)gameTime.ElapsedGameTime.TotalSeconds;
                }
                else
                {
                    int iterations = (int)speed;
                    //Update position
                    Vector2 velocityUnit = velocity;
                    velocityUnit.Normalize();

                    Vector2 distancetravelled = Vector2.Zero;

                    bool hit = false;
                    for (int i = 0; i < iterations + 1; i++)
                    {
                        distancetravelled += velocityUnit;
                        if (i == iterations)
                        {
                            position += velocity - distancetravelled;
                        }
                        else
                        {
                            position += velocityUnit * GlobalVariables.DistanceScaler * (float)gameTime.ElapsedGameTime.TotalSeconds;
                        }

                        Vector2 pos;
                        for (int j = 0; j < numEdgePieces; j++)
                        {
                            pos = position + edgePointVectors[j];
                            int x = (int)(pos.X);
                            int y = (int)(pos.Y);
                            if (x < 0 || y < 0 || x > 799 || y > 479)
                            {
                                //Off screen we are hit - Should not happen if moving one unit at a time
                            }
                            else
                            {
                                Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];
                                if (colour != GlobalVariables.CLEARSPACE) hit = true;
                            }

                        }

                        if (hit) break;
                    }
                }

                //Now we know that we have reversed until there is atleast one clear space pixel
                //We work out our collision vectors

                Vector2 collisionvector = Vector2.Zero;
                Vector2 collisionvectoryellow = Vector2.Zero;

                //Loop around the edge of the circle checking for collision
                for (int i = 0; i < numEdgePieces; i++)
                {
                    Vector2 pos;
                    pos = position + edgePointVectors[i];
                    int x = (int)(pos.X);
                    int y = (int)(pos.Y);

                    if (x < 0 || y < 0 || x > 799 || y > 479)
                    {
                        //Off Screen
                        //collisionvector += edgePointVectors[i];
                        //Dead
                        alive = false;
                    }
                    else
                    {
                        Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];

                        if (colour == GlobalVariables.GREY)
                        {
                            collisionvector += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.YELLOW)
                        {
                            collisionvector += edgePointVectors[i];
                            collisionvectoryellow += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.BLUE)
                        {
                            collisionvector += edgePointVectors[i];
                        }
                        else if (colour == GlobalVariables.GREEN)
                        {
                            //Level Complete
                            reachedendoflevel = true;
                        }
                        else if (colour == GlobalVariables.RED)
                        {
                            //Dead
                            alive = false;
                        }
                        else
                        {
                            //Do Nothign
                            //Debug.WriteLine("Did not hit anything");
                        }
                    }
                }

                if (collisionvector != Vector2.Zero)
                {
                    collisionvector.Normalize();
                    velocity -= collisionvector * (Vector2.Dot(collisionvector, velocity) + (0.7f * Vector2.Dot(collisionvector, velocity)));

                    //create unit vector rotated by 90 degrees to the collision vector
                    Vector2 rotatedunit = new Vector2(collisionvector.Y, collisionvector.X);
                    velocity -= rotatedunit * GlobalVariables.CoefficientOfTangentialFriction * (Vector2.Dot(rotatedunit, velocity));
                }

                if (collisionvectoryellow != Vector2.Zero)
                {
                    collisionvectoryellow.Normalize();
                    velocity -= 0.7f * collisionvectoryellow * (Vector2.Dot(collisionvectoryellow, initalvelocity));
                }

                //Now we need to make sure we are not still stuck in the wall

                if (collisionvector != Vector2.Zero)
                {
                    bool escape;
                    do
                    {
                        escape = true;
                        Vector2 pos;
                        for (int i = 0; i < numEdgePieces; i++)
                        {
                            pos = position + edgePointVectors[i];
                            int x = (int)(pos.X);
                            int y = (int)(pos.Y);
                            if (x < 0 || y < 0 || x > 799 || y > 479)
                            {
                                
                            }
                            else
                            {
                                Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];
                                if (colour != GlobalVariables.CLEARSPACE) escape = false;
                            }
                        }
                        //Not completely encased so can back up in line with the negative of the collision vector
                        if (!escape) position -= collisionvector;

                    } while (!escape);
                }
            }//End of If Gapple, else others

            positionLast = positionTemp;
        }//End of Update

    }//End of Class
}//End of NameSpace
