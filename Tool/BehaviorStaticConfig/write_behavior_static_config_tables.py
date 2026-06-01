from __future__ import annotations

from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill
from openpyxl.utils import get_column_letter


REPO_ROOT = Path(__file__).resolve().parents[2]
DATA_DIR = REPO_ROOT / "Config" / "Luban" / "Datas"


ID_REGISTRY_HEADERS = ["id", "kind", "numericId", "owner", "displayName", "desc"]
ID_REGISTRY_TYPES = ["string", "string", "long", "string", "string", "string"]
ID_REGISTRY_DESC = ["字符串 id", "id 类型", "显式数字 id", "归属", "显示名", "说明"]
ID_REGISTRY_ROWS = [
    ["无输入", "InputSlot", 0, "Core", "无输入", "不需要运行时输入槽"],
    ["无策略", "Policy", 0, "Core", "无策略", "不需要额外 policy"],
    ["无claim资源", "ClaimResource", 0, "Core", "无claim资源", "不需要显式 claim resource"],
    ["无GE堆叠策略", "GameplayEffectStackPolicy", 0, "GameplayEffect", "无GE堆叠策略", "第一版不处理 stack 聚合"],
    ["无GE刷新策略", "GameplayEffectRefreshPolicy", 0, "GameplayEffect", "无GE刷新策略", "第一版不处理 refresh"],
    ["GE每目标每行为每tick去重", "GameplayEffectTriggerPolicy", 1, "GameplayEffect", "GE每目标每行为每tick去重", "Target + TriggerEventId + BehaviorDefinitionId + Tick"],
    ["GE目标作为Owner", "GameplayEffectEntityBinding", 1, "GameplayEffect", "GE目标作为Owner", "BehaviorStartRequest.Owner 使用 effect target"],
    ["GE施加者作为Owner", "GameplayEffectEntityBinding", 2, "GameplayEffect", "GE施加者作为Owner", "BehaviorStartRequest.Owner 使用 effect instigator"],
    ["GE目标作为Anchor", "GameplayEffectEntityBinding", 3, "GameplayEffect", "GE目标作为Anchor", "BehaviorStartRequest.Anchor 使用 effect target"],
    ["GE施加者作为Anchor", "GameplayEffectEntityBinding", 4, "GameplayEffect", "GE施加者作为Anchor", "BehaviorStartRequest.Anchor 使用 effect instigator"],
    ["GE目标作为Target", "GameplayEffectEntityBinding", 5, "GameplayEffect", "GE目标作为Target", "预留给后续 adapter 输入"],
    ["GE触发OnApplied", "GameplayEffectTriggerEvent", 1, "GameplayEffect", "GE触发OnApplied", "active effect StartTick == 当前 tick"],
    ["GE触发OnActiveTick", "GameplayEffectTriggerEvent", 2, "GameplayEffect", "GE触发OnActiveTick", "active effect 激活期间按周期触发"],
    ["网格位移输入", "InputSlot", 1, "MovePush", "网格位移输入", "request 必须提供网格位移方向输入"],
    ["目标刚体范围解析", "ResolverContract", 1, "MovePush", "目标刚体范围解析", "按 request target 解析刚体作用范围"],
    ["后果失败", "ResultReason", 6, "Core", "后果失败", "ConsequenceFailed"],
    ["后果阻塞", "ResultReason", 7, "Core", "后果阻塞", "ConsequenceBlocked"],
    ["计划拒绝", "ResultReason", 8, "Core", "计划拒绝", "PlanRejected"],
    ["推动请求已创建", "ResultReason", 9, "MovePush", "推动请求已创建", "PushRequestCreated"],
    ["移动推动模块", "Module", 100, "MovePush", "移动推动模块", "Move / Push 模块静态声明归属"],
    ["移动推动Trace阶段", "TraceStage", 100, "MovePush", "移动推动Trace阶段", "MovePush 模块诊断 Trace stage id"],
    ["移动推动声明Trace", "TraceKind", 1001, "MovePush", "移动推动声明Trace", "Move / Push declaration trace kind"],
    ["推动请求创建Trace", "TraceKind", 1002, "MovePush", "推动请求创建Trace", "PushRequestCreated trace kind"],
    ["网格位移计划", "PlanKind", 1, "MovementGrid", "网格位移计划", "Movement/Grid grid displacement final plan kind"],
    ["写入网格位置冲突键", "PlanConflictKey", 1, "MovementGrid", "写入网格位置冲突键", "写 GridPosition 的 plan conflict key"],
    ["占用网格单元冲突键", "PlanConflictKey", 2, "MovementGrid", "占用网格单元冲突键", "占用目标 cell 的 plan conflict key"],
    ["移动目标冲突键", "PlanConflictKey", 3, "MovementGrid", "移动目标冲突键", "移动目标对象的 plan conflict key"],
    ["网格位置事实", "AuthorityFact", 1, "MovementGrid", "网格位置事实", "GridPosition authority fact kind"],
    ["写入网格位置效果", "FinalEffect", 1, "MovementGrid", "写入网格位置效果", "写 GridPosition 的 final effect kind"],
    ["占用网格单元效果", "FinalEffect", 2, "MovementGrid", "占用网格单元效果", "占用目标 cell 的 final effect kind"],
    ["移动目标效果", "FinalEffect", 3, "MovementGrid", "移动目标效果", "移动目标对象的 final effect kind"],
    ["移动请求", "RequestType", 1001, "MovePush", "移动请求", "Move request type"],
    ["推动请求", "RequestType", 1002, "MovePush", "推动请求", "Push request type"],
    ["尝试移动", "BehaviorDefinition", 3001, "MovePush", "尝试移动", "MoveRequest -> branch -> finish / push / fail"],
    ["调试移动", "Command", 4001, "RuntimeWorldEditor", "调试移动", "Runtime World Editor / Debug PlayerControl 移动命令"],
    ["Owner目标", "CommandTargetBinding", 1, "Core", "Owner目标", "入口命令把 request target 绑定到 runtime owner"],
    ["可被绳子拉动", "GameplayEffect", 430001, "RopeConstraint", "可被绳子拉动", "GE granted tag 示例"],
    ["Ropeable", "GameplayTag", 431003, "RopeConstraint", "Ropeable", "绳子约束只读的 tag view"],
    ["BodySource.Rigid效果", "GameplayEffect", 421001, "RigidBodyRelation", "BodySource.Rigid效果", "授予刚体 BodySource tag"],
    ["BodySource.Rigid", "GameplayTag", 411001, "RigidBodyRelation", "BodySource.Rigid", "RigidBody adapter 只读的 source marker"],
    ["Port.Right效果", "GameplayEffect", 420001, "RigidBodyRelation", "Port.Right效果", "授予右端口 tag"],
    ["Port.Right", "GameplayTag", 410001, "RigidBodyRelation", "Port.Right", "RigidBody adapter 只读的右端口 marker"],
    ["Port.Down效果", "GameplayEffect", 420002, "RigidBodyRelation", "Port.Down效果", "授予下端口 tag"],
    ["Port.Down", "GameplayTag", 410002, "RigidBodyRelation", "Port.Down", "RigidBody adapter 只读的下端口 marker"],
    ["Port.Left效果", "GameplayEffect", 420003, "RigidBodyRelation", "Port.Left效果", "授予左端口 tag"],
    ["Port.Left", "GameplayTag", 410003, "RigidBodyRelation", "Port.Left", "RigidBody adapter 只读的左端口 marker"],
    ["Port.Up效果", "GameplayEffect", 420004, "RigidBodyRelation", "Port.Up效果", "授予上端口 tag"],
    ["Port.Up", "GameplayTag", 410004, "RigidBodyRelation", "Port.Up", "RigidBody adapter 只读的上端口 marker"],
    ["BodySource.Health效果", "GameplayEffect", 422001, "HealthBodyRelation", "BodySource.Health效果", "授予生命 BodySource tag"],
    ["BodySource.Health", "GameplayTag", 412001, "HealthBodyRelation", "BodySource.Health", "HealthBody adapter 只读的 source marker"],
    ["GE示例权重", "GameplayModifierChannel", 430101, "GameplayEffect", "GE示例权重", "GE modifier 示例 channel"],
    ["GE示例OnApplied启动尝试移动", "GameplayEffectTriggerBinding", 430201, "GameplayEffect", "GE示例OnApplied启动尝试移动", "测试用 GE OnApplied trigger binding"],
    ["GE示例OnActiveTick启动尝试移动", "GameplayEffectTriggerBinding", 430202, "GameplayEffect", "GE示例OnActiveTick启动尝试移动", "测试用 GE OnActiveTick trigger binding"],
]


