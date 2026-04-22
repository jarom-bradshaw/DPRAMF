using System.Globalization;
using Dpramf.Core.Contracts;

namespace Dpramf.Core.Simulation;

public interface ISimulationRunner
{
    SimulationRunResult Run(EmraldModelContract model, SimulationRunContext context);
}

public sealed class SimulationRunner : ISimulationRunner
{
    private readonly IEventEvaluatorRegistry _eventRegistry;
    private readonly IActionExecutorRegistry _actionRegistry;

    public SimulationRunner(IEventEvaluatorRegistry eventRegistry, IActionExecutorRegistry actionRegistry)
    {
        _eventRegistry = eventRegistry;
        _actionRegistry = actionRegistry;
    }

    public SimulationRunResult Run(EmraldModelContract model, SimulationRunContext context)
    {
        var seed = context.Seed ?? Random.Shared.Next(int.MinValue, int.MaxValue);
        var maxSimTime = ParseDurationToHours(context.MaxSimTime);
        var runResult = new SimulationRunResult
        {
            Seed = seed,
            NumRuns = context.NumRuns
        };

        var stateList = model.StateList!;
        var eventList = model.EventList!;
        var actionList = model.ActionList!;

        var stateByName = stateList.ToDictionary(s => s.Name, StringComparer.Ordinal);
        var eventByName = eventList.ToDictionary(e => e.Name, StringComparer.Ordinal);
        var actionByName = actionList.ToDictionary(a => a.Name, StringComparer.Ordinal);
        var keyStates = stateList
            .Where(s => string.Equals(s.StateType, "stKeyState", StringComparison.Ordinal))
            .Select(s => s.Name)
            .ToArray();
        var startStates = stateList
            .Where(s => string.Equals(s.StateType, "stStart", StringComparison.Ordinal))
            .Select(s => s.Name)
            .ToArray();
        var terminalStates = stateList
            .Where(s => string.Equals(s.StateType, "stTerminal", StringComparison.Ordinal))
            .Select(s => s.Name)
            .ToHashSet(StringComparer.Ordinal);
        var keyCounts = keyStates.ToDictionary(s => s, _ => 0, StringComparer.Ordinal);

        for (var runIndex = 0; runIndex < context.NumRuns; runIndex++)
        {
            var random = new Random(seed + runIndex);
            var runContext = new SimulationRunContext
            {
                Seed = seed,
                NumRuns = context.NumRuns,
                MaxSimTime = context.MaxSimTime,
                Random = random
            };

            var snapshot = new SimulationStateSnapshot
            {
                CurrentTime = 0,
                ActiveStates = startStates.ToHashSet(StringComparer.Ordinal)
            };

            RunSingleSimulation(snapshot, runContext, stateByName, eventByName, actionByName, terminalStates, maxSimTime);

            foreach (var keyState in keyStates)
            {
                if (snapshot.ActiveStates.Contains(keyState))
                {
                    keyCounts[keyState]++;
                }
            }
        }

        foreach (var keyState in keyStates)
        {
            runResult.KeyStates.Add(new KeyStateAggregate
            {
                Name = keyState,
                Count = keyCounts[keyState],
                Rate = context.NumRuns == 0 ? 0 : (double)keyCounts[keyState] / context.NumRuns
            });
        }

        return runResult;
    }

    private void RunSingleSimulation(
        SimulationStateSnapshot snapshot,
        SimulationRunContext context,
        Dictionary<string, StateContract> stateByName,
        Dictionary<string, EventContract> eventByName,
        Dictionary<string, ActionContract> actionByName,
        HashSet<string> terminalStates,
        double maxSimTime)
    {
        while (true)
        {
            if (snapshot.ActiveStates.Any(terminalStates.Contains))
            {
                break;
            }

            var candidates = BuildCandidates(snapshot, context, stateByName, eventByName);
            if (candidates.Count == 0)
            {
                break;
            }

            var selected = candidates
                .OrderBy(c => c.EventTime)
                .ThenBy(c => c.StateName, StringComparer.Ordinal)
                .ThenBy(c => c.EventIndex)
                .First();

            if (selected.EventTime > maxSimTime)
            {
                break;
            }

            snapshot.CurrentTime = selected.EventTime;
            ExecuteSelectedActions(selected, snapshot, context, actionByName);
        }
    }

    private List<EventCandidate> BuildCandidates(
        SimulationStateSnapshot snapshot,
        SimulationRunContext context,
        Dictionary<string, StateContract> stateByName,
        Dictionary<string, EventContract> eventByName)
    {
        var candidates = new List<EventCandidate>();

        foreach (var stateName in snapshot.ActiveStates)
        {
            if (!stateByName.TryGetValue(stateName, out var state))
            {
                continue;
            }

            var pairCount = Math.Min(state.Events.Count, state.EventActions.Count);
            for (var pairIndex = 0; pairIndex < pairCount; pairIndex++)
            {
                var eventName = state.Events[pairIndex];
                if (!eventByName.TryGetValue(eventName, out var eventContract))
                {
                    continue;
                }

                if (!_eventRegistry.TryGet(eventContract.EvType, out var evaluator))
                {
                    continue;
                }

                var evaluation = evaluator.Evaluate(eventContract, snapshot, context);
                if (!evaluation.Triggered || !evaluation.NextEventTime.HasValue)
                {
                    continue;
                }

                if (evaluation.NextEventTime.Value < snapshot.CurrentTime)
                {
                    continue;
                }

                candidates.Add(new EventCandidate
                {
                    StateName = stateName,
                    EventIndex = pairIndex,
                    EventAction = state.EventActions[pairIndex],
                    EventTime = evaluation.NextEventTime.Value
                });
            }
        }

        return candidates;
    }

    private void ExecuteSelectedActions(
        EventCandidate selected,
        SimulationStateSnapshot snapshot,
        SimulationRunContext context,
        Dictionary<string, ActionContract> actionByName)
    {
        foreach (var actionName in selected.EventAction.Actions)
        {
            if (!actionByName.TryGetValue(actionName, out var actionContract))
            {
                continue;
            }

            if (!_actionRegistry.TryGet(actionContract.ActType, out var executor))
            {
                continue;
            }

            executor.Execute(actionContract, snapshot, context);
        }
    }

    private static double ParseDurationToHours(string value)
    {
        var duration = TimeSpan.ParseExact(value, @"d\.hh\:mm\:ss", CultureInfo.InvariantCulture);
        return duration.TotalHours;
    }

    private sealed class EventCandidate
    {
        public string StateName { get; set; } = string.Empty;

        public int EventIndex { get; set; }

        public EventActionContract EventAction { get; set; } = new();

        public double EventTime { get; set; }
    }
}
