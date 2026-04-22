namespace Dpramf.Core.Simulation;

public interface IEventEvaluatorRegistry
{
    bool TryGet(string eventType, out IEventEvaluator evaluator);
}

public interface IActionExecutorRegistry
{
    bool TryGet(string actionType, out IActionExecutor executor);
}