DECL_HEADERS = [
    "requestId",
    "moduleId",
    "requiredInputSlotId",
    "resolverContractId",
    "policyId",
    "claimResourceId",
    "missingInputReasonId",
    "traceLabel",
    "enabled",
    "desc",
]
DECL_TYPES = [
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "string",
    "bool",
    "string",
]
DECL_DESC = [
    "request id",
    "module id",
    "必需输入槽",
    "resolver 契约",
    "policy id",
    "claim resource id",
    "缺输入 result reason",
    "trace 标签",
    "是否启用",
    "说明",
]
DECL_ROWS = [
    [
        "移动请求",
        "移动推动模块",
        "网格位移输入",
        "目标刚体范围解析",
        "无策略",
        "无claim资源",
        "后果失败",
        "Move",
        True,
        "Move request declaration 静态契约",
    ],
    [
        "推动请求",
        "移动推动模块",
        "网格位移输入",
        "目标刚体范围解析",
        "无策略",
        "无claim资源",
        "后果失败",
        "Push",
        True,
        "Push request declaration 静态契约",
    ],
]

DEFINITION_HEADERS = ["behaviorId", "runtimeMaxStepsPerTick", "enabled", "desc"]
DEFINITION_TYPES = ["string", "int", "bool", "string"]
DEFINITION_DESC = ["行为定义 id", "单 runtime 每 tick 最大 step", "是否启用", "说明"]
DEFINITION_ROWS = [
    ["尝试移动", 16, True, "先发移动请求，再按 result 分支"],
]

