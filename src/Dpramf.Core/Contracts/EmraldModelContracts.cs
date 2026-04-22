using System.Text.Json.Serialization;

namespace Dpramf.Core.Contracts;

public sealed class EmraldModelContract
{
    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "EMRALD_Model";

    [JsonPropertyName("version")]
    public double Version { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("desc")]
    public string? Desc { get; set; }

    [JsonPropertyName("emraldVersion")]
    public double EmraldVersion { get; set; }

    [JsonPropertyName("versionHistory")]
    public List<VersionHistoryItemContract> VersionHistory { get; set; } = [];

    [JsonPropertyName("DiagramList")]
    public List<DiagramContract> DiagramList { get; set; } = [];

    [JsonPropertyName("ExtSimList")]
    public List<ExtSimContract> ExtSimList { get; set; } = [];

    [JsonPropertyName("StateList")]
    public List<StateContract> StateList { get; set; } = [];

    [JsonPropertyName("ActionList")]
    public List<ActionContract> ActionList { get; set; } = [];

    [JsonPropertyName("EventList")]
    public List<EventContract> EventList { get; set; } = [];

    [JsonPropertyName("LogicNodeList")]
    public List<LogicNodeContract> LogicNodeList { get; set; } = [];

    [JsonPropertyName("VariableList")]
    public List<VariableContract> VariableList { get; set; } = [];
}

public sealed class VersionHistoryItemContract
{
    [JsonPropertyName("version")]
    public double Version { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}

public sealed class DiagramContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "Diagram";

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("diagramType")]
    public string DiagramType { get; set; } = string.Empty;

    [JsonPropertyName("diagramLabel")]
    public string DiagramLabel { get; set; } = string.Empty;

    [JsonPropertyName("states")]
    public List<string> States { get; set; } = [];
}

public sealed class ExtSimContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "ExtSim";

    [JsonPropertyName("resourceName")]
    public string ResourceName { get; set; } = string.Empty;
}

public sealed class StateContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "State";

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("stateType")]
    public string StateType { get; set; } = string.Empty;

    [JsonPropertyName("diagramName")]
    public string DiagramName { get; set; } = string.Empty;

    [JsonPropertyName("immediateActions")]
    public List<string> ImmediateActions { get; set; } = [];

    [JsonPropertyName("events")]
    public List<string> Events { get; set; } = [];

    [JsonPropertyName("eventActions")]
    public List<EventActionContract> EventActions { get; set; } = [];
}

public sealed class EventActionContract
{
    [JsonPropertyName("actions")]
    public List<string> Actions { get; set; } = [];

    [JsonPropertyName("moveFromCurrent")]
    public bool MoveFromCurrent { get; set; }
}

public sealed class ActionContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "Action";

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("actType")]
    public string ActType { get; set; } = string.Empty;

    [JsonPropertyName("mainItem")]
    public bool MainItem { get; set; }

    [JsonPropertyName("newStates")]
    public List<NewStateContract>? NewStates { get; set; }
}

public sealed class NewStateContract
{
    [JsonPropertyName("toState")]
    public string ToState { get; set; } = string.Empty;

    [JsonPropertyName("prob")]
    public double Prob { get; set; }

    [JsonPropertyName("failDesc")]
    public string FailDesc { get; set; } = string.Empty;
}

public sealed class EventContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "Event";

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("mainItem")]
    public bool MainItem { get; set; }

    [JsonPropertyName("evType")]
    public string EvType { get; set; } = string.Empty;

    [JsonPropertyName("time")]
    public string? Time { get; set; }

    [JsonPropertyName("lambda")]
    public object? Lambda { get; set; }

    [JsonPropertyName("lambdaTimeRate")]
    public string? LambdaTimeRate { get; set; }
}

public sealed class LogicNodeContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "LogicNode";

    [JsonPropertyName("desc")]
    public string Desc { get; set; } = string.Empty;

    [JsonPropertyName("gateType")]
    public string GateType { get; set; } = string.Empty;

    [JsonPropertyName("compChildren")]
    public List<CompChildContract> CompChildren { get; set; } = [];

    [JsonPropertyName("gateChildren")]
    public List<string> GateChildren { get; set; } = [];

    [JsonPropertyName("isRoot")]
    public bool IsRoot { get; set; }
}

public sealed class CompChildContract
{
    [JsonPropertyName("diagramName")]
    public string DiagramName { get; set; } = string.Empty;
}

public sealed class VariableContract
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objType")]
    public string ObjType { get; set; } = "Variable";

    [JsonPropertyName("varScope")]
    public string VarScope { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public object? Value { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
}
