using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.GamerServices;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;

namespace GoodOleGolf
{
    //Base class for the swing control
    public class BaseSwingControl
    {
        public bool boolSwingJustStarted = false;
        public bool boolHasInitialSwingFinished = false;
        public bool boolStillFinishingSwing = false;

        public Vector2 ballLaunchVelocity;

        public float arm_angle = 0.0f;

        public Texture2D redsquare;

        public BaseSwingControl(Texture2D RedSquare)
        {
            redsquare = RedSquare;
        }

        public virtual void Update(GameTime gametime, inputEngine input)
        {

        }

        public virtual void Draw(GameTime gametime, SpriteBatch spritebatch)
        {

        }

        public virtual void Reset()
        {

        }
    }

    //Press and Flick type enums
    public enum PressHoldFlick_State { Nothing, Pressing, Flicking, Firing, Fired }
    public enum SwingStage { PullBack, DownSwing, UpSwing, HeldHigh}

    //Press Hold Flick Type
    public class NormalSwing_PressHoldFlick : BaseSwingControl
    {

        PressHoldFlick_State state;
        SwingStage swing_stage;

        float maxangle = (float)(Math.PI * 0.85f);
        float timeformaximum = 1000.0f;
        float timeheld = 0.0f;
        int direction = 1;

        float shotdirection;

        float timeforhalfswing = 300.0f;
        float swingtime = 0.0f;

        Vector2 startposition;
        Vector2 endposition;

        Vector2 unit_direction;
        float shot_force;

        bool juststartswing = false;
        bool justfired = false;

        public NormalSwing_PressHoldFlick(Texture2D RedSquare) : base (RedSquare)
        {
            Reset();
        }
        public override void Update(GameTime gametime, inputEngine input)
        {
            switch (state)
            {
                case PressHoldFlick_State.Nothing:
                    if (input.NumberOfCurrentTouchPoints > 0 && input.CurrentTouchPoints[0].TimeTouched == 0.0f)
                    {
                        state = PressHoldFlick_State.Pressing;
                        startposition = new Vector2(input.CurrentTouchPoints[0].XPos, input.CurrentTouchPoints[0].YPos);
                        direction = 0;
                    }
                    break;
                case PressHoldFlick_State.Pressing:
                    if (input.NumberOfCurrentTouchPoints > 0)
                    {
                        if (direction == 1)
                        {
                            timeheld += (float)gametime.ElapsedGameTime.TotalMilliseconds;
                            if (timeheld > timeformaximum)
                            {
                                timeheld = timeformaximum;
                                direction = -1;
                            }
                        }
                        else
                        {
                            timeheld -= (float)gametime.ElapsedGameTime.TotalMilliseconds;
                            if (timeheld < 0.0f)
                            {
                                timeheld = 0.0f;
                                direction = 1;
                            }
                        }

                        endposition = new Vector2(input.CurrentTouchPoints[0].XPos, input.CurrentTouchPoints[0].YPos);
                    }
                    else
                    {
                        state = PressHoldFlick_State.Flicking;
                    }
                    break;
                case PressHoldFlick_State.Flicking:
                    unit_direction = endposition - startposition;
                    unit_direction.Normalize();
                    if (unit_direction.X >= 0) shotdirection = 1.0f;
                    else shotdirection = -1.0f;
                    shot_force = timeheld / timeformaximum;
                    juststartswing = true;
                    state = PressHoldFlick_State.Firing;
                    swing_stage = SwingStage.PullBack;
                    break;
                case PressHoldFlick_State.Firing:
                    if (juststartswing)
                    {
                        juststartswing = false;
                        arm_angle = 0.0f;
                        swingtime = 0.0f;
                        swing_stage = SwingStage.PullBack;
                    }

                    switch (swing_stage)
                    {
                        case SwingStage.PullBack:
                            swingtime += (float)gametime.ElapsedGameTime.TotalMilliseconds;

                            if (swingtime > timeforhalfswing)
                            {
                                swingtime = timeforhalfswing;
                                swing_stage = SwingStage.DownSwing;
                            }

                            //Sort out the angle
                            arm_angle = shotdirection * shot_force * ((float)((Math.Cos((double)(Math.PI + (swingtime * (Math.PI / timeforhalfswing)))) + 1.0) / 2.0) * maxangle);

                            //Now set the swing time to zero if we are moving on
                            if (swing_stage == SwingStage.DownSwing) swingtime = 0.0f;
                            break;

                        case SwingStage.DownSwing:
                            swingtime += (float)gametime.ElapsedGameTime.TotalMilliseconds;

                            if (swingtime > timeforhalfswing)
                            {
                                swingtime = timeforhalfswing;
                                state = PressHoldFlick_State.Fired;
                                justfired = true;
                                swing_stage = SwingStage.UpSwing;
                            }

                            arm_angle = shotdirection * shot_force * (maxangle - (((float)(Math.Cos((double)(Math.PI + (swingtime * (Math.PI / (2.0f * timeforhalfswing))))) + 1.0)) * maxangle));

                            if (swing_stage == SwingStage.UpSwing) swingtime = 0.0f;
                            break;
                    }

                    break;
                case PressHoldFlick_State.Fired:
                    if (justfired)
                    {
                        justfired = false;
                        boolHasInitialSwingFinished = true;
                        boolStillFinishingSwing = true;
                        ballLaunchVelocity = unit_direction * GlobalVariables.hit_power_scaler * shot_force;
                    }

                    switch (swing_stage)
                    {
                        case SwingStage.UpSwing:
                              swingtime += (float)gametime.ElapsedGameTime.TotalMilliseconds;

                            if (swingtime > timeforhalfswing)
                            {
                                swingtime = timeforhalfswing;
                                swing_stage = SwingStage.HeldHigh;
                            }

                            arm_angle = shotdirection * shot_force * ((((float)(Math.Cos((double)(Math.PI + (swingtime * (Math.PI / (2.0f * timeforhalfswing))))) + 1.0)) * -maxangle));

                            break;
                        case SwingStage.HeldHigh:
                            arm_angle =shot_force * -maxangle;
                            boolStillFinishingSwing = false;
                            break;
                    }
                    break;
            }

            base.Update(gametime, input);
        }

