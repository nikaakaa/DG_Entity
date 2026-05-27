# Change: 定义 Gameplay Pipeline 链路契约

## Why

当前项目已经有 Behavior 请求 / 求解 / 提交管线，也已经有 Gameplay Effect v0 的状态管线，但二者之间还缺少一份统一的链路契约。

这导致后续借鉴 GAS 的 tag、effect、attribute、cost、cooldown、execution、cue 等概念时，很难判断它们应该作为状态来源、请求入口、gate、adapter、rule、plan、commit 还是 presentation 输入接入。

## What Changes

- 新增 `gameplay-pipeline-contract` capability，定义 Gameplay State、Request、Gate、Adapter、Rule Module、Plan、Commit、Result、Presentation Read 的职责。
- 明确 Gameplay Effect、Behavior pipeline、Relation Protocol、Movement Reducer、Commit、Presentation 之间允许的读取、请求和写入关系。
- 明确后续 GAS 可借鉴概念在本项目中的落点，而不是引入中心化 AbilitySystemComponent 或分裂管线。
- 规定 bridge / adapter 只能把状态翻译成已批准阶段的输入，不能创建新的权威事实路径。
- 规划文档、Path 依赖和少量 EditMode contract tests，先整理链路，不实现具体玩法闭环。

## Impact

- Affected specs:
  - `gameplay-pipeline-contract` 新增
- Related specs:
  - `gameplay-effect`
  - `behavior-service-modular-contracts`
  - `behavior-program-runtime`
  - `behavior-consequence-plan`
  - `behavior-movement-reducer`
  - `behavior-commit`
  - `relation-protocol`
  - `presentation-layer`
- Affected docs:
  - `docs/Goal/Service/Gameplay/*`
  - `docs/Path/Service/Gameplay/*`
  - 相关 Behavior / Relation / Presentation Path 双向依赖
- Affected code:
  - 本 change 的提案阶段不写代码。
  - apply 阶段优先新增文档和少量 contract tests；只有当测试需要可编译标记或 helper 时才补最小测试辅助代码。

## Non-Goals

- 不实现 `Rooted blocks Move`、Dash cooldown、damage、heal、cost、granted ability 或 attribute。
- 不新增 AbilitySystemComponent、EventBus、独立 Motion 层、独立 GE 执行队列或新 Presentation 渲染路径。
- 不改变现有 Behavior / GE / Relation / Presentation runtime 行为。
