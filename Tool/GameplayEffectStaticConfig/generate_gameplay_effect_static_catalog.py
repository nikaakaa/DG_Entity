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
    / "Gameplay"
    / "Effect"
    / "StaticConfig"
    / "Generated"
    / "GameplayEffectGeneratedStaticCatalog.cs"
)


KIND_BY_FIELD = {
    "effectId": "GameplayEffect",
    "tagId": "GameplayTag",
    "channelId": "GameplayModifierChannel",
    "stackPolicyId": "GameplayEffectStackPolicy",
    "refreshPolicyId": "GameplayEffectRefreshPolicy",
    "bindingId": "GameplayEffectTriggerBinding",
    "triggerEventId": "GameplayEffectTriggerEvent",
    "behaviorId": "BehaviorDefinition",
    "ownerBindingId": "GameplayEffectEntityBinding",
    "anchorBindingId": "GameplayEffectEntityBinding",
    "targetBindingId": "GameplayEffectEntityBinding",
    "policyId": "GameplayEffectTriggerPolicy",
}

MODIFIER_OPS = {
    "Add": "GameplayModifierOp.Add",
    "Override": "GameplayModifierOp.Override",
}

RUNTIME_ONLY_TOKENS = [
    "direction",
    "targetEntity",
    "target entity",
    "blocker",
    "winner",
    "currentCell",
    "resolver",
    "planOutput",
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


def optional_string(row: dict, key: str) -> str:
    value = row.get(key)
    if value is None:
        return ""
    if isinstance(value, str):
        return value.strip()
    raise SystemExit(f"field {key} must be string")


def require_bool(row: dict, key: str, index: int) -> bool:
    value = row.get(key)
    if not isinstance(value, bool):
        raise SystemExit(f"row {index} field {key} must be bool")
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


def require_uint(row: dict, key: str, index: int) -> int:
    value = require_int(row, key, index)
    if value > 0xFFFFFFFF:
        raise SystemExit(f"row {index} field {key} must be <= uint.MaxValue")
    return value


def check_runtime_fields(row: dict, row_name: str) -> None:
    for key in row:
        for token in RUNTIME_ONLY_TOKENS:
            if token.lower() in key.lower():
                raise SystemExit(f"runtime-only field is not allowed in {row_name}: {key}")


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


def load_definitions(path: Path, registry: dict[str, IdRow]) -> dict[int, dict]:
    rows = load_json(path)
    definitions: dict[int, dict] = {}

    for index, row in enumerate(rows, start=1):
        check_runtime_fields(row, "gameplay effect definition")
        if not require_bool(row, "enabled", index):
            continue

        effect_id = resolve_id(registry, row, "effectId", index)
        if effect_id in definitions:
            raise SystemExit(f"duplicate gameplay effect definition: {effect_id}")

        duration_ticks = require_uint(row, "durationTicks", index)
        priority = require_signed_int(row, "priority", index)
        resolve_id(registry, row, "stackPolicyId", index)
        resolve_id(registry, row, "refreshPolicyId", index)
        definitions[effect_id] = {
            "effectId": effect_id,
            "durationTicks": duration_ticks,
            "priority": priority,
            "tags": [],
            "modifiers": [],
            "triggers": [],
        }

    return definitions


def load_granted_tags(path: Path, registry: dict[str, IdRow], definitions: dict[int, dict]) -> None:
    rows = load_json(path)
    seen: set[tuple[int, int]] = set()

    for index, row in enumerate(rows, start=1):
        check_runtime_fields(row, "gameplay effect granted tag")
        if not require_bool(row, "enabled", index):
            continue

        effect_id = resolve_id(registry, row, "effectId", index)
        tag_id = resolve_id(registry, row, "tagId", index)
        if effect_id not in definitions:
            raise SystemExit(f"row {index} field effectId references disabled or missing effect: {effect_id}")

        key = (effect_id, tag_id)
        if key in seen:
            raise SystemExit(f"duplicate gameplay effect granted tag: effect={effect_id} tag={tag_id}")
        seen.add(key)
        definitions[effect_id]["tags"].append(tag_id)

    for definition in definitions.values():
        definition["tags"].sort()


def load_modifiers(path: Path, registry: dict[str, IdRow], definitions: dict[int, dict]) -> None:
    rows = load_json(path)
    seen: set[tuple[int, int, str, int, int]] = set()

    for index, row in enumerate(rows, start=1):
        check_runtime_fields(row, "gameplay effect modifier")
        if not require_bool(row, "enabled", index):
            continue

        effect_id = resolve_id(registry, row, "effectId", index)
        channel_id = resolve_id(registry, row, "channelId", index)
        op = require_string(row, "op", index)
        if op not in MODIFIER_OPS:
            raise SystemExit(f"row {index} field op has unsupported value: {op}")
        value = require_signed_int(row, "value", index)
        priority = require_signed_int(row, "priority", index)

        if effect_id not in definitions:
            raise SystemExit(f"row {index} field effectId references disabled or missing effect: {effect_id}")

        key = (effect_id, channel_id, op, value, priority)
        if key in seen:
            raise SystemExit(
                f"duplicate gameplay effect modifier: effect={effect_id} channel={channel_id} op={op} value={value} priority={priority}"
            )
        seen.add(key)
        definitions[effect_id]["modifiers"].append(
            {
                "channelId": channel_id,
                "op": op,
                "value": value,
                "priority": priority,
            }
        )

    for definition in definitions.values():
        definition["modifiers"].sort(key=lambda item: (item["channelId"], item["op"], item["priority"], item["value"]))


def load_triggers(path: Path, registry: dict[str, IdRow], definitions: dict[int, dict]) -> None:
    rows = load_json(path)
    seen: set[int] = set()

    for index, row in enumerate(rows, start=1):
        check_runtime_fields(row, "gameplay effect trigger binding")
        if not require_bool(row, "enabled", index):
            continue

        binding_id = resolve_id(registry, row, "bindingId", index)
        if binding_id in seen:
            raise SystemExit(f"duplicate gameplay effect trigger binding: {binding_id}")
        seen.add(binding_id)

        effect_id = resolve_id(registry, row, "effectId", index)
        if effect_id not in definitions:
            raise SystemExit(f"row {index} field effectId references disabled or missing effect: {effect_id}")

        trigger = {
            "bindingId": binding_id,
            "effectId": effect_id,
            "triggerEventId": resolve_id(registry, row, "triggerEventId", index),
            "behaviorId": resolve_id(registry, row, "behaviorId", index),
            "ownerBindingId": resolve_id(registry, row, "ownerBindingId", index),
            "anchorBindingId": resolve_id(registry, row, "anchorBindingId", index),
            "targetBindingId": resolve_id(registry, row, "targetBindingId", index),
            "policyId": resolve_id(registry, row, "policyId", index),
            "delayTicks": require_uint(row, "delayTicks", index),
            "periodTicks": require_uint(row, "periodTicks", index),
            "maxStartsPerTick": require_int(row, "maxStartsPerTick", index),
        }
        definitions[effect_id]["triggers"].append(trigger)

    for definition in definitions.values():
        definition["triggers"].sort(key=lambda item: item["bindingId"])


def write_catalog(path: Path, definitions: dict[int, dict]) -> None:
    sorted_definitions = [definitions[key] for key in sorted(definitions)]
    tags: list[int] = []
    modifiers: list[dict] = []
    triggers: list[dict] = []
    entries: list[dict] = []

    for definition in sorted_definitions:
        entry = {
            "effectId": definition["effectId"],
            "durationTicks": definition["durationTicks"],
            "priority": definition["priority"],
            "tagStart": len(tags),
            "tagCount": len(definition["tags"]),
            "modifierStart": len(modifiers),
            "modifierCount": len(definition["modifiers"]),
            "triggerStart": len(triggers),
            "triggerCount": len(definition["triggers"]),
        }
        entries.append(entry)
        tags.extend(definition["tags"])
        modifiers.extend(definition["modifiers"])
        triggers.extend(definition["triggers"])

    entry_cases = "\n\n".join(
        f"""            case {index}:
                return new GameplayEffectGeneratedSpecEntry
                {{
                    SpecId = new GameplayEffectSpecId {{ Value = {entry["effectId"]}UL }},
                    DurationTicks = {entry["durationTicks"]}U,
                    Priority = {entry["priority"]},
                    TagStart = {entry["tagStart"]},
                    TagCount = {entry["tagCount"]},
                    ModifierStart = {entry["modifierStart"]},
                    ModifierCount = {entry["modifierCount"]},
                    TriggerStart = {entry["triggerStart"]},
                    TriggerCount = {entry["triggerCount"]}
                }};"""
        for index, entry in enumerate(entries)
    )

    tag_cases = "\n\n".join(
        f"""            case {index}:
                return new GameplayTagId {{ Value = {tag_id}UL }};"""
        for index, tag_id in enumerate(tags)
    )

    modifier_cases = "\n\n".join(
        f"""            case {index}:
                return new GameplayEffectGeneratedModifierEntry
                {{
                    Channel = new GameplayModifierChannelId {{ Value = {modifier["channelId"]}UL }},
                    Op = {MODIFIER_OPS[modifier["op"]]},
                    Value = {modifier["value"]},
                    Priority = {modifier["priority"]}
                }};"""
        for index, modifier in enumerate(modifiers)
    )

    trigger_cases = "\n\n".join(
        f"""            case {index}:
                return new GameplayEffectTriggerBinding
                {{
                    BindingId = new GameplayEffectTriggerBindingId {{ Value = {trigger["bindingId"]}UL }},
                    EffectId = new GameplayEffectSpecId {{ Value = {trigger["effectId"]}UL }},
                    TriggerEventId = new GameplayEffectTriggerEventId {{ Value = {trigger["triggerEventId"]}UL }},
                    DefinitionId = new BehaviorDefinitionId {{ Value = {trigger["behaviorId"]}UL }},
                    OwnerBindingId = new GameplayEffectEntityBindingId {{ Value = {trigger["ownerBindingId"]}UL }},
                    AnchorBindingId = new GameplayEffectEntityBindingId {{ Value = {trigger["anchorBindingId"]}UL }},
                    TargetBindingId = new GameplayEffectEntityBindingId {{ Value = {trigger["targetBindingId"]}UL }},
                    PolicyId = new GameplayEffectTriggerPolicyId {{ Value = {trigger["policyId"]}UL }},
                    DelayTicks = {trigger["delayTicks"]}U,
                    PeriodTicks = {trigger["periodTicks"]}U,
                    MaxStartsPerTick = {trigger["maxStartsPerTick"]}
                }};"""
        for index, trigger in enumerate(triggers)
    )

    text = f"""// <auto-generated />

public struct GameplayEffectGeneratedSpecEntry
{{
    public GameplayEffectSpecId SpecId;
    public uint DurationTicks;
    public int Priority;
    public int TagStart;
    public int TagCount;
    public int ModifierStart;
    public int ModifierCount;
    public int TriggerStart;
    public int TriggerCount;
}}

public struct GameplayEffectGeneratedModifierEntry
{{
    public GameplayModifierChannelId Channel;
    public GameplayModifierOp Op;
    public int Value;
    public int Priority;
}}

public static class GameplayEffectGeneratedStaticCatalog
{{
    public const int SpecCount = {len(entries)};

    public static GameplayEffectGeneratedSpecEntry GetSpec(int index)
    {{
        switch (index)
        {{
{entry_cases}
            default:
                return default;
        }}
    }}

    public static GameplayTagId GetGrantedTag(int index)
    {{
        switch (index)
        {{
{tag_cases}
            default:
                return default;
        }}
    }}

    public static GameplayEffectGeneratedModifierEntry GetModifier(int index)
    {{
        switch (index)
        {{
{modifier_cases}
            default:
                return default;
        }}
    }}

    public static GameplayEffectTriggerBinding GetTriggerBinding(int index)
    {{
        switch (index)
        {{
{trigger_cases}
            default:
                return default;
        }}
    }}
}}
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--data-dir", type=Path, default=DATA_DIR)
    parser.add_argument("--output", type=Path, default=OUTPUT_PATH)
    args = parser.parse_args()

    registry = load_registry(args.data_dir / "behavior_id_registry.json")
    definitions = load_definitions(args.data_dir / "gameplay_effect_definitions.json", registry)
    load_granted_tags(args.data_dir / "gameplay_effect_granted_tags.json", registry, definitions)
    load_modifiers(args.data_dir / "gameplay_effect_modifiers.json", registry, definitions)
    load_triggers(args.data_dir / "gameplay_effect_trigger_bindings.json", registry, definitions)
    write_catalog(args.output, definitions)


if __name__ == "__main__":
    main()
