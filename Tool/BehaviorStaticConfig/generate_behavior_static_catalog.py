from __future__ import annotations

import argparse
import json
from dataclasses import dataclass
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[2]
DATA_DIR = REPO_ROOT / "Config" / "Luban" / "Generated" / "Data"
OUTPUT_PATH = (
    REPO_ROOT
    / "Client"
    / "DG_ECS_Client"
    / "Assets"
    / "Game"
    / "Runtime"
    / "AOT"
    / "Service"
    / "Behavior"
    / "StaticConfig"
    / "Generated"
    / "BehaviorGeneratedStaticRequestCatalog.cs"
)
DEFINITION_OUTPUT_PATH = (
    REPO_ROOT
    / "Client"
    / "DG_ECS_Client"
    / "Assets"
    / "Game"
    / "Runtime"
    / "AOT"
    / "Service"
    / "Behavior"
    / "StaticConfig"
    / "Generated"
    / "BehaviorGeneratedDefinitionCatalog.cs"
)
COMMAND_OUTPUT_PATH = (
    REPO_ROOT
    / "Client"
    / "DG_ECS_Client"
    / "Assets"
    / "Game"
    / "Runtime"
    / "AOT"
    / "Service"
    / "Behavior"
    / "StaticConfig"
    / "Generated"
    / "BehaviorGeneratedCommandBindingCatalog.cs"
)
ID_REGISTRY_OUTPUT_PATH = (
    REPO_ROOT
    / "Client"
    / "DG_ECS_Client"
    / "Assets"
    / "Game"
    / "Runtime"
    / "AOT"
    / "Service"
    / "Behavior"
    / "StaticConfig"
    / "Generated"
    / "BehaviorGeneratedIdRegistryCatalog.cs"
)

KIND_BY_FIELD = {
    "commandId": "Command",
    "requestId": "RequestType",
    "moduleId": "Module",
    "requiredInputSlotId": "InputSlot",
    "runtimeInputSlotId": "InputSlot",
    "targetBindingId": "CommandTargetBinding",
    "resolverContractId": "ResolverContract",
    "policyId": "Policy",
    "claimResourceId": "ClaimResource",
    "missingInputReasonId": "ResultReason",
    "behaviorId": "BehaviorDefinition",
    "reasonId": "ResultReason",
}

STEP_MODES = {
    "SameTick",
    "NextTick",
    "WaitTicks",
    "WaitRequest",
    "Finish",
    "Fail",
    "BranchOnLastResult",
    "Jump",
}

BRANCH_FALLBACK_MODES = {
    "Fail",
    "JumpToTarget",
}

REASON_MATCH_MODES = {
    "Exact",
    "Any",
}

RESULT_CLASS_IDS = {
    "Succeeded": 1,
    "Failed": 2,
    "Rejected": 3,
    "Blocked": 4,
    "Interrupted": 5,
}

RUNTIME_ONLY_TOKENS = [
    "direction",
    "targetEntity",
    "target entity",
    "blocker",
    "winner",
    "GridPosition",
    "currentCell",
    "runtimeValue",
]


@dataclass(frozen=True)
class IdRow:
    id: str
    kind: str
    numeric_id: int
    owner: str


def load_json(path: Path) -> list[dict]:
    if not path.exists():
        raise SystemExit(f"missing generated data: {path}")

    with path.open("r", encoding="utf-8") as handle:
        data = json.load(handle)

    if not isinstance(data, list):
        raise SystemExit(f"expected list json: {path}")

    return data


def load_registry(path: Path) -> dict[str, IdRow]:
    rows = load_json(path)
    by_id: dict[str, IdRow] = {}
    by_kind_number: dict[tuple[str, int], str] = {}

    for index, row in enumerate(rows, start=1):
        id_value = require_string(row, "id", index)
        kind = require_string(row, "kind", index)
        numeric_id = require_int(row, "numericId", index)
        owner = require_string(row, "owner", index)

        if id_value in by_id:
            raise SystemExit(f"duplicate IdRegistry id: {id_value}")

        numeric_key = (kind, numeric_id)
        if numeric_key in by_kind_number:
            other = by_kind_number[numeric_key]
            raise SystemExit(f"duplicate IdRegistry kind+numericId: {kind} {numeric_id} ({other}, {id_value})")

        by_id[id_value] = IdRow(id=id_value, kind=kind, numeric_id=numeric_id, owner=owner)
        by_kind_number[numeric_key] = id_value

    return by_id


