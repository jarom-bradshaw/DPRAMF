using System.Text.Json;
using Dpramf.Core.Contracts;
using Dpramf.Core.Validation;

namespace Dpramf.UnitTests;

public sealed class ValidationEngineTests
{
    private readonly IEmraldModelValidator _modelValidator = new EmraldModelValidator();
    private readonly IRunRequestValidator _runValidator = new RunRequestValidator();

    [Fact]
    public void ValidateModel_ValidMinimalTimerFailRateFixture_Passes()
    {
        var model = LoadFixture("valid_minimal_timer_failrate.json");

        var result = _modelValidator.Validate(model);

        Assert.True(result.IsValid);
        Assert.False(result.HasUnsupportedTypes);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ValidateModel_UnsupportedDistributionEvent_ReturnsUnsupportedEvType()
    {
        var model = LoadFixture("invalid_unsupported_evtype_distribution.json");

        var result = _modelValidator.Validate(model);

        Assert.False(result.IsValid);
        Assert.True(result.HasUnsupportedTypes);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.UnsupportedEventType);
    }

    [Fact]
    public void ValidateModel_BrokenActionReference_ReturnsUnresolvedReferenceError()
    {
        var model = LoadFixture("invalid_broken_action_reference.json");

        var result = _modelValidator.Validate(model);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.Code == ValidationCodes.UnresolvedReference && e.Path.Contains(".eventActions[0].actions[0]", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateModel_EventEventActionsLengthMismatch_ReturnsPairingError()
    {
        var model = LoadFixture("invalid_event_eventActions_length_mismatch.json");

        var result = _modelValidator.Validate(model);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.EventActionLengthMismatch);
    }

    [Fact]
    public void ValidateRunRequest_NumRunsAndMaxSimTimeGuardrails_AreEnforced()
    {
        var runRequest = new RunRequest
        {
            ModelId = "model-1",
            NumRuns = 10001,
            MaxSimTime = "366.00:00:00"
        };

        var result = _runValidator.Validate(runRequest, modelExists: true, modelValidationResult: new EmraldModelValidationResult());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.RunInvalidOptionsMaxNumRuns);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.RunInvalidOptionsMaxSimTime);
    }

    [Fact]
    public void ValidateRunRequest_ModelNotFound_ReturnsRunModelNotFoundCode()
    {
        var runRequest = new RunRequest
        {
            ModelId = "missing-model",
            NumRuns = 10,
            MaxSimTime = "1.00:00:00"
        };

        var result = _runValidator.Validate(runRequest, modelExists: false, modelValidationResult: null);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.RunModelNotFound);
    }

    [Fact]
    public void ValidateRunRequest_UnsupportedModelTypeAndInvalidModel_ReturnsMappedCodes()
    {
        var runRequest = new RunRequest
        {
            ModelId = "model-unsupported",
            NumRuns = 1,
            MaxSimTime = "1.00:00:00"
        };

        var modelValidationResult = new EmraldModelValidationResult
        {
            HasUnsupportedTypes = true
        };
        modelValidationResult.Errors.Add(new ValidationErrorItem
        {
            Code = ValidationCodes.UnsupportedEventType,
            Path = "$.EventList[0].evType",
            Message = "Unsupported event type."
        });

        var result = _runValidator.Validate(runRequest, modelExists: true, modelValidationResult);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.RunModelUnsupportedType);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.RunModelInvalid);
    }

    [Fact]
    public void ValidateModel_MissingRequiredTopLevelLists_ReturnsStructuredErrorsWithoutThrowing()
    {
        var model = new EmraldModelContract
        {
            ObjType = "EMRALD_Model",
            Version = 1,
            EmraldVersion = 3.2,
            VersionHistory = [],
            DiagramList = null,
            ExtSimList = null,
            StateList = null,
            ActionList = null,
            EventList = null,
            LogicNodeList = null,
            VariableList = null
        };

        var result = _modelValidator.Validate(model);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.MissingRequiredList && e.Path == "$.DiagramList");
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.MissingRequiredList && e.Path == "$.StateList");
        Assert.All(result.Errors, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Code));
            Assert.False(string.IsNullOrWhiteSpace(e.Path));
            Assert.False(string.IsNullOrWhiteSpace(e.Message));
        });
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
}