STEP_HEADERS = [
    "behaviorId",
    "stepIndex",
    "op",
    "requestId",
    "priority",
    "waitTicks",
    "resultContinuationDelayTicks",
    "targetStepIndex",
    "branchFallbackMode",
    "desc",
]
STEP_TYPES = ["string", "int", "string", "string", "int", "long", "long", "int", "string", "string"]
STEP_DESC = [
    "行为定义 id",
    "step 编号",
    "VM 指令",
    "WaitRequest 使用的 request id",
    "request 优先级",
    "WaitTicks 使用",
    "result 后继续等待 tick",
    "Jump 或 Branch fallback 目标 step",
    "Branch fallback",
    "说明",
]
STEP_ROWS = [
    ["尝试移动", 0, "WaitRequest", "移动请求", 1, 0, 0, -1, "Fail", "发出 Move request"],
    ["尝试移动", 1, "BranchOnLastResult", "", 0, 0, 0, 4, "JumpToTarget", "按 Move result 分支"],
    ["尝试移动", 2, "Finish", "", 0, 0, 0, -1, "Fail", "移动成功结束"],
    ["尝试移动", 3, "WaitRequest", "推动请求", 0, 0, 0, -1, "Fail", "可推动时发出 Push request"],
    ["尝试移动", 4, "Fail", "", 0, 0, 0, -1, "Fail", "失败结束"],
]

