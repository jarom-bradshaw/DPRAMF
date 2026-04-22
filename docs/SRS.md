# Software Requirements Specification (SRS)

## 1) Purpose and Scope

This SRS defines the implementable requirements for the DPRAMF EMRALD-compatible Scenario API MVP.

- **FR-001** The system MUST provide an HTTP API to import, validate, run, query, and export EMRALD-shaped models.
- **FR-002** The system MUST prioritize implementation clarity, deterministic testability, and a bounded MVP subset.
- **FR-003** The system MUST use the current build plan and EMRALD MVP reference as source-of-truth inputs.

## 2) In Scope / Out of Scope

### In Scope

- **FR-010** C# ASP.NET Core API, local execution only.
- **FR-011** EMRALD JSON as internal truth for MVP.
- **FR-012** Synchronous simulation runs only.
- **FR-013** Single-threaded simulation runner.
- **FR-014** Structured validation errors using `code`, `path`, `message`.
- **FR-015** `runId` MUST be UUID; response MUST include `displayId`.

### Out of Scope

- **FR-020** No EMRALD UI parity.
- **FR-021** No external coupling implementation (XMPP/WebSocket execution path).
- **FR-022** No asynchronous queueing/background workers for runs.
- **FR-023** No database persistence beyond MVP local process scope.
- **FR-024** Unsupported `evType`/`actType` listed in this SRS are rejected.

## 3) Terminology and Enums

### State Types

- **VAL-001** Supported `stateType`: `stStart`, `stStandard`, `stKeyState`, `stTerminal`.
- **VAL-002** Any other `stateType` value MUST be rejected.

### Event Types

- **VAL-010** Supported `evType`: `etTimer`, `etFailRate`.
- **VAL-011** Rejected in MVP: `etStateCng`, `etComponentLogic`, `et3dSimEv`, `etDistribution`, `etVarCond`.

### Action Types

- **VAL-020** Supported `actType`: `atTransition`.
- **VAL-021** Rejected in MVP: `atCngVarVal`, `at3DSimMsg`, `atRunExtApp`.

## 4) Data Contract and Model Constraints

- **VAL-100** Root object MUST be EMRALD-shaped and include required top-level lists:
  - `DiagramList`, `ExtSimList`, `StateList`, `ActionList`, `EventList`, `LogicNodeList`, `VariableList`.
- **VAL-101** Required top-level metadata MUST include:
  - `objType`, `version`, `emraldVersion`, `versionHistory`.
- **VAL-102** State-level `events[]` and `eventActions[]` MUST be positionally aligned.
- **VAL-103** Name references MUST resolve across model lists (state/event/action references).
- **VAL-104** Unsupported enum values MUST fail validation and MUST NOT be executed.

## 5) API Contract per Endpoint

### API-001 `POST /models/import`

- **API-001.1** Request body MUST be EMRALD-shaped model JSON.
- **API-001.2** On success, response MUST include `modelId` and status `imported`.
- **API-001.3** On validation failure, response MUST include status `invalid` and `errors[]`.

### API-002 `POST /models/{modelId}/validate`

- **API-002.1** MUST validate shape and semantic constraints for the referenced model.
- **API-002.2** Response MUST include `valid` and `errors[]`.

### API-003 `POST /runs`

- **API-003.1** Request MUST include `modelId`, `numRuns`, `maxSimTime`; MAY include `seed`.
- **API-003.2** Endpoint MUST execute synchronously and block until run completion or failure.
- **API-003.3** Success response MUST include `runId`, `displayId`, `modelId`, status `completed`.

### API-004 `GET /runs/{runId}`

- **API-004.1** MUST return run metadata including `runId`, `displayId`, `modelId`, status, and run count metadata.

### API-005 `GET /runs/{runId}/results`

- **API-005.1** MUST return aggregate simulation results including key-state summary.
- **API-005.2** Response MUST include `runId` and `displayId`.

### API-006 `GET /models/{modelId}/export?format=emrald`

