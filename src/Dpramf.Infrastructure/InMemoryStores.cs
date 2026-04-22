using Dpramf.Core.Contracts;
using Dpramf.Core.Simulation;
using Dpramf.Core.Validation;

namespace Dpramf.Infrastructure;

public interface IModelStore
{
    string Save(EmraldModelContract model, EmraldModelValidationResult validationResult);

    bool TryGet(string modelId, out StoredModel model);
}

public sealed class StoredModel
{
    public string ModelId { get; set; } = string.Empty;

    public EmraldModelContract Model { get; set; } = new();

    public EmraldModelValidationResult ValidationResult { get; set; } = new();
}

public sealed class InMemoryModelStore : IModelStore
{
    private readonly Dictionary<string, StoredModel> _models = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public string Save(EmraldModelContract model, EmraldModelValidationResult validationResult)
    {
        var modelId = Guid.NewGuid().ToString("N");
        var item = new StoredModel
        {
            ModelId = modelId,
            Model = model,
            ValidationResult = validationResult
        };

        lock (_gate)
        {
            _models[modelId] = item;
        }

        return modelId;
    }

    public bool TryGet(string modelId, out StoredModel model)
    {
        lock (_gate)
        {
            return _models.TryGetValue(modelId, out model!);
        }
    }
}

public interface IRunStore
{
    void Save(StoredRun run);

    bool TryGet(Guid runId, out StoredRun run);
}

public sealed class StoredRun
{
    public Guid RunId { get; set; }

    public string DisplayId { get; set; } = string.Empty;

    public string ModelId { get; set; } = string.Empty;

    public int NumRuns { get; set; }

    public int Seed { get; set; }

    public RunExecutionStatus Status { get; set; } = RunExecutionStatus.Completed;

    public SimulationRunResult Result { get; set; } = new();
}

public sealed class InMemoryRunStore : IRunStore
{
    private readonly Dictionary<Guid, StoredRun> _runs = [];
    private readonly object _gate = new();

    public void Save(StoredRun run)
    {
        lock (_gate)
        {
            _runs[run.RunId] = run;
        }
    }

    public bool TryGet(Guid runId, out StoredRun run)
    {
        lock (_gate)
        {
            return _runs.TryGetValue(runId, out run!);
        }
    }
}
