using System.Globalization;
using Dpramf.Core.Contracts;

namespace Dpramf.Core.Validation;

public interface IRunRequestValidator
{
    RunRequestValidationResult Validate(
        RunRequest request,
        bool modelExists,
        EmraldModelValidationResult? modelValidationResult);
}

public sealed class RunRequestValidator : IRunRequestValidator
{
    private static readonly TimeSpan MaxAllowedSimTime = new(365, 0, 0, 0);

    public RunRequestValidationResult Validate(
        RunRequest request,
        bool modelExists,
        EmraldModelValidationResult? modelValidationResult)
    {
        var result = new RunRequestValidationResult();

        if (!modelExists)
        {
            AddError(
                result,
                ValidationCodes.RunModelNotFound,
                "$.modelId",
                $"Model '{request.ModelId}' was not found.");
        }

        if (request.NumRuns <= 0 || request.NumRuns > 10000)
        {
            AddError(
                result,
                ValidationCodes.RunInvalidOptionsMaxNumRuns,
                "$.numRuns",
                "numRuns must be between 1 and 10000.");
        }

        if (!TryParseMaxSimTime(request.MaxSimTime, out var parsedDuration) || parsedDuration > MaxAllowedSimTime)
        {
            AddError(
                result,
                ValidationCodes.RunInvalidOptionsMaxSimTime,
                "$.maxSimTime",
                "maxSimTime must use d.hh:mm:ss and be <= 365.00:00:00.");
        }

        if (modelValidationResult is not null)
        {
            if (modelValidationResult.HasUnsupportedTypes)
            {
                AddError(
                    result,
                    ValidationCodes.RunModelUnsupportedType,
                    "$.modelId",
                    "Model includes unsupported stateType, evType, or actType values.");
            }

            if (!modelValidationResult.IsValid)
            {
                AddError(
                    result,
                    ValidationCodes.RunModelInvalid,
                    "$.modelId",
                    "Model failed semantic validation and cannot be executed.");
            }
        }

        return result;
    }

    private static bool TryParseMaxSimTime(string? value, out TimeSpan parsedDuration)
    {
        parsedDuration = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return TimeSpan.TryParseExact(
            value,
            @"d\.hh\:mm\:ss",
            CultureInfo.InvariantCulture,
            out parsedDuration);
    }

    private static void AddError(RunRequestValidationResult result, string code, string path, string message)
    {
        result.Errors.Add(new ValidationErrorItem
        {
            Code = code,
            Path = path,
            Message = message
        });
    }
}
