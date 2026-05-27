# Change: 新增 Behavior Consequence 模块接入合同

## Why

当前 Behavior 主链路已经有 Consequence Resolve 阶段，Move / Push 也已经通过 Movement contribution、reducer、solve、plan build 接入。但 Consequence 阶段还缺一份明确的模块接入合同：后续 Rooted、Conveyor、Wind、ApplyGE、Damage、Relation intent 等业务模块应该读什么、写什么、不能绕过什么，目前主要依赖 Path 文档和既有 MovePush 实现示范。

在继续接入 GE 只读视图、GA -> GE apply 桥、Damage / Attribute 或更多移动规则前，需要先把 Consequence 模块的 ECS 数据边界收口，避免每个业务模块自己创建 plan、result、commit 或第二套队列。

## What Changes

- 为 Consequence Resolve 增加模块接入合同，明确模块只能通过 approved ECS component / buffer / system group 接入。
- 明确 Consequence 模块的输入边界：`BehaviorRequest`、stage filter、resolver output、可选 claim intent、Domain facts、approved derived views 和当前 tick。
- 明确 Consequence 模块的输出边界：typed reducer input、typed outcome、`BehaviorConsequencePlan`、typed plan effect、`BehaviorPlanConflictKey`、downstream request 或 `BehaviorRequestTerminal`。
- 明确模块禁止直接写权威事实、`BehaviorResult`、runtime state、transient event、Presentation view / cue 或 GE / Attribute / Relation 权威事实。
- 明确本 change 不实现 Rooted、不消费 `OwnedGameplayTag` / `GameplayModifierAggregate`、不实现 GA -> GE bridge、不新增运行时可变 handler registry；编译期生成的静态 catalog 只可作为 id / metadata 来源。

## Impact

- Affected specs:
  - `behavior-consequence-plan`
  - `behavior-service-modular-contracts`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Consequence/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/**`
  - related EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
