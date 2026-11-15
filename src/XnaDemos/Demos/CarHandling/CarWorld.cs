using System.Numerics;
using Box2D.NET;
using XnaDemos.Demos.CarHandling.Model;
using static Box2D.NET.B2Bodies;
using static Box2D.NET.B2Geometries;
using static Box2D.NET.B2Hulls;
using static Box2D.NET.B2MathFunction;
using static Box2D.NET.B2Shapes;
using static Box2D.NET.B2Types;
using static Box2D.NET.B2Worlds;

namespace XnaDemos.Demos.CarHandling;

/// <summary>
/// The physics world of Car Handling on Box2D.NET 3.1.654 (the only file that uses it), in metres:
/// the Farseer set-up of Game1.cs:108-252 and Car.cs:184-208, 325-328
/// (legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseer/). Calls follow
/// docs/reference/box2d-net/Box2DNetWorld.cs.
///
/// Step does what Game1.Update does for one car (Game1.cs:297-316): fill the wheel surfaces from
/// the mask (Car.cs:206), run the car model on the body state (Car.cs:207), apply its four wheel
/// impulses at their world points and its centre impulse, step the world by min(dt, 1/30)
/// (Game1.cs:306), and read the body back (Car.cs:325-328).
///
/// Box2D.NET keeps at most 128 worlds in one static array, so dispose every CarWorld.
/// </summary>
public sealed class CarWorld : IDisposable
{
    // b2CreateWorld and b2DestroyWorld share a static world array with no lock of their own, and
    // xunit runs test classes in parallel.
    private static readonly object WorldLock = new();

    /// <summary>Box2D sub-steps per step (docs/reference/box2d-net/README.md: Step(dt) -> b2World_Step(world, dt, 4)).</summary>
    public const int SubSteps = 4;

    /// <summary>Track texture size, px (Game1.cs:123-124; track_texture_texture.png is 2048x2048).</summary>
    public const int TrackWidthPx = 2048;
    /// <summary>Track texture size, px (Game1.cs:123-124).</summary>
    public const int TrackHeightPx = 2048;

    /// <summary>Car fixture restitution. Config.cs:13.</summary>
    public const float CarRestitution = 0.7f;
    /// <summary>Car fixture friction. Config.cs:14.</summary>
    public const float CarFriction = 0.4f;
    /// <summary>Wall fixture restitution. Config.cs:16.</summary>
    public const float WallRestitution = 0.7f;
    /// <summary>Wall fixture friction. Config.cs:17.</summary>
    public const float WallFriction = 0.5f;
    /// <summary>Wall polygon density (BodyFactory.CreatePolygon(world, verts, 1.0f)). Game1.cs:241.</summary>
    public const float WallDensity = 1.0f;

    /// <summary>Player 1's start, track px. Game1.cs:380.</summary>
    public static readonly Vector2 StartPositionPixels = new(230, 800);
    /// <summary>Starting rotation, rad (-MathHelper.PiOver2). Config.cs:37.</summary>
    public const float StartRotation = -MathF.PI / 2f;

    private readonly B2WorldId _worldId;
    private readonly B2BodyId _carId;
    private readonly TrackMask? _mask;
    private bool _disposed;

    /// <summary>The car model this world drives (1/3's port of Car.cs).</summary>
    public CarModel Model { get; } = new();

    /// <summary>The car body after the last step (or reset).</summary>
    public BodyState Body { get; private set; }

    /// <summary>Car centre in track px: body position / f_pixelwidth. Car.cs:327.</summary>
    public Vector2 PositionPixels => Body.Position / CarModel.MetresPerPixel;

    /// <summary>Number of wall polygons made into static bodies (degenerate hulls are skipped).</summary>
    public int WallCount { get; }

    /// <summary>Number of polygons passed in.</summary>
    public int PolygonCount { get; }

    /// <summary>The input of the last step.</summary>
    public CarInput LastInput { get; private set; }