        public override void Draw(GameTime gametime, SpriteBatch spritebatch)
        {
            switch (state)
            {
                case PressHoldFlick_State.Nothing:
                    break;
                case PressHoldFlick_State.Pressing:
                     spritebatch.Draw(redsquare, new Rectangle(40,40, (int)(200.0f * (timeheld / timeformaximum)), 20), new Rectangle(0,0,1,1), Color.Red);
                    break;
                case PressHoldFlick_State.Flicking:
                    spritebatch.Draw(redsquare, new Rectangle(40, 40, (int)(200.0f * shot_force), 20), new Rectangle(0, 0, 1, 1), Color.Red);
                    break;
                case PressHoldFlick_State.Firing:
                    spritebatch.Draw(redsquare, new Rectangle(40, 40, (int)(200.0f * shot_force), 20), new Rectangle(0, 0, 1, 1), Color.Red);
                    break;
                case PressHoldFlick_State.Fired:
                    spritebatch.Draw(redsquare, new Rectangle(40, 40, (int)(200.0f * shot_force), 20), new Rectangle(0, 0, 1, 1), Color.Red);
                    break;
            }

            base.Draw(gametime, spritebatch);
        }

        public override void Reset()
        {
            state = PressHoldFlick_State.Nothing;
            swing_stage = SwingStage.PullBack;
            swingtime = 0.0f;
            arm_angle = 0.0f;
            timeheld = 0.0f;
            direction = 1;
            juststartswing = false;
            justfired = false;

            base.Reset();
        }
    }

    //Swipe by putting control type
    public class PuttingSwing_SwipeBy : BaseSwingControl
    {
        public PuttingSwing_SwipeBy(Texture2D RedSquare) : base (RedSquare)
        {

        }
        public override void Update(GameTime gametime, inputEngine input)
        {
            base.Update(gametime, input);
        }

        public override void Draw(GameTime gametime, SpriteBatch spritebatch)
        {
            base.Draw(gametime, spritebatch);
        }

        public override void Reset()
        {
            base.Reset();
        }
    }
}