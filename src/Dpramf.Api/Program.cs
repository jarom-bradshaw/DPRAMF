using Dpramf.Core.Contracts;
using Dpramf.Core.Simulation;
using Dpramf.Core.Validation;
using Dpramf.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IEmraldModelValidator, EmraldModelValidator>();
builder.Services.AddSingleton<IRunRequestValidator, RunRequestValidator>();
builder.Services.AddSingleton<IModelStore, InMemoryModelStore>();
builder.Services.AddSingleton<IRunStore, InMemoryRunStore>();

builder.Services.AddSingleton<IEventEvaluatorRegistry>(_ =>
    new DefaultEventEvaluatorRegistry([new TimerEventEvaluator(), new FailRateEventEvaluator()]));
builder.Services.AddSingleton<IActionExecutorRegistry>(_ =>
    new DefaultActionExecutorRegistry([new TransitionActionExecutor()]));
builder.Services.AddSingleton<ISimulationRunner, SimulationRunner>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => "DPRAMF API");
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/models/import", (EmraldModelContract model, IEmraldModelValidator validator, IModelStore modelStore) =>
{
    var validation = validator.Validate(model);
    var modelId = modelStore.Save(model, validation);

    if (!validation.IsValid)
    {
        return Results.UnprocessableEntity(new ErrorResponse
        {
            ModelId = modelId,
            Status = ModelImportStatus.Invalid,
            Errors = validation.Errors
        });
    }

    return Results.Ok(new ImportModelResponse
    {
        ModelId = modelId,
        Status = ModelImportStatus.Imported
    });
});

app.MapPost("/models/{modelId}/validate", (string modelId, IModelStore modelStore, IEmraldModelValidator validator) =>
{
    if (!modelStore.TryGet(modelId, out var storedModel))
    {
        return Results.NotFound(new
        {
            errors = new[]
            {
                new ValidationErrorItem
                {
                    Code = ValidationCodes.RunModelNotFound,
                    Path = "$.modelId",
                    Message = $"Model '{modelId}' was not found."
                }
            }
        });
    }

    var validation = validator.Validate(storedModel.Model);
    storedModel.ValidationResult = validation;
    if (!validation.IsValid)
    {
        return Results.UnprocessableEntity(new ValidateModelResponse
        {
            ModelId = modelId,
            Valid = false,
            Errors = validation.Errors
        });
    }

    return Results.Ok(new ValidateModelResponse
    {
        ModelId = modelId,
        Valid = true,
        Errors = validation.Errors
    });
});

app.MapPost("/runs", (
    RunRequest request,
    IModelStore modelStore,
    IRunRequestValidator requestValidator,
    IEmraldModelValidator modelValidator,
    ISimulationRunner runner,
    IRunStore runStore) =>
{
    EmraldModelValidationResult? modelValidationResult = null;
    var modelExists = modelStore.TryGet(request.ModelId, out var storedModel);
    if (modelExists && storedModel is not null)
    {
        modelValidationResult = modelValidator.Validate(storedModel.Model);
        storedModel.ValidationResult = modelValidationResult;
    }

    var validation = requestValidator.Validate(request, modelExists, modelValidationResult);
    if (!validation.IsValid)
    {
        if (validation.Errors.Any(e => e.Code == ValidationCodes.RunModelNotFound))
        {
            return Results.NotFound(new { errors = validation.Errors });
        }

        return Results.UnprocessableEntity(new ErrorResponse
        {
            Status = ModelImportStatus.Invalid,
            Errors = validation.Errors
        });
    }

    var simulationResult = runner.Run(storedModel!.Model, new SimulationRunContext
    {
        Seed = request.Seed,
        NumRuns = request.NumRuns,
        MaxSimTime = request.MaxSimTime
    });

    var runId = Guid.NewGuid();
    var displayId = $"run_{runId.ToString("N")[..8]}";

    runStore.Save(new StoredRun
    {
        RunId = runId,
        DisplayId = displayId,
        ModelId = request.ModelId,
        NumRuns = request.NumRuns,
        Seed = simulationResult.Seed,
        Status = RunExecutionStatus.Completed,
        Result = simulationResult
    });

    return Results.Ok(new RunStartResponse
    {
        RunId = runId,
        DisplayId = displayId,
        ModelId = request.ModelId,
        Status = RunExecutionStatus.Completed,
        Seed = simulationResult.Seed
    });
});

app.MapGet("/runs/{runId:guid}", (Guid runId, IRunStore runStore) =>
{
    if (!runStore.TryGet(runId, out var run))
    {
        return Results.NotFound();
    }

    return Results.Ok(new RunStatusResponse
    {
        RunId = run.RunId,
        DisplayId = run.DisplayId,
        ModelId = run.ModelId,
        Status = run.Status,
        NumRuns = run.NumRuns,
        Seed = run.Seed
    });
});

app.MapGet("/runs/{runId:guid}/results", (Guid runId, IRunStore runStore) =>
{
    if (!runStore.TryGet(runId, out var run))
    {
        return Results.NotFound();
    }

    return Results.Ok(new RunResultsResponse
    {
        RunId = run.RunId,
        DisplayId = run.DisplayId,
        Seed = run.Seed,
        Summary = new RunResultsSummary
        {
            KeyStates = run.Result.KeyStates
                .Select(k => new KeyStateResult { Name = k.Name, Count = k.Count, Rate = k.Rate })
                .ToList()
        }
    });
});

app.MapGet("/models/{modelId}/export", (string modelId, string format, IModelStore modelStore) =>
{
    if (!string.Equals(format, "emrald", StringComparison.OrdinalIgnoreCase))
    {
        return Results.UnprocessableEntity(new ErrorResponse
        {
            Status = ModelImportStatus.Invalid,
            Errors =
            [
                new ValidationErrorItem
                {
                    Code = "export.unsupportedFormat",
                    Path = "$.format",
                    Message = "Only format=emrald is supported."
                }
            ]
        });
    }

    if (!modelStore.TryGet(modelId, out var storedModel))
    {
        return Results.NotFound();
    }

    return Results.Ok(storedModel.Model);
});

app.Run();

public partial class Program;
