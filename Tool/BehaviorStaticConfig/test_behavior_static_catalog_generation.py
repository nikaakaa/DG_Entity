from __future__ import annotations

import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path


SCRIPT = Path(__file__).resolve().parent / "generate_behavior_static_catalog.py"

BASE_REGISTRY = [
    {"id": "移动请求", "kind": "RequestType", "numericId": 1001, "owner": "MovePush", "displayName": "移动请求", "desc": ""},
    {"id": "推动请求", "kind": "RequestType", "numericId": 1002, "owner": "MovePush", "displayName": "推动请求", "desc": ""},
    {"id": "移动推动模块", "kind": "Module", "numericId": 100, "owner": "MovePush", "displayName": "移动推动模块", "desc": ""},
    {"id": "网格位移输入", "kind": "InputSlot", "numericId": 1, "owner": "MovePush", "displayName": "网格位移输入", "desc": ""},
    {"id": "目标刚体范围解析", "kind": "ResolverContract", "numericId": 1, "owner": "MovePush", "displayName": "目标刚体范围解析", "desc": ""},
    {"id": "无策略", "kind": "Policy", "numericId": 0, "owner": "Core", "displayName": "无策略", "desc": ""},
    {"id": "无claim资源", "kind": "ClaimResource", "numericId": 0, "owner": "Core", "displayName": "无claim资源", "desc": ""},
    {"id": "后果失败", "kind": "ResultReason", "numericId": 6, "owner": "Core", "displayName": "后果失败", "desc": ""},
    {"id": "后果阻塞", "kind": "ResultReason", "numericId": 7, "owner": "Core", "displayName": "后果阻塞", "desc": ""},
    {"id": "推动请求已创建", "kind": "ResultReason", "numericId": 9, "owner": "MovePush", "displayName": "推动请求已创建", "desc": ""},
    {"id": "尝试移动", "kind": "BehaviorDefinition", "numericId": 3001, "owner": "MovePush", "displayName": "尝试移动", "desc": ""},
    {"id": "移动推动Trace阶段", "kind": "TraceStage", "numericId": 100, "owner": "MovePush", "displayName": "移动推动Trace阶段", "desc": ""},
    {"id": "移动推动声明Trace", "kind": "TraceKind", "numericId": 1001, "owner": "MovePush", "displayName": "移动推动声明Trace", "desc": ""},
    {"id": "推动请求创建Trace", "kind": "TraceKind", "numericId": 1002, "owner": "MovePush", "displayName": "推动请求创建Trace", "desc": ""},
    {"id": "网格位移计划", "kind": "PlanKind", "numericId": 1, "owner": "MovementGrid", "displayName": "网格位移计划", "desc": ""},
    {"id": "写入网格位置冲突键", "kind": "PlanConflictKey", "numericId": 1, "owner": "MovementGrid", "displayName": "写入网格位置冲突键", "desc": ""},
    {"id": "占用网格单元冲突键", "kind": "PlanConflictKey", "numericId": 2, "owner": "MovementGrid", "displayName": "占用网格单元冲突键", "desc": ""},
    {"id": "移动目标冲突键", "kind": "PlanConflictKey", "numericId": 3, "owner": "MovementGrid", "displayName": "移动目标冲突键", "desc": ""},
    {"id": "网格位置事实", "kind": "AuthorityFact", "numericId": 1, "owner": "MovementGrid", "displayName": "网格位置事实", "desc": ""},
    {"id": "写入网格位置效果", "kind": "FinalEffect", "numericId": 1, "owner": "MovementGrid", "displayName": "写入网格位置效果", "desc": ""},
    {"id": "占用网格单元效果", "kind": "FinalEffect", "numericId": 2, "owner": "MovementGrid", "displayName": "占用网格单元效果", "desc": ""},
    {"id": "移动目标效果", "kind": "FinalEffect", "numericId": 3, "owner": "MovementGrid", "displayName": "移动目标效果", "desc": ""},
    {"id": "调试移动", "kind": "Command", "numericId": 4001, "owner": "RuntimeWorldEditor", "displayName": "调试移动", "desc": ""},
    {"id": "Owner目标", "kind": "CommandTargetBinding", "numericId": 1, "owner": "Core", "displayName": "Owner目标", "desc": ""},
]

BASE_DECLARATIONS = [
    {
        "requestId": "移动请求",
        "moduleId": "移动推动模块",
        "requiredInputSlotId": "网格位移输入",
        "resolverContractId": "目标刚体范围解析",
        "policyId": "无策略",
        "claimResourceId": "无claim资源",
        "missingInputReasonId": "后果失败",
        "traceLabel": "Move",
        "enabled": True,
        "desc": "",
    }
]

