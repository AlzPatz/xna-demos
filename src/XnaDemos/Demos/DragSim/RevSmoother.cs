namespace XnaDemos.Demos.DragSim;

/// <summary>
/// The rev counter smoothing ("CheatAndHideShakyRevs", Game1.cs:86-92, :284-305): the needle shows
/// the average of the last <see cref="NumRevsToStore"/> rpm values. Slots 0..3 fill first, then the
/// oldest is overwritten in a ring starting at slot 0.
/// Port note: the original keeps the store in static fields (Game1.cs:90-92); here each instance has
/// its own, so a new demo starts empty.
/// </summary>
internal sealed class RevSmoother
{
    /// <summary>Game1.cs:90.</summary>
    public const int NumRevsToStore = 4;

    private readonly float[] _storedRevs = new float[NumRevsToStore]; // Game1.cs:91
    private int _revStoreCount;                                      // Game1.cs:88
    private int _numberRevs;                                         // Game1.cs:89

    /// <summary>The last average (RPMTOSHOW, Game1.cs:92); 0 before the first push.</summary>
    public float Value { get; private set; }

    /// <summary>Stores <paramref name="rpm"/> and returns the average of the stored values. Game1.cs:286-304.</summary>
    public float Push(float rpm)
    {
        if (_numberRevs < NumRevsToStore)
        {
            _storedRevs[_numberRevs] = rpm;
            _numberRevs++;
            _revStoreCount = 0; // Game1.cs:290: replace slot 0 once full
        }
        else
        {
            _storedRevs[_revStoreCount] = rpm;
            _revStoreCount++;
            if (_revStoreCount > (NumRevsToStore - 1)) _revStoreCount = 0; // Game1.cs:296
        }

        // Game1.cs:300-302: average what we have
        float sum = 0.0f;
        for (int i = 0; i < _numberRevs; i++) sum += _storedRevs[i];
        Value = sum / (1.0f * _numberRevs);
        return Value;
    }

    /// <summary>Forgets every stored value.</summary>
    public void Clear()
    {
        Array.Clear(_storedRevs);
        _revStoreCount = 0;
        _numberRevs = 0;
        Value = 0.0f;
    }
}
