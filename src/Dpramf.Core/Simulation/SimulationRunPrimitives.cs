namespace Dpramf.Core.Simulation;

public sealed class SimulationRunContext
{
    public int? Seed { get; set; }

    public int NumRuns { get; set; }

    public string MaxSimTime { get; set; } = "365.00:00:00";
}

public sealed class SimulationStateSnapshot
{
    public double CurrentTime { get; set; }

    public HashSet<string> ActiveStates { get; set; } = [];
}
