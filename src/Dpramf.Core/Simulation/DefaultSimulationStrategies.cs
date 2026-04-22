using System.Globalization;
using Dpramf.Core.Contracts;

namespace Dpramf.Core.Simulation;

public sealed class TimerEventEvaluator : IEventEvaluator
{
    public string SupportedEventType => "etTimer";

    public EventEvaluationResult Evaluate(
        EventContract eventContract,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context)
    {
        if (string.IsNullOrWhiteSpace(eventContract.Time))
        {
            return new EventEvaluationResult { Triggered = false };
        }

        var duration = TimeSpan.ParseExact(eventContract.Time, @"d\.hh\:mm\:ss", CultureInfo.InvariantCulture);
        return new EventEvaluationResult
        {
            Triggered = true,
            NextEventTime = snapshot.CurrentTime + duration.TotalHours
        };
    }
}

public sealed class FailRateEventEvaluator : IEventEvaluator
{
    public string SupportedEventType => "etFailRate";

    public EventEvaluationResult Evaluate(
        EventContract eventContract,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context)
    {
        if (!TryParseLambda(eventContract.Lambda, out var lambda) || lambda <= 0)
        {
            return new EventEvaluationResult { Triggered = false };
        }

        var scale = ToHoursScale(eventContract.LambdaTimeRate);
        var lambdaPerHour = lambda * scale;
        if (lambdaPerHour <= 0)
        {
            return new EventEvaluationResult { Triggered = false };
        }

        var u = 1.0 - context.Random.NextDouble();
        var delta = -Math.Log(u) / lambdaPerHour;

        return new EventEvaluationResult
        {
            Triggered = true,
            NextEventTime = snapshot.CurrentTime + delta
        };
    }

    private static bool TryParseLambda(object? value, out double lambda)
    {
        lambda = 0;
        if (value is null)
        {
            return false;
        }

        if (value is double d)
        {
            lambda = d;
            return true;
        }

        if (value is int i)
        {
            lambda = i;
            return true;
        }

        if (value is string s)
        {
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out lambda);
        }

        if (value is System.Text.Json.JsonElement element)
        {
            if (element.ValueKind == System.Text.Json.JsonValueKind.Number && element.TryGetDouble(out var number))
            {
                lambda = number;
                return true;
            }

            if (element.ValueKind == System.Text.Json.JsonValueKind.String &&
                double.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var stringNumber))
            {
                lambda = stringNumber;
                return true;
            }
        }

        return false;
    }

    private static double ToHoursScale(string? lambdaTimeRate)
    {
        return lambdaTimeRate switch
        {
            "hr" => 1d,
            "min" => 60d,
            "sec" => 3600d,
            "day" => 1d / 24d,
            _ => 1d
        };
    }
}

public sealed class TransitionActionExecutor : IActionExecutor
{
    public string SupportedActionType => "atTransition";

    public void Execute(
        ActionContract actionContract,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context)
    {
        if (actionContract.NewStates is null || actionContract.NewStates.Count == 0)
        {
            return;
        }

        var nextState = SelectNextState(actionContract, context.Random);
        if (nextState is null || string.IsNullOrWhiteSpace(nextState.ToState))
        {
            return;
        }

        snapshot.ActiveStates = [nextState.ToState];
    }

    private static NewStateContract? SelectNextState(ActionContract actionContract, Random random)
    {
        var transitions = actionContract.NewStates!;
        var totalWeight = transitions.Sum(t => t.Prob);
        if (totalWeight <= 0)
        {
            return transitions[0];
        }

        var roll = random.NextDouble() * totalWeight;
        var cumulative = 0d;
        foreach (var transition in transitions)
        {
            cumulative += transition.Prob;
            if (roll <= cumulative)
            {
                return transition;
            }
        }

        return transitions[^1];
    }
}

public sealed class DefaultEventEvaluatorRegistry : IEventEvaluatorRegistry
{
    private readonly Dictionary<string, IEventEvaluator> _evaluators;

    public DefaultEventEvaluatorRegistry(IEnumerable<IEventEvaluator> evaluators)
    {
        _evaluators = evaluators.ToDictionary(e => e.SupportedEventType, StringComparer.Ordinal);
    }

    public bool TryGet(string eventType, out IEventEvaluator evaluator)
    {
        return _evaluators.TryGetValue(eventType, out evaluator!);
    }
}

public sealed class DefaultActionExecutorRegistry : IActionExecutorRegistry
{
    private readonly Dictionary<string, IActionExecutor> _executors;

    public DefaultActionExecutorRegistry(IEnumerable<IActionExecutor> executors)
    {
        _executors = executors.ToDictionary(e => e.SupportedActionType, StringComparer.Ordinal);
    }

    public bool TryGet(string actionType, out IActionExecutor executor)
    {
        return _executors.TryGetValue(actionType, out executor!);
    }
}
