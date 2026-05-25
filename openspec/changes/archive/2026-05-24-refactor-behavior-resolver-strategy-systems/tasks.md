## 0. 前置确认

- [x] 0.1 确认 `add-behavior-propagation-resolver` 已被批准并作为本 change 的前置语义。
- [x] 0.2 确认本 change 只做 resolver strategy system 重构，不新增玩法请求入口。
- [x] 0.3 确认不新增 strategy enum、scope enum、edge enum。
- [x] 0.4 确认不新增运行时 registry、反射扫描或事件总线。
- [x] 0.5 确认新增策略应通过新增 system 扩展，不继续堆进中心 resolver 类。

## 1. 代码结构

- [x] 1.1 盘点 `BehaviorPropagationResolverSystem` 当前职责：tick 门槛、声明校验、scope 查找、edge 过滤、strategy 执行、output 写入。
- [x] 1.2 新增或提取 `BehaviorResolverOutput` helper。
- [x] 1.3 将 `EnsureOutputBuffers` 移入 output helper。
- [x] 1.4 将 `SetResolveResult` 移入 output helper。
- [x] 1.5 将 `AddBody` 移入 output helper。
- [x] 1.6 将 `AddMembers` 移入 output helper。
- [x] 1.7 将 `AddEdge` 移入 output helper。
- [x] 1.8 新增或提取 scoped body lookup helper。
- [x] 1.9 新增或提取 edge filter helper。
- [x] 1.10 保证 helper 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy`、`DestroyRequest`、`BehaviorResult` 或 transient event。

## 2. 声明校验

- [x] 2.1 新增 declaration validation system 或收窄原中心 resolver system。
- [x] 2.2 校验缺失 strategy 时写入 deterministic failed resolve result。
- [x] 2.3 校验多个互斥 strategy 时写入 deterministic failed resolve result。
- [x] 2.4 校验缺失 scope 时写入 deterministic failed resolve result。
- [x] 2.5 校验多个互斥 scope 时写入 deterministic failed resolve result。
- [x] 2.6 评估是否新增 `BehaviorResolveStatus.AmbiguousScope`。
- [x] 2.7 确保声明校验不处理已经带 `BehaviorResolveResult` 的 request。
- [x] 2.8 确保声明校验只在 `TickPipelineFlags.BehaviorVm` 授权下运行。

## 3. TargetScopedBody strategy systems

- [x] 3.1 新增 `TargetScopedBodyResolverSystem<TScope>` 或等价 concrete 结构。
- [x] 3.2 新增 RigidBody scope 的 concrete target scoped resolver system。
- [x] 3.3 新增 HealthBody scope 的 concrete target scoped resolver system。
- [x] 3.4 concrete system 只查询带 `BehaviorRequest`、`BehaviorResolveWithTargetScopedBody` 和对应 `BehaviorResolveScope<TScope>` 的 request。
- [x] 3.5 concrete system 排除已有 `BehaviorResolveResult` 的 request。
- [x] 3.6 target 缺失时写 `MissingTarget`。
- [x] 3.7 target 找不到对应 scope body 时写 `MissingScopeBody`。
- [x] 3.8 target 命中 body 时输出 resolved body 和 resolved members。
- [x] 3.9 移除原中心类里的 TargetScopedBody 具体分支。

## 4. IncidentEdgeScopedBody strategy systems

- [x] 4.1 新增 `IncidentEdgeScopedBodyResolverSystem<TScope, TEdgeTag>` 或等价 concrete 结构。
- [x] 4.2 新增 RigidBody + HardEdge 的 concrete incident edge resolver system。
- [x] 4.3 新增 HealthBody + HealthEdge 的 concrete incident edge resolver system。
- [x] 4.4 concrete system 只查询带 `BehaviorRequest`、`BehaviorResolveWithIncidentEdgeScopedBody`、对应 `BehaviorResolveScope<TScope>` 和对应 `BehaviorResolveEdgeFilter<TEdgeTag>` 的 request。
- [x] 4.5 concrete system 排除已有 `BehaviorResolveResult` 的 request。
- [x] 4.6 origin 仍按 Target 优先、缺失时 Actor fallback。
- [x] 4.7 origin 缺失时写 `MissingTarget`。
- [x] 4.8 origin 找不到对应 scope body 时写 `MissingScopeBody`。
- [x] 4.9 只读取 origin body member 上的 `GraphIncidentEdge`。
- [x] 4.10 只接受带对应 edge tag 的 `GraphEdge`。
- [x] 4.11 endpoint 不可用或 candidate body 缺失时跳过该 edge。
- [x] 4.12 命中时输出 resolved edge、resolved body 和 resolved members。
- [x] 4.13 保持第一版只做一跳，不新增 traversal 深度。
- [x] 4.14 移除原中心类里的 IncidentEdgeScopedBody 具体分支。

## 5. EditMode 测试

- [x] 5.1 保留并迁移现有 `BehaviorPropagationResolverTests`。
- [x] 5.2 测试 TargetScopedBody 仍能解析 RigidBody scope。
- [x] 5.3 测试 TargetScopedBody 仍能解析 HealthBody scope。
- [x] 5.4 测试 IncidentEdgeScopedBody 仍使用 RigidBody + HardEdge concrete system。
- [x] 5.5 测试 IncidentEdgeScopedBody 仍使用 HealthBody + HealthEdge concrete system。
- [x] 5.6 测试 missing strategy 由声明校验确定性失败。
- [x] 5.7 测试 ambiguous strategy 由声明校验确定性失败。
- [x] 5.8 测试 missing scope 由声明校验确定性失败。
- [x] 5.9 测试 ambiguous scope 不再按硬编码顺序选择第一个 scope。
- [x] 5.10 测试一个 request 已有 `BehaviorResolveResult` 时不会被后续 concrete strategy system 重复处理。
- [x] 5.11 测试新增 mock / test-only strategy system 可以复用 output helper，不修改旧 strategy system。
- [x] 5.12 测试 resolver helper 和 strategy system 不写权威事实、不创建 `BehaviorResult`、不调用 destroy 或 transient event。
- [x] 5.13 测试没有 `BehaviorVm` flag 时声明校验和 concrete strategy system 都不处理 request。

## 6. 文档

- [x] 6.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 resolver strategy systems 的当前结构。
- [x] 6.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，明确新增 strategy 的扩展规则。
- [x] 6.3 更新 `docs/Path/Domain/Relation/body-path.md`，确认 resolver 仍只读 Body public facts。
- [x] 6.4 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，确认 incident edge strategy 仍只读 Graph public facts 和 incident index。
- [x] 6.5 更新 `docs/Path/Domain/Relation/relation-protocol-path.md`，确认 resolver 仍不调用 Relation Protocol CRUD 写入口。
- [x] 6.6 递归检查 Path 双向依赖。

## 7. 验证

- [x] 7.1 运行相关 Unity EditMode 测试。
- [x] 7.2 运行全量 Unity EditMode 测试。
- [x] 7.3 运行 Path dependency checker 或记录等价人工双向依赖检查方式。
- [x] 7.4 运行 `openspec validate refactor-behavior-resolver-strategy-systems --strict --no-interactive`。
- [x] 7.5 手动验证：在 Unity 中创建同一套 TargetScopedBody 和 IncidentEdgeScopedBody request，确认重构后输出与重构前一致。
- [x] 7.6 手动验证：创建同时带多个 scope marker 的 request，确认不会按硬编码顺序静默选择某个 scope，而是输出确定性失败。

## 8. 实现后严厉评估记录

- [x] 8.1 记录声明校验仍保留 strategy / scope / edge filter 白名单，后续新增 scope 或 edge filter 仍可能修改中心校验系统。
- [x] 8.2 记录当前缺少 `BehaviorResolverStrategySystemGroup`，新增 strategy 仍依赖人工维护 update order。
- [x] 8.3 记录多 edge filter 语义尚未定义，后续需要明确冲突、union 或 intersection。
- [x] 8.4 记录多 scope / 多 group 作用尚未支持，当前只是用 `AmbiguousScope` 拒绝冲突声明。
- [x] 8.5 记录 `BehaviorResolverBodyLookup.FindScopedBody<TScope>` 是全表扫描，后续需要 member 到 scoped body 的派生索引。
- [x] 8.6 记录同一 member 属于多个同 scope body 时当前缺少确定性冲突处理。
- [x] 8.7 记录当前多个 resolver helper / strategy class 仍集中在同一个 `.cs` 文件，后续可按职责拆文件，避免重新膨胀。

## 9. 严重问题补充实现

- [x] 9.1 新增 `BehaviorResolverDeclarationSystemGroup`，让 strategy / scope / edge filter 声明统计系统进入同一声明阶段。
- [x] 9.2 新增 `BehaviorResolverDeclarationCountResetSystem`，每个 BehaviorVm tick 重新计算声明计数，避免跨 tick 累加。
- [x] 9.3 新增 strategy declaration concrete systems：`TargetScopedBodyStrategyDeclarationSystem`、`IncidentEdgeScopedBodyStrategyDeclarationSystem`。
- [x] 9.4 新增 scope declaration concrete systems：`RigidBodyScopeDeclarationSystem`、`HealthBodyScopeDeclarationSystem`。
- [x] 9.5 新增 edge filter declaration concrete systems：`HardEdgeFilterDeclarationSystem`、`HealthEdgeFilterDeclarationSystem`。
- [x] 9.6 将中心 declaration validation 改为读取声明计数组件，不再直接 `HasComponent<BehaviorResolveScope<RigidBodyScopeTag>>()` / `HasComponent<BehaviorResolveEdgeFilter<HardEdgeTag>>()`。
- [x] 9.7 新增 `BehaviorResolverStrategySystemGroup`，让 concrete resolver strategy systems 挂在 strategy group 下，由 group 统一排在 declaration validation 之后、request-result lifecycle 之前。
- [x] 9.8 新增 Domain 层 `BodyMemberOwner<TScope>` 派生索引组件。
- [x] 9.9 新增 `ScopedBodyMemberOwnerIndexSystem<TScope>` 和 Rigid / Health concrete index systems，在 Body lifecycle 后重建 member 到 scoped body 的只读索引。
- [x] 9.10 将 `BehaviorResolverBodyLookup.FindScopedBody<TScope>` 改为读取 `BodyMemberOwner<TScope>`，不再全表扫描 `BodyTag<TScope>` / `BodyMember`。
- [x] 9.11 新增 `AmbiguousScopeBody`，当同一 member 属于多个同 scope body 时确定性失败。
- [x] 9.12 新增 `AmbiguousEdgeFilter`，当同一 request 声明多个 edge filter 时确定性失败。
- [x] 9.13 保持多 scope / 多 group 作用语义仍为 `AmbiguousScope` 拒绝，不在本 refactor 中偷做 composite resolve。
- [x] 9.14 补充 EditMode 测试：多 edge filter 确定性失败。
- [x] 9.15 补充 EditMode 测试：同 scope 多 body owner 确定性失败。
- [x] 9.16 重新运行 `BehaviorPropagationResolverTests`。
- [x] 9.17 重新运行 `BehaviorRuntimeKernelTests` 和 `BehaviorRequestLifecycleTests`，确认 request-result lifecycle 仍能消费 / 清理结果。
- [x] 9.18 重新运行全量 Unity EditMode 测试。
- [x] 9.19 重新运行 `openspec validate refactor-behavior-resolver-strategy-systems --strict --no-interactive`。