def require_string(row: dict, key: str, index: int) -> str:
    value = row.get(key)
    if not isinstance(value, str) or not value:
        raise SystemExit(f"row {index} field {key} must be non-empty string")
    return value


def require_int(row: dict, key: str, index: int) -> int:
    value = row.get(key)
    if not isinstance(value, int):
        raise SystemExit(f"row {index} field {key} must be int")
    if value < 0:
        raise SystemExit(f"row {index} field {key} must be >= 0")
    return value


def require_signed_int(row: dict, key: str, index: int) -> int:
    value = row.get(key)
    if not isinstance(value, int):
        raise SystemExit(f"row {index} field {key} must be int")
    return value


def require_bool(row: dict, key: str, index: int) -> bool:
    value = row.get(key)
    if not isinstance(value, bool):
        raise SystemExit(f"row {index} field {key} must be bool")
    return value


def resolve_id(registry: dict[str, IdRow], row: dict, field: str, index: int) -> int:
    id_value = require_string(row, field, index)
    if id_value not in registry:
        raise SystemExit(f"row {index} field {field} references missing id: {id_value}")

    id_row = registry[id_value]
    expected_kind = KIND_BY_FIELD[field]
    if id_row.kind != expected_kind:
        raise SystemExit(
            f"row {index} field {field} references kind {id_row.kind}, expected {expected_kind}: {id_value}"
        )

    return id_row.numeric_id


def resolve_optional_id(registry: dict[str, IdRow], row: dict, field: str, index: int) -> int:
    id_value = optional_string(row, field)
    if not id_value:
        return 0
    if id_value not in registry:
        raise SystemExit(f"row {index} field {field} references missing id: {id_value}")

    id_row = registry[id_value]
    expected_kind = KIND_BY_FIELD[field]
    if id_row.kind != expected_kind:
        raise SystemExit(
            f"row {index} field {field} references kind {id_row.kind}, expected {expected_kind}: {id_value}"
        )

    return id_row.numeric_id


def optional_string(row: dict, key: str) -> str:
    value = row.get(key)
    if value is None:
        return ""
    if isinstance(value, str):
        return value.strip()
    raise SystemExit(f"field {key} must be string")


def require_uint(row: dict, key: str, index: int) -> int:
    value = require_int(row, key, index)
    if value > 0xFFFFFFFF:
        raise SystemExit(f"row {index} field {key} must be <= uint.MaxValue")
    return value


def require_enum(row: dict, key: str, allowed: set[str], index: int) -> str:
    value = require_string(row, key, index)
    if value not in allowed:
        raise SystemExit(f"row {index} field {key} has unsupported value: {value}")
    return value


def load_declarations(path: Path, registry: dict[str, IdRow]) -> list[dict]:
    rows = load_json(path)
    declarations: list[dict] = []
    seen_request_ids: set[int] = set()

    for index, row in enumerate(rows, start=1):
        enabled = require_bool(row, "enabled", index)
        if not enabled:
            continue

        for key in row:
            for token in RUNTIME_ONLY_TOKENS:
                if token.lower() in key.lower():
                    raise SystemExit(f"runtime-only field is not allowed in request declaration: {key}")

        declaration = {
            "requestTypeId": resolve_id(registry, row, "requestId", index),
            "moduleId": resolve_id(registry, row, "moduleId", index),
            "requiredInputSlotId": resolve_id(registry, row, "requiredInputSlotId", index),
            "resolverContractId": resolve_id(registry, row, "resolverContractId", index),
            "policyId": resolve_id(registry, row, "policyId", index),
            "claimResourceId": resolve_id(registry, row, "claimResourceId", index),
            "missingInputReasonId": resolve_id(registry, row, "missingInputReasonId", index),
            "traceLabel": require_string(row, "traceLabel", index),
        }

        if declaration["requestTypeId"] in seen_request_ids:
            raise SystemExit(f"duplicate request declaration: {declaration['requestTypeId']}")
        seen_request_ids.add(declaration["requestTypeId"])
        declarations.append(declaration)

    declarations.sort(key=lambda item: item["requestTypeId"])
    return declarations