    /// <summary>
    /// Builds the world: zero gravity, the boundary loop, the walls and the car at the start.
    /// </summary>
    /// <param name="walls">Wall polygons in metres (TrackCollisionXml.Parse).</param>
    /// <param name="mask">Surface mask; null = every wheel on surface 0.</param>
    public CarWorld(IReadOnlyList<TrackPolygon> walls, TrackMask? mask)
    {
        _mask = mask;
        PolygonCount = walls.Count;

        var worldDef = b2DefaultWorldDef();
        worldDef.gravity = new B2Vec2(0f, 0f); // new World(Vector2.Zero), Game1.cs:111
        lock (WorldLock)
        {
            _worldId = b2CreateWorld(in worldDef);
        }
        if (_worldId.index1 == 0)
        {
            throw new InvalidOperationException(
                "Box2D.NET allows at most 128 worlds at once; dispose a world before creating another.");
        }

        CreateBoundary();
        WallCount = CreateWalls(walls);
        _carId = CreateCar();
        Body = ReadBody();
    }

    /// <summary>
    /// The track boundary, Game1.cs:167-175: a static loop round the 2048x2048 px track.
    /// Farseer's loop collides on both sides, but a Box2D v3 chain is one-sided (it collides on the
    /// side its segment normals point to, the right of each segment's direction). The legacy order
    /// (0,0), (W,0), (W,H), (0,H) would put the normals outside, so the points are listed in the
    /// reverse order here to make the solid side face the inside of the track.
    /// </summary>
    private void CreateBoundary()
    {
        float w = TrackWidthPx * CarModel.MetresPerPixel;  // Game1.cs:169-170
        float h = TrackHeightPx * CarModel.MetresPerPixel; // Game1.cs:170-171
        var points = new[]
        {
            new B2Vec2(0f, 0f), // Game1.cs:168
            new B2Vec2(0f, h),  // Game1.cs:171
            new B2Vec2(w, h),   // Game1.cs:170
            new B2Vec2(w, 0f),  // Game1.cs:169
        };

        var bodyDef = b2DefaultBodyDef();
        bodyDef.type = B2BodyType.b2_staticBody; // loopEdge.IsStatic = true, Game1.cs:174
        var bodyId = b2CreateBody(_worldId, in bodyDef);

        // Farseer's CreateLoopShape fixture keeps its defaults in the original; the walls'
        // material is used here, as the plan asks.
        var shapeDef = b2DefaultShapeDef();
        shapeDef.material.friction = WallFriction;
        shapeDef.material.restitution = WallRestitution;

        var chain = b2DefaultChainDef();
        chain.points = points;
        chain.count = points.Length;
        chain.materials = new[] { shapeDef.material };
        chain.materialCount = 1;
        chain.filter = shapeDef.filter;
        chain.isLoop = true;
        b2CreateChain(bodyId, in chain);
    }

    /// <summary>
    /// AddTrackCollisionObjects, Game1.cs:231-252: one static polygon body per wall, at its centre.
    /// b2ComputeHull orders the points itself (the original calls ForceCounterClockWise,
    /// Game1.cs:240). A polygon whose hull is degenerate is skipped.
    /// </summary>
    private int CreateWalls(IReadOnlyList<TrackPolygon> walls)
    {
        int made = 0;
        foreach (var wall in walls)
        {
            var points = new B2Vec2[wall.Vertices.Length];
            for (int i = 0; i < points.Length; i++) points[i] = V(wall.Vertices[i]);
            var hull = b2ComputeHull(points, points.Length);
            if (hull.count == 0) continue;

            var bodyDef = b2DefaultBodyDef();
            bodyDef.type = B2BodyType.b2_staticBody; // body.IsStatic = true, Game1.cs:242
            bodyDef.position = V(wall.Centre);       // body.Position, Game1.cs:243
            var bodyId = b2CreateBody(_worldId, in bodyDef);

            var shapeDef = b2DefaultShapeDef();
            shapeDef.density = WallDensity;                      // Game1.cs:241
            shapeDef.material.restitution = WallRestitution;     // Game1.cs:246
            shapeDef.material.friction = WallFriction;           // Game1.cs:247
            var polygon = b2MakePolygon(in hull, 0f);
            b2CreatePolygonShape(bodyId, in shapeDef, in polygon);
            made++;
        }
        return made;
    }

