# WP7 Verification Gate

## Gate Commands

Run from `DPRAMF` root:

- `dotnet restore Dpramf.sln`
- `dotnet build Dpramf.sln`
- `dotnet test Dpramf.sln`
- `dotnet run --project src/Dpramf.Api`

## Command Results (2026-04-22)

- `dotnet restore Dpramf.sln` passed.
- `dotnet build Dpramf.sln` passed with 0 warnings and 0 errors.
- `dotnet test Dpramf.sln` passed:
  - `Dpramf.UnitTests`: 11 passed
  - `Dpramf.IntegrationTests`: 4 passed

## Swagger/API Smoke Checklist

Base URL used: `http://localhost:5128`

1. `POST /models/import` with `testdata/valid_minimal_timer_failrate.json`
   - Result: success (`status=Imported`)
2. `POST /models/{modelId}/validate`
   - Result: `valid=true`
3. `POST /runs` with `numRuns=10`, `maxSimTime=5.00:00:00`, `seed=123`
   - Result: `status=Completed`
4. `GET /runs/{runId}`
   - Result: `status=Completed`
5. `GET /runs/{runId}/results`
   - Result: key-state summary returned
6. `GET /models/{modelId}/export?format=emrald`
   - Result: payload returned with `objType=EMRALD_Model`
7. Negative check: `POST /models/import` with `testdata/invalid_unsupported_evtype_distribution.json`
   - Result: HTTP 422
   - First error: `code=unsupported.evType`
   - Error fields present: `code`, `path`, `message`

Here is the specific terminal I/O:

$base='http://localhost:5128'; $validPath='testdata/valid_minimal_timer_failrate.json'; $invalidPath='testdata/invalid_unsupported_evtype_distribution.json'; $validJson=Get-Content $validPath -Raw; $import=Invoke-RestMethod -Method Post -Uri "$base/models/import" -ContentType 'application/json' -Body $validJson; Write-Output "IMPORT_STATUS=$($import.status)"; Write-Output "MODEL_ID=$($import.modelId)"; $validate=Invoke-RestMethod -Method Post -Uri "$base/models/$($import.modelId)/validate"; Write-Output "VALIDATE_VALID=$($validate.valid)"; $runBody=@{ modelId=$import.modelId; numRuns=10; maxSimTime='5.00:00:00'; seed=123 } | ConvertTo-Json; $run=Invoke-RestMethod -Method Post -Uri "$base/runs" -ContentType 'application/json' -Body $runBody; Write-Output "RUN_STATUS=$($run.status)"; Write-Output "RUN_ID=$($run.runId)"; $runStatus=Invoke-RestMethod -Method Get -Uri "$base/runs/$($run.runId)"; Write-Output "RUN_STATUS_LOOKUP=$($runStatus.status)"; $runResults=Invoke-RestMethod -Method Get -Uri "$base/runs/$($run.runId)/results"; Write-Output "RUN_RESULTS_KEYSTATE_COUNT=$($runResults.summary.keyStates.Count)"; $export=Invoke-RestMethod -Method Get -Uri "$base/models/$($import.modelId)/export?format=emrald"; Write-Output "EXPORT_OBJTYPE=$($export.objType)"; try { $invalidJson=Get-Content $invalidPath -Raw; Invoke-RestMethod -Method Post -Uri "$base/models/import" -ContentType 'application/json' -Body $invalidJson -ErrorAction Stop | Out-Null; Write-Output 'NEGATIVE_IMPORT=UNEXPECTED_SUCCESS'; } catch { $resp=$_.Exception.Response; $reader = New-Object System.IO.StreamReader($resp.GetResponseStream()); $body=$reader.ReadToEnd(); $reader.Close(); $parsed=$body | ConvertFrom-Json; Write-Output "NEGATIVE_IMPORT_STATUS=$([int]$resp.StatusCode)"; Write-Output "NEGATIVE_ERROR_CODE=$($parsed.errors[0].code)"; Write-Output "NEGATIVE_ERROR_HAS_PATH=$([string]::IsNullOrWhiteSpace($parsed.errors[0].path) -eq $false)"; Write-Output "NEGATIVE_ERROR_HAS_MESSAGE=$([string]::IsNullOrWhiteSpace($parsed.errors[0].message) -eq $false)"; }
IMPORT_STATUS=Imported
MODEL_ID=0941e701b7014b5c92f59161fd55f771
VALIDATE_VALID=True
RUN_STATUS=Completed
RUN_ID=aadf4f15-a3d5-4ed7-a059-04f4ecee597a
RUN_STATUS_LOOKUP=Completed
RUN_RESULTS_KEYSTATE_COUNT=1
EXPORT_OBJTYPE=EMRALD_Model
NEGATIVE_IMPORT_STATUS=422
NEGATIVE_ERROR_CODE=unsupported.evType
NEGATIVE_ERROR_HAS_PATH=True
NEGATIVE_ERROR_HAS_MESSAGE=True

## Outcome

WP7 gate commands and smoke checks passed for current MVP scope.
