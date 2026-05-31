# Change: Gameplay Contract Surface

## Why

当前 GE / GameplayTag / Relation Adapter / Movement semantic query 已经能支持玩法继续推进，但公开语义入口还偏 ECS 细节：玩法代码可能直接读取 `OwnedGameplayTag`、引用 GE core 的 tag 常量、混用 `PushableTag` / `RopeableTag` 这类 ECS 兼容 tag，或把 concrete marker 当成 GE core 概念。

需要先定义一个很薄的 Gameplay Contract Surface，把“玩法对外语义接口”和“内部 ECS / GE 派生事实”分开，避免后续玩法内容在 GE tag、ECS tag、Relation source、Movement capability 之间产生分裂路径。

## What Changes

- 新增 `gameplay-contract-surface` capability，定义玩法语义契约层的边界、允许入口、禁止入口和迁移规则。
- 明确四类概念：
  - 公开语义契约：玩法代码优先调用的查询 / 命令 / marker id 入口。
  - 派生视图：`OwnedGameplayTag`、`GameplayModifierAggregate` 等 GE view，只能由契约查询或 approved adapter 读取。
  - 兼容事实：`PushableTag`、`RopeableTag`、旧 `GameplayPort*` alias 等，只能被契约查询短期读取。
  - 权威事实：`ActiveGameplayEffect`、`BodySourceTag<TScope>`、`GraphEdge`、`GridPosition` 等仍由各自 owner 写入。
- 定义后续实现时应新增薄接口，例如 GE apply/remove command helper、Gameplay semantic tag query、Movement/Rope/Relation capability query 的公开入口。
- 明确 concrete marker catalog 的归属：Relation marker 靠近 Relation adapter，Movement marker 靠近 Movement semantic query，GE core 不定义 concrete gameplay marker。
- 明确本 change 不实现 Attribute、Damage、Cost、Cooldown，也不新增 EventBus、AbilitySystemComponent、第二套 tag 系统或新的 Relation / Movement 管线。

## Impact

- Affected specs:
  - `gameplay-contract-surface`
  - `gameplay-effect`
  - `gameplay-pipeline-contract`
  - `runtime-folder-layout`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Semantics/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Semantics/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs after approval:
  - `docs/Goal/Service/Gameplay/gameplay-contract-surface-goal.md`
  - `docs/Path/Service/Gameplay/gameplay-contract-surface-path.md`
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
  - `docs/Path/Service/Gameplay/Tag/gameplay-tag-path.md`
  - `docs/Path/Service/Gameplay/Relation/*`
  - `docs/Path/Service/Behavior/*Movement*`

## Current Mixed Points

- `GameplayTagId` / `OwnedGameplayTag` 是共享派生视图，但 concrete marker 分散在 Relation、Movement、Rope，并且缺少统一“对玩法公开”的命名层。
- `PushableTag` 和 `RopeableTag` 是 ECS component 兼容事实；Movement / Rope query 当前会同时读取 legacy ECS tag 和 GE-derived gameplay tag。
- `RopeConstraintGameplayTags.Ropeable` 当前引用 `GameplayEffectStaticIds.RopeableTag`，让 Movement/Rope 语义看起来依赖 GE core static id。
- `GameplayPortTagIds` / `GameplayPortEffectSpecIds` 是旧别名，语义已迁到 RigidBody relation adapter，但外部仍可能继续按 Port 独立层理解。
- `GameplayEffectStaticSpecRegistry` 仍作为测试 / 迁移入口存在；生产玩法应优先走 generated provider / approved apply request，不应把 registry 当正式玩法配置路径。

## Approval Notes

本 change 是契约层 proposal。实现阶段必须保持薄封装：只收口读写入口和命名，不新增权威事实、不新增长期缓存、不新增行为管线、不把兼容 ECS tag 提升为长期玩法来源。
