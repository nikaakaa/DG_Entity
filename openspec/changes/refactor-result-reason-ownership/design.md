## Context

当前配置数据已经有 `IdRegistry(kind = ResultReason)`：

```text
后果失败 -> 6 -> Core
后果阻塞 -> 7 -> Core
计划拒绝 -> 8 -> Core
推动请求已创建 -> 9 -> MovePush
```

但 C# common 仍有：

```text
BehaviorResultReasons.PushRequestCreated
BehaviorResultReasonId.ToString() -> PushRequestCreated
```

这让 Pipeline common 仍然认识 MovePush 专属原因。这个问题不是 result 数据形态的问题，`BehaviorResultReasonId` 已经是数字 id；问题是 id 常量的所有权和调试展示还混在中心 common 中。

## Goals

- Pipeline common 只保留跨模块通用 stage reason。
- MovePush 专属 reason 由 MovePush 模块侧常量或 generated id 访问表达。
- 数字 id 保持不变，继续来自 `IdRegistry`。
- VM branch、request-result lifecycle、terminal writer 仍使用同一个 `BehaviorResultReasonId` 数据，不产生桥接或并行路径。
- `ToString()` 不为了业务模块扩展继续增加中心 switch。

## Non-Goals

- 不要求第一版把所有 Core reason 都挪到表生成常量。
- 不要求第一版生成完整 ResultReason typed C# catalog。
- 不移除 `BehaviorResultReasonId`、`BehaviorResultReasons.None` 或共享阶段 reason。
- 不把 Trace `BehaviorTraceKind.PushRequestCreated` 一并泛化；Trace kind 的模块化可以后续单独处理。

## Decisions

### Decision: 第一版先迁出 MovePush 专属 reason

`PushRequestCreated` 是当前最明显的模块专属 result reason。它应该放在 MovePush 模块侧，例如：

```text
BehaviorMovePushResultReasons.PushRequestCreated -> Value 9
```

该值必须与 `IdRegistry` / generated catalog 中 `推动请求已创建` 保持一致。测试应证明数字 id 没变，并且 VM transition 仍匹配同一个 id。

### Decision: Pipeline common 保留通用 stage reason

当前的 `ResolverFailed`、`ClaimFailed`、`ArbitrationFailed`、`CommitFailed`、`TagBlocked`、`ConsequenceFailed`、`ConsequenceBlocked`、`PlanRejected` 仍可留在 Pipeline common，因为它们描述共享阶段结果，而不是某个行为实例名。后续如果某个原因变成模块专属，再按同样规则迁出。

### Decision: 不新增 result 运行时路径

本 change 只改 id 常量归属和引用位置。`BehaviorRequestTerminal`、`BehaviorResult`、`BehaviorLastResult`、`BehaviorResultTransition` 仍使用同一个 `BehaviorResultReasonId`。

## Risks / Trade-offs

- 如果只迁 `PushRequestCreated`，仍会有一些共享阶段 reason 在 Core common 中。这个是有意的，因为它们现在仍是管线阶段语义，不是业务实例。
- 如果立刻生成所有 reason 常量，会扩大生成器和测试影响面。第一版只要求 MovePush 专属 reason 不再污染 Pipeline common。
- `ToString()` 失去业务专属名称后，调试文本可能显示数字 id。可接受；需要稳定调试名时应由 generated catalog 或 Trace detail 提供，不让 Pipeline common 增加业务 switch。

## Validation Strategy

- EditMode 测试证明 Pipeline request lifecycle component 文件不包含 `PushRequestCreated`。
- EditMode 测试证明 MovePush 模块 reason 常量值等于 generated `IdRegistry` 中的 `推动请求已创建` 数字 id。
- EditMode 测试证明 MovePush downstream push 仍以 `Succeeded / PushRequestCreated` 终结 source request。
- EditMode 测试证明 VM 对 `PushRequestCreated` 的 branch 仍匹配 generated transition id。
- 工具层测试证明 `推动请求已创建` 仍 owner=`MovePush`、kind=`ResultReason`、numericId 不变。
