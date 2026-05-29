## Context

配置驱动主链路已经落到真实 Move 入口：

```text
CommandBinding
-> BehaviorStartRequest
-> generated BehaviorDefinition
-> Program Runtime emits BehaviorRequest
-> generated request declaration
-> module adapter
-> resolver / reducer / plan arbitration / commit / result lifecycle
```

现在剩下的问题不是“Move 有没有走配置”，而是主管线抽象还没有完全从 Move 这个第一实例中脱身。

目前观察到的具体残留：

- `BehaviorTraceStage.MovePush` 与 `BehaviorTraceKind.PushRequestCreated` 位于 Pipeline common。
- `BehaviorTraceWriter.Append` 无条件创建 request trace buffer。
- `BehaviorConsequencePlanKind.GridDisplacement`、`BehaviorPlanConflictKeyKind.WriteGridPosition / OccupyGridCell / MoveTarget`、`BehaviorPlanStaticIds.GridPositionFact` 位于 Pipeline Plan common。
- `BehaviorConsequenceGridDisplacementPlanWriter` 位于 Pipeline Consequence common，但只服务 Movement/Grid。
- `BehaviorGridPositionCommitSystem` 位于 Pipeline Commit common，直接提交 `BehaviorGridDisplacementEffect -> GridPosition`。
- Presentation motion bridge 位于 Pipeline Presentation，但只消费 grid displacement effect。

## Goals

- 让 Behavior Pipeline 每段只认识流程协议和稳定聚合点，不认识具体行为实例。
- 保持单一主链路：request、resolver、module reducer、final plan、plan arbitration、commit、result lifecycle 不分裂。
- 将 Movement/Grid 现有 typed effect / commit / presentation bridge 作为模块 adapter 接入共享 Plan / Commit / Presentation stage。
- Trace 继续只是 debug / observability，不参与行为结果，并且能在正式游戏关闭。
- 通过 EditMode 架构测试防止以后新增模块时又把业务名塞进 Pipeline common。

## Non-Goals

- 不实现 Damage、Tag、Attribute、Relation、Destroy 或 GE 新玩法效果。
- 不引入 runtime handler registry、反射扫描、EventBus、隐藏队列或私有 commit。
- 不把 Trace 做成事件系统、网络同步数据或正式 presentation cue。
- 不重命名所有历史测试，只调整必要的 owner 与边界。
- 不改变 Move / Push 当前玩家可见行为。

## Decisions

### Decision: Pipeline 保留流程枚举，业务扩展点用 id

稳定流程可以继续使用 enum-like 表达，例如 runtime step op、branch fallback、trace 基础阶段、plan status、result reason match mode。会不断扩展的业务语义必须使用 id：request type、module、input slot、resolver contract、result reason、trace kind、plan kind、effect kind、authority fact kind、commit boundary。

### Decision: final effect 与 commit 用 typed adapter，不做运行时注册表

共享 Plan Arbitration 只需要看到统一 plan、priority、stable sort、conflict key 和 status。具体 effect buffer 仍可以是 typed ECS buffer，例如 grid displacement；对应 commit 系统作为 concrete adapter 挂到 `BehaviorCommitSystemGroup`。新增 Damage/Tag/Relation 时新增自己的 typed effect / commit adapter，而不是扩展中心 switch。

第一版迁移目标是把 GridPosition commit 从 Pipeline common 语义中迁出到 Movement/Grid module-owned adapter，同时保持系统组还是共享 Commit stage。

### Decision: Trace 开关是 hot-path guard，不是玩法分支

Trace 关闭时 `BehaviorTraceWriter` 应快速返回，不创建 `BehaviorTraceRecord` buffer，不追加记录。所有调用方仍可以调用 writer，避免散落 `if trace enabled`。关闭 Trace 后 request terminal、BehaviorResult、Plan Arbitration、Commit、Presentation cue 必须等价。

Trace 开关来源第一版可以是一个 singleton config component 或等价 bootstrap static config；默认值需明确区分测试 / 开发调试与正式配置。正式游戏可以关闭 Trace；Runtime World Editor 需要显示 Trace 时必须显式开启。

### Decision: Trace 业务名属于模块

Trace 是 debug-only，但 Pipeline common 不应因为 debug 而持有 `MovePush` / `PushRequestCreated` 这种业务名。公共 Trace record 可以保存稳定 stage id、module id、kind id、reason id、detail label。模块负责自己的 trace kind id / label，或由 generated static config 提供。

### Decision: 分阶段实现，但不制造分裂路径

本 change 可以按阶段落地：

1. 先加 Trace 开关并证明开关关闭不影响结果。
2. 再把 Trace 业务 enum 迁成 id / module-owned label。
3. 再把 grid displacement writer / commit / presentation bridge owner 移到 Movement/Grid adapter，同时保持共享系统组。
4. 最后加架构扫描测试，防止 Pipeline common 重新引用 MovePush / MoveDirection / GridDisplacement 等具体业务。

每一步都必须通过现有主链路，不允许为迁移临时创建第二套 request、plan、commit 或 result path。

## Risks / Trade-offs

- 一次性抽象所有阶段容易范围过大。缓解：任务拆成可验证小切片，每个切片保留当前行为等价。
- 彻底去掉所有 movement 名称可能影响大量测试。缓解：先迁 owner 与文件夹边界，再逐步清理命名；测试断言以行为等价和 owner 边界为主。
- Trace 关闭后 debug UI 缺少 timeline。缓解：Runtime World Editor 明确提示 / 容忍无 trace，正式行为不受影响。

## Migration Plan

1. 增加 `BehaviorTraceSettings` 或等价 config，并让 writer no-op。
2. 更新 Trace tests，覆盖 enabled / disabled 两条路径和 outcome equivalence。
3. 引入 id 化 Trace record 字段或等价扩展，迁出 MovePush-specific trace enum。
4. 将 Movement/Grid plan writer、grid displacement effect ids、grid commit adapter、motion presentation bridge 移到模块所有权位置。
5. 保持 Plan Arbitration 只读 unified plan / conflict key，不读 typed raw contribution。
6. 更新 Path 文档与 folder layout 文档。
7. 通过 Unity MCP 跑相关 EditMode 测试，并由用户做 MovePushDebug 手动端到端验证。

