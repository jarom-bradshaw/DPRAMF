# DPRAMF — Dynamic Probabilistic Risk Assessment Mini Framework

A small ASP.NET Core API that runs **Monte Carlo risk simulations** over state-based models. It accepts models in the JSON format used by [EMRALD](https://emrald.inl.gov/) (Idaho National Laboratory's dynamic PRA tool), validates them, simulates them many times, and reports how often each key outcome is reached.

> This is an independent, limited-scope implementation built to learn discrete-event simulation and dynamic PRA. It is not affiliated with INL and does not aim for full EMRALD compatibility. See [Supported subset](#supported-subset).

## What it does

A model describes a system as **states** (e.g. *Normal Operation*, *Pump Failed*, *Core Damage*), **events** that can fire while a state is active (a fixed timer, or a random failure at a given rate), and **actions** that move the system to new states (optionally with branching probabilities).

For each simulation run, DPRAMF:

1. Starts at t = 0 in the model's start state(s).
2. Asks every active event when it will next fire. Timers fire after a fixed delay; failure-rate events sample an exponential time from λ.
3. Advances the clock to the earliest event, then runs its actions (weighted-random choice between branches).
4. Repeats until a terminal state is reached or the max simulation time passes.
5. Records which **key states** the run ended in.

Across N runs this gives an estimated probability for each key state, such as how often a scenario ends in failure before the mission time.

## Highlights

- **Repeatable results:** pass a `seed` and the same model + options produce identical results. If you omit it, the server generates one and returns it so any run can be reproduced.
- **Pluggable simulation logic:** event and action types are dispatched through registries (`IEventEvaluator`, `IActionExecutor`), so adding a new type means adding one class, without touching the runner.
- **Clear validation errors:** bad models are rejected with HTTP 422 and a list of errors, each with a machine-readable `code`, a JSON `path` and a human-readable `message`, covering shape, unsupported types, unresolved references and mismatched event/action pairs.
- **Written spec, tested against it:** [`docs/SRS.md`](docs/SRS.md) lists numbered requirements, and each test fixture is traced to the requirements it covers. [`docs/WP7_VERIFICATION.md`](docs/WP7_VERIFICATION.md) records the build, test and API smoke-check results.

## Tech stack

- C# / .NET 10, ASP.NET Core minimal APIs
- Swagger / OpenAPI (Development)
- xUnit unit tests and `WebApplicationFactory` integration tests
- In-memory storage (no database)

## Project layout

```
src/
  Dpramf.Api/             HTTP endpoints and dependency wiring (Program.cs)
  Dpramf.Core/
    Contracts/            EMRALD model and API request/response types
    Simulation/           Runner, event evaluators, action executors, registries
    Validation/           Model and run-request validation, error codes
  Dpramf.Infrastructure/  In-memory model and run stores
tests/
  Dpramf.UnitTests/         Simulation runner tests
  Dpramf.IntegrationTests/  End-to-end API tests
testdata/                 Valid, invalid and demo nuclear-scenario models
docs/                     Requirements spec and verification record
```

## Getting started

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build Dpramf.sln
dotnet test Dpramf.sln
dotnet run --project src/Dpramf.Api
```

The API listens on `http://localhost:5128`. In Development, Swagger UI is at `http://localhost:5128/swagger`.

## API

| Method | Route | Purpose |
|---|---|---|
| `POST` | `/models/import` | Import and validate a model; returns `modelId` |
| `POST` | `/models/{modelId}/validate` | Re-validate a stored model |
| `POST` | `/runs` | Run the simulation (synchronous) |
| `GET` | `/runs/{runId}` | Run metadata |
| `GET` | `/runs/{runId}/results` | Key-state counts and rates |
| `GET` | `/models/{modelId}/export?format=emrald` | Export the model as EMRALD JSON |
| `GET` | `/health` | Health check |

### Example (PowerShell)

```powershell
$base = 'http://localhost:5128'

# 1. Import a model
$model  = Get-Content testdata/valid_minimal_timer_failrate.json -Raw
$import = Invoke-RestMethod -Method Post "$base/models/import" -ContentType 'application/json' -Body $model

# 2. Run it 1,000 times with a fixed seed, for up to 10 hours of simulated time
$body = @{ modelId = $import.modelId; numRuns = 1000; maxSimTime = '0.10:00:00'; seed = 123 } | ConvertTo-Json
$run  = Invoke-RestMethod -Method Post "$base/runs" -ContentType 'application/json' -Body $body

# 3. Get the results
Invoke-RestMethod "$base/runs/$($run.runId)/results" | ConvertTo-Json -Depth 5
```

In this model a 1-hour timer moves the system into `KeyState`, and a failure rate of λ = 0.1/hr then moves it to `TerminalState`. A key state is counted if the run *ends* in it, so the rate estimates P(no failure in the remaining 9 hours) = e^(−0.9) ≈ 0.41. The response looks like this (IDs and exact counts vary):

```json
{
  "runId": "aadf4f15-a3d5-4ed7-a059-04f4ecee597a",
  "displayId": "run_aadf4f15",
  "seed": 123,
  "summary": {
    "keyStates": [
      { "name": "KeyState", "count": 407, "rate": 0.407 }
    ]
  }
}
```

An invalid model returns HTTP 422 (abridged):

```json
{
  "status": "Invalid",
  "errors": [
    {
      "code": "unsupported.evType",
      "path": "$.EventList[0].evType",
      "message": "Unsupported evType 'etDistribution'."
    }
  ]
}
```

### Run options

| Field | Required | Notes |
|---|---|---|
| `modelId` | yes | From `/models/import` |
| `numRuns` | yes | Up to 10,000 |
| `maxSimTime` | yes | `d.hh:mm:ss`, up to `365.00:00:00` |
| `seed` | no | Integer; generated and returned if omitted |

## Supported subset

| Category | Supported | Rejected during validation |
|---|---|---|
| State types | `stStart`, `stStandard`, `stKeyState`, `stTerminal` | anything else |
| Event types | `etTimer`, `etFailRate` | `etStateCng`, `etComponentLogic`, `et3dSimEv`, `etDistribution`, `etVarCond` |
| Action types | `atTransition` | `atCngVarVal`, `at3DSimMsg`, `atRunExtApp` |

Not in scope: an EMRALD-style UI, external simulator coupling, async or background runs, and persistent storage.

## Sample models

| File | Shows |
|---|---|
| `valid_minimal_timer_failrate.json` | Smallest working model: a timer, then a failure rate |
| `demo_nuclear_competing_failrates.json` | Competing failure modes racing each other |
| `demo_nuclear_multitarget_branching.json` | Probabilistic branching to several outcomes |
| `invalid_*.json` | One validation failure each (unsupported type, broken reference, mismatched event/action lists) |

## Possible next steps

- More event types, e.g. `etDistribution` and `etStateCng`
- Variables and `atCngVarVal`
- Time-to-key-state statistics in results
- Async runs and persistent storage

## License

MIT. See [LICENSE](LICENSE).
