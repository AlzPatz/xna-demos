using System.Numerics;
using Box2D.NET;
using static Box2D.NET.B2Types;
using static Box2D.NET.B2Worlds;
using static Box2D.NET.B2Bodies;
using static Box2D.NET.B2Shapes;
using static Box2D.NET.B2Geometries;
using static Box2D.NET.B2Hulls;
using static Box2D.NET.B2MathFunction;
using static Box2D.NET.B2Joints;
using static Box2D.NET.B2DistanceJoints;

namespace Gas2D
{
    /// <summary>
    /// The <see cref="PhysicsWorld"/> backend for ikpil's Box2D.NET 3.1.654. One Box2D.NET world in metres.
    /// Box2D.NET allows at most 128 worlds at once, so dispose every world.
    /// </summary>
    public sealed class Box2DNetWorld : PhysicsWorld
    {
        // b2CreateWorld and b2DestroyWorld share a static world array with no lock of their own.
        private static readonly object WorldLock = new();

        private readonly B2WorldId worldId;

        /// <summary>
        /// Makes a Box2D.NET world with the given settings.
        /// </summary>
        /// <param name="settings">The settings, in game units.</param>
        /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The settings are out of range (see <see cref="PhysicsWorld"/>).</exception>
        /// <exception cref="InvalidOperationException">128 Box2D.NET worlds already exist.</exception>
        public Box2DNetWorld(PhysicsSettings settings)
            : base(settings)
        {
            var def = b2DefaultWorldDef();
            def.gravity = V(ToMetres(settings.Gravity));
            def.enableSleep = settings.AllowSleep;

            lock (WorldLock)
            {
                worldId = b2CreateWorld(in def);
            }

            if (worldId.index1 == 0)
            {
                throw new InvalidOperationException(
                    "Box2D.NET allows at most 128 worlds at once; dispose a world before creating another.");
            }
        }

        /// <inheritdoc/>
        protected override BodyId CreateBodyCore(BodySpec specInMetres)
        {
            var def = b2DefaultBodyDef();
            def.type = specInMetres.Kind switch
            {
                BodyKind.Static => B2BodyType.b2_staticBody,
                BodyKind.Kinematic => B2BodyType.b2_kinematicBody,
                _ => B2BodyType.b2_dynamicBody,
            };
            def.position = V(specInMetres.Position);
            def.rotation = b2MakeRot(specInMetres.Angle);
            def.linearVelocity = V(specInMetres.Velocity);
            def.angularVelocity = specInMetres.AngularVelocity;
            def.linearDamping = specInMetres.LinearDamping;
            def.angularDamping = specInMetres.AngularDamping;
            def.gravityScale = specInMetres.GravityScale;
            def.motionLocks.angularZ = specInMetres.FixedRotation;
            def.isBullet = specInMetres.IsBullet;

            return Pack(b2CreateBody(worldId, in def));
        }

        /// <inheritdoc/>
        protected override ShapeId AddShapeCore(BodyId body, ShapeSpec shapeInMetres)
        {
            var bodyId = UnpackBody(body);
            var shape = shapeInMetres;

            var def = b2DefaultShapeDef();
            def.density = shape.Density;
            def.material.friction = shape.Friction;
            def.material.restitution = shape.Bounciness;
            def.isSensor = shape.IsSensor;
            def.filter.categoryBits = shape.Filter.Category;
            def.filter.maskBits = shape.Filter.Mask;
            def.filter.groupIndex = shape.Filter.Group;
            def.enableSensorEvents = true;
            def.enableContactEvents = true;

            switch (shape.Kind)
            {
                case ShapeKind.Box:
                {
                    var polygon = b2MakeOffsetBox(shape.Size.X / 2f, shape.Size.Y / 2f, V(shape.Offset), b2MakeRot(shape.Angle));
                    return Pack(b2CreatePolygonShape(bodyId, in def, in polygon));
                }

                case ShapeKind.Circle:
                {
                    var circle = new B2Circle(V(shape.Offset), shape.Radius);
                    return Pack(b2CreateCircleShape(bodyId, in def, in circle));
                }

                case ShapeKind.Segment:
                {
                    var segment = new B2Segment(V(shape.Points[0]), V(shape.Points[1]));
                    return Pack(b2CreateSegmentShape(bodyId, in def, in segment));
                }

                case ShapeKind.Polygon:
                {
                    var points = ToB2(shape.Points);
                    var hull = b2ComputeHull(points, points.Length);
                    if (hull.count == 0)
                    {
                        throw new ArgumentException("The polygon's points make no convex hull.", nameof(shapeInMetres));
                    }

                    var polygon = b2MakePolygon(in hull, 0f);
                    return Pack(b2CreatePolygonShape(bodyId, in def, in polygon));
                }

                case ShapeKind.Chain:
                {
                    // Chains keep the engine's own winding: solid on the right of the point order (see ShapeSpec.Chain).
                    var points = ToB2(shape.Points);
                    var material = def.material;
                    var chain = b2DefaultChainDef();
                    chain.points = points;
                    chain.count = points.Length;
                    chain.materials = new[] { material };
                    chain.materialCount = 1;
                    chain.filter = def.filter;
                    chain.isLoop = shape.Loop;
                    chain.enableSensorEvents = true;
                    b2CreateChain(bodyId, in chain);
                    return ShapeId.None;
                }

                default:
                    throw new ArgumentException($"Unknown shape kind {shape.Kind}.", nameof(shapeInMetres));
            }
        }