BASE_DEFINITIONS = [
    {
        "behaviorId": "尝试移动",
        "runtimeMaxStepsPerTick": 16,
        "enabled": True,
        "desc": "",
    }
]

BASE_STEPS = [
    {
        "behaviorId": "尝试移动",
        "stepIndex": 0,
        "op": "WaitRequest",
        "requestId": "移动请求",
        "priority": 0,
        "waitTicks": 0,
        "resultContinuationDelayTicks": 0,
        "targetStepIndex": -1,
        "branchFallbackMode": "Fail",
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "stepIndex": 1,
        "op": "BranchOnLastResult",
        "requestId": "",
        "priority": 0,
        "waitTicks": 0,
        "resultContinuationDelayTicks": 0,
        "targetStepIndex": 4,
        "branchFallbackMode": "JumpToTarget",
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "stepIndex": 2,
        "op": "Finish",
        "requestId": "",
        "priority": 0,
        "waitTicks": 0,
        "resultContinuationDelayTicks": 0,
        "targetStepIndex": -1,
        "branchFallbackMode": "Fail",
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "stepIndex": 3,
        "op": "WaitRequest",
        "requestId": "推动请求",
        "priority": 0,
        "waitTicks": 0,
        "resultContinuationDelayTicks": 0,
        "targetStepIndex": -1,
        "branchFallbackMode": "Fail",
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "stepIndex": 4,
        "op": "Fail",
        "requestId": "",
        "priority": 0,
        "waitTicks": 0,
        "resultContinuationDelayTicks": 0,
        "targetStepIndex": -1,
        "branchFallbackMode": "Fail",
        "desc": "",
    },
]

BASE_TRANSITIONS = [
    {
        "behaviorId": "尝试移动",
        "fromStepIndex": 1,
        "resultClassId": "Succeeded",
        "reasonMatchMode": "Any",
        "reasonId": "",
        "nextStepIndex": 2,
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "fromStepIndex": 1,
        "resultClassId": "Blocked",
        "reasonMatchMode": "Exact",
        "reasonId": "后果阻塞",
        "nextStepIndex": 3,
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "fromStepIndex": 1,
        "resultClassId": "Failed",
        "reasonMatchMode": "Any",
        "reasonId": "",
        "nextStepIndex": 4,
        "desc": "",
    },
    {
        "behaviorId": "尝试移动",
        "fromStepIndex": 1,
        "resultClassId": "Rejected",
        "reasonMatchMode": "Any",
        "reasonId": "",
        "nextStepIndex": 4,
        "desc": "",
    },
]

BASE_COMMAND_BINDINGS = [
    {
        "commandId": "调试移动",
        "behaviorId": "尝试移动",
        "runtimeInputSlotId": "网格位移输入",
        "requestId": "移动请求",
        "targetBindingId": "Owner目标",
        "enabled": True,
        "desc": "",
    }
]


def write_json(path: Path, rows: list[dict]) -> None:
    path.write_text(json.dumps(rows, ensure_ascii=False), encoding="utf-8")


def write_data(
    directory: Path,
    registry: list[dict],
    declarations: list[dict],
    definitions: list[dict],
    steps: list[dict],
    transitions: list[dict],
    command_bindings: list[dict],
) -> None:
    directory.mkdir(parents=True, exist_ok=True)
    write_json(directory / "behavior_id_registry.json", registry)
    write_json(directory / "behavior_request_declarations.json", declarations)
    write_json(directory / "behavior_definitions.json", definitions)
    write_json(directory / "behavior_program_steps.json", steps)
    write_json(directory / "behavior_result_transitions.json", transitions)
    write_json(directory / "behavior_command_bindings.json", command_bindings)


def run_case(
    registry: list[dict] = BASE_REGISTRY,
    declarations: list[dict] = BASE_DECLARATIONS,
    definitions: list[dict] = BASE_DEFINITIONS,
    steps: list[dict] = BASE_STEPS,
    transitions: list[dict] = BASE_TRANSITIONS,
    command_bindings: list[dict] = BASE_COMMAND_BINDINGS,
) -> subprocess.CompletedProcess[str]:
    with tempfile.TemporaryDirectory() as temp_root:
        root = Path(temp_root)
        data_dir = root / "data"
        output = root / "catalog.cs"
        definition_output = root / "definition_catalog.cs"
        command_output = root / "command_catalog.cs"
        id_registry_output = root / "id_registry_catalog.cs"
        write_data(data_dir, registry, declarations, definitions, steps, transitions, command_bindings)
        return subprocess.run(
            [
                sys.executable,
                str(SCRIPT),
                "--data-dir",
                str(data_dir),
                "--output",
                str(output),
                "--definition-output",
                str(definition_output),
                "--command-output",
                str(command_output),
                "--id-registry-output",
                str(id_registry_output),
            ],
            text=True,
            encoding="utf-8",
            errors="replace",
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            check=False,
        )


