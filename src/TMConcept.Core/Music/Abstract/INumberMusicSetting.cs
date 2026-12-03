namespace TMConcept.Core.Music;

/// <summary>A number setting (music 1): a whole number when <see cref="Decimals"/> is 0, otherwise a decimal one; a slider with a box.</summary>
public interface INumberMusicSetting : IMusicSetting
{
    /// <summary>The smallest value.</summary>
    double Min { get; }

    /// <summary>The largest value.</summary>
    double Max { get; }

    /// <summary>The step of the slider and the box.</summary>
    double Step { get; }

    /// <summary>The decimal places shown and passed (0 = a whole number).</summary>
    int Decimals { get; }
}
