using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace GrappleGranny
{
    public class GrapplingHook
    {
        public int numSegments;
        public int numConstraintRelaxationInterations = 100;
        public Segment[] segments;

        public float disBetweenSegmentsMin = 2.0f;
        public float disBeteenSegmentsChange = 0.0004f;
        public float disBetweenSegmentsDefault = 4.5f;
        public float disBetweenSegments;
        public float disBetweenSegmentsSquared;

        public float massRopeSegment = 1.0f;
        public float massEnd = 10.0f;

        Vector2 attachPoint;

        public bool pullsin = true;

        public bool grappleFailed = false;

        public GrapplingHook(ref Vector2 grannyposition, ref Vector2 grannypositionlast, touchpoint touch, ref Color[,] levelmask, ref CameraType type)
        {
            //Ok, so the hook has just been fired, so we have to work out exactly where the hook touches the wall
            //For this, let's do it instantly, i.e. no travel time...

            //Create a unit vector in the direction of the touch point versus the granny
            Vector2 touchposition;
            touchposition = new Vector2(touch.XPos, touch.YPos);


            Vector2 deltaPosition;
            if (type == CameraType.Fixed)
                deltaPosition = touchposition - grannyposition;
            else
                deltaPosition = touchposition - new Vector2(400, 240);

            Vector2 deltapositionUnit = deltaPosition;
            deltapositionUnit.Normalize();

            Vector2 pos = grannyposition;
            Vector2 lastpositionchange = grannyposition - grannypositionlast;

            bool finish = false;
            do
            {
                if ((int)pos.X < 0 || (int)pos.Y < 0 || (int)pos.X > 799 || (int)pos.Y > 479)
                {
                    grappleFailed = true;
                    finish = true;
                }
                else
                {
                    if (levelmask[(int)pos.X, (int)pos.Y] == GlobalVariables.GREY || levelmask[(int)pos.X, (int)pos.Y] == GlobalVariables.BLUE
                                                                                  || levelmask[(int)pos.X, (int)pos.Y] == GlobalVariables.GREEN)
                    {
                        finish = true;
                        //Store the wall attachment point in a vector
                        attachPoint = pos;

                        Vector2 distance = pos - grannyposition;
                        float length = distance.Length();
                        numSegments = (int)(length / disBetweenSegmentsDefault); //Sets number of segments
                        disBetweenSegments = length / (1.0f * numSegments);

                        segments = new Segment[numSegments];
                        for (int i = 0; i < numSegments; i++)
                        {
                            segments[i] = new Segment();
                            segments[i].positionCurrent = attachPoint - (i * deltapositionUnit * disBetweenSegments);
                            segments[i].positionLast = segments[i].positionCurrent - lastpositionchange;
                        }
                    }
                    else pos += deltapositionUnit;
                }
            } while (!finish);

            if (!grappleFailed) disBetweenSegmentsSquared = disBetweenSegments * disBetweenSegments;
        }

        public void PullIn(GameTime gameTime)
        {
            disBetweenSegments -= disBeteenSegmentsChange * (float)gameTime.ElapsedGameTime.TotalMilliseconds;
            if (disBetweenSegments < disBetweenSegmentsMin) disBetweenSegments = disBetweenSegmentsMin;
            disBetweenSegmentsSquared = disBetweenSegments * disBetweenSegments;
        }

        public void VerletIntegrationStep(GameTime gameTime)
        {
            for (int i = 0; i < numSegments; i++)
            {
                segments[i].VerletIntegrationStep(gameTime);
            }
        }

        public void SatisfyConstraints(ref Color[,] levelmask)
        {
            //Variables for distance between particle constraints
            float distancesquared;
            float xdiff;
            float ydiff;
            float distance;
            float fraction;
            float unitx;
            float unity;
            float distancetocorrect;

            for (int j = 0; j < numConstraintRelaxationInterations; j++)
            {
                //First Constraint is that the Top Particle Remains Fixed to its position x=240.0f, y = 0.0f;
                segments[0].positionCurrent = attachPoint;

                //Now we need to make sure that the segments do not become more than a certain distance apart, starting from the top we correct
                for (int i = 1; i < numSegments; i++)
                {
                    xdiff = segments[i].positionCurrent.X - segments[i - 1].positionCurrent.X;
                    ydiff = segments[i].positionCurrent.Y - segments[i - 1].positionCurrent.Y;
                    distancesquared = (xdiff * xdiff) + (ydiff * ydiff);
                    if (distancesquared > disBetweenSegmentsSquared)
                    {
                        //Have to move lower particle
                        distance = (float)Math.Sqrt((double)distancesquared);
                        unitx = xdiff / distance;
                        unity = ydiff / distance;
                        distancetocorrect = distance - disBetweenSegments;

                        if (i < numSegments - 1)
                        {
                            segments[i].positionCurrent.X -= 0.5f * distancetocorrect * unitx;
                            segments[i].positionCurrent.Y -= 0.5f * distancetocorrect * unity;

                            segments[i - 1].positionCurrent.X += 0.5f * distancetocorrect * unitx;
                            segments[i - 1].positionCurrent.Y += 0.5f * distancetocorrect * unity;
                        }
                        else
                        {
                            fraction = massRopeSegment / (massEnd + massRopeSegment);
                            segments[i].positionCurrent.X -= fraction * distancetocorrect * unitx;
                            segments[i].positionCurrent.Y -= fraction * distancetocorrect * unity;

                            fraction = massEnd / (massEnd + massRopeSegment);
                            segments[i - 1].positionCurrent.X += fraction * distancetocorrect * unitx;
                            segments[i - 1].positionCurrent.Y += fraction * distancetocorrect * unity;
                        }
                    }
                }

                //Now we must check that a segment is not in a wall (do all but the last segment, cos that is the end weight which will need to bounce etc)
                for (int i = 1; i < numSegments - 1; i++) //We don't do the granny, is collision detection is different and donw prior to satisfying constraints
                {
                    if ((int)segments[i].positionCurrent.X >= 0 && (int)segments[i].positionCurrent.X < 800 && (int)segments[i].positionCurrent.Y >= 0 && (int)segments[i].positionCurrent.Y < 480)
                    {
                        if (levelmask[(int)segments[i].positionCurrent.X, (int)segments[i].positionCurrent.Y] != GlobalVariables.CLEARSPACE)
                        {
                            segments[i].moveunit = (segments[i].positionCurrent - segments[i].positionLast);
                            bool finish = false;
                            if (segments[i].moveunit != Vector2.Zero)
                            {
                                segments[i].moveunit.Normalize();
                                do
                                {
                                    segments[i].positionCurrent -= segments[i].moveunit;
                                    if ((int)segments[i].positionCurrent.X >= 0 && (int)segments[i].positionCurrent.X < 800 && (int)segments[i].positionCurrent.Y >= 0 && (int)segments[i].positionCurrent.Y < 480)
                                    {
                                        if (levelmask[(int)segments[i].positionCurrent.X, (int)segments[i].positionCurrent.Y] == GlobalVariables.CLEARSPACE)
                                            finish = true;
                                    }
                                    else
                                    {
                                        segments[i].positionCurrent = segments[i].positionLast;
                                        finish = true;
                                    }
                                } while (!finish);

                            }

                            /*
                            if (segments[i].moveunit != Vector2.Zero)
                            {
                                segments[i].moveunit.Normalize();
                                bool finish = false;
                                do
                                {
                                    segments[i].positionCurrent -= segments[i].moveunit;
                                    segments[i].moved += segments[i].moveunit;
                                    if ((levelmask[(int)segments[i].positionCurrent.X, (int)segments[i].positionCurrent.Y] == GlobalVariables.CLEARSPACE)||
                                        (segments[i].moved.LengthSquared() > (segments[i].positionCurrent - segments[i].positionLast).LengthSquared()))
                                    finish = true;
                                }
                                while (!finish);
                            }
                             */
                        }
                    }
                }

                //Constraint is that the Top Particle Remains Fixed to its position x=240.0f, y = 0.0f;
                segments[0].positionCurrent = attachPoint;
            }
        }
    }

    public class Segment
    {
        public Vector2 positionTemp;
        public Vector2 positionCurrent;
        public Vector2 positionLast;
        public Vector2 moveunit;
        public Vector2 moved;

        public Segment() { }

        public void VerletIntegrationStep(GameTime gameTime)
        {
            positionTemp = positionCurrent;

            positionCurrent.X += positionCurrent.X - positionLast.X;
            positionCurrent.Y += positionCurrent.Y - positionLast.Y + (float)(GlobalVariables.DistanceScaler*GlobalVariables.Gravity * gameTime.ElapsedGameTime.TotalSeconds * gameTime.ElapsedGameTime.TotalSeconds);

            positionLast = positionTemp;
        }
    }
}
