# Change: Gameplay Effect 配置表源与触发适配器

## Why

当前 GE 已经能作为 `Service/Gameplay` 下的权威状态存在，但 spec 仍由 C# `GameplayEffectStaticSpecRegistry` 注册，且 GE v0 明确不触发行为。接下来如果要让 `Ropeable`、中毒、燃烧、周期效果等都走配置，就需要先把 GE 静态数据和“GE 导致行为发生”的聚合点定清楚，避免 GE core、Behavior VM 和具体模块互相抢职责。

## What Changes

- 新增 GE Excel / Luban 表源契约：`GameplayEffectDefinition`、`GameplayEffectGrantedTag`、`GameplayEffectModifier`，由 IdRegistry 显式分配数字 id，并生成 runtime 可消费的 GE spec provider 数据。
- 新增 GE Trigger Adapter 契约：GE core 仍只维护 active effect、tag view、modifier view；触发行为由 adapter 在统一聚合点读取 GE 状态 / 派生视图后创建标准 `BehaviorStartRequest`。
- 明确 trigger 聚合点位于 GE state / view rebuild 之后、Behavior start/runtime 处理之前；adapter 必须按静态 trigger binding 做去重和预算控制，不能让每个 active effect 私自发 request。
- 新增 `GameplayEffectTriggerBinding` 表源契约，用 id 配置触发事件、触发的 `BehaviorDefinitionId`、目标绑定、冷却 / 周期等静态参数；不配置运行时方向、当前 target 查询结果、winner、blocker 或求解输出。
- 明确 `Ropeable` 的正式来源是 GE granted gameplay tag；RopeConstraint 只读 `OwnedGameplayTag(Ropeable)`，不引入独立能力系统，不让 GE 执行 rope 求解。

## Impact

- Affected specs:
  - `gameplay-effect`
  - `gameplay-pipeline-contract`
- Affected code after approval:
  - `Config/Luban/Defines/*`
  - `Config/Luban/Datas/*.xlsx`
  - `Tool/*` 或新增 `Tool/GameplayEffectStaticConfig/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs after approval:
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
  - `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-rope-constraint-path.md`

## Approval Notes

本 change 当前只做规划，不写实现代码。实现阶段必须保留单一路径：GE core 不创建私有 request，不执行行为 VM，不写 Grid / Graph / Body；所有 GE 触发行为都通过 approved GE Trigger Adapter 聚合后创建标准 `BehaviorStartRequest`。