def run_case_and_read_id_catalog(
    registry: list[dict] = BASE_REGISTRY,
    declarations: list[dict] = BASE_DECLARATIONS,
    definitions: list[dict] = BASE_DEFINITIONS,
    steps: list[dict] = BASE_STEPS,
    transitions: list[dict] = BASE_TRANSITIONS,
    command_bindings: list[dict] = BASE_COMMAND_BINDINGS,
) -> str:
    with tempfile.TemporaryDirectory() as temp_root:
        root = Path(temp_root)
        data_dir = root / "data"
        output = root / "catalog.cs"
        definition_output = root / "definition_catalog.cs"
        command_output = root / "command_catalog.cs"
        id_registry_output = root / "id_registry_catalog.cs"
        write_data(data_dir, registry, declarations, definitions, steps, transitions, command_bindings)
        result = subprocess.run(
            [
                sys.executable,
                str(SCRIPT),
                "--data-dir",
                str(data_dir),
                "--output",
                str(output),
                "--definition-output",
                str(definition_output),
                "--command-output",
                str(command_output),
                "--id-registry-output",
                str(id_registry_output),
            ],
            text=True,
            encoding="utf-8",
            errors="replace",
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            check=False,
        )

        if result.returncode != 0:
            raise AssertionError(result.stdout + result.stderr)

        return id_registry_output.read_text(encoding="utf-8")


def expect_failure(name: str, expected: str, **kwargs: list[dict]) -> None:
    result = run_case(**kwargs)
    combined = (result.stdout or "") + (result.stderr or "")
    if result.returncode == 0:
        raise AssertionError(f"{name} unexpectedly succeeded")
    if expected not in combined:
        raise AssertionError(f"{name} did not mention {expected!r}: {combined}")


def registry_with_kind(id_value: str, kind: str) -> list[dict]:
    return [
        {**row, "kind": kind} if row["id"] == id_value else row
        for row in BASE_REGISTRY
    ]


