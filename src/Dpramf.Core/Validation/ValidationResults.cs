using Dpramf.Core.Contracts;

namespace Dpramf.Core.Validation;

public sealed class EmraldModelValidationResult
{
    public bool IsValid => Errors.Count == 0;

    public bool HasUnsupportedTypes { get; set; }

    public List<ValidationErrorItem> Errors { get; } = [];
}

public sealed class RunRequestValidationResult
{
    public bool IsValid => Errors.Count == 0;

    public List<ValidationErrorItem> Errors { get; } = [];
}