    /// <summary>
    /// InitialiseBody, Car.cs:184-200: one dynamic bullet box, BoxLength x BoxWidth (0.95 of the
    /// 0.22-scaled 240x90 sprite, Car.cs:187), density = mass / box area (Car.cs:186).
    /// </summary>
    private B2BodyId CreateCar()
    {
        var bodyDef = b2DefaultBodyDef();
        bodyDef.type = B2BodyType.b2_dynamicBody;                                 // IsStatic = false, Car.cs:188
        bodyDef.isBullet = true;                                                  // Car.cs:189
        bodyDef.position = V(StartPositionPixels * CarModel.MetresPerPixel);      // Car.cs:192
        bodyDef.rotation = b2MakeRot(StartRotation);                              // Car.cs:193
        var bodyId = b2CreateBody(_worldId, in bodyDef);

        var shapeDef = b2DefaultShapeDef();
        shapeDef.density = CarModel.CarMass / (CarModel.BoxLength * CarModel.BoxWidth); // Car.cs:186
        shapeDef.material.restitution = CarRestitution;                                 // Car.cs:197
        shapeDef.material.friction = CarFriction;                                       // Car.cs:198
        var box = b2MakeBox(CarModel.BoxLength / 2f, CarModel.BoxWidth / 2f);           // Car.cs:187
        b2CreatePolygonShape(bodyId, in shapeDef, in box);
        return bodyId;
    }

    /// <summary>
    /// One update for the car (Game1.cs:299-310): surfaces (Car.cs:206), the model (Car.cs:207),
    /// its impulses (Car.cs:425, 591, 891), world.Step(min(dt, 1/30)) (Game1.cs:306), then
    /// UpdatePosition (Car.cs:325-328).
    /// </summary>
    public void Step(float dt, CarInput input)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        LastInput = input;

        BodyState body = ReadBody();
        if (_mask != null)
            _mask.SurfaceUnderTyres(body.Position / CarModel.MetresPerPixel, body.Rotation, Model.WheelSurface);
        else
            Array.Clear(Model.WheelSurface);

        var impulses = Model.Step(dt, input, body);
        foreach (var impulse in impulses)
            b2Body_ApplyLinearImpulse(_carId, V(impulse.Impulse), V(impulse.Point), true); // Car.cs:591
        b2Body_ApplyLinearImpulseToCenter(_carId, V(Model.CentreImpulse), true);           // Car.cs:425, 891

        b2World_Step(_worldId, MathF.Min(dt, CarModel.MaxStep), SubSteps); // Game1.cs:306

        Body = ReadBody(); // Car.cs:327
    }

    /// <summary>Puts the car somewhere for a test: position (m), rotation (rad), velocity (m/s), no spin.</summary>
    internal void ResetCar(Vector2 positionMetres, float rotation, Vector2 velocity)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        b2Body_SetTransform(_carId, V(positionMetres), b2MakeRot(rotation));
        b2Body_SetLinearVelocity(_carId, V(velocity));
        b2Body_SetAngularVelocity(_carId, 0f);
        Body = ReadBody();
    }

    private BodyState ReadBody() => new(
        U(b2Body_GetPosition(_carId)),
        b2Rot_GetAngle(b2Body_GetRotation(_carId)),
        U(b2Body_GetLinearVelocity(_carId)),
        b2Body_GetAngularVelocity(_carId));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        lock (WorldLock)
        {
            if (b2World_IsValid(_worldId))
                b2DestroyWorld(_worldId);
        }
    }

    private static B2Vec2 V(Vector2 v) => new(v.X, v.Y);

    private static Vector2 U(B2Vec2 v) => new(v.X, v.Y);
}
