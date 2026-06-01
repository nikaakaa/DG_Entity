from __future__ import annotations

import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path


SCRIPT = Path(__file__).resolve().parent / "generate_gameplay_effect_static_catalog.py"

BASE_REGISTRY = [
    {"id": "可被绳子拉动", "kind": "GameplayEffect", "numericId": 430001, "owner": "RopeConstraint", "displayName": "可被绳子拉动", "desc": ""},
    {"id": "Ropeable", "kind": "GameplayTag", "numericId": 431003, "owner": "RopeConstraint", "displayName": "Ropeable", "desc": ""},
    {"id": "BodySource.Rigid效果", "kind": "GameplayEffect", "numericId": 421001, "owner": "RigidBodyRelation", "displayName": "BodySource.Rigid效果", "desc": ""},
    {"id": "BodySource.Rigid", "kind": "GameplayTag", "numericId": 411001, "owner": "RigidBodyRelation", "displayName": "BodySource.Rigid", "desc": ""},
    {"id": "GE示例权重", "kind": "GameplayModifierChannel", "numericId": 430101, "owner": "GameplayEffect", "displayName": "GE示例权重", "desc": ""},
    {"id": "无GE堆叠策略", "kind": "GameplayEffectStackPolicy", "numericId": 0, "owner": "GameplayEffect", "displayName": "无GE堆叠策略", "desc": ""},
    {"id": "无GE刷新策略", "kind": "GameplayEffectRefreshPolicy", "numericId": 0, "owner": "GameplayEffect", "displayName": "无GE刷新策略", "desc": ""},
    {"id": "GE每目标每行为每tick去重", "kind": "GameplayEffectTriggerPolicy", "numericId": 1, "owner": "GameplayEffect", "displayName": "GE每目标每行为每tick去重", "desc": ""},
    {"id": "GE目标作为Owner", "kind": "GameplayEffectEntityBinding", "numericId": 1, "owner": "GameplayEffect", "displayName": "GE目标作为Owner", "desc": ""},
    {"id": "GE目标作为Anchor", "kind": "GameplayEffectEntityBinding", "numericId": 3, "owner": "GameplayEffect", "displayName": "GE目标作为Anchor", "desc": ""},
    {"id": "GE目标作为Target", "kind": "GameplayEffectEntityBinding", "numericId": 5, "owner": "GameplayEffect", "displayName": "GE目标作为Target", "desc": ""},
    {"id": "GE触发OnApplied", "kind": "GameplayEffectTriggerEvent", "numericId": 1, "owner": "GameplayEffect", "displayName": "GE触发OnApplied", "desc": ""},
    {"id": "GE示例OnApplied启动尝试移动", "kind": "GameplayEffectTriggerBinding", "numericId": 430201, "owner": "GameplayEffect", "displayName": "GE示例OnApplied启动尝试移动", "desc": ""},
    {"id": "尝试移动", "kind": "BehaviorDefinition", "numericId": 3001, "owner": "MovePush", "displayName": "尝试移动", "desc": ""},
]

BASE_DEFINITIONS = [
    {
        "effectId": "可被绳子拉动",
        "durationTicks": 0,
        "priority": 0,
        "stackPolicyId": "无GE堆叠策略",
        "refreshPolicyId": "无GE刷新策略",
        "enabled": True,
        "desc": "",
    },
    {
        "effectId": "BodySource.Rigid效果",
        "durationTicks": 0,
        "priority": 0,
        "stackPolicyId": "无GE堆叠策略",
        "refreshPolicyId": "无GE刷新策略",
        "enabled": True,
        "desc": "",
    },
]

BASE_TAGS = [
    {
        "effectId": "可被绳子拉动",
        "tagId": "Ropeable",
        "enabled": True,
        "desc": "",
    },
    {
        "effectId": "BodySource.Rigid效果",
        "tagId": "BodySource.Rigid",
        "enabled": True,
        "desc": "",
    },
]

BASE_MODIFIERS = [
    {
        "effectId": "可被绳子拉动",
        "channelId": "GE示例权重",
        "op": "Add",
        "value": 0,
        "priority": 0,
        "enabled": False,
        "desc": "",
    }
]

BASE_TRIGGERS = [
    {
        "bindingId": "GE示例OnApplied启动尝试移动",
        "effectId": "可被绳子拉动",
        "triggerEventId": "GE触发OnApplied",
        "behaviorId": "尝试移动",
        "ownerBindingId": "GE目标作为Owner",
        "anchorBindingId": "GE目标作为Anchor",
        "targetBindingId": "GE目标作为Target",
        "policyId": "GE每目标每行为每tick去重",
        "delayTicks": 0,
        "periodTicks": 0,
        "maxStartsPerTick": 1,
        "enabled": True,
        "desc": "",
    }
]


