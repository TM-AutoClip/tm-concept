namespace TMConcept.Core.Diagnostics;

/// <summary>A running timed step (<see cref="StepScope"/>, code layout 3): disposing it (once) writes the step's line.</summary>
public interface IStepScope : IDisposable;