TRANSITION_HEADERS = [
    "behaviorId",
    "fromStepIndex",
    "resultClassId",
    "reasonMatchMode",
    "reasonId",
    "nextStepIndex",
    "desc",
]
TRANSITION_TYPES = ["string", "int", "string", "string", "string", "int", "string"]
TRANSITION_DESC = [
    "行为定义 id",
    "Branch step 编号",
    "result 大类",
    "reason 匹配模式",
    "Exact 使用的 reason id",
    "目标 step",
    "说明",
]
TRANSITION_ROWS = [
    ["尝试移动", 1, "Succeeded", "Any", "", 2, "Move 成功则结束"],
    ["尝试移动", 1, "Succeeded", "Exact", "推动请求已创建", 2, "Move 已派生 Push request 时结束"],
    ["尝试移动", 1, "Blocked", "Exact", "后果阻塞", 3, "被可推动对象阻挡则发 Push request"],
    ["尝试移动", 1, "Rejected", "Any", "", 4, "Move 被拒绝则失败"],
    ["尝试移动", 1, "Failed", "Any", "", 4, "Move 失败则失败"],
]

COMMAND_BINDING_HEADERS = [
    "commandId",
    "behaviorId",
    "runtimeInputSlotId",
    "requestId",
    "targetBindingId",
    "enabled",
    "desc",
]
COMMAND_BINDING_TYPES = ["string", "string", "string", "string", "string", "bool", "string"]
COMMAND_BINDING_DESC = [
    "入口命令 id",
    "启动的行为定义 id",
    "入口必须提供的运行时输入槽",
    "运行时输入转交给哪个 request",
    "request target 绑定方式",
    "是否启用",
    "说明",
]
COMMAND_BINDING_ROWS = [
    ["调试移动", "尝试移动", "网格位移输入", "移动请求", "Owner目标", True, "调试 / 玩家移动入口启动尝试移动，方向仍由运行时输入携带"],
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

    header_fill = PatternFill("solid", fgColor="1F4E78")
    header_font = Font(color="FFFFFF", bold=True)
    meta_fill = PatternFill("solid", fgColor="D9EAF7")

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
                width = max(width, min(42, len(str(value)) + 4))
        sheet.column_dimensions[get_column_letter(col_index)].width = width

    sheet.freeze_panes = "B5"
    path.parent.mkdir(parents=True, exist_ok=True)
    workbook.save(path)


def main() -> None:
    write_sheet(
        DATA_DIR / "BehaviorDefinition.xlsx",
        "BehaviorDefinition",
        DEFINITION_HEADERS,
        DEFINITION_TYPES,
        DEFINITION_DESC,
        DEFINITION_ROWS,
    )
    write_sheet(
        DATA_DIR / "BehaviorProgramStep.xlsx",
        "BehaviorProgramStep",
        STEP_HEADERS,
        STEP_TYPES,
        STEP_DESC,
        STEP_ROWS,
    )
    write_sheet(
        DATA_DIR / "BehaviorResultTransition.xlsx",
        "BehaviorResultTransition",
        TRANSITION_HEADERS,
        TRANSITION_TYPES,
        TRANSITION_DESC,
        TRANSITION_ROWS,
    )
    write_sheet(
        DATA_DIR / "BehaviorIdRegistry.xlsx",
        "IdRegistry",
        ID_REGISTRY_HEADERS,
        ID_REGISTRY_TYPES,
        ID_REGISTRY_DESC,
        ID_REGISTRY_ROWS,
    )
    write_sheet(
        DATA_DIR / "BehaviorRequestDeclaration.xlsx",
        "RequestDeclaration",
        DECL_HEADERS,
        DECL_TYPES,
        DECL_DESC,
        DECL_ROWS,
    )
    write_sheet(
        DATA_DIR / "BehaviorCommandBinding.xlsx",
        "CommandBinding",
        COMMAND_BINDING_HEADERS,
        COMMAND_BINDING_TYPES,
        COMMAND_BINDING_DESC,
        COMMAND_BINDING_ROWS,
    )


if __name__ == "__main__":
    main()
