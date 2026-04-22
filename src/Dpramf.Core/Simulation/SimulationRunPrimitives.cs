namespace Dpramf.Core.Simulation;

public sealed class SimulationRunContext
{
    public int? Seed { get; set; }

    public int NumRuns { get; set; }

    public string MaxSimTime { get; set; } = "365.00:00:00";

    public Random Random { get; set; } = Random.Shared;
}

public sealed class SimulationStateSnapshot
{
    public double CurrentTime { get; set; }

    public HashSet<string> ActiveStates { get; set; } = [];
}

public sealed class SimulationRunResult
{
    public int Seed { get; set; }

    public int NumRuns { get; set; }

    public List<KeyStateAggregate> KeyStates { get; set; } = [];
}

public sealed class KeyStateAggregate
{
    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }

    public double Rate { get; set; }
}
