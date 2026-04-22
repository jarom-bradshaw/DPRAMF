using Dpramf.Core.Contracts;

namespace Dpramf.Core.Simulation;

public interface IActionExecutor
{
    string SupportedActionType { get; }

    void Execute(
        ActionContract actionContract,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context);
}