def load_definitions(path: Path, registry: dict[str, IdRow]) -> dict[int, dict]:
    rows = load_json(path)
    definitions: dict[int, dict] = {}

    for index, row in enumerate(rows, start=1):
        enabled = require_bool(row, "enabled", index)
        if not enabled:
            continue

        behavior_id = resolve_id(registry, row, "behaviorId", index)
        if behavior_id in definitions:
            raise SystemExit(f"duplicate behaviorId: {behavior_id}")

        runtime_budget = require_int(row, "runtimeMaxStepsPerTick", index)
        if runtime_budget <= 0:
            raise SystemExit(f"row {index} field runtimeMaxStepsPerTick must be > 0")

        definitions[behavior_id] = {
            "definitionId": behavior_id,
            "runtimeMaxStepsPerTick": runtime_budget,
            "steps": [],
            "transitions": [],
        }

    return definitions


def load_steps(path: Path, registry: dict[str, IdRow], definitions: dict[int, dict]) -> None:
    rows = load_json(path)
    seen: set[tuple[int, int]] = set()

    for index, row in enumerate(rows, start=1):
        behavior_id = resolve_id(registry, row, "behaviorId", index)
        if behavior_id not in definitions:
            raise SystemExit(f"row {index} field behaviorId references disabled or missing behavior: {behavior_id}")

        step_index = require_int(row, "stepIndex", index)
        if step_index < 0:
            raise SystemExit(f"row {index} field stepIndex must be >= 0")

        key = (behavior_id, step_index)
        if key in seen:
            raise SystemExit(f"duplicate stepIndex: behavior={behavior_id} step={step_index}")
        seen.add(key)

        op = require_enum(row, "op", STEP_MODES, index)
        request_id = resolve_optional_id(registry, row, "requestId", index)
        priority = require_int(row, "priority", index)
        wait_ticks = require_uint(row, "waitTicks", index)
        result_delay = require_uint(row, "resultContinuationDelayTicks", index)
        target_step_index = require_signed_int(row, "targetStepIndex", index)
        branch_fallback = require_enum(row, "branchFallbackMode", BRANCH_FALLBACK_MODES, index)

        if op == "WaitRequest" and request_id == 0:
            raise SystemExit(f"row {index} WaitRequest must have requestId")
        if op != "WaitRequest" and request_id != 0:
            raise SystemExit(f"row {index} non-WaitRequest step must not have requestId")
        if op in {"Finish", "Fail"} and target_step_index >= 0:
            raise SystemExit(f"row {index} {op} must not have targetStepIndex")
        if op in {"Finish", "Fail"} and request_id != 0:
            raise SystemExit(f"row {index} {op} must not have requestId")
        if op != "WaitRequest" and result_delay > 0:
            raise SystemExit(f"row {index} resultContinuationDelayTicks requires WaitRequest")

        definitions[behavior_id]["steps"].append(
            {
                "stepIndex": step_index,
                "advanceMode": op,
                "requestTypeId": request_id,
                "priority": priority,
                "waitTicks": wait_ticks,
                "resultContinuationDelayTicks": result_delay,
                "targetStepIndex": target_step_index,
                "branchFallbackMode": branch_fallback,
            }
        )

    for definition in definitions.values():
        steps = sorted(definition["steps"], key=lambda item: item["stepIndex"])
        if not steps:
            raise SystemExit(f"behavior {definition['definitionId']} has no steps")

        for expected, step in enumerate(steps):
            if step["stepIndex"] != expected:
                raise SystemExit(f"behavior {definition['definitionId']} stepIndex must start at 0 and be continuous")

        step_indexes = {step["stepIndex"] for step in steps}
        for step in steps:
            if step["advanceMode"] == "Jump" and step["targetStepIndex"] not in step_indexes:
                raise SystemExit(f"behavior {definition['definitionId']} Jump targetStepIndex does not exist")
            if (
                step["advanceMode"] == "BranchOnLastResult"
                and step["branchFallbackMode"] == "JumpToTarget"
                and step["targetStepIndex"] not in step_indexes
            ):
                raise SystemExit(f"behavior {definition['definitionId']} Branch fallback targetStepIndex does not exist")

        definition["steps"] = steps


