# Car Physics Test (2011)

A Windows Phone 7 prototype of top-down car handling (title text "PIXEL PEASANT : CAR PHYSICS TEST"). It sits between the 2009 drag sim and the 2012 Farseer car, and it is where the `TorqueCurve` (sine segments) and `Frictional_Slip_Model` classes first appear. They were later reused nearly verbatim in CarPhysicsFarseer. `Car.cs` (571 lines) models the engine (1000–8000 rpm), flywheel, clutch slip, a 6-speed box, a drivetrain treated as one cylinder, FR/FF/AWD drive types (FR is used), per-wheel road-slip velocity and a single slip-friction curve per wheel. It integrates the car's velocity and position by hand: there is no physics library. **The car body's rotation is commented out**, so `car_direction` never changes: steering only tilts the front-wheel forces, and the car cannot turn. The screen is 800x480 at 30 Hz (`TargetElapsedTime` 333333 ticks): a track image (an 800x480 `trackmask.png` is loaded into a colour array but never used), the car and four wheels, a semi-transparent touch steering bar (bottom left), a throttle/brake slider (right), gear up/down arrows, rpm and speed dials, and debug text. Input is touch only (`inputEngine` over TouchPanel), with GamePad Back to exit.

- XNA 4.0, Windows Phone profile (Reach). Files dated 27 April–12 May 2011.
- Source: `~/Documents/old_code/old_code/Coding/OldCode/Car Physics Test` (the only copy).
- Left out: `*.suo`, `*.user`, `*.cachefile`, bin/obj. No third-party libraries.
- Cleaning: nothing needed (`Car.cs:175` "engine retardation" is the physics term).
