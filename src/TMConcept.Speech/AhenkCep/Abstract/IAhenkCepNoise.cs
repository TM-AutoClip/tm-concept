namespace TMConcept.Speech.AhenkCep;

/// <summary>The seeded random numbers of Ahenk Cep's sampler.</summary>
internal interface IAhenkCepNoise
{
    /// <summary>The next 32-bit number.</summary>
    uint Next();
}
