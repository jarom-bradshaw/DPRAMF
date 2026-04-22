namespace Dpramf.Core.Contracts;

public sealed class ImportModelRequest
{
    public EmraldModelContract Model { get; set; } = new();
}

public sealed class ImportModelResponse
{
    public string ModelId { get; set; } = string.Empty;

    public string Status { get; set; } = "imported";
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
    public string RunId { get; set; } = string.Empty;

    public string DisplayId { get; set; } = string.Empty;

    public string Status { get; set; } = "completed";

    public string ModelId { get; set; } = string.Empty;
}

public sealed class RunStatusResponse
{
    public string RunId { get; set; } = string.Empty;

    public string DisplayId { get; set; } = string.Empty;

    public string ModelId { get; set; } = string.Empty;

    public string Status { get; set; } = "completed";

    public int NumRuns { get; set; }
}

public sealed class RunResultsResponse
{
    public string RunId { get; set; } = string.Empty;

    public string DisplayId { get; set; } = string.Empty;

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
    public string Status { get; set; } = "invalid";

    public List<ValidationErrorItem> Errors { get; set; } = [];
}

public sealed class ValidationErrorItem
{
    public string Code { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