def write_json(path: Path, rows: list[dict]) -> None:
    path.write_text(json.dumps(rows, ensure_ascii=False), encoding="utf-8")


def write_data(
    directory: Path,
    registry: list[dict],
    definitions: list[dict],
    tags: list[dict],
    modifiers: list[dict],
    triggers: list[dict],
) -> None:
    directory.mkdir(parents=True, exist_ok=True)
    write_json(directory / "behavior_id_registry.json", registry)
    write_json(directory / "gameplay_effect_definitions.json", definitions)
    write_json(directory / "gameplay_effect_granted_tags.json", tags)
    write_json(directory / "gameplay_effect_modifiers.json", modifiers)
    write_json(directory / "gameplay_effect_trigger_bindings.json", triggers)


def run_case(
    registry: list[dict] = BASE_REGISTRY,
    definitions: list[dict] = BASE_DEFINITIONS,
    tags: list[dict] = BASE_TAGS,
    modifiers: list[dict] = BASE_MODIFIERS,
    triggers: list[dict] = BASE_TRIGGERS,
) -> subprocess.CompletedProcess[str]:
    with tempfile.TemporaryDirectory() as temp_root:
        root = Path(temp_root)
        data_dir = root / "data"
        output = root / "catalog.cs"
        write_data(data_dir, registry, definitions, tags, modifiers, triggers)
        return subprocess.run(
            [
                sys.executable,
                str(SCRIPT),
                "--data-dir",
                str(data_dir),
                "--output",
                str(output),
            ],
            text=True,
            encoding="utf-8",
            errors="replace",
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            check=False,
        )


def run_case_and_read_output() -> str:
    with tempfile.TemporaryDirectory() as temp_root:
        root = Path(temp_root)
        data_dir = root / "data"
        output = root / "catalog.cs"
        write_data(data_dir, BASE_REGISTRY, BASE_DEFINITIONS, BASE_TAGS, BASE_MODIFIERS, BASE_TRIGGERS)
        result = subprocess.run(
            [
                sys.executable,
                str(SCRIPT),
                "--data-dir",
                str(data_dir),
                "--output",
                str(output),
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

        return output.read_text(encoding="utf-8")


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

    output = run_case_and_read_output()
    expected_patterns = [
        r"SpecId = new GameplayEffectSpecId \{ Value = 430001UL \}",
        r"SpecId = new GameplayEffectSpecId \{ Value = 421001UL \}",
        r"DurationTicks = 0U",
        r"return new GameplayTagId \{ Value = 431003UL \}",
        r"return new GameplayTagId \{ Value = 411001UL \}",
        r"BindingId = new GameplayEffectTriggerBindingId \{ Value = 430201UL \}",
        r"DefinitionId = new BehaviorDefinitionId \{ Value = 3001UL \}",
    ]
    for pattern in expected_patterns:
        if not re.search(pattern, output):
            raise AssertionError(f"generated catalog missing pattern: {pattern}")

    wrong_effect_kind = registry_with_kind("可被绳子拉动", "GameplayTag")
    expect_failure("wrong effect kind", "expected GameplayEffect", registry=wrong_effect_kind)

    wrong_tag_kind = registry_with_kind("Ropeable", "GameplayEffect")
    expect_failure("wrong tag kind", "expected GameplayTag", registry=wrong_tag_kind)

    wrong_behavior_kind = registry_with_kind("尝试移动", "GameplayEffect")
    expect_failure("wrong behavior kind", "expected BehaviorDefinition", registry=wrong_behavior_kind)

    duplicate_definition = [*BASE_DEFINITIONS, {**BASE_DEFINITIONS[0]}]
    expect_failure("duplicate definition", "duplicate gameplay effect definition", definitions=duplicate_definition)

    duplicate_trigger = [*BASE_TRIGGERS, {**BASE_TRIGGERS[0]}]
    expect_failure("duplicate trigger", "duplicate gameplay effect trigger binding", triggers=duplicate_trigger)

    bad_modifier_op = [{**BASE_MODIFIERS[0], "enabled": True, "op": "Scale"}]
    expect_failure("bad modifier op", "unsupported value", modifiers=bad_modifier_op)

    runtime_field = [{**BASE_TRIGGERS[0], "directionValue": "Right"}]
    expect_failure("runtime field", "runtime-only field is not allowed", triggers=runtime_field)

    first = run_case()
    second = run_case()
    if first.stdout != second.stdout or first.stderr != second.stderr or first.returncode != second.returncode:
        raise AssertionError("generator output is not stable")


if __name__ == "__main__":
    main()
