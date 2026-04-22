# EMRALD MVP Reference (Backend-First, No ML)

This reference is intentionally small and only covers what is needed to build a quick MVP for an EMRALD-compatible Scenario API.

## 1) Purpose and Constraints

- Build a backend service that can ingest EMRALD-style models, validate, run, and return results.
- Keep this integration-compatible, not a full EMRALD clone.
- No machine learning.
- Prioritize: schema alignment, deterministic runs (seed), results parsing, and clean API boundaries.

Primary references:
- `EMRALD/emrald-docs/docs/Modeling/Introduction.md`
- `EMRALD/emrald-docs/docs/Modeling/schema-intro.md`
- `EMRALD/Emrald-UI/src/utils/Upgrades/v3_2/EMRALD_JsonSchemaV3_2.json`

## 2) EMRALD Model Essentials (What Matters for MVP)

EMRALD models are state/event/action driven with logic and simulation outputs:
- States have immediate actions and event-triggered actions.
- Events trigger transitions or variable changes.
- Actions move state or mutate variables.
- Variables support scripts and optional external coupling use.
- Solver runs Monte Carlo style simulations and emits key-state/path outputs.

References:
- `EMRALD/emrald-docs/docs/Modeling/states.md`
- `EMRALD/emrald-docs/docs/Modeling/events.md`
- `EMRALD/emrald-docs/docs/Modeling/actions.md`
- `EMRALD/emrald-docs/docs/Modeling/variables.md`
- `EMRALD/emrald-docs/docs/Modeling/solver.md`

## 3) Minimum Schema Subset to Support First

Use the UI schema as source of truth for MVP compatibility:
- `EMRALD/Emrald-UI/src/utils/Upgrades/v3_2/EMRALD_JsonSchemaV3_2.json`

Required top-level fields to support:
- `objType` (`EMRALD_Model`)
- `version`
- `emraldVersion`
- `versionHistory`
- `DiagramList`
- `ExtSimList`
- `StateList`
- `ActionList`
- `EventList`
- `LogicNodeList`
- `VariableList`

Minimum object support:
- Diagram: `name`, `objType`, `desc`, `diagramType`, `diagramLabel`, `states`
- State: `name`, `objType`, `desc`, `stateType`, `diagramName`, `immediateActions`, `events`, `eventActions`
- Event: `name`, `objType`, `desc`, `mainItem`, `evType`
- Action: `name`, `objType`, `desc`, `actType`, `mainItem`
- Variable: `name`, `objType`, `varScope`, `value`, `type`

MVP schema caveat:
- Docs include generated references around v3.0 (`emrald-docs/.../schema-md`), but runtime-facing UI schema in repo is v3.2 path.
- `EMRALD_JsonSchemaV3_2.json` text still says "version 3.1" in description; use file location/versioning path as practical target.

## 4) API Contract for Quick MVP

### POST `/models/import`
- Input: canonical model JSON or EMRALD JSON.
- Behavior: validate basic shape, normalize to internal format, store version metadata.
- Output: `modelId`, warnings/errors, normalized summary.

### POST `/models/{modelId}/validate`
- Behavior: schema + semantic checks.
- Key semantic checks:
  - state/event/action name references resolve,
  - `events[]` and `eventActions[]` one-to-one for each state,
  - single-state diagrams have evaluable true/false coverage as needed.
- Output: pass/fail + structured findings.

### POST `/runs`
- Input: `modelId`, `numRuns`, `maxSimTime`, optional `seed`, optional monitor vars.
- Behavior: run simulation job async (or sync for tiny runs).
- Output: `runId`, status `queued|running|done|failed`.

### GET `/runs/{runId}`
- Output: run metadata and progress.

### GET `/runs/{runId}/results`
- Output (minimum):
  - key states with counts/rates,
  - optional percentiles/range if available,
  - time-to-key-state stats,
  - watched variable snapshots when applicable.

### GET `/models/{modelId}/export?format=emrald`
- Output: EMRALD-compatible JSON payload.

## 5) Simulation Assumptions (MVP)

From solver behavior, MVP run config should include:
- number of runs,
- max simulation time,
- optional seed,
- optional watched variables.

From solver/result docs, return:
- key-state frequency/rate,
- path-like causation summaries (later if needed),
- monitored variable values (if requested).

Reference:
- `EMRALD/emrald-docs/docs/Modeling/solver.md`

## 6) Coupling Notes (Adapter-Ready, Deferred by Default)

EMRALD supports XMPP and WebSocket transports for external coupling and both use `MessageProtocol.json` payload concepts.

For MVP, do this:
- Keep coupling out of v1 execution path.
- Add an adapter interface placeholder so integration can be added without changing core model/run APIs.
- If you prototype one coupling path later, prefer WebSocket first for lighter setup.

References:
- `EMRALD/emrald-docs/docs/Modeling/couplingProtocols.md`
- `EMRALD/MessageDefLib/MessageProtocol.json`

## 7) Canonical-to-EMRALD Mapping (MVP Fields)

- `model.id` -> EMRALD top-level `id` (optional)
- `model.name` -> `name`
- `model.version` -> `version`
- `model.schemaVersion` -> `emraldVersion`
- `diagrams[]` -> `DiagramList[]`
- `states[]` -> `StateList[]`
- `events[]` -> `EventList[]`
- `actions[]` -> `ActionList[]`
- `logicNodes[]` -> `LogicNodeList[]`
- `variables[]` -> `VariableList[]`
- `externalSims[]` -> `ExtSimList[]`

State linkage pattern:
- `State.events[i]` references event names in `EventList`.
- `State.eventActions[i].actions[]` references action names in `ActionList`.
- Keep positional pairing between `events` and `eventActions`.

## 8) MVP Non-Goals

- No UI parity with EMRALD editor.
- No complete support for every event distribution/action option on day 1.
- No full transport coupling implementation in v1.
- No template editing workflows.
- No advanced multi-thread parity tuning.

## 9) Build Checklist and Acceptance Criteria

Build checklist:
- Parse and validate minimum EMRALD-compatible model structure.
- Implement import/validate/run/status/results/export endpoints.
- Support deterministic runs with optional seed.
- Persist run metadata and result summaries.
- Add automated tests:
  - schema validation success/failure,
  - unresolved reference failures,
  - deterministic run with fixed seed,
  - results response shape.

Acceptance criteria:
- Can import a small EMRALD-style model JSON and pass validation.
- Can execute simulation with `numRuns`, `maxSimTime`, and optional `seed`.
- Can fetch key-state metrics from `/runs/{id}/results`.
- Can export model back to EMRALD-compatible JSON shape.
- No coupling required to complete end-to-end MVP.
