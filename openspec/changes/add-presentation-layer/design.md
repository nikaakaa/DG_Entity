## Context

当前底层已经具备：

```text
GridPosition / GridPresenceTag / GridBlockerTag
RelationEdge / RelationGroup / RelationGroupMember
Body / BodyMember 目标语义
PendingDestroy / EntityLifecycle.CanUse
TickPipelineEvent / TickEndSystemGroup
TransientEventWriter / TransientEventTag / EventCleanupSystem
domain displacement result event
com.unity.entities.graphics
```

表现层不是 GameObject proxy。游戏实体渲染应走 ECS entity，UGUI 以后作为 UI 层单独接入，不混进实体渲染链路。

本变更只搭建最小表现层骨架，让后续可视化测试能看到：

```text
Domain entity 当前在哪里
Relation edge 当前连接谁
Body 位移或 domain displacement 是否成功或失败
Entity 是否进入销毁表现
```

## Goals / Non-Goals

- Goals:
  - 建立 ECS-to-ECS 表现投影：Domain entity / relation edge 投影成 Presentation entity。
  - 表现层只读领域事实，不写 `GridPosition`、`RelationEdge`、`RelationGroup` 或 destroy 请求。
  - 通过 Baker 烘焙表现 prefab / catalog，运行时不手写 GameObject 代理。
  - 让表现 entity 使用 Entities Graphics 兼容的数据形状，预留 GPU instancing。
  - 将 transient event 转成表现 cue，用于可视化测试和后续动画驱动。
  - 保证没有事件时也能从当前 ECS facts 重建表现状态。
- Non-Goals:
  - 不实现 UGUI。
  - 不实现完整动画插值、timeline、特效池或音频。
  - 不新增 EventBus、callback 订阅或事件树。
  - 不实现运行时 Mesh / Material 注册系统。
  - 不实现复杂渲染排序、LOD、遮挡或批次优化。
  - 不改变 Body、Relation Graph、Destroy、Tick 的业务语义。

## Decisions

- Decision: 表现实体由 ECS 表现投影维护，而不是 GameObject 代理。
  - Reason: 项目方向是实体直接 ECS 渲染；GameObject proxy 会形成第二套生命周期和引用路径。

- Decision: Domain entity 和 Presentation entity 分离。
  - Reason: Domain entity 承载权威玩法事实；Presentation entity 承载渲染组件、表现状态和 cue。表现实体可以被销毁并重建，不影响领域事实。

- Decision: 第一版使用烘焙出来的表现 prefab / catalog。
  - Reason: 用户确认肯定烘焙；表现 prefab 应由 Authoring/Baker 把 Mesh、Material 和默认表现配置转成 ECS 可实例化资源，运行时只按 catalog 选择并实例化。

- Decision: GPU instancing 通过共享 Mesh/Material 加 per-instance 组件扩展。
  - Reason: Entities Graphics 已在项目依赖中。第一版不做性能优化，但表现数据形状必须避免每个实体运行时生成独立材质或网格。

- Decision: 表现状态从当前 facts 重建，表现 cue 从 transient event 派生。
  - Reason: transient event 生命周期短，适合描述“刚发生什么”；长期画面状态必须能从 `GridPosition`、`RelationEdge` 等当前事实恢复。

- Decision: 表现层第一版只桥接明确已有的事件。
  - Reason: displacement result、`EntityDestroyingEvent`、`EntityDestroyedEvent`、Tree lifecycle events 通过 transient event writer 进入表现层。Relation create/destroy result event 尚未存在，不在本变更中补一套新事件分类。

- Decision: 系统顺序放在 tick 末端，事件清理之前。
  - Reason: 表现投影需要看到本 tick 已提交的 `GridPosition` / relation facts；表现桥接必须在 `EventCleanupSystem` 前读取 transient events。

## Proposed Data Shape

