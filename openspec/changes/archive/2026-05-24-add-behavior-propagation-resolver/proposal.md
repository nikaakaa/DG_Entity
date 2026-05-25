# Change: 重整 Behavior Propagation Resolver 输入边界

## Why

现有 resolver 切片已经证明可以从 Relation Body / Graph 只读视图解析候选，但它额外引入了 `BehaviorPropagationResolveRequest`，并把 strategy / scope 做成 enum。这会把行为请求拆成两条入口，也让 Domain 已经存在的 scope 和 ECS tag 语义被重复表达。

这一层应该只做一件事：消费已经存在的 `BehaviorRequest`，把 Actor / Target 按显式 strategy、domain scope 和 edge filter 解析成后续 Claim 可消费的候选。

## What Changes

- **BREAKING**：Resolver 输入改为 `BehaviorRequest`，不再新增或消费独立的 `BehaviorPropagationResolveRequest`。
- **BREAKING**：`BehaviorRequest` 成为行为对外 envelope，携带 `Actor`、`Target`、稳定请求类型 ID、创建 tick、原始 request id 和 runtime 回链信息。
- **BREAKING**：请求类型使用稳定 ID，不使用 `BehaviorRequestKind` enum 表达具体玩法请求类型。
- **BREAKING**：resolver strategy 使用 `BehaviorRequest` entity 上的 ECS marker / tag 声明，不使用 `BehaviorResolverStrategy` enum。
- **BREAKING**：resolver scope 使用 Domain 已有 scope tag / generic scope marker 声明，不使用 `BehaviorResolverScope` enum。
- 保留 edge filter 的 ECS marker 方向，例如 `BehaviorResolveEdgeFilter<TEdgeTag>`，不引回 edge enum。
- Resolver 成功时只在同一个 `BehaviorRequest` 上追加解析状态和候选 buffer，不创建最终 `BehaviorResult`。
- Resolver 失败时只把 request 标记为 terminal / failed resolve，最终 `BehaviorResult` 交给 request-result lifecycle proposal 统一发出。
- 第一版仍只支持 `TargetScopedBody` 和 `IncidentEdgeScopedBody` 两类 resolver strategy。
- 本 change 不实现 Claim、Arbitration、Result cleanup、Motion Resolve、Commit、tag gate 或 interrupt。

## Impact

- Affected specs: `behavior-propagation-resolver`
- Related specs: `behavior-program-runtime`, `behavior-runtime-kernel`, `relation-protocol`, `relation-body`, `relation-graph`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/BehaviorRuntimeComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 递归检查 Relation Graph / Body / Protocol Path 的只读依赖描述
