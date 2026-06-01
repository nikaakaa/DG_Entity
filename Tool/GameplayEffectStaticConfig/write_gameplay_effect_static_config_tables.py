from __future__ import annotations

from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill
from openpyxl.utils import get_column_letter


REPO_ROOT = Path(__file__).resolve().parents[2]
DATA_DIR = REPO_ROOT / "Config" / "Luban" / "Datas"


DEFINITION_HEADERS = [
    "effectId",
    "durationTicks",
    "priority",
    "stackPolicyId",
    "refreshPolicyId",
    "enabled",
    "desc",
]
DEFINITION_TYPES = ["string", "long", "int", "string", "string", "bool", "string"]
DEFINITION_DESC = ["GE id", "持续 tick，0 为无限", "优先级", "堆叠策略", "刷新策略", "是否启用", "说明"]
DEFINITION_ROWS = [
    ["可被绳子拉动", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 Ropeable tag"],
    ["BodySource.Rigid效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 BodySource.Rigid tag"],
    ["Port.Right效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 Port.Right tag"],
    ["Port.Down效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 Port.Down tag"],
    ["Port.Left效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 Port.Left tag"],
    ["Port.Up效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 Port.Up tag"],
    ["BodySource.Health效果", 0, 0, "无GE堆叠策略", "无GE刷新策略", True, "给目标授予 BodySource.Health tag"],
]


GRANTED_TAG_HEADERS = ["effectId", "tagId", "enabled", "desc"]
GRANTED_TAG_TYPES = ["string", "string", "bool", "string"]
GRANTED_TAG_DESC = ["GE id", "授予的 gameplay tag id", "是否启用", "说明"]
GRANTED_TAG_ROWS = [
    ["可被绳子拉动", "Ropeable", True, "RopeConstraint 只读 tag view"],
    ["BodySource.Rigid效果", "BodySource.Rigid", True, "RigidBody adapter 只读 source marker"],
    ["Port.Right效果", "Port.Right", True, "RigidBody adapter 只读右端口 marker"],
    ["Port.Down效果", "Port.Down", True, "RigidBody adapter 只读下端口 marker"],
    ["Port.Left效果", "Port.Left", True, "RigidBody adapter 只读左端口 marker"],
    ["Port.Up效果", "Port.Up", True, "RigidBody adapter 只读上端口 marker"],
    ["BodySource.Health效果", "BodySource.Health", True, "HealthBody adapter 只读 source marker"],
]


MODIFIER_HEADERS = ["effectId", "channelId", "op", "value", "priority", "enabled", "desc"]
MODIFIER_TYPES = ["string", "string", "string", "int", "int", "bool", "string"]
MODIFIER_DESC = ["GE id", "modifier channel id", "Add / Override", "值", "优先级", "是否启用", "说明"]
MODIFIER_ROWS = [
    ["可被绳子拉动", "GE示例权重", "Add", 0, 0, False, "示例占位，默认禁用"],
]


TRIGGER_HEADERS = [
    "bindingId",
    "effectId",
    "triggerEventId",
    "behaviorId",
    "ownerBindingId",
    "anchorBindingId",
    "targetBindingId",
    "policyId",
    "delayTicks",
    "periodTicks",
    "maxStartsPerTick",
    "enabled",
    "desc",
]
TRIGGER_TYPES = [
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "long",
    "long",
    "int",
    "bool",
    "string",
]
TRIGGER_DESC = [
    "binding id",
    "GE id",
    "trigger event id",
    "启动的 BehaviorDefinition id",
    "Owner 绑定策略",
    "Anchor 绑定策略",
    "Target 绑定策略",
    "trigger policy",
    "延迟 tick",
    "周期 tick，0 表示每 tick",
    "同 binding 每 tick 最大启动数，0 表示不限制",
    "是否启用",
    "说明",
]
TRIGGER_ROWS = [
    [
        "GE示例OnApplied启动尝试移动",
        "可被绳子拉动",
        "GE触发OnApplied",
        "尝试移动",
        "GE目标作为Owner",
        "GE目标作为Anchor",
        "GE目标作为Target",
        "GE每目标每行为每tick去重",
        0,
        0,
        1,
        True,
        "测试用：GE 应用时经 Trigger Adapter 启动行为",
    ],
    [
        "GE示例OnActiveTick启动尝试移动",
        "可被绳子拉动",
        "GE触发OnActiveTick",
        "尝试移动",
        "GE目标作为Owner",
        "GE目标作为Anchor",
        "GE目标作为Target",
        "GE每目标每行为每tick去重",
        0,
        2,
        1,
        False,
        "测试用：周期触发示例，默认禁用避免影响 Ropeable",
    ],
]


def sheet_matches(path: Path, sheet_name: str, headers: list[str], types: list[str], desc: list[str], rows: list[list[object]]) -> bool:
    if not path.exists():
        return False

    workbook = load_workbook(path, data_only=True)
    if sheet_name not in workbook.sheetnames:
        workbook.close()
        return False

    sheet = workbook[sheet_name]
    expected = [
        ["##var", *headers],
        ["##type", *types],
        ["##group", *(["c"] * len(headers))],
        ["##desc", *desc],
        *[["", *row] for row in rows],
    ]

    if sheet.max_row != len(expected) or sheet.max_column != len(expected[0]):
        workbook.close()
        return False

    for row_index, expected_row in enumerate(expected, start=1):
        for col_index, expected_value in enumerate(expected_row, start=1):
            current_value = sheet.cell(row=row_index, column=col_index).value
            if current_value is None and expected_value == "":
                current_value = ""

            if current_value != expected_value:
                workbook.close()
                return False

    workbook.close()
    return True


def write_sheet(path: Path, sheet_name: str, headers: list[str], types: list[str], desc: list[str], rows: list[list[object]]) -> None:
    if sheet_matches(path, sheet_name, headers, types, desc, rows):
        return

    workbook = Workbook()
    sheet = workbook.active
    sheet.title = sheet_name
    sheet.append(["##var", *headers])
    sheet.append(["##type", *types])
    sheet.append(["##group", *(["c"] * len(headers))])
    sheet.append(["##desc", *desc])

    for row in rows:
        sheet.append(["", *row])

    header_fill = PatternFill("solid", fgColor="375623")
    header_font = Font(color="FFFFFF", bold=True)
    meta_fill = PatternFill("solid", fgColor="E2F0D9")

    for cell in sheet[1]:
        cell.fill = header_fill
        cell.font = header_font

    for row_index in range(2, 5):
        for cell in sheet[row_index]:
            cell.fill = meta_fill

    for col_index in range(1, len(headers) + 2):
        width = 16
        for row in sheet.iter_rows(min_col=col_index, max_col=col_index):
            value = row[0].value
            if value is not None:
                width = max(width, min(46, len(str(value)) + 4))
        sheet.column_dimensions[get_column_letter(col_index)].width = width

    sheet.freeze_panes = "B5"
    path.parent.mkdir(parents=True, exist_ok=True)
    workbook.save(path)


def main() -> None:
    write_sheet(
        DATA_DIR / "GameplayEffectDefinition.xlsx",
        "GameplayEffectDefinition",
        DEFINITION_HEADERS,
        DEFINITION_TYPES,
        DEFINITION_DESC,
        DEFINITION_ROWS,
    )
    write_sheet(
        DATA_DIR / "GameplayEffectGrantedTag.xlsx",
        "GameplayEffectGrantedTag",
        GRANTED_TAG_HEADERS,
        GRANTED_TAG_TYPES,
        GRANTED_TAG_DESC,
        GRANTED_TAG_ROWS,
    )
    write_sheet(
        DATA_DIR / "GameplayEffectModifier.xlsx",
        "GameplayEffectModifier",
        MODIFIER_HEADERS,
        MODIFIER_TYPES,
        MODIFIER_DESC,
        MODIFIER_ROWS,
    )
    write_sheet(
        DATA_DIR / "GameplayEffectTriggerBinding.xlsx",
        "GameplayEffectTriggerBinding",
        TRIGGER_HEADERS,
        TRIGGER_TYPES,
        TRIGGER_DESC,
        TRIGGER_ROWS,
    )


if __name__ == "__main__":
    main()