        /// <inheritdoc/>
        protected override void DestroyBodyCore(BodyId body) => b2DestroyBody(UnpackBody(body));

        /// <inheritdoc/>
        protected override bool IsValidCore(BodyId body) => b2Body_IsValid(UnpackBody(body));

        /// <inheritdoc/>
        protected override BodyId BodyOfCore(ShapeId shape)
        {
            var id = UnpackShape(shape);
            return b2Shape_IsValid(id) ? Pack(b2Shape_GetBody(id)) : BodyId.None;
        }

        /// <inheritdoc/>
        protected override Vector2 GetPositionCore(BodyId body) => U(b2Body_GetPosition(UnpackBody(body)));

        /// <inheritdoc/>
        protected override float GetAngleCore(BodyId body) => b2Rot_GetAngle(b2Body_GetRotation(UnpackBody(body)));

        /// <inheritdoc/>
        protected override void SetTransformCore(BodyId body, Vector2 position, float angle) =>
            b2Body_SetTransform(UnpackBody(body), V(position), b2MakeRot(angle));

        /// <inheritdoc/>
        protected override Vector2 GetVelocityCore(BodyId body) => U(b2Body_GetLinearVelocity(UnpackBody(body)));

        /// <inheritdoc/>
        protected override void SetVelocityCore(BodyId body, Vector2 velocity) =>
            b2Body_SetLinearVelocity(UnpackBody(body), V(velocity));

        /// <inheritdoc/>
        protected override float GetAngularVelocityCore(BodyId body) => b2Body_GetAngularVelocity(UnpackBody(body));

        /// <inheritdoc/>
        protected override void SetAngularVelocityCore(BodyId body, float radiansPerSecond) =>
            b2Body_SetAngularVelocity(UnpackBody(body), radiansPerSecond);

        /// <inheritdoc/>
        protected override void ApplyImpulseCore(BodyId body, Vector2 impulse) =>
            b2Body_ApplyLinearImpulseToCenter(UnpackBody(body), V(impulse), true);

        /// <inheritdoc/>
        protected override void ApplyForceCore(BodyId body, Vector2 force) =>
            b2Body_ApplyForceToCenter(UnpackBody(body), V(force), true);

        /// <inheritdoc/>
        protected override void StepCore(float stepSeconds, int subSteps, List<Touch> began, List<Touch> ended)
        {
            b2World_Step(worldId, stepSeconds, subSteps);

            var contacts = b2World_GetContactEvents(worldId);
            for (int i = 0; i < contacts.beginCount; i++)
            {
                AddTouch(began, contacts.beginEvents[i].shapeIdA, contacts.beginEvents[i].shapeIdB, false);
            }

            for (int i = 0; i < contacts.endCount; i++)
            {
                AddTouch(ended, contacts.endEvents[i].shapeIdA, contacts.endEvents[i].shapeIdB, false);
            }

            var sensors = b2World_GetSensorEvents(worldId);
            for (int i = 0; i < sensors.beginCount; i++)
            {
                AddTouch(began, sensors.beginEvents[i].sensorShapeId, sensors.beginEvents[i].visitorShapeId, true);
            }

            for (int i = 0; i < sensors.endCount; i++)
            {
                AddTouch(ended, sensors.endEvents[i].sensorShapeId, sensors.endEvents[i].visitorShapeId, true);
            }
        }

        /// <inheritdoc/>
        protected override void CastRayCore(
            Vector2 origin, Vector2 translation, CollisionFilter filter, bool includeSensors, bool closestOnly, List<RayHit> into)
        {
            // b2World_CastRay, not b2World_CastRayClosest: the latter stops at a sensor. Hit order isn't part of the
            // engine's contract; the base sorts. Return -1 to skip a shape, the fraction to clip, 1 to go on.
            var query = Query(filter);
            b2World_CastRay(
                worldId,
                V(origin),
                V(translation),
                query,
                (shapeId, point, normal, fraction, _) =>
                {
                    if (!includeSensors && b2Shape_IsSensor(shapeId))
                    {
                        return -1f;
                    }

                    into.Add(new RayHit(Pack(b2Shape_GetBody(shapeId)), Pack(shapeId), U(point), U(normal), fraction));
                    return closestOnly ? fraction : 1f;
                },
                this);
        }

