using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using System.Diagnostics;

namespace GoodOleGolf
{
    public class GolfBall
    {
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

        public bool reachedendoflevel = false;
        public bool hitwaterhazard = false;

        public bool hascometorest = false;
        public float timeatrest = 0.0f;
        public float timeatrestbeforenewswing = 1000.0f;
        public bool isongreen = false;

        public int levelwidth;
        public int levelheight;

        public GolfBall(float startx, float starty, int levelWidth, int levelHeight)
        {
            position.X = startx;
            position.Y = starty;

            velocity.X = 0.0f;
            velocity.Y = 0.0f;

            levelwidth = levelWidth;
            levelheight = levelHeight;

            radius = 2.0f;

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

            velocity.Y += GlobalVariables.Gravity * (float)gameTime.ElapsedGameTime.TotalSeconds;
            velocity += GlobalVariables.WindAcceleration * (float)gameTime.ElapsedGameTime.TotalSeconds;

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
                        if (x < 0 || y < 0 || x > levelwidth - 1 || y > levelheight - 1)
                        {
                            hit = true;
                        }
                        else
                        {
                            Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];
                            if (colour != GlobalVariables.CLEARSPACE && colour != GlobalVariables.WHITEOBJECT) hit = true;
                        }

                    }

                    if (hit) break;
                }
            }

            //Now we know that we have reversed until there is atleast one clear space pixel
            //We work out our collision vectors

            Vector2 collisionvector = Vector2.Zero;
            Vector2 collisionvectorsand = Vector2.Zero;

            //Loop around the edge of the circle checking for collision
            for (int i = 0; i < numEdgePieces; i++)
            {
                Vector2 pos;
                pos = position + edgePointVectors[i];
                int x = (int)(pos.X);
                int y = (int)(pos.Y);

                if (x < 0 || y < 0 || x > levelwidth -1|| y > levelheight -1)
                {
                    //Create the edge of the screen as a bouncey wall
                    //Normal Collision
                    collisionvector += edgePointVectors[i];
                }
                else
                {
                    Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];

                    //Normal Collision
                    if (colour != GlobalVariables.CLEARSPACE && colour != GlobalVariables.WHITEOBJECT) collisionvector += edgePointVectors[i];

                    if (colour == GlobalVariables.SANDYELLOW) collisionvectorsand += edgePointVectors[i];
                    else if (colour == GlobalVariables.WATERBLUE) hitwaterhazard = true;
                    else if (colour == GlobalVariables.HOLEGREEN) reachedendoflevel = true;
                    else
                    {
                        //Do Nothing
                    }
                }
            }

            if (collisionvector != Vector2.Zero)
            {
                collisionvector.Normalize();
                //Work out the new velocity based on the collision
                velocity -= collisionvector * (Vector2.Dot(collisionvector, velocity) + (GlobalVariables.VerticalDamping * Vector2.Dot(collisionvector, velocity)));

                //create unit vector rotated by 90 degrees to the collision vector, so we can do the slow down the ball in the direction of the hit
                Vector2 rotatedunit = new Vector2(collisionvector.Y, collisionvector.X);
                velocity -= rotatedunit * GlobalVariables.CoefficientOfTangentialFriction * (Vector2.Dot(rotatedunit, velocity));

                /*
                //Slow down more if it was sand
                if (collisionvectorsand != Vector2.Zero)
                {
                    velocity = Vector2.Zero;
                   
                    collisionvectorsand.Normalize();
                    Vector2 rotatedunit2 = new Vector2(collisionvectorsand.Y, collisionvectorsand.X);
                    velocity -= rotatedunit2 * GlobalVariables.CoefficientOfTangentialFriction * (Vector2.Dot(rotatedunit2, velocity));
                    velocity.Y = 0.0f;
                 
                }
                */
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
                        if (x < 0 || y < 0 || x > levelwidth -1 || y > levelheight -1)
                        {
                            escape = false;
                        }
                        else
                        {
                            Color colour = levelmask[(int)(pos.X), (int)(pos.Y)];
                            if (colour != GlobalVariables.CLEARSPACE && colour != GlobalVariables.WHITEOBJECT) escape = false;
                        }
                    }
                    //Not completely encased so can back up in line with the negative of the collision vector
                    if (!escape) position -= collisionvector;

                } while (!escape);
            }

            if (collisionvectorsand != Vector2.Zero)
            {
                velocity = Vector2.Zero;
            }

            positionLast = positionTemp;

            Vector2 distanceT = position - positionLast;
            if (distanceT == Vector2.Zero)
            {
                timeatrest += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
                if(timeatrest > timeatrestbeforenewswing) hascometorest = true;
                
            }
            else
            {
                float distance = distanceT.Length();
                if (distance < GlobalVariables.minimum_distance_travel)
                {
                    timeatrest += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
                    if (timeatrest > timeatrestbeforenewswing) hascometorest = true;
                }
                else
                {
                    hascometorest = false;
                    timeatrest = 0.0f;
                }
            }

        }//End of Update


    }//End of Class
}//End of NameSpace