def main() -> None:
    success = run_case()
    if success.returncode != 0:
        raise AssertionError(success.stdout + success.stderr)

    owner_map = {row["id"]: row["owner"] for row in BASE_REGISTRY}
    if owner_map["网格位移输入"] != "MovePush":
        raise AssertionError("GridDisplacement input slot must be owned by MovePush")
    if owner_map["目标刚体范围解析"] != "MovePush":
        raise AssertionError("Target scoped rigid body resolver contract must be owned by MovePush")

    push_created = next(row for row in BASE_REGISTRY if row["id"] == "推动请求已创建")
    if push_created["kind"] != "ResultReason":
        raise AssertionError("PushRequestCreated must be a ResultReason id")
    if push_created["owner"] != "MovePush":
        raise AssertionError("PushRequestCreated must be owned by MovePush")
    if push_created["numericId"] != 9:
        raise AssertionError("PushRequestCreated numeric id must remain 9")

    expected_generated_ids = {
        ("TraceStage", "移动推动Trace阶段", "MovePush", 100),
        ("TraceKind", "移动推动声明Trace", "MovePush", 1001),
        ("TraceKind", "推动请求创建Trace", "MovePush", 1002),
        ("PlanKind", "网格位移计划", "MovementGrid", 1),
        ("PlanConflictKey", "写入网格位置冲突键", "MovementGrid", 1),
        ("PlanConflictKey", "占用网格单元冲突键", "MovementGrid", 2),
        ("PlanConflictKey", "移动目标冲突键", "MovementGrid", 3),
        ("AuthorityFact", "网格位置事实", "MovementGrid", 1),
        ("FinalEffect", "写入网格位置效果", "MovementGrid", 1),
        ("FinalEffect", "占用网格单元效果", "MovementGrid", 2),
        ("FinalEffect", "移动目标效果", "MovementGrid", 3),
    }
    actual_generated_ids = {(row["kind"], row["id"], row["owner"], row["numericId"]) for row in BASE_REGISTRY}
    missing_generated_ids = expected_generated_ids - actual_generated_ids
    if missing_generated_ids:
        raise AssertionError(f"missing generated id registry rows: {sorted(missing_generated_ids)}")

    id_catalog = run_case_and_read_id_catalog()
    for kind, id_value, owner, numeric_id in expected_generated_ids:
        pattern = (
            rf'Id = new FixedString64Bytes\("{re.escape(id_value)}"\).*?'
            rf'Kind = new FixedString64Bytes\("{re.escape(kind)}"\).*?'
            rf'Owner = new FixedString64Bytes\("{re.escape(owner)}"\).*?'
            rf'NumericId = {numeric_id}UL'
        )
        if not re.search(pattern, id_catalog, re.S):
            raise AssertionError(f"generated id catalog mismatch: {kind}:{id_value}:{owner}:{numeric_id}")

    duplicate_id = [*BASE_REGISTRY, {**BASE_REGISTRY[0], "numericId": 2000}]
    expect_failure("duplicate id", "duplicate IdRegistry id", registry=duplicate_id)

    duplicate_number = [*BASE_REGISTRY, {**BASE_REGISTRY[0], "id": "另一个移动请求"}]
    expect_failure("duplicate numeric id", "duplicate IdRegistry kind+numericId", registry=duplicate_number)

    missing_ref = [row for row in BASE_REGISTRY if row["id"] != "后果失败"]
    expect_failure("missing declaration ref", "references missing id", registry=missing_ref)

    wrong_kind_registry = registry_with_kind("移动推动模块", "RequestType")
    expect_failure("wrong declaration kind", "expected Module", registry=wrong_kind_registry)

    duplicate_behavior = [*BASE_DEFINITIONS, {**BASE_DEFINITIONS[0]}]
    expect_failure("duplicate behavior", "duplicate behaviorId", definitions=duplicate_behavior)

    duplicate_step = [*BASE_STEPS, {**BASE_STEPS[0]}]
    expect_failure("duplicate step", "duplicate stepIndex", steps=duplicate_step)

    gap_steps = [{**row, "stepIndex": (2 if row["stepIndex"] == 1 else row["stepIndex"])} for row in BASE_STEPS if row["stepIndex"] != 2]
    expect_failure("step gap", "stepIndex must start at 0 and be continuous", steps=gap_steps)

    missing_request = [{**BASE_STEPS[0], "requestId": ""}, *BASE_STEPS[1:]]
    expect_failure("missing request", "WaitRequest must have requestId", steps=missing_request)

    wrong_request_kind = registry_with_kind("移动请求", "ResultReason")
    expect_failure("wrong request kind", "expected RequestType", registry=wrong_request_kind)

    missing_reason_registry = [row for row in BASE_REGISTRY if row["id"] != "后果阻塞"]
    expect_failure("missing reason", "references missing id", registry=missing_reason_registry)

    wrong_reason_kind = registry_with_kind("后果阻塞", "RequestType")
    expect_failure("wrong reason kind", "expected ResultReason", registry=wrong_reason_kind)

    bad_jump = [*BASE_STEPS, {**BASE_STEPS[4], "stepIndex": 5, "op": "Jump", "targetStepIndex": 99}]
    expect_failure("jump target", "Jump targetStepIndex does not exist", steps=bad_jump)

    transition_from_non_branch = [{**BASE_TRANSITIONS[0], "fromStepIndex": 0}, *BASE_TRANSITIONS[1:]]
    expect_failure("transition from", "transition from step must be BranchOnLastResult", transitions=transition_from_non_branch)

    transition_next_bad = [{**BASE_TRANSITIONS[0], "nextStepIndex": 99}, *BASE_TRANSITIONS[1:]]
    expect_failure("transition next", "transition nextStepIndex does not exist", transitions=transition_next_bad)

    duplicate_exact = [*BASE_TRANSITIONS, {**BASE_TRANSITIONS[1]}]
    expect_failure("duplicate exact", "duplicate Exact transition", transitions=duplicate_exact)

    duplicate_any = [*BASE_TRANSITIONS, {**BASE_TRANSITIONS[0]}]
    expect_failure("duplicate any", "duplicate Any transition", transitions=duplicate_any)

    exact_missing_reason = [BASE_TRANSITIONS[0], {**BASE_TRANSITIONS[1], "reasonId": ""}, BASE_TRANSITIONS[2]]
    expect_failure("exact missing reason", "Exact transition must have reasonId", transitions=exact_missing_reason)

    duplicate_command = [*BASE_COMMAND_BINDINGS, {**BASE_COMMAND_BINDINGS[0]}]
    expect_failure("duplicate command", "duplicate command binding", command_bindings=duplicate_command)

    wrong_command_kind = registry_with_kind("调试移动", "BehaviorDefinition")
    expect_failure("wrong command kind", "expected Command", registry=wrong_command_kind)

    wrong_target_binding_kind = registry_with_kind("Owner目标", "Command")
    expect_failure("wrong target binding kind", "expected CommandTargetBinding", registry=wrong_target_binding_kind)

    runtime_value_field = [{**BASE_COMMAND_BINDINGS[0], "directionValue": "Right"}]
    expect_failure("runtime field", "runtime-only field is not allowed in command binding", command_bindings=runtime_value_field)

    first = run_case()
    second = run_case()
    if first.stdout != second.stdout or first.stderr != second.stderr or first.returncode != second.returncode:
        raise AssertionError("generator output is not stable")


if __name__ == "__main__":
    main()
