# Change: 收口 Relation 对外 CRUD 协议

## Why

当前 Relation 层已经有 Tree、Graph、Body 三个子模块，但对外可用的请求、事实、tag、事件散落在各自目录中。后续 Behavior、Resolver、Presentation 或 Effect 如果直接拼 `Tree*Request`、`Graph*Request`、`BodySourceTag<TScope>` 和各种 edge tag，会把 Relation 底层实现细节扩散到上层。

需要先收一个 Relation 对外协议层，让外部以后只通过 Relation CRUD / Query 协议表达结构、传播关系和 Body source 声明，不再直接写底层组件或 dirty tag。

## What Changes

- 新增 `relation-protocol` 能力，定义 Relation 对外 CRUD / Query 协议边界。
- 新增 Relation CRUD 门面契约，用于提交 Tree、Graph、Body source 的外部请求。
- Relation Protocol 实现必须放在 `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/*/Domain/Relation` 对应目录下，不新增 Relation 之外的协议目录或并行服务入口。
- 对外 CRUD 暴露泛型统一接口，例如 `DeclareBodySource<TScope>`、`RevokeBodySource<TScope>`、`WithEdgeTag<TEdgeTag>`，不以 concrete-only helper 作为主要外部接口。
- 新增 Relation Query / read-only fact 契约，明确哪些事实可以被 Behavior / Resolver 读取。
- 明确 `BodySourceTag<TScope>` 是底层落地事实，不是推荐外部直接写入口。
- 明确 `TreeDirtyTag`、`BodyDirtyTag<TScope>`、`TransientEventWriter`、`EntityLifecycle.TryRequestDestroy` 和具体 lifecycle system 是内部实现细节。
- 不新增新的 authority、runtime registry、EventBus、Resolver 或缓存管线。

## Impact

- Affected specs: `relation-protocol`
- Related specs: `relation-graph`, `relation-body`, `entity-lifecycle`, `event-infrastructure`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Relation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Domain/Relation`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 新增或更新 Relation Protocol Path 文档
  - 更新 Tree / Relation Graph / Body / Behavior Path 的双向依赖
