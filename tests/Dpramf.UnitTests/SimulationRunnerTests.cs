using System.Text.Json;
using Dpramf.Core.Contracts;
using Dpramf.Core.Simulation;

namespace Dpramf.UnitTests;

public sealed class SimulationRunnerTests
{
    private readonly ISimulationRunner _runner;

    public SimulationRunnerTests()
    {
        var eventRegistry = new DefaultEventEvaluatorRegistry(
        [
            new TimerEventEvaluator(),
            new FailRateEventEvaluator()
        ]);
        var actionRegistry = new DefaultActionExecutorRegistry([new TransitionActionExecutor()]);
        _runner = new SimulationRunner(eventRegistry, actionRegistry);
    }

    [Fact]
    public void Run_SameSeed_ProducesDeterministicAggregateResults()
    {
        var model = CreateSeedSensitiveModel();
        var context = new SimulationRunContext
        {
            Seed = 12345,
            NumRuns = 250,
            MaxSimTime = "5.00:00:00"
        };

        var first = _runner.Run(model, context);
        var second = _runner.Run(model, context);

        Assert.Equal(first.Seed, second.Seed);
        Assert.Equal(first.NumRuns, second.NumRuns);
        Assert.Equal(first.KeyStates.Count, second.KeyStates.Count);

        for (var i = 0; i < first.KeyStates.Count; i++)
        {
            Assert.Equal(first.KeyStates[i].Name, second.KeyStates[i].Name);
            Assert.Equal(first.KeyStates[i].Count, second.KeyStates[i].Count);
            Assert.Equal(first.KeyStates[i].Rate, second.KeyStates[i].Rate);
        }
    }

    [Fact]
    public void Run_MaxSimTimeStopsBeforeLateTimerTransition()
    {
        var model = LoadFixture("valid_minimal_timer_failrate.json");
        var context = new SimulationRunContext
        {
            Seed = 42,
            NumRuns = 100,
            MaxSimTime = "0.00:30:00"
        };

        var result = _runner.Run(model, context);
        var keyState = Assert.Single(result.KeyStates);

        Assert.Equal("KeyState", keyState.Name);
        Assert.Equal(0, keyState.Count);
        Assert.Equal(0d, keyState.Rate);
    }

    [Fact]
    public void Run_WithoutSeed_GeneratesSeedAndReturnsIt()
    {
        var model = LoadFixture("valid_minimal_timer_failrate.json");
        var context = new SimulationRunContext
        {
            Seed = null,
            NumRuns = 10,
            MaxSimTime = "5.00:00:00"
        };

        var result = _runner.Run(model, context);

        Assert.Equal(10, result.NumRuns);
        Assert.IsType<int>(result.Seed);
    }

    private static EmraldModelContract LoadFixture(string fileName)
    {
        var fixturePath = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "..",
                "testdata",
                fileName));

        var json = File.ReadAllText(fixturePath);
        var model = JsonSerializer.Deserialize<EmraldModelContract>(json);
        Assert.NotNull(model);
        return model!;
    }

    private static EmraldModelContract CreateSeedSensitiveModel()
    {
        return new EmraldModelContract
        {
            ObjType = "EMRALD_Model",
            Version = 1,
            EmraldVersion = 3.2,
            VersionHistory = [],
            DiagramList =
            [
                new DiagramContract
                {
                    Name = "Main",
                    States = ["Start", "Key", "Terminal"]
                }
            ],
            ExtSimList = [],
            StateList =
            [
                new StateContract
                {
                    Name = "Start",
                    StateType = "stStart",
                    DiagramName = "Main",
                    Events = ["SlowTimer", "FastFailure"],
                    EventActions =
                    [
                        new EventActionContract
                        {
                            Actions = ["ToKey"]
                        },
                        new EventActionContract
                        {
                            Actions = ["ToTerminal"]
                        }
                    ]
                },
                new StateContract
                {
                    Name = "Key",
                    StateType = "stKeyState",
                    DiagramName = "Main",
                    Events = [],
                    EventActions = []
                },
                new StateContract
                {
                    Name = "Terminal",
                    StateType = "stTerminal",
                    DiagramName = "Main",
                    Events = [],
                    EventActions = []
                }
            ],
            ActionList =
            [
                new ActionContract
                {
                    Name = "ToKey",
                    ActType = "atTransition",
                    NewStates = [new NewStateContract { ToState = "Key", Prob = 1 }]
                },
                new ActionContract
                {
                    Name = "ToTerminal",
                    ActType = "atTransition",
                    NewStates = [new NewStateContract { ToState = "Terminal", Prob = 1 }]
                }
            ],
            EventList =
            [
                new EventContract
                {
                    Name = "SlowTimer",
                    EvType = "etTimer",
                    Time = "0.01:00:00"
                },
                new EventContract
                {
                    Name = "FastFailure",
                    EvType = "etFailRate",
                    Lambda = 4.0,
                    LambdaTimeRate = "hr"
                }
            ],
            LogicNodeList = [],
            VariableList = []
        };
    }
}