def load_transitions(path: Path, registry: dict[str, IdRow], definitions: dict[int, dict]) -> None:
    rows = load_json(path)
    exact_keys: set[tuple[int, int, str, int]] = set()
    any_keys: set[tuple[int, int, str]] = set()

    for index, row in enumerate(rows, start=1):
        behavior_id = resolve_id(registry, row, "behaviorId", index)
        if behavior_id not in definitions:
            raise SystemExit(f"row {index} field behaviorId references disabled or missing behavior: {behavior_id}")

        definition = definitions[behavior_id]
        steps_by_index = {step["stepIndex"]: step for step in definition["steps"]}
        from_step = require_int(row, "fromStepIndex", index)
        next_step = require_int(row, "nextStepIndex", index)
        result_class = require_enum(row, "resultClassId", set(RESULT_CLASS_IDS), index)
        reason_match_mode = require_enum(row, "reasonMatchMode", REASON_MATCH_MODES, index)
        reason_id = resolve_optional_id(registry, row, "reasonId", index)

        if from_step not in steps_by_index:
            raise SystemExit(f"row {index} transition fromStepIndex does not exist")
        if steps_by_index[from_step]["advanceMode"] != "BranchOnLastResult":
            raise SystemExit(f"row {index} transition from step must be BranchOnLastResult")
        if next_step not in steps_by_index:
            raise SystemExit(f"row {index} transition nextStepIndex does not exist")
        if reason_match_mode == "Exact" and reason_id == 0:
            raise SystemExit(f"row {index} Exact transition must have reasonId")

        if reason_match_mode == "Any":
            key = (behavior_id, from_step, result_class)
            if key in any_keys:
                raise SystemExit(f"duplicate Any transition: behavior={behavior_id} from={from_step} class={result_class}")
            any_keys.add(key)
        else:
            key = (behavior_id, from_step, result_class, reason_id)
            if key in exact_keys:
                raise SystemExit(
                    f"duplicate Exact transition: behavior={behavior_id} from={from_step} class={result_class} reason={reason_id}"
                )
            exact_keys.add(key)

        definition["transitions"].append(
            {
                "fromStepIndex": from_step,
                "resultClassId": result_class,
                "reasonMatchMode": reason_match_mode,
                "reasonId": reason_id,
                "nextStepIndex": next_step,
            }
        )

    for definition in definitions.values():
        definition["transitions"].sort(
            key=lambda item: (
                item["fromStepIndex"],
                RESULT_CLASS_IDS[item["resultClassId"]],
                0 if item["reasonMatchMode"] == "Any" else 1,
                item["reasonId"],
                item["nextStepIndex"],
            )
        )


def load_command_bindings(path: Path, registry: dict[str, IdRow]) -> list[dict]:
    rows = load_json(path)
    bindings: list[dict] = []
    seen_command_ids: set[int] = set()

    for index, row in enumerate(rows, start=1):
        enabled = require_bool(row, "enabled", index)
        if not enabled:
            continue

        for key in row:
            for token in RUNTIME_ONLY_TOKENS:
                if token.lower() in key.lower():
                    raise SystemExit(f"runtime-only field is not allowed in command binding: {key}")

        binding = {
            "commandId": resolve_id(registry, row, "commandId", index),
            "definitionId": resolve_id(registry, row, "behaviorId", index),
            "runtimeInputSlotId": resolve_id(registry, row, "runtimeInputSlotId", index),
            "requestTypeId": resolve_id(registry, row, "requestId", index),
            "targetBindingId": resolve_id(registry, row, "targetBindingId", index),
        }

        if binding["commandId"] in seen_command_ids:
            raise SystemExit(f"duplicate command binding: {binding['commandId']}")
        seen_command_ids.add(binding["commandId"])
        bindings.append(binding)

    bindings.sort(key=lambda item: item["commandId"])
    return bindings


