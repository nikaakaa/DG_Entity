# Change: Refactor Behavior Pipeline Abstraction Boundaries

## Why

当前 Move 已经从真实入口进入配置驱动主链路，但行为主管线里仍残留一些具体业务语义：Trace enum 认识 MovePush，Plan / Commit 公共层直接以 GridDisplacement / GridPosition 为中心，部分公共 writer 和 static id 容器仍像 Movement 专用工具。这样继续新增 Damage、Tag、Relation、Rotate、Rope 等行为时，容易重新把业务实例塞回 Pipeline。

同时 Trace 当前是 request-owned debug 记录，不是权威玩法逻辑；但它无条件写 buffer，对性能紧缺的正式游戏不友好，也会让正式构建背负不必要的诊断开销。

## What Changes

- 收紧 Behavior Pipeline 每个阶段的抽象边界：Pipeline 只拥有稳定阶段、通用 envelope、通用 arbitration / lifecycle 协议；具体 request input、typed reducer、typed final effect、commit adapter、module trace id 由模块或 generated static config 拥有。
- 将现有 movement/grid final effect 与 commit 写入整理为模块/adapter 形态，保留同一 Plan Arbitration / Commit / ResultLifecycle 主链路，不新增并行提交路径。
- 将 final plan 和 conflict key 的中心字段改向 id 化表达，避免新增业务效果时扩展中心业务 enum。
- 给 Behavior Trace 增加可配置开关和 no-op 写入路径；关闭 Trace 时不创建 `BehaviorTraceRecord` buffer，不影响 request terminal、BehaviorResult、plan arbitration、commit 或表现 cue。
- 将 MovePush / Movement / GridPosition 相关 Trace 语义从 Pipeline common 的具体业务 enum 中迁出到模块-owned id / label 或等价 generated id。

## Impact

- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-consequence-plan`
  - `behavior-commit`
  - `behavior-structured-trace`
  - `behavior-static-config`
  - `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/**`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/**`
  - `docs/Path/Service/Behavior/**`