```text
PresentationPrefabCatalog
-> NodePrefab
-> RelationPrefab

PresentationSource
-> Source

PresentationNodeState
-> Source
-> GridPosition
-> StableId
-> Tick

PresentationRelationState
-> SourceEdge
-> A
-> B
-> Tick

PresentationCueTag

PresentationDisplacementCue
-> Target
-> Body
-> Succeeded
-> FailureKind

PresentationDestroyingCue
-> Source
-> Tick

PresentationDestroyedCue
-> Source
-> Tick
```

真实实现时可以按编译依赖拆成多个文件，但第一版不引入复杂抽象。

## Flow

```text
Authoring prefab
-> Baker
-> PresentationPrefabCatalog / ECS presentation prefab

TickEndSystemGroup
-> RelationGroupCacheBuildSystem
-> Body / displacement systems
-> PresentationProjectionSystem
   -> 扫描可用 GridPosition entity
   -> 为缺失表现的 domain entity 实例化 node presentation entity
   -> 更新 node LocalTransform / PresentationNodeState
   -> 扫描可用 RelationEdge
   -> 为缺失表现的 relation edge 实例化 relation presentation entity
   -> 更新 relation PresentationRelationState
   -> 清理或标记源事实不可用的 presentation entity
-> PresentationCueBridgeSystem
   -> 读取 domain displacement result
   -> 读取 EntityDestroyingEvent / EntityDestroyedEvent
   -> 生成 presentation cue
-> EventCleanupSystem
```

## Prefab / GPU Instancing Direction

第一版的 prefab 策略：

```text
PresentationPrefabCatalogAuthoring
-> NodePresentationPrefab
-> RelationPresentationPrefab
-> Baker 获取 prefab entity 引用
-> 写入 PresentationPrefabCatalog singleton
```

运行时策略：

```text
Projection system 只 EntityManager.Instantiate catalog 中的 ECS prefab
不运行时创建 Mesh
不运行时复制 Material
不使用 GameObject.Instantiate
```

GPU instancing 预留：

```text
同类 node 使用同一个 Mesh/Material
不同实例只改 LocalTransform 和少量 per-instance presentation data
后续颜色、选中、高亮、失败闪烁等走 material property component 或 cue 系统
```

## Risks / Trade-offs

- Risk: 第一版 projection 重建 / 扫描方式性能不是最终形态。
  - Mitigation: 先服务可视化测试和语义验证；有实体数量和性能数据后再引入增量索引。

- Risk: 表现 cue 和长期状态混淆。
  - Mitigation: spec 明确 cue 只表示瞬时表现意图，长期状态必须来自 projection state。

- Risk: 烘焙 prefab catalog 太早绑定具体美术资源。
  - Mitigation: 第一版只要求最小 node / relation prefab 槽位，具体 mesh/material 可以使用测试资源。

- Risk: displacement result 当前不含 from/to。
  - Mitigation: 第一版 cue 只承载成功/失败；移动视觉位置由 projection 读取更新后的 `GridPosition`，后续如需插值再独立扩展 result 或 presentation history。

## Manual Verification

实现后建议手动验证：

```text
1. 在 Sandbox SubScene 中放入 PresentationPrefabCatalogAuthoring，并绑定 node / relation ECS prefab。
2. 创建 A、B、C 三个带 GridPosition 的 domain entity。
3. 创建 A-B、B-C 的 HardRelationTag relation edge，并推进 ActiveGameplay。
4. 确认 node presentation entities 和 relation presentation entities 被创建并显示。
5. 对 A 对应 Body 发起 displacement request，推进 ActiveGameplay。
6. 确认 A、B、C 的表现位置随 GridPosition 更新。
7. 放置外部 GridBlockerTag，再发起位移。
8. 确认位置不变，并能观察到 displacement failure cue。
9. 对一个 domain entity 发起 DestroyRequest 并推进 Cleanup。
10. 确认对应表现进入 destroying cue 或被清理。
```

## Open Questions

- 第一版 node / relation 的测试 prefab 使用什么具体 mesh/material 由实现阶段决定；spec 只要求通过 Baker 提供 ECS prefab 引用。