def write_catalog(path: Path, declarations: list[dict]) -> None:
    cases = []
    for item in declarations:
        cases.append(
            f"""            case {item["requestTypeId"]}UL:
                declaration = new BehaviorStaticRequestDeclaration
                {{
                    RequestTypeId = new BehaviorRequestTypeId {{ Value = {item["requestTypeId"]}UL }},
                    ModuleId = new BehaviorModuleId {{ Value = {item["moduleId"]}UL }},
                    RequiredInputSlotId = new BehaviorInputSlotId {{ Value = {item["requiredInputSlotId"]}UL }},
                    ResolverContractId = new BehaviorResolverContractId {{ Value = {item["resolverContractId"]}UL }},
                    PolicyId = new BehaviorPolicyId {{ Value = {item["policyId"]}UL }},
                    ClaimResourceId = new BehaviorClaimResourceId {{ Value = {item["claimResourceId"]}UL }},
                    MissingInputReasonId = new BehaviorResultReasonId {{ Value = {item["missingInputReasonId"]} }},
                    TraceLabel = new FixedString64Bytes("{escape_csharp(item["traceLabel"])}")
                }};
                return true;"""
        )

    switch_cases = "\n\n".join(cases)
    text = f"""// <auto-generated />
using Unity.Collections;

public static class BehaviorGeneratedStaticRequestCatalog
{{
    public static bool TryGetRequestDeclaration(
        BehaviorRequestTypeId requestTypeId,
        out BehaviorStaticRequestDeclaration declaration)
    {{
        switch (requestTypeId.Value)
        {{
{switch_cases}
            default:
                declaration = default;
                return false;
        }}
    }}
}}
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def write_command_binding_catalog(path: Path, bindings: list[dict]) -> None:
    cases = []
    for item in bindings:
        cases.append(
            f"""            case {item["commandId"]}UL:
                binding = new BehaviorStaticCommandBinding
                {{
                    CommandId = new BehaviorCommandId {{ Value = {item["commandId"]}UL }},
                    DefinitionId = new BehaviorDefinitionId {{ Value = {item["definitionId"]}UL }},
                    RuntimeInputSlotId = new BehaviorInputSlotId {{ Value = {item["runtimeInputSlotId"]}UL }},
                    RequestTypeId = new BehaviorRequestTypeId {{ Value = {item["requestTypeId"]}UL }},
                    TargetBindingId = new BehaviorCommandTargetBindingId {{ Value = {item["targetBindingId"]}UL }}
                }};
                return true;"""
        )

    switch_cases = "\n\n".join(cases)
    text = f"""// <auto-generated />

