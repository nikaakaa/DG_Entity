# Change: 新增 Gameplay Effect v0

## Why

当前 Behavior pipeline 已经承担了 GA-like 行为执行、跨 tick request、resolver、consequence、plan、commit 和 result 回链，但缺少 UE GAS 风格的持续状态载体。

需要新增一个独立的 Gameplay Effect v0，让 buff / debuff / 状态 tag / 简单 modifier 能作为 `Service/Gameplay` 下的权威玩法状态存在，并为后续 Relation 连接、MovementPermission、PushWeight、Cooldown、Cost、Attribute 等能力提供稳定入口。

## What Changes

- 新增 `gameplay-effect` capability，定义 GE v0 的权威状态、请求入口、duration、tag、modifier 和聚合视图边界。
- 新增 Service/Gameplay/Effect 目标文档，明确 GE 与 Behavior pipeline、Relation、Move / Push、Attribute、GameplayTag 的关系。
- 第一版 GE 使用 `SimulationTick` 表达持续时间，`DurationTicks = 0` 表达无限持续，直到显式 remove。
- 第一版 GE 通过 `GameplayEffectApplyRequest` 进入，在 ActiveGameplay 授权 tick 中创建 `ActiveGameplayEffect`。
- 第一版 GE 支持静态 C# registry 作为 `GameplayEffectSpec` provider，后续替换为 Luban 配置源。
- 第一版 GE 支持 granted tag、tag count 派生视图、简单 int modifier、modifier aggregate 派生视图。
- 第一版 GE 支持按 active effect entity 显式 remove，并在 expire / remove 后通过 EntityLifecycle 清理。

## Non-Goals

- 不实现完整 Attribute 系统、Damage、Heal、Cost 或 Cooldown 消耗。
- 不实现 GE periodic / triggered executor，不让 GE v0 自动创建 BehaviorRequest。
- 不实现 stacking、refresh、replace、immunity、dispel query 或 tag hierarchy 匹配。
- 不实现 Relation bridge 自动创建 `GraphEdge`，GE 只为后续 Relation 系统提供状态 / intent 入口。
- 不修改 Move / Push resolver、movement reducer、plan arbitration 或 commit 规则。
- 不新增 EventBus、独立缓存管线、Presentation 权威写入或绕过 TickPipeline 的入口。

## Impact

- Affected specs: `gameplay-effect`
- Affected docs:
  - `docs/Goal/Service/Gameplay/Effect/gameplay-effect-goal.md`
  - `docs/Goal/layered-implementation-roadmap.md`
  - `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`
- Affected future code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
