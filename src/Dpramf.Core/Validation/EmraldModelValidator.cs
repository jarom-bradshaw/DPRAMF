using Dpramf.Core.Contracts;

namespace Dpramf.Core.Validation;

public interface IEmraldModelValidator
{
    EmraldModelValidationResult Validate(EmraldModelContract? model);
}

public sealed class EmraldModelValidator : IEmraldModelValidator
{
    private static readonly HashSet<string> SupportedStateTypes = ["stStart", "stStandard", "stKeyState", "stTerminal"];
    private static readonly HashSet<string> SupportedEventTypes = ["etTimer", "etFailRate"];
    private static readonly HashSet<string> SupportedActionTypes = ["atTransition"];

    public EmraldModelValidationResult Validate(EmraldModelContract? model)
    {
        var result = new EmraldModelValidationResult();
        if (model is null)
        {
            result.Errors.Add(new ValidationErrorItem
            {
                Code = ValidationCodes.MissingRequiredField,
                Path = "$",
                Message = "Model payload is required."
            });

            return result;
        }

        ValidateRequiredMetadata(model, result);
        ValidateRequiredLists(model, result);
        if (HasRequiredFieldOrListErrors(result))
        {
            return result;
        }

        var diagramList = model.DiagramList!;
        var stateList = model.StateList!;
        var actionList = model.ActionList!;
        var eventList = model.EventList!;

        ValidateSupportMatrix(stateList, eventList, actionList, result);
        ValidateReferencesAndPairing(diagramList, stateList, eventList, actionList, result);

        return result;
    }

    private static bool HasRequiredFieldOrListErrors(EmraldModelValidationResult result)
    {
        return result.Errors.Any(e =>
            e.Code == ValidationCodes.MissingRequiredField ||
            e.Code == ValidationCodes.MissingRequiredList);
    }

    private static void ValidateRequiredMetadata(EmraldModelContract model, EmraldModelValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(model.ObjType))
        {
            AddError(result, ValidationCodes.MissingRequiredField, "$.objType", "The objType field is required.");
        }

        if (model.Version <= 0)
        {
            AddError(result, ValidationCodes.MissingRequiredField, "$.version", "The version field is required.");
        }

        if (model.EmraldVersion <= 0)
        {
            AddError(result, ValidationCodes.MissingRequiredField, "$.emraldVersion", "The emraldVersion field is required.");
        }

