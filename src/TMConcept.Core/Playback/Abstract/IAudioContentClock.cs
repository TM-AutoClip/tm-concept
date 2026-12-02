namespace TMConcept.Core.Playback;

/// <summary>The contract of <see cref="AudioContentClock"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IAudioContentClock
{
    /// <summary>The device read <paramref name="real"/> bytes of sound followed by <paramref name="padding"/> bytes of silence.</summary>
    void Given(int real, int padding);

    /// <summary>Real sound bytes played when the device has played <paramref name="deviceBytes"/> bytes.</summary>
    long ContentBytes(long deviceBytes);
}
