using System.Net;
using System.Net.Http.Json;
using Dpramf.Core.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dpramf.IntegrationTests;

public sealed class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ValidModel_HappyPath_ImportValidateRunResultsAndExportWork()
    {
        var model = await LoadFixtureJsonAsync("valid_minimal_timer_failrate.json");
        var import = await _client.PostAsync("/models/import", CreateJsonContent(model));
        Assert.Equal(HttpStatusCode.OK, import.StatusCode);

        var importBody = await import.Content.ReadFromJsonAsync<ImportModelResponse>();
        Assert.NotNull(importBody);
        Assert.Equal(ModelImportStatus.Imported, importBody!.Status);
        Assert.False(string.IsNullOrWhiteSpace(importBody.ModelId));

        var validate = await _client.PostAsync($"/models/{importBody.ModelId}/validate", content: null);
        Assert.Equal(HttpStatusCode.OK, validate.StatusCode);
        var validateBody = await validate.Content.ReadFromJsonAsync<ValidateModelResponse>();
        Assert.NotNull(validateBody);
        Assert.True(validateBody!.Valid);
        Assert.Empty(validateBody.Errors);

        var runRequest = new RunRequest
        {
            ModelId = importBody.ModelId,
            NumRuns = 25,
            MaxSimTime = "5.00:00:00",
            Seed = 123
        };
        var run = await _client.PostAsJsonAsync("/runs", runRequest);
        Assert.Equal(HttpStatusCode.OK, run.StatusCode);
        var runBody = await run.Content.ReadFromJsonAsync<RunStartResponse>();
        Assert.NotNull(runBody);
        Assert.Equal(RunExecutionStatus.Completed, runBody!.Status);
        Assert.Equal(importBody.ModelId, runBody.ModelId);
        Assert.Equal(123, runBody.Seed);
        Assert.NotEqual(Guid.Empty, runBody.RunId);
        Assert.StartsWith("run_", runBody.DisplayId, StringComparison.Ordinal);

        var runStatus = await _client.GetAsync($"/runs/{runBody.RunId}");
        Assert.Equal(HttpStatusCode.OK, runStatus.StatusCode);
        var runStatusBody = await runStatus.Content.ReadFromJsonAsync<RunStatusResponse>();
        Assert.NotNull(runStatusBody);
        Assert.Equal(runBody.RunId, runStatusBody!.RunId);
        Assert.Equal(importBody.ModelId, runStatusBody.ModelId);
        Assert.Equal(25, runStatusBody.NumRuns);

        var runResults = await _client.GetAsync($"/runs/{runBody.RunId}/results");
        Assert.Equal(HttpStatusCode.OK, runResults.StatusCode);
        var runResultsBody = await runResults.Content.ReadFromJsonAsync<RunResultsResponse>();
        Assert.NotNull(runResultsBody);
        Assert.Equal(runBody.RunId, runResultsBody!.RunId);
        Assert.NotEmpty(runResultsBody.Summary.KeyStates);

        var export = await _client.GetAsync($"/models/{importBody.ModelId}/export?format=emrald");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var exportBody = await export.Content.ReadFromJsonAsync<EmraldModelContract>();
        Assert.NotNull(exportBody);
        Assert.Equal("EMRALD_Model", exportBody!.ObjType);
    }

    [Fact]
    public async Task UnsupportedEventTypeFixture_ImportReturns422WithUnsupportedEvType()
    {
        var model = await LoadFixtureJsonAsync("invalid_unsupported_evtype_distribution.json");

        var import = await _client.PostAsync("/models/import", CreateJsonContent(model));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, import.StatusCode);
        var importBody = await import.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(importBody);
        Assert.Equal(ModelImportStatus.Invalid, importBody!.Status);
        AssertValidationErrorsAreStructured(importBody.Errors);
        Assert.Contains(importBody.Errors, e => e.Code == "unsupported.evType");
        Assert.False(string.IsNullOrWhiteSpace(importBody.ModelId));

        var validate = await _client.PostAsync($"/models/{importBody.ModelId}/validate", content: null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, validate.StatusCode);
        var validateBody = await validate.Content.ReadFromJsonAsync<ValidateModelResponse>();
        Assert.NotNull(validateBody);
        Assert.False(validateBody!.Valid);
        AssertValidationErrorsAreStructured(validateBody.Errors);
        Assert.Contains(validateBody.Errors, e => e.Code == "unsupported.evType");
    }

    [Fact]
    public async Task BrokenActionReferenceFixture_ImportReturns422WithReferenceError()
    {
        var model = await LoadFixtureJsonAsync("invalid_broken_action_reference.json");

        var import = await _client.PostAsync("/models/import", CreateJsonContent(model));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, import.StatusCode);
        var importBody = await import.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(importBody);
        AssertValidationErrorsAreStructured(importBody!.Errors);
        Assert.Contains(importBody!.Errors, e => e.Code == "reference.unresolved");
        Assert.False(string.IsNullOrWhiteSpace(importBody.ModelId));

        var validate = await _client.PostAsync($"/models/{importBody.ModelId}/validate", content: null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, validate.StatusCode);
        var validateBody = await validate.Content.ReadFromJsonAsync<ValidateModelResponse>();
        Assert.NotNull(validateBody);
        Assert.False(validateBody!.Valid);
        AssertValidationErrorsAreStructured(validateBody.Errors);
        Assert.Contains(validateBody.Errors, e => e.Code == "reference.unresolved");
    }

    [Fact]
    public async Task EventEventActionsLengthMismatchFixture_ImportReturns422WithPairingError()
    {
        var model = await LoadFixtureJsonAsync("invalid_event_eventActions_length_mismatch.json");

        var import = await _client.PostAsync("/models/import", CreateJsonContent(model));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, import.StatusCode);
        var importBody = await import.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(importBody);
        AssertValidationErrorsAreStructured(importBody!.Errors);
        Assert.Contains(importBody!.Errors, e => e.Code == "state.eventActionLengthMismatch");
        Assert.False(string.IsNullOrWhiteSpace(importBody.ModelId));

        var validate = await _client.PostAsync($"/models/{importBody.ModelId}/validate", content: null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, validate.StatusCode);
        var validateBody = await validate.Content.ReadFromJsonAsync<ValidateModelResponse>();
        Assert.NotNull(validateBody);
        Assert.False(validateBody!.Valid);
        AssertValidationErrorsAreStructured(validateBody.Errors);
        Assert.Contains(validateBody.Errors, e => e.Code == "state.eventActionLengthMismatch");
    }

    private static StringContent CreateJsonContent(string json)
    {
        return new StringContent(json, System.Text.Encoding.UTF8, "application/json");
    }

    private static async Task<string> LoadFixtureJsonAsync(string fileName)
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

        return await File.ReadAllTextAsync(fixturePath);
    }

    private static void AssertValidationErrorsAreStructured(List<ValidationErrorItem> errors)
    {
        Assert.NotEmpty(errors);
        Assert.All(errors, error =>
        {
            Assert.False(string.IsNullOrWhiteSpace(error.Code));
            Assert.False(string.IsNullOrWhiteSpace(error.Path));
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        });
    }
}
