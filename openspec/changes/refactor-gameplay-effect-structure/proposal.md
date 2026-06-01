# Change: Gameplay Effect 结构收口与配置驱动边界

## Why

当前 GE 已经具备 active effect、派生 tag / modifier view、generated static catalog、Trigger Adapter 和 Relation Adapter，但结构上仍有几个摩擦点：

- GE core、trigger 聚合点、relation adapter、tag abstraction、contract surface 的目录职责没有被 spec 明确成长期编排规则。
- `GameplayEffectStaticSpecRegistry`、Relation port / body source C# 注册入口和 generated catalog 并存，容易让生产配置源出现双路径理解。
- `GameplayEffectComponents.cs` 与 RigidBody relation tags 文件承担过多概念，阅读时需要在 id、runtime state、trigger binding、menu、diagnostics、adapter marker 之间来回跳。
- `GameplayRelationUpdateSystemGroup` 位于 `Effect/Systems`，目录语义弱化了 GE state update 与 Gameplay relation adapter 的分层关系。

在继续扩展 damage、cooldown、periodic effect、attribute 或更多 GE-driven adapter 前，需要先把 GE 结构、数据配置驱动、聚合点和文件夹编排收清楚，避免后续功能沿着历史兼容入口继续分裂。

## What Changes

- 明确 GE runtime folder 编排：core lifecycle、runtime components、spec/provider、generated config、trigger adapter、contract surface、shared tag view、concrete relation adapters 分别落在清晰目录。
- 收口 GE 配置来源：生产配置以 generated static catalog / provider 为正式来源，C# registry 仅保留测试或迁移入口，并需要被目录和命名显式标注。
- 明确 Trigger Adapter 是 GE 到 Behavior start 的唯一聚合点：先 collect / dedupe / budget，再创建标准 `BehaviorStartRequest`，不把 trigger 逻辑混入 core lifecycle。
- 明确 Relation Adapter 是 GE view 到 Relation Protocol / BodySource grant input 的聚合点：concrete marker catalog 靠近消费方，adapter 不直接写 Relation / Body authority。
- 调整文件夹与文件拆分，让文件名表达职责：例如 group、runtime data、static ids、test/migration registry、menu/debug diagnostics 不混在同一核心文件。
- 更新 Path 文档和双向依赖，补充 EditMode contract tests 与手动 E2E 验证步骤。

## Impact

- Affected specs:
  - `gameplay-effect`
  - `gameplay-pipeline-contract`
  - `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Contract/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/*`
  - `Config/Luban/Defines/gameplay_effect_static_config.xml`
  - `Config/Luban/Datas/GameplayEffect*.xlsx`
  - `Tool/GameplayEffectStaticConfig/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*Gameplay*Effect*`
- Affected docs:
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
  - `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`
  - `docs/Path/Service/Gameplay/gameplay-contract-surface-path.md`
  - `docs/Path/Service/Gameplay/Tag/gameplay-tag-path.md`
  - `docs/Path/Service/Gameplay/Relation/*`
  - downstream Behavior / Presentation Path docs that directly reference GE files

## Approval Notes

本 change 是结构收口，不新增新的 GE 执行语义，不新增 EventBus，不新增独立 AbilitySystemComponent，不新增第二套 TickPipeline，不让 GE core 写 Grid / Graph / Body / Behavior / Presentation authority。实现阶段必须只搬清现有 approved seam，并用 EditMode 测试证明行为不变、配置源不分裂、聚合点唯一。
