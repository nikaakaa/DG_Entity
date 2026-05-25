# Change: 拆分 Behavior Resolver Strategy Systems

## Why

`BehaviorPropagationResolverSystem` 当前把 strategy、scope 和 edge filter 的白名单都硬编码在同一个类里。这个 v0 能证明边界，但后续新增求解策略、scope 或 edge filter 都必须修改同一个大 system，容易把 Resolver 变成新的中心分裂点。

本 change 只做结构重构：保留 `BehaviorRequest` 单入口、ECS marker 声明、同 request 输出候选和只读 Relation facts 的语义，把具体求解策略拆成可独立扩展的 strategy system。

## What Changes

- 将当前 `BehaviorPropagationResolverSystem` 中的具体策略逻辑拆成独立 system 或可复用基类 / helper。
- 保留 `BehaviorResolveWithTargetScopedBody` 和 `BehaviorResolveWithIncidentEdgeScopedBody` 两个现有 strategy marker。
- 保留 `BehaviorResolveScope<TScope>` 和 `BehaviorResolveEdgeFilter<TEdgeTag>`，不新增 scope enum、strategy enum 或动态反射 registry。
- 新增公共 resolver 输出 helper，统一写 `BehaviorResolveResult`、`BehaviorResolvedBody`、`BehaviorResolvedMember` 和 `BehaviorResolvedEdge`。
- 新增策略声明校验路径，保证缺失 strategy、互斥 strategy、缺失 scope、互斥 scope 能确定性失败。
- concrete scope / edge filter 仍通过显式闭包 system 或显式注册白名单扩展；新增策略应新增 system，不修改旧策略 system。
- 本 change 不实现 Claim、Arbitration、Motion Resolve、Commit、request-result lifecycle、tag gate 或 interruption。

## Impact

- Affected specs: `behavior-propagation-resolver`
- Depends on active change: `add-behavior-propagation-resolver`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Resolver`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPropagationResolverTests.cs`
- Documentation:
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 递归检查 `docs/Path/Domain/Relation/body-path.md`
  - 递归检查 `docs/Path/Domain/Relation/relation-graph-path.md`
  - 递归检查 `docs/Path/Domain/Relation/relation-protocol-path.md`

## 严厉评估后的已知不足

本 change 完成的是第一步拆分，不应被解释为 resolver strategy 架构已经完全对修改关闭。实现后评估发现以下缺陷需要进入后续 proposal：

- 严重问题 1：多 scope / 多 group 作用语义尚未解决。当前只是用 `AmbiguousScope` 拒绝同一 request 上的多个 scope marker，避免静默选择第一个 scope；但它没有支持“一次行为同时作用多个 group / scope”的候选聚合。如果上层自行拆成多个 request 或多个 GA，会把一次行为语义拆成多个 request 生命周期、多个结果和可能分裂的成功 / 失败路径，后续仲裁和 Commit 难以保证原子语义。后续必须先明确 composite resolve、candidate set policy 或禁止多 group 行为。
- 严重问题 2：声明校验仍有中心白名单。strategy、scope、edge filter 的识别仍需要修改 `BehaviorPropagationResolverSystem`，新增 scope / edge filter 时还不能只新增 concrete strategy system。这会让中心 resolver 继续成为扩展瓶颈。后续应设计编译期声明描述或去中心化声明校验，但不能用运行时反射 registry 或事件总线绕过 OpenSpec / Path。
- 严重问题 3：`BehaviorResolverBodyLookup.FindScopedBody<TScope>` 仍是全表扫描。Target resolve 每个 request 至少查一次，IncidentEdge resolve 还会对 origin 和 candidate member 多次查找。规模扩大后会成为性能热点；长期应由 Body / Relation 派生层提供 `member -> scoped body` 的只读索引，并定义同一 member 属于多个同 scope body 时的确定性冲突处理。
- 声明校验仍有中心白名单：strategy、scope、edge filter 的识别仍需要修改 `BehaviorPropagationResolverSystem`，新增 scope / edge filter 时还不能只新增 concrete strategy system。
- 系统调度仍缺少专门的 resolver strategy group：新增 strategy 需要人工维护 `UpdateAfter` / `UpdateBefore`，测试也主要手动调用系统顺序，没有充分验证 Unity group 中的真实排序。
- 多 edge filter 没有明确冲突语义：同一 request 同时声明多个 `BehaviorResolveEdgeFilter<TEdgeTag>` 时当前不会确定性失败，也没有定义 union / intersection。
- 多 scope / 多 group 作用没有解决：当前选择确定性失败 `AmbiguousScope`，只是避免静默选第一个 scope，并没有支持一个行为同时作用多个 scope 的候选聚合。
- `BehaviorResolverBodyLookup.FindScopedBody<TScope>` 仍是全表扫描，规模上来后会有明显性能问题；并且同一 member 如果属于多个同 scope body，当前返回第一个匹配 body，缺少确定性冲突处理。
- 文件物理结构仍过于集中：虽然类职责拆开了，但多个 helper、抽象策略和 concrete strategy 仍在同一个 `.cs` 文件里，后续策略增加时容易重新膨胀。

这些不足不回滚本 change 的方向，但说明下一步应继续拆声明模型、调度分组和 body lookup 索引，而不是继续往中心 resolver 增加白名单。