- **API-006.1** MUST return EMRALD-shaped JSON for the specified model.

## 6) HTTP Status and Error Matrix

- **ERR-001** Validation failures MUST use structured `errors[]` entries:
  - `code`: machine-readable rule key
  - `path`: JSON path/pointer
  - `message`: human-readable explanation
- **ERR-002** Model import/validate failures for invalid content MUST return HTTP 422.
- **ERR-003** Missing model/run resource MUST return HTTP 404.
- **ERR-004** Bad run request mappings:
  - `run.modelNotFound` -> 404
  - `run.invalidOptions.maxNumRuns` -> 422
  - `run.invalidOptions.maxSimTime` -> 422
  - `run.modelUnsupportedType` -> 422
  - `run.modelInvalid` -> 422

## 7) Simulation Run-Loop Semantics

- **SIM-001** Time origin MUST be `t=0` at run start.
- **SIM-002** Active state initialization MUST start from `stStart` states.
- **SIM-003** Candidate events MUST be built only from supported types (`etTimer`, `etFailRate`) on active states.
- **SIM-004** Simulation clock MUST advance to the earliest candidate event time.
- **SIM-005** Associated `atTransition` action(s) MUST update active state set.
- **SIM-006** Loop MUST continue until terminal condition (`stTerminal`) or max simulation time reached.
- **SIM-007** Key-state counting rule MUST count `stKeyState` occupancy at run end.
- **SIM-008** Time-to-key-state samples MAY be included in result summaries where applicable.

## 8) Minimal Extensibility Contracts

- **FR-200** The runner MUST support a minimal event strategy contract `IEventEvaluator`.
- **FR-201** The runner MUST support a minimal action strategy contract `IActionExecutor`.
- **FR-202** The runtime MUST use registry dispatch:
  - `evType -> IEventEvaluator`
  - `actType -> IActionExecutor`
- **FR-203** Validation and runtime support matrices MUST be consistent (same supported/rejected set).

## 9) Non-Functional Requirements

- **NFR-001** Determinism: when `seed` is provided, results MUST be reproducible for same model + run options.
- **NFR-002** If `seed` is omitted, system MUST generate one server-side and return it in run metadata.
- **NFR-003** Guardrails:
  - `maxNumRuns = 10000`
  - `maxSimTime <= 365.00:00:00`
  - duration format MUST be `d.hh:mm:ss`
- **NFR-004** Environment assumptions: local execution only for MVP.
- **NFR-005** Swagger/OpenAPI SHOULD be enabled in Development for manual verification.

## 10) Test Traceability (Requirements to Fixtures)

- **TST-001** `valid_minimal_timer_failrate.json`
  - Covers: FR-010..015, API-001..006 happy path, SIM-001..007
  - Expected: import success, validate `valid=true`, run `completed`, results present

- **TST-002** `invalid_unsupported_evtype_distribution.json`
  - Covers: VAL-011, ERR-001..002
  - Expected: HTTP 422, `errors[].code = unsupported.evType`

- **TST-003** `invalid_broken_action_reference.json`
  - Covers: VAL-103, ERR-001..002
  - Expected: HTTP 422 with reference-resolution error code/path/message

- **TST-004** `invalid_event_eventActions_length_mismatch.json`
  - Covers: VAL-102, ERR-001..002
  - Expected: HTTP 422 with event-action pairing error code/path/message

## Suggested Response Shape Constraints

- **API-300** Import status values MUST be `imported` or `invalid`.
- **API-301** Run status values MUST be `completed` or `failed`.
- **API-302** `runId` MUST be UUID format; `displayId` MUST be present in run responses.

## Assumptions

- EMRALD schema compatibility in MVP is constrained to the support matrix in this SRS.
- EMRALD JSON schema versioning nuances are accepted as implementation caveats; current target remains MVP contract correctness and testability.
- Local-only operation is sufficient for this milestone.

## Open Questions

None for MVP execution. If future scope expands (async runs, additional event/action types, external coupling), this SRS should be versioned and extended.