public static class BehaviorGeneratedCommandBindingCatalog
{{
    public static bool TryGetBinding(
        BehaviorCommandId commandId,
        out BehaviorStaticCommandBinding binding)
    {{
        switch (commandId.Value)
        {{
{switch_cases}
            default:
                binding = default;
                return false;
        }}
    }}
}}
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def write_id_registry_catalog(path: Path, registry: dict[str, IdRow]) -> None:
    rows = sorted(registry.values(), key=lambda item: (item.kind, item.numeric_id, item.id))
    cases = []
    for index, item in enumerate(rows):
        cases.append(
            f"""            case {index}:
                return new BehaviorGeneratedIdRegistryEntry
                {{
                    Id = new FixedString64Bytes("{escape_csharp(item.id)}"),
                    Kind = new FixedString64Bytes("{escape_csharp(item.kind)}"),
                    Owner = new FixedString64Bytes("{escape_csharp(item.owner)}"),
                    NumericId = {item.numeric_id}UL
                }};"""
        )

    switch_cases = "\n\n".join(cases)
    text = f"""// <auto-generated />
using Unity.Collections;

public struct BehaviorGeneratedIdRegistryEntry
{{
    public FixedString64Bytes Id;
    public FixedString64Bytes Kind;
    public FixedString64Bytes Owner;
    public ulong NumericId;
}}

public static class BehaviorGeneratedIdRegistryCatalog
{{
    public const int EntryCount = {len(rows)};

    public static BehaviorGeneratedIdRegistryEntry GetEntry(int index)
    {{
        switch (index)
        {{
{switch_cases}
            default:
                return default;
        }}
    }}
}}
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def write_definition_catalog(path: Path, definitions: dict[int, dict]) -> None:
    sorted_definitions = [definitions[key] for key in sorted(definitions)]
    entries: list[dict] = []
    steps: list[dict] = []
    transitions: list[dict] = []

    for definition in sorted_definitions:
        entry = {
            "definitionId": definition["definitionId"],
            "runtimeMaxStepsPerTick": definition["runtimeMaxStepsPerTick"],
            "stepStart": len(steps),
            "stepCount": len(definition["steps"]),
            "transitionStart": len(transitions),
            "transitionCount": len(definition["transitions"]),
        }
        entries.append(entry)
        steps.extend(definition["steps"])
        transitions.extend(definition["transitions"])

    entry_cases = "\n\n".join(
        f"""            case {index}:
                return new BehaviorGeneratedDefinitionEntry
                {{
                    DefinitionId = new BehaviorDefinitionId {{ Value = {entry["definitionId"]}UL }},
                    RuntimeMaxStepsPerTick = {entry["runtimeMaxStepsPerTick"]},
                    StepStart = {entry["stepStart"]},
                    StepCount = {entry["stepCount"]},
                    TransitionStart = {entry["transitionStart"]},
                    TransitionCount = {entry["transitionCount"]}
                }};"""
        for index, entry in enumerate(entries)
    )

    step_cases = "\n\n".join(
        f"""            case {index}:
                return new BehaviorStaticProgramStep
                {{
                    AdvanceMode = BehaviorStepAdvanceMode.{step["advanceMode"]},
                    ResultContinuationDelayTicks = {step["resultContinuationDelayTicks"]}U,
                    WaitTicks = {step["waitTicks"]}U,
                    RequestTypeId = new BehaviorRequestTypeId {{ Value = {step["requestTypeId"]}UL }},
                    Priority = {step["priority"]},
                    TargetStepIndex = {step["targetStepIndex"]},
                    BranchFallbackMode = BehaviorBranchFallbackMode.{step["branchFallbackMode"]}
                }};"""
        for index, step in enumerate(steps)
    )

    transition_cases = "\n\n".join(
        f"""            case {index}:
                return new BehaviorStaticResultTransition
                {{
                    FromStepIndex = {transition["fromStepIndex"]},
                    ResultClassId = new BehaviorResultClassId {{ Value = {RESULT_CLASS_IDS[transition["resultClassId"]]} }},
                    ReasonMatchMode = BehaviorResultReasonMatchMode.{transition["reasonMatchMode"]},
                    ReasonId = new BehaviorResultReasonId {{ Value = {transition["reasonId"]} }},
                    NextStepIndex = {transition["nextStepIndex"]}
                }};"""
        for index, transition in enumerate(transitions)
    )

    text = f"""// <auto-generated />

public static class BehaviorGeneratedDefinitionCatalog
{{
    public const int DefinitionCount = {len(entries)};

    public static BehaviorGeneratedDefinitionEntry GetDefinition(int index)
    {{
        switch (index)
        {{
{entry_cases}
            default:
                return default;
        }}
    }}

    public static BehaviorStaticProgramStep GetStep(int index)
    {{
        switch (index)
        {{
{step_cases}
            default:
                return default;
        }}
    }}

    public static BehaviorStaticResultTransition GetTransition(int index)
    {{
        switch (index)
        {{
{transition_cases}
            default:
                return default;
        }}
    }}
}}
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def escape_csharp(value: str) -> str:
    return value.replace("\\", "\\\\").replace('"', '\\"')


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--data-dir", type=Path, default=DATA_DIR)
    parser.add_argument("--output", type=Path, default=OUTPUT_PATH)
    parser.add_argument("--definition-output", type=Path, default=DEFINITION_OUTPUT_PATH)
    parser.add_argument("--command-output", type=Path, default=COMMAND_OUTPUT_PATH)
    parser.add_argument("--id-registry-output", type=Path, default=ID_REGISTRY_OUTPUT_PATH)
    args = parser.parse_args()

    registry = load_registry(args.data_dir / "behavior_id_registry.json")
    declarations = load_declarations(args.data_dir / "behavior_request_declarations.json", registry)
    definitions = load_definitions(args.data_dir / "behavior_definitions.json", registry)
    load_steps(args.data_dir / "behavior_program_steps.json", registry, definitions)
    load_transitions(args.data_dir / "behavior_result_transitions.json", registry, definitions)
    command_bindings = load_command_bindings(args.data_dir / "behavior_command_bindings.json", registry)
    write_catalog(args.output, declarations)
    write_definition_catalog(args.definition_output, definitions)
    write_command_binding_catalog(args.command_output, command_bindings)
    write_id_registry_catalog(args.id_registry_output, registry)


if __name__ == "__main__":
    main()
