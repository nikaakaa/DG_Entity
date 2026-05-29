# Change: 整理行为运行时输入与静态 id 边界

## Why

行为配置驱动主链路已经落地，但共享抽象里仍残留 MovePush 样例知识：`BehaviorRuntimeRequestInputTransfer` 直接认识 `MoveDirection`，`BehaviorCoreStaticIds` 直接暴露 Movement / RigidBody 语义 id。这样后续新增 Dash、Attack、Skill 等行为输入时，容易再次修改 Pipeline 或把 Core static id 变成业务 id 仓库。

## What Changes

- 将行为启动到 request step 的 typed runtime input 转交边界从 Pipeline core 中拆出来，让 Program Runtime 不再直接引用 `MoveDirection`。
- 为 MovePush 提供模块侧或生成侧 input transfer adapter，负责把 `MoveDirection` 从 `BehaviorStartRequest` / runtime 转交给匹配的 Move request。
- 将 `GridDisplacementInput`、`TargetScopedRigidBodyResolver` 等具体业务 id 从 `BehaviorCoreStaticIds` 移出，改由模块侧静态 id 或 generated catalog 表达。
- 保持 Excel / Luban / generated catalog 仍只配置静态契约，不配置方向、target entity、blocker、winner 或本次执行数值。
- 保持真实 Move 入口仍启动 `尝试移动` 行为，Move request 后续仍走现有 declaration、resolver、Movement Reducer、Plan Arbitration、Commit 和 Result Lifecycle。

## Non-Goals

- 不泛化 Runtime World Editor / Debug PlayerControl 的 command executor。
- 不迁移 `BehaviorResultReasons.PushRequestCreated` 或其它 result reason 常量。
- 不新增 Damage、Tag、Relation 等非 movement final effect / commit adapter。
- 不改变现有 MovePush declaration、resolver、movement reducer、push handler 或 commit 语义。

## Impact

- Affected specs: `behavior-program-runtime`, `behavior-static-config`, `behavior-service-modular-contracts`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/Systems/BehaviorRuntimeRequestInputTransfer.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Components/BehaviorStaticConfigComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/...`
  - `Tool/BehaviorStaticConfig/...`
  - `Config/Luban/Datas/...`
  - 相关 EditMode 测试与 Path 文档
