namespace Dpramf.Core.Simulation;

public static class SimulationSupportMatrix
{
    public static readonly HashSet<string> SupportedStateTypes = ["stStart", "stStandard", "stKeyState", "stTerminal"];
    public static readonly HashSet<string> SupportedEventTypes = ["etTimer", "etFailRate"];
    public static readonly HashSet<string> SupportedActionTypes = ["atTransition"];
}
