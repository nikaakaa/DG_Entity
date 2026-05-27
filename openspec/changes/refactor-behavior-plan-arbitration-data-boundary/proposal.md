# Change: Refactor Behavior Plan Arbitration Data Boundary

## Why
当前 `BehaviorPlanArbitrationSystem` 已经保持正确的 Plan Arbitration 语义，但收集 request / plan、读取 conflict key buffer、执行冲突选择、写 plan 状态、写 terminal、传播 source terminal 和追加 Trace 都集中在同一个系统实现里。

这会让后续优化很难推进：核心 winner / loser 选择逻辑不能脱离 `EntityManager` 单独测试，也不利于后续把冲突选择迁移到 Burst job 或按 conflict key 分桶。第一步应先收紧数据边界，让 arbitration 计算只消费输入快照并输出 decision，再由系统 apply ECS 写入。

## What Changes
- 新增 Plan Arbitration 输入快照类型，表达 request entity、request id、plan id、priority、stable sort、plan index 和 conflict keys 等仲裁所需数据。
- 新增纯数据 arbitration decider，把 proposed plans 转换为 accepted / rejected decision。
- `BehaviorPlanArbitrationSystem` 保持 TickPipeline 授权、现有 Plan Arbitration 语义和外部组件契约不变，但内部改为 collect input -> decide -> apply。
- apply 阶段继续负责写 `BehaviorConsequencePlan.Status`、`BehaviorConsequencePlanArbitrated`、`BehaviorRequestTerminal`、source terminal propagation 和 request-owned Trace。
- 保留当前确定性语义；本 change 不要求引入 Burst、IJob、并行分桶或新的 conflict key 类型。
- 增加 EditMode 测试覆盖纯 decision 逻辑、系统级语义不变、source terminal propagation、同 request 多 plan rejection 和不写权威事实。

## Impact
- Affected specs: `behavior-consequence-plan`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Systems/BehaviorPlanArbitrationSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/Components/BehaviorPlanComponents.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorConsequencePlanTests.cs`
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
