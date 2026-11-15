namespace Gas2D
{
    /// <summary>
    /// How a physics body moves.
    /// </summary>
    public enum BodyKind : byte
    {
        /// <summary>Never moves and has infinite mass.</summary>
        Static = 0,

        /// <summary>Moves only by its set velocity; forces and collisions don't push it.</summary>
        Kinematic = 1,

        /// <summary>Moves under gravity, forces, impulses and collisions.</summary>
        Dynamic = 2,
    }
}
