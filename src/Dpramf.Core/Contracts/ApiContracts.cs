using System.Text.Json.Serialization;

namespace Dpramf.Core.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ModelImportStatus>))]
public enum ModelImportStatus
{
    Imported,
    Invalid
}

[JsonConverter(typeof(JsonStringEnumConverter<RunExecutionStatus>))]
public enum RunExecutionStatus
{
    Completed,
    Failed
}

public sealed class ImportModelResponse
{
    public string ModelId { get; set; } = string.Empty;

    public ModelImportStatus Status { get; set; } = ModelImportStatus.Imported;
}

public sealed class ValidateModelResponse
{
    public string ModelId { get; set; } = string.Empty;

    public bool Valid { get; set; }

    public List<ValidationErrorItem> Errors { get; set; } = [];
}

public sealed class RunRequest
{
    public string ModelId { get; set; } = string.Empty;

    public int NumRuns { get; set; }

    public string MaxSimTime { get; set; } = "365.00:00:00";

    public int? Seed { get; set; }
}

public sealed class RunStartResponse
{
    public Guid RunId { get; set; }

    public string DisplayId { get; set; } = string.Empty;

    public RunExecutionStatus Status { get; set; } = RunExecutionStatus.Completed;

    public string ModelId { get; set; } = string.Empty;

    public int Seed { get; set; }
}

public sealed class RunStatusResponse
{
    public Guid RunId { get; set; }

    public string DisplayId { get; set; } = string.Empty;

    public string ModelId { get; set; } = string.Empty;

    public RunExecutionStatus Status { get; set; } = RunExecutionStatus.Completed;

    public int NumRuns { get; set; }

    public int Seed { get; set; }
}

public sealed class RunResultsResponse
{
    public Guid RunId { get; set; }

    public string DisplayId { get; set; } = string.Empty;

    public int Seed { get; set; }

    public RunResultsSummary Summary { get; set; } = new();
}

public sealed class RunResultsSummary
{
    public List<KeyStateResult> KeyStates { get; set; } = [];
}

public sealed class KeyStateResult
{
    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }

    public double Rate { get; set; }
}

public sealed class ErrorResponse
{
    public string? ModelId { get; set; }

    public ModelImportStatus Status { get; set; } = ModelImportStatus.Invalid;

    public List<ValidationErrorItem> Errors { get; set; } = [];
}

public sealed class ValidationErrorItem
{
    public string Code { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
