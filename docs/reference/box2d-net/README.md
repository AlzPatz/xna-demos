# Box2D.NET reference (for the Car Handling port)

Package: `Box2D.NET` **3.1.654** (pure managed C#, no dependencies, in the offline cache). Pin it exactly: `<PackageReference Include="Box2D.NET" Version="[3.1.654]" />`.

`Box2DNetWorld.cs` and the spec files here are copied from the gas2d library (`gas2d/src/Gas2d/Physics/`), where they compile and are tested against this exact version. Use them as the working example of the API: world creation with zero gravity, static polygons, chains (loops), dynamic boxes, bullets, material friction/restitution, impulses, stepping, and reading position/rotation/velocity. They won't compile here as-is (they reference gas2d types); copy the calls, not the files.

Farseer 3.3 → Box2D.NET mapping (from the survey of `legacy/CarPhysicsFarseer`):
- `World(Vector2.Zero)` → `b2DefaultWorldDef()` with gravity (0,0), `b2CreateWorld`
- `CreateLoopShape` → `b2CreateChain` with loop = true
- `CreatePolygon` (3–8 verts) → `b2ComputeHull` + `b2MakePolygon` + `b2CreatePolygonShape` on a static body
- `CreateRectangle` → `b2MakeBox` on a dynamic body; `IsBullet` → bodyDef.isBullet / `b2Body_SetBullet`
- `Fixture.Restitution/Friction` → shape def material, or `b2Shape_SetRestitution/SetFriction`
- `ApplyLinearImpulse(i, p)` → `b2Body_ApplyLinearImpulse(id, i, p, true)`
- `Step(dt)` → `b2World_Step(world, dt, 4)`
- reads → `b2Body_GetPosition/GetRotation/GetLinearVelocity/GetAngularVelocity`, `b2Rot_GetAngle`
Box2D v3's soft-step solver won't bounce exactly like Farseer 3.3; re-tune restitution only if walls feel wrong.
