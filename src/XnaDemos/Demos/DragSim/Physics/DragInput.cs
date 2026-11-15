namespace XnaDemos.Demos.DragSim.Physics;

/// <summary>
/// One step of driver input for <see cref="DragCar.Step"/>.
/// </summary>
/// <param name="Throttle">0..1, the right trigger (Game1.cs:185).</param>
/// <param name="Brake">0..1, the left trigger (Game1.cs:193).</param>
/// <param name="Clutch">
/// How far the clutch pedal is pressed, 0..1 (0 = fully out, engaged). The original passes the
/// engagement value 1 - pressed to the car (Game1.cs:186-190), and only a pressed amount of exactly 0
/// counts as "clutch fully out" for the lock-up test (CarClass.cs:247-248).
/// </param>
/// <param name="GearUp">Edge: true on the one step the gear-up button goes down (Game1.cs:196-203).</param>
/// <param name="GearDown">Edge: true on the one step the gear-down button goes down (Game1.cs:204-211).</param>
/// <param name="Boost">
/// Held boost. Selects the boost factor 3.0f (Game1.cs:98, 178), otherwise 1.0f (Game1.cs:179).
/// </param>
public readonly record struct DragInput(float Throttle, float Brake, float Clutch, bool GearUp, bool GearDown, bool Boost);
