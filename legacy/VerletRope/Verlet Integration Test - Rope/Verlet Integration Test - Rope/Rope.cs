using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace Verlet_Integration_Test___Rope
{
    public class Rope
    {
        public int numSegments = 50;
        public int numConstraintRelaxationInterations =100;
        public Segment[] segments;
        public int numVerletSteps = 2;

        public float disBetweenSegments = 4.5f;
        public float disBetweenSegmentsSquared;

        public float massRopeSegment = 1.0f;
        public float massEnd = 7.0f;

        public Rope()
        {
           
            segments = new Segment[numSegments];
            
            //Set up a rope dangling straight down
            for (int i = 0; i < numSegments; i++)
            {
                segments[i] = new Segment();
                segments[i].xCurrent = 240.0f -(i*2.0f);
                segments[i].yCurrent = 400.0f + (i * 3.0f);
            }

            SatisfyConstraints();
            SatisfyConstraints();
            SatisfyConstraints();
            SatisfyConstraints();
            SatisfyConstraints();
            SatisfyConstraints();

            for (int i = 0; i < numSegments; i++)
            {
                segments[i].xLast = segments[i].xCurrent;
                segments[i].yLast = segments[i].yCurrent;
            }

            disBetweenSegmentsSquared = disBetweenSegments * disBetweenSegments;
        }

        public void VerletIntegrationStep(GameTime gameTime)
        {
                for (int i = 0; i < numSegments; i++)
                {
                    segments[i].VerletIntegrationStep(gameTime);
                }
        }

        public void SatisfyConstraints()
        {
            //First Constraint is that the Top Particle Remains Fixed to its position x=240.0f, y = 0.0f;
            segments[0].xCurrent = 240.0f;
            segments[0].yCurrent = 400.0f;

            //Now we need to make sure that the segments do not become more than a certain distance apart, starting from the top we correct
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
                for (int i = 1; i < numSegments; i++)
                {
                    xdiff = segments[i].xCurrent - segments[i - 1].xCurrent;
                    ydiff = segments[i].yCurrent - segments[i - 1].yCurrent;
                    distancesquared = (xdiff * xdiff) + (ydiff * ydiff);
                    if (distancesquared > disBetweenSegmentsSquared)
                    {
                        //Have to move lower particle
                        distance = (float)Math.Sqrt((double)distancesquared);

                        /*
                        fraction = disBetweenSegments / distance;
                        fraction = 1.0f - fraction;
                        segments[i].xCurrent -= fraction * xdiff;
                        segments[i].yCurrent -= fraction * ydiff;
                         */

                        /*
                        unitx = xdiff / distance;
                        unity = ydiff / distance;
                        distancetocorrect = distance - disBetweenSegments;

                        segments[i].xCurrent -= distancetocorrect * unitx;
                        segments[i].yCurrent -= distancetocorrect * unity;
                        */

                        unitx = xdiff / distance;
                        unity = ydiff / distance;
                        distancetocorrect = distance - disBetweenSegments;

                        if (i < numSegments - 1)
                        {
                            segments[i].xCurrent -= 0.5f * distancetocorrect * unitx;
                            segments[i].yCurrent -= 0.5f * distancetocorrect * unity;

                            segments[i - 1].xCurrent += 0.5f * distancetocorrect * unitx;
                            segments[i - 1].yCurrent += 0.5f * distancetocorrect * unity;
                        }
                        else
                        {
                            fraction = massRopeSegment / (massEnd + massRopeSegment);
                            segments[i].xCurrent -= fraction * distancetocorrect * unitx;
                            segments[i].yCurrent -= fraction * distancetocorrect * unity;

                            fraction = massEnd / (massEnd + massRopeSegment);
                            segments[i - 1].xCurrent += fraction * distancetocorrect * unitx;
                            segments[i - 1].yCurrent += fraction * distancetocorrect * unity;
                        }
                    }
                }

                //First Constraint is that the Top Particle Remains Fixed to its position x=240.0f, y = 0.0f;
                segments[0].xCurrent = 240.0f;
                segments[0].yCurrent = 400.0f;
            }
        }
    }

    public class Segment
    {
        //static float gravity = 9.81f;
        static float gravity = 75.0f;
        public float xTemp;
        public float yTemp;

        public float xCurrent;
        public float yCurrent;

        public float xLast;
        public float yLast;

        public Segment() { }

        public void VerletIntegrationStep(GameTime gameTime)
        {
                xTemp = xCurrent;
                yTemp = yCurrent;

                xCurrent += xCurrent- xLast;
                xLast = xTemp;

                yCurrent += yCurrent - yLast + (float)(gravity * gameTime.ElapsedGameTime.TotalSeconds * gameTime.ElapsedGameTime.TotalSeconds);
                yLast = yTemp;
        }
    }
}
