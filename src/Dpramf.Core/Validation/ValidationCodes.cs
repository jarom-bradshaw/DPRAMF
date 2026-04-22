namespace Dpramf.Core.Validation;

public static class ValidationCodes
{
    public const string MissingRequiredField = "missing.requiredField";
    public const string MissingRequiredList = "missing.requiredList";
    public const string UnsupportedStateType = "unsupported.stateType";
    public const string UnsupportedEventType = "unsupported.evType";
    public const string UnsupportedActionType = "unsupported.actType";
    public const string UnresolvedReference = "reference.unresolved";
    public const string EventActionLengthMismatch = "state.eventActionLengthMismatch";

    public const string RunModelNotFound = "run.modelNotFound";
    public const string RunInvalidOptionsMaxNumRuns = "run.invalidOptions.maxNumRuns";
    public const string RunInvalidOptionsMaxSimTime = "run.invalidOptions.maxSimTime";
    public const string RunModelUnsupportedType = "run.modelUnsupportedType";
    public const string RunModelInvalid = "run.modelInvalid";
}
