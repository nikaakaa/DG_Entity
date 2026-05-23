## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认不新增 Behavior Resolver、Gameplay Request、Motion Resolve 或 Commit。
- [x] 0.3 确认不新增 EventBus、runtime scope registry、独立缓存管线或第二套 authority。
- [x] 0.4 确认 Relation Protocol 的外部写入口只创建 request / command，不直接写最终事实。
- [x] 0.5 确认 `add-presentation-layer` 活跃 change 不与本 change 同时修改同一表现层语义。
- [x] 0.6 确认 Relation Protocol 实现文件只放在 `Component/Domain/Relation` 和 `System/Domain/Relation` 对应目录下。
- [x] 0.7 确认对外 CRUD 主协议是泛型统一接口，不以 concrete-only helper 作为外部主入口。

## 1. 协议组件与目录

- [x] 1.1 在 `Component/Domain/Relation` 下新增 Relation Protocol 目录或文件，用于放外部 CRUD / Query 协议。
- [x] 1.2 新增 `BodySourceDeclareRequest<TScope>`。
- [x] 1.3 新增 `BodySourceRevokeRequest<TScope>`。
- [x] 1.4 为 `RigidBodyScopeTag` 注册 declare / revoke closed generic request。
- [x] 1.5 为 `HealthBodyScopeTag` 注册 declare / revoke closed generic request。
- [x] 1.6 确认新增 request 保持 unmanaged ECS component 约束。

## 2. Relation CRUD 门面

- [x] 2.1 新增最小 `RelationCrud` 或等价 command helper。
- [x] 2.2 实现 Tree attach command，底层创建 `TreeAttachRequest`。
- [x] 2.3 实现 Tree detach command，底层创建 `TreeDetachRequest`。
- [x] 2.4 实现 Tree move subtree command，底层创建 `TreeMoveSubtreeRequest`。
- [x] 2.5 实现 Tree destroy subtree command，底层创建 `TreeDestroySubtreeRequest`。
- [x] 2.6 实现 Graph create edge command，底层创建 `GraphCreateRequest`。
- [x] 2.7 实现 Graph retag edge command，底层创建 `GraphRetagRequest`。
- [x] 2.8 实现 Graph destroy edge command，底层创建 `GraphDestroyRequest`。
- [x] 2.9 实现泛型 edge semantic builder，使用 `WithEdgeTag<TEdgeTag>` 声明 Relation 已批准的 edge semantic。
- [x] 2.10 实现 `DeclareBodySource<TScope>`，底层创建 `BodySourceDeclareRequest<TScope>`。
- [x] 2.11 实现 `RevokeBodySource<TScope>`，底层创建 `BodySourceRevokeRequest<TScope>`。
- [x] 2.12 确认 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 是对外主入口。
- [x] 2.13 确认 Graph retag builder 使用泛型 edge tag 声明目标全量 semantic 集合。
- [x] 2.14 确认不提供 concrete-only CRUD 作为外部主协议；如有 convenience helper，只能转调泛型主入口。
- [x] 2.15 确认 CRUD helper 不直接写 `TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy` 或 transient event。

## 3. Body Source Command System

- [x] 3.1 在 `System/Domain/Relation` 下新增 scoped Body source command system generic core。
- [x] 3.2 在 `System/Domain/Relation` 下新增 rigid Body source command concrete system。
- [x] 3.3 在 `System/Domain/Relation` 下新增 health Body source command concrete system。
- [x] 3.4 command system 只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 时消费 declare / revoke request。
- [x] 3.5 declare request 目标通过 `EntityLifecycle.CanUse` 时添加 `BodySourceTag<TScope>`。
- [x] 3.6 revoke request 目标存在且可处理时移除 `BodySourceTag<TScope>`。
- [x] 3.7 declare / revoke 成功或有效消费后由 Relation 内部写 `BodyDirtyTag<TScope>`。
- [x] 3.8 invalid / missing / pending target 的 request 必须被消费，且不写 source tag。
- [x] 3.9 command system 不写 `BodyTag<TScope>`、`BodyMember` 或 `GraphEdge`。

## 4. Query 协议边界

- [x] 4.1 记录 public read-only facts：Tree facts、Graph facts、Graph incident index、Body facts、Body events。
- [x] 4.2 记录 internal-only 细节：dirty tag、generic core systems、incident rebuild system、TransientEventWriter、EntityLifecycle destroy API。
- [x] 4.3 如果新增 query helper，仅提供只读判断，不写任何 Relation 权威事实。
- [x] 4.4 确认 `GraphIncidentEdge` 文档标注为只读派生索引，不是 Graph authority。

## 5. EditMode 测试

- [x] 5.1 测试 CRUD attach 只创建 `TreeAttachRequest`，不直接写 `TreeChild`。
- [x] 5.2 测试 CRUD `CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()` 只创建 `GraphCreateRequest + HardEdgeTag`，不直接写 `GraphEdge`。
- [x] 5.3 测试 CRUD destroy edge 只创建 `GraphDestroyRequest`，真实销毁仍走 Graph / DeferredDestroy。
- [x] 5.4 测试 `DeclareBodySource<RigidBodyScopeTag>` 创建 declare request，不直接写 `BodySourceTag<RigidBodyScopeTag>`。
- [x] 5.5 测试 rigid declare request 在 ActiveGameplay 后写 `BodySourceTag<RigidBodyScopeTag>` 并标 `BodyDirtyTag<RigidBodyScopeTag>`。
- [x] 5.6 测试 rigid declare request 在无授权 tick 时保留 request，不写 source tag。
- [x] 5.7 测试 pending target 的 declare request 被消费，且不写 source tag。
- [x] 5.8 测试 revoke request 移除 source tag 并标对应 dirty。
- [x] 5.9 测试 declare / revoke 不写 `BodyMember`，Body lifecycle 后续才 materialize Body。
- [x] 5.10 测试 health scope declare / revoke 与 rigid scope 互不污染。
- [x] 5.11 测试 CRUD helper 不触碰 `TreeDirtyTag` / `BodyDirtyTag<TScope>`，dirty 只由内部系统写。
- [x] 5.12 测试 Graph retag 泛型 builder 表达目标 edge semantic 全量集合。
- [x] 5.13 更新现有 Body lifecycle 测试，使外部 setup 优先走 Relation CRUD 或受控测试 helper。

## 6. 文档

- [x] 6.1 新增 `docs/Path/Domain/Relation/relation-protocol-path.md`。
- [x] 6.2 更新 `docs/Path/Domain/Relation/tree-path.md`，说明外部 Tree 写入口收口到 Relation CRUD。
- [x] 6.3 更新 `docs/Path/Domain/Relation/relation-graph-path.md`，说明外部 Graph 写入口收口到 Relation CRUD，edge tag 仍是底层事实语义。
- [x] 6.4 更新 `docs/Path/Domain/Relation/body-path.md`，说明外部 Body source 声明收口到 declare / revoke request。
- [x] 6.5 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，说明 Behavior / Resolver 后续不直接写底层 Relation 组件。
- [x] 6.6 递归检查并维护 Path 双向依赖。

## 7. 验证

- [x] 7.1 运行相关 Unity EditMode 测试。
- [x] 7.2 运行全量 Unity EditMode 测试。
- [x] 7.3 运行 Path dependency checker。
- [x] 7.4 运行 `openspec validate add-relation-crud-protocol --strict --no-interactive`。
- [x] 7.5 提供手动端到端验证步骤：通过 Relation CRUD 声明 rigid source、创建 hard edge、推进 ActiveGameplay 后确认 Body lifecycle 生成 scoped Body，且外部没有直接写底层 dirty / fact。