        /// <inheritdoc/>
        protected override void OverlapBoxCore(Vector2 lower, Vector2 upper, CollisionFilter filter, bool includeSensors, List<BodyId> into)
        {
            // The engine tests its padded tree boxes, not the exact shapes.
            var query = Query(filter);
            var aabb = new B2AABB(V(lower), V(upper));
            b2World_OverlapAABB(
                worldId,
                aabb,
                query,
                (shapeId, _) =>
                {
                    if (includeSensors || !b2Shape_IsSensor(shapeId))
                    {
                        into.Add(Pack(b2Shape_GetBody(shapeId)));
                    }

                    return true;
                },
                this);
        }

        /// <inheritdoc/>
        protected override JointId CreateDistanceJointCore(BodyId a, BodyId b, DistanceJointSpec specInMetres)
        {
            var spec = specInMetres;
            var def = b2DefaultDistanceJointDef();
            def.@base.bodyIdA = UnpackBody(a);
            def.@base.bodyIdB = UnpackBody(b);

            // The default frames have identity rotation; only the attachment points change.
            def.@base.localFrameA.p = V(spec.LocalAnchorA);
            def.@base.localFrameB.p = V(spec.LocalAnchorB);
            def.@base.collideConnected = spec.CollideConnected;
            def.length = spec.Length;
            def.enableLimit = spec.EnableLimit;
            def.minLength = spec.MinLength;
            def.maxLength = spec.MaxLength;
            def.enableSpring = spec.EnableSpring;
            def.hertz = spec.SpringHertz;
            def.dampingRatio = spec.SpringDamping;

            return Pack(b2CreateDistanceJoint(worldId, def));
        }

        /// <inheritdoc/>
        protected override void SetDistanceRangeCore(JointId joint, float minLength, float maxLength)
        {
            var id = UnpackJoint(joint);
            b2DistanceJoint_SetLengthRange(id, minLength, maxLength);

            // Setting the range leaves sleeping bodies asleep, so the new range would have no effect.
            b2Joint_WakeBodies(id);
        }

        /// <inheritdoc/>
        protected override void DestroyJointCore(JointId joint) => b2DestroyJoint(UnpackJoint(joint), true);

        /// <inheritdoc/>
        protected override bool IsValidJointCore(JointId joint) => b2Joint_IsValid(UnpackJoint(joint));

        /// <inheritdoc/>
        protected override void DisposeCore()
        {
            lock (WorldLock)
            {
                if (b2World_IsValid(worldId))
                {
                    b2DestroyWorld(worldId);
                }
            }
        }

        // A touch naming a destroyed shape (e.g. the end event after a touching body is destroyed) is dropped.
        private static void AddTouch(List<Touch> into, B2ShapeId a, B2ShapeId b, bool isSensor)
        {
            if (!b2Shape_IsValid(a) || !b2Shape_IsValid(b))
            {
                return;
            }

            into.Add(new Touch(Pack(b2Shape_GetBody(a)), Pack(a), Pack(b2Shape_GetBody(b)), Pack(b), isSensor));
        }

        private static BodyId Pack(B2BodyId id) =>
            new((long)(uint)id.index1 | (long)id.world0 << 32 | (long)id.generation << 48);

        private static ShapeId Pack(B2ShapeId id) =>
            new((long)(uint)id.index1 | (long)id.world0 << 32 | (long)id.generation << 48);

        private static B2BodyId UnpackBody(BodyId id) =>
            new((int)(uint)(id.Value & 0xFFFFFFFF), (ushort)(id.Value >> 32), (ushort)(id.Value >> 48));

        private static B2ShapeId UnpackShape(ShapeId id) =>
            new((int)(uint)(id.Value & 0xFFFFFFFF), (ushort)(id.Value >> 32), (ushort)(id.Value >> 48));

        private static JointId Pack(B2JointId id) =>
            new((long)(uint)id.index1 | (long)id.world0 << 32 | (long)id.generation << 48);

        private static B2JointId UnpackJoint(JointId id) =>
            new((int)(uint)(id.Value & 0xFFFFFFFF), (ushort)(id.Value >> 32), (ushort)(id.Value >> 48));

        // The engine applies the query rule itself: (shape.Category & Mask) != 0 && (Category & shape.Mask) != 0.
        private static B2QueryFilter Query(CollisionFilter filter)
        {
            var query = b2DefaultQueryFilter();
            query.categoryBits = filter.Category;
            query.maskBits = filter.Mask;
            return query;
        }

        private static B2Vec2[] ToB2(IReadOnlyList<Vector2> points)
        {
            var result = new B2Vec2[points.Count];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = V(points[i]);
            }

            return result;
        }

        private static B2Vec2 V(Vector2 v) => new(v.X, v.Y);

        private static Vector2 U(B2Vec2 v) => new(v.X, v.Y);
    }
}
