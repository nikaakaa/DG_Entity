# Design: Burst Job Hot Paths

## Context

当前性能数据里，普通帧大约 5-8ms，高峰帧约 29-32ms。高峰主要在 tick 内：

- `BehaviorConsequenceResolveSystemGroup` / downstream request / rule / reduce 合计仍占较大比例。
- `RigidTargetScopedBodyResolverSystem`、`GameplayRigidBodyRelationAdapterSystem` 已经不是最大头，但会随请求和连接数量增长。
- `PresentationMaterializationSystem` 和 RuntimeWorldEditor 在普通帧也有成本，但包含结构化实例化、调试扫描和表现层对象写入，不适合作为第一批 Burst job 化目标。

上一轮 `refactor-dots-burst-friendly-hot-paths` 已经建立了 collect / decide / apply 的语义边界。本 change 是第二阶段：把适合的纯数据计算真正变成 `[BurstCompile]` Unity job。第一版允许同帧 schedule + complete，不做跨帧分帧，不建立项目级 JobHandle 总线。

## Goals

- 让 Movement reduction / solve / plan draft 的核心决策通过 Burst job 执行。
- 让 Target scoped body resolver 的 read/decide 部分通过 job 输入输出表达。
- 让 RigidBody relation adapter 的 port candidate matching 通过 job 输出 relation intent。
- 让 Graph incident index 和 GridSpatialIndex 的构建计算通过 approved Unity job 执行。
- 保持 ECS apply 阶段负责所有 buffer / component / terminal / trace / relation request 写入。
- 提供 EditMode 测试证明 job 输出和现有语义一致。
- 提供手动 profiler 验证步骤，验证 tick 高峰是否下降以及是否出现新的主线程峰值。

## Non-Goals

- 不迁移全项目到 `ISystem`。
- 不把所有热区一次性改成并行 `IJobChunk`。
- 不使用 unsafe 代码。
- 不新增自定义 scheduler、跨帧 JobHandle 总线、隐藏队列、EventBus 或分帧 tick。
- 不让 job 直接写 `GridPosition`、`GraphEdge`、`BodyMember`、`BehaviorResult`、`PendingDestroy`、Relation authority fact 或 Presentation state。
- 不 job 化 RuntimeWorldEditor、PresentationMaterialization 和结构性 Entity 实例化路径。
- 不改变 MovePush、Body、Relation Protocol、resolver failure、trace 或 terminal 语义。

## Decisions

### Decision: 第一版使用同帧 Unity Job

Job 由现有 system 在授权 tick 内 schedule 并 complete，同一 system 随后 apply 输出。这不会制造跨帧一致性问题，也不会改变当前 tick 峰值出现的时刻。收益来自 Burst 编译、连续 Native 数据访问和减少 `EntityManager` 决策期随机访问；并行化可在数据边界稳定后继续推进。

### Decision: collect 和 apply 留在 ECS 主线程

Collect 可以读取 `EntityManager`、`DynamicBuffer`、`ComponentLookup` 或现有 derived view，把输入压成 unmanaged snapshot。Apply 可以写 buffer/component、调用 terminal writer、trace writer、plan writer、RelationCrud。Job 只消费 unmanaged input 并写 unmanaged output。

### Decision: 先 job 化高收益纯计算，结构性写入不进 job

Movement reduction / solve / plan draft 已经有纯数据 decider，改造风险最低。Target scoped body resolver 和 adapter 的收益来自把批量请求 / candidate matching 从系统循环中拆出来。Graph/Grid 派生索引构建天然是纯数据构建。Presentation 和 RuntimeWorldEditor 因为结构性对象操作多，第一版不纳入。

### Decision: job 输出 intent，不输出 authority fact

Relation adapter job 输出 grant / release / hard edge create intent；resolver job 输出 resolve status / body / members intent；Movement job 输出 reduction / solve outcome / plan draft intent。所有 intent 均由原系统按现有路径应用。

### Decision: 不使用 unsafe

第一版只使用 `NativeArray`、`NativeList`、`NativeParallelHashMap`、`NativeParallelMultiHashMap`、`ComponentLookup` / `BufferLookup` 的安全可用形态。若后续发现必须使用 unsafe container 或指针优化，需要单独补 OpenSpec。

## Sequencing

1. 先补 Burst/job 测试基线和 job 编译验证，避免只改代码但没有证据。
2. Movement reduction job：输入为单 subject 当前 tick contributions，输出 reduction 和 source records。
3. Movement solve job：输入为 reduction、body member snapshot、blocker snapshot、movement capability flags，输出 outcome 和 pushable blocker list。
4. Movement plan draft job：输入为 outcome、member snapshot、source snapshot，输出 plan effect/source draft。
5. GridSpatialIndex build：把现有 `.Run()` 改为 approved schedule + complete 路径，并补测试覆盖 dirty/fingerprint gate 后的 build 输出。
6. Graph incident rebuild：先生成 endpoint incident records，再由 apply 阶段清空/发布 endpoint buffer。
7. Target scoped body resolver：批量收集请求和 owner/member lookup 所需输入，job 决定 status/body，apply 阶段写 resolver output。
8. RigidBody relation adapter：批量收集 source/tag/port/grid/grant/edge snapshot，job 输出 relation intents，apply 阶段走 Relation Protocol。
9. 更新 Path 文档和手动 profiler 清单。

## Risks / Trade-offs

- 风险：同帧 schedule + complete 不能把 30ms 峰值完全摊平。
  - 缓解：本 change 先拿到 Burst 和数据布局收益；跨帧分帧需要独立设计，因为会影响音乐节拍 tick 语义。
- 风险：collect/apply 仍然主线程，收益不如预期。
  - 缓解：任务中要求记录 job 内外 profiler marker，手动验证时分辨 collect、job、apply 三段。
- 风险：job 输出和现有系统语义不一致。
  - 缓解：每个 job 都需要 EditMode 对照测试，覆盖成功、失败和边界路径。
- 风险：adapter job 过早扩大范围。
  - 缓解：先输出 intent，不改变 Relation Protocol；若需要清理 stale edge 或改变 port 规则，另开 proposal。

## Validation

- 自动验证只使用 Unity TestFramework EditMode，经 UnityMCP 运行。
- OpenSpec strict 校验必须通过。
- 手动 E2E 使用 `MovePushDebug` 或用户当前压力场景，对比改造前后高峰帧：
  - `TickServiceSystemGroup`
  - `BehaviorConsequenceResolveSystemGroup`
  - `BehaviorConsequenceRuleSystemGroup`
  - `BehaviorConsequenceReduceSystemGroup`
  - `BehaviorConsequenceDownstreamRequestSystemGroup`
  - `RigidTargetScopedBodyResolverSystem`
  - `GameplayRigidBodyRelationAdapterSystem`
  - `GraphIncidentIndexBuildSystem`
  - `GridSpatialIndexBuildSystem`