        if (model.VersionHistory is null)
        {
            AddError(result, ValidationCodes.MissingRequiredField, "$.versionHistory", "The versionHistory field is required.");
        }
    }

    private static void ValidateRequiredLists(EmraldModelContract model, EmraldModelValidationResult result)
    {
        if (model.DiagramList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.DiagramList", "The DiagramList field is required.");
        if (model.ExtSimList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.ExtSimList", "The ExtSimList field is required.");
        if (model.StateList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.StateList", "The StateList field is required.");
        if (model.ActionList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.ActionList", "The ActionList field is required.");
        if (model.EventList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.EventList", "The EventList field is required.");
        if (model.LogicNodeList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.LogicNodeList", "The LogicNodeList field is required.");
        if (model.VariableList is null) AddError(result, ValidationCodes.MissingRequiredList, "$.VariableList", "The VariableList field is required.");
    }

    private static void ValidateSupportMatrix(
        List<StateContract> stateList,
        List<EventContract> eventList,
        List<ActionContract> actionList,
        EmraldModelValidationResult result)
    {
        for (var i = 0; i < stateList.Count; i++)
        {
            var stateType = stateList[i].StateType;
            if (!SupportedStateTypes.Contains(stateType))
            {
                result.HasUnsupportedTypes = true;
                AddError(
                    result,
                    ValidationCodes.UnsupportedStateType,
                    $"$.StateList[{i}].stateType",
                    $"Unsupported stateType '{stateType}'.");
            }
        }

        for (var i = 0; i < eventList.Count; i++)
        {
            var eventType = eventList[i].EvType;
            if (!SupportedEventTypes.Contains(eventType))
            {
                result.HasUnsupportedTypes = true;
                AddError(
                    result,
                    ValidationCodes.UnsupportedEventType,
                    $"$.EventList[{i}].evType",
                    $"Unsupported evType '{eventType}'.");
            }
        }

        for (var i = 0; i < actionList.Count; i++)
        {
            var actionType = actionList[i].ActType;
            if (!SupportedActionTypes.Contains(actionType))
            {
                result.HasUnsupportedTypes = true;
                AddError(
                    result,
                    ValidationCodes.UnsupportedActionType,
                    $"$.ActionList[{i}].actType",
                    $"Unsupported actType '{actionType}'.");
            }
        }
    }

    private static void ValidateReferencesAndPairing(
        List<DiagramContract> diagramList,
        List<StateContract> stateList,
        List<EventContract> eventList,
        List<ActionContract> actionList,
        EmraldModelValidationResult result)
    {
        var stateNames = stateList.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        var eventNames = eventList.Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        var actionNames = actionList.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
        var diagramNames = diagramList.Select(d => d.Name).ToHashSet(StringComparer.Ordinal);

        for (var i = 0; i < diagramList.Count; i++)
        {
            for (var stateIndex = 0; stateIndex < diagramList[i].States.Count; stateIndex++)
            {
                var stateName = diagramList[i].States[stateIndex];
                if (!stateNames.Contains(stateName))
                {
                    AddError(
                        result,
                        ValidationCodes.UnresolvedReference,
                        $"$.DiagramList[{i}].states[{stateIndex}]",
                        $"State reference '{stateName}' was not found.");
                }
            }
        }

        for (var i = 0; i < stateList.Count; i++)
        {
            var state = stateList[i];
            if (!string.IsNullOrWhiteSpace(state.DiagramName) && !diagramNames.Contains(state.DiagramName))
            {
                AddError(
                    result,
                    ValidationCodes.UnresolvedReference,
                    $"$.StateList[{i}].diagramName",
                    $"Diagram reference '{state.DiagramName}' was not found.");
            }

            if (state.Events.Count != state.EventActions.Count)
            {
                AddError(
                    result,
                    ValidationCodes.EventActionLengthMismatch,
                    $"$.StateList[{i}]",
                    "State events and eventActions must be the same length.");
            }

            for (var eventIndex = 0; eventIndex < state.Events.Count; eventIndex++)
            {
                var eventName = state.Events[eventIndex];
                if (!eventNames.Contains(eventName))
                {
                    AddError(
                        result,
                        ValidationCodes.UnresolvedReference,
                        $"$.StateList[{i}].events[{eventIndex}]",
                        $"Event reference '{eventName}' was not found.");
                }
            }

            for (var immediateActionIndex = 0; immediateActionIndex < state.ImmediateActions.Count; immediateActionIndex++)
            {
                var actionName = state.ImmediateActions[immediateActionIndex];
                if (!actionNames.Contains(actionName))
                {
                    AddError(
                        result,
                        ValidationCodes.UnresolvedReference,
                        $"$.StateList[{i}].immediateActions[{immediateActionIndex}]",
                        $"Action reference '{actionName}' was not found.");
                }
            }

            for (var eventActionIndex = 0; eventActionIndex < state.EventActions.Count; eventActionIndex++)
            {
                var eventAction = state.EventActions[eventActionIndex];
                for (var actionIndex = 0; actionIndex < eventAction.Actions.Count; actionIndex++)
                {
                    var actionName = eventAction.Actions[actionIndex];
                    if (!actionNames.Contains(actionName))
                    {
                        AddError(
                            result,
                            ValidationCodes.UnresolvedReference,
                            $"$.StateList[{i}].eventActions[{eventActionIndex}].actions[{actionIndex}]",
                            $"Action reference '{actionName}' was not found.");
                    }
                }
            }
        }

        for (var i = 0; i < actionList.Count; i++)
        {
            var action = actionList[i];
            if (action.NewStates is null)
            {
                continue;
            }

            for (var newStateIndex = 0; newStateIndex < action.NewStates.Count; newStateIndex++)
            {
                var nextState = action.NewStates[newStateIndex];
                if (!stateNames.Contains(nextState.ToState))
                {
                    AddError(
                        result,
                        ValidationCodes.UnresolvedReference,
                        $"$.ActionList[{i}].newStates[{newStateIndex}].toState",
                        $"State reference '{nextState.ToState}' was not found.");
                }
            }
        }
    }

    private static void AddError(EmraldModelValidationResult result, string code, string path, string message)
    {
        result.Errors.Add(new ValidationErrorItem
        {
            Code = code,
            Path = path,
            Message = message
        });
    }
}
