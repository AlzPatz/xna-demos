namespace XnaDemos.Demos.CarHandling.Model;

/// <summary>
/// One step's controls for the car, mapping obj_CarInput.cs:10-16
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/Car/obj_CarInput.cs).
/// </summary>
/// <param name="Throttle">0..1 (f_Acc, obj_CarInput.cs:10).</param>
/// <param name="Brake">0..1 (f_Brake, obj_CarInput.cs:11).</param>
/// <param name="Steering">Stick X, -1..1: negative = left, positive = right; full lock is
/// pi/8 rad (Car.cs:78) (f_Steering, obj_CarInput.cs:12).</param>
/// <param name="Clutch">Clutch engagement, 0..1: 1 = engaged (drive), 0 = pedal down (f_Clutch,
/// obj_CarInput.cs:13). The original stores 1 minus the right stick (Game1.cs:457-462), so a pad at
/// rest is fully engaged; that mapping belongs to the host (ticket 2), not the model.</param>
/// <param name="ShiftUp">Shift-up button edge for this step (b_JustChangedUp, obj_CarInput.cs:14).
/// Only read with the Manual transmission (Car.cs:269-279).</param>
/// <param name="ShiftDown">Shift-down button edge for this step (b_JustChangedDown,
/// obj_CarInput.cs:15). Only read with the Manual transmission (Car.cs:280-288).</param>
/// <param name="Reverse">Reverse push held (b_Reverse, obj_CarInput.cs:16; Car.cs:887-892).</param>
public readonly record struct CarInput(
    float Throttle,
    float Brake,
    float Steering,
    float Clutch,
    bool ShiftUp,
    bool ShiftDown,
    bool Reverse);
