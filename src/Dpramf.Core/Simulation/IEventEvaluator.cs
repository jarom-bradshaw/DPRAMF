using Dpramf.Core.Contracts;

namespace Dpramf.Core.Simulation;

public interface IEventEvaluator
{
    string SupportedEventType { get; }

    EventEvaluationResult Evaluate(
        EventContract eventContract,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context);
}

public sealed class EventEvaluationResult
{
    public bool Triggered { get; set; }

    public double? NextEventTime { get; set; }
}
