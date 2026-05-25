## Context

当前 Relation / Behavior 仍在演进。表现层需要尽早提供可视化测试能力，但不能为了可视化去直接读取 `TreeChild`、`GraphEdge`、`BodyMember`、`BodySourceTag<TScope>` 等当前底层组件，否则 Presentation 会变成第二套 Relation 解释器，并且会阻塞并行开发。

第一版只搭建稳定输入契约和 materialization：

```text
手动测试输入或未来 Service / Behavior 输入
-> BehaviorPresentation*View / Presentation*Cue
-> PresentationMaterializationSystem
-> ECS presentation entity
```

真实上游接入后仍使用同一组 view / cue：

```text
Relation public facts / Behavior result
-> BehaviorPresentationEmissionSystem / CueBridgeSystem
-> BehaviorPresentation*View / Presentation*Cue
-> PresentationMaterializationSystem
```

表现层不是 GameObject proxy。游戏实体渲染应走 ECS entity，UGUI 以后作为 UI 层单独接入，不混进实体渲染链路。

## Goals / Non-Goals

- Goals:
  - 定义 presentation view / cue 输入契约，让测试和后续 Service / Behavior 可以用同一组组件喂给表现层。
  - 实现 ECS-to-ECS materialization：Presentation 只消费 view / cue 和 prefab catalog，创建或更新 presentation entity。
  - 通过 Baker 烘焙表现 prefab / catalog，运行时不手写 GameObject proxy。
  - 让表现 entity 使用 Entities Graphics 兼容的数据形状，预留 GPU instancing。
  - EditMode 测试可以手动创建 node / relation / scoped body debug view 和 cue 来验证显示链路。
  - 保证 Presentation 不读取 Tree / Relation Graph / Body 当前底层组件，不写任何 Domain fact。
- Non-Goals:
  - 不实现真实 `BehaviorPresentationEmissionSystem`。
  - 不实现真实 `BehaviorPresentationCueBridgeSystem`。
  - 不读取 `GridPosition`、Tree、Relation Graph、`Body<TScope>` / BodyMember 来生成表现语义。
  - 不实现 UGUI。
  - 不实现完整动画插值、timeline、特效池或音频。
  - 不新增 EventBus、callback 订阅或事件树。
  - 不实现运行时 Mesh / Material 注册系统。
  - 不实现复杂渲染排序、LOD、遮挡或批次优化。
  - 不改变 Body、Relation Graph、Destroy、Tick 的业务语义。

## Decisions

- Decision: 第一版输入可以由 EditMode 测试直接创建。
  - Reason: 这样表现层可以并行开发，并用 fake view / cue 验证 materialization，不等待 Relation / Behavior 完成。

- Decision: `BehaviorPresentation*View` 是跨 Service / Behavior 与 Presentation 的数据契约，不代表本 change 必须实现真实 Behavior emission。
  - Reason: 先稳定消费侧和数据形状，后续上游只需要发同样组件，不需要改 Presentation。

- Decision: 表现实体由 ECS materialization 维护，而不是 GameObject 代理。
  - Reason: 项目方向是实体直接 ECS 渲染；GameObject proxy 会形成第二套生命周期和引用路径。

- Decision: Domain entity 和 Presentation entity 分离。
  - Reason: Domain entity 承载权威玩法事实；Presentation entity 承载渲染组件、表现状态和 cue。表现实体可以被销毁并重建，不影响领域事实。

- Decision: 第一版使用烘焙出来的表现 prefab / catalog。
  - Reason: 表现 prefab 应由 Authoring / Baker 把 Mesh、Material 和默认表现配置转成 ECS 可实例化资源，运行时只按 catalog 选择并实例化。

- Decision: GPU instancing 通过共享 Mesh / Material 加 per-instance 组件扩展。
  - Reason: Entities Graphics 已在项目依赖中。第一版不做性能优化，但表现数据形状必须避免每个实体运行时生成独立材质或网格。

- Decision: Cue 是瞬时表现输入，不是长期状态。
  - Reason: 成功 / 失败、销毁中、已销毁等适合驱动反馈；长期位置、关系和调试状态必须来自 presentation view。

## Proposed Data Shape

```text
PresentationPrefabCatalog
-> NodePrefab
-> RelationPrefab

BehaviorPresentationNodeView
-> Source
-> Body
-> TreeRoot
-> GridPosition
-> StableId
-> Tick

BehaviorPresentationRelationView
-> SourceEdge
-> A
-> B
-> Tick

BehaviorPresentationBodyView<TScope>
-> SourceBody
-> MemberCount
-> Tick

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

`BehaviorPresentationBodyView<TScope>` 第一版只用于调试显示，不支持交互选择，不作为行为入口或权威事实。

## Flow

第一版：

```text
Authoring prefab
-> Baker
-> PresentationPrefabCatalog / ECS presentation prefab

EditMode test / debug bootstrap / future Service Behavior
-> 创建 BehaviorPresentationNodeView
-> 创建 BehaviorPresentationRelationView
-> 创建 BehaviorPresentationBodyView<TScope>
-> 创建 PresentationDisplacementCue / DestroyingCue / DestroyedCue
-> PresentationMaterializationSystem
   -> 只消费 presentation view / cue 和 prefab catalog
   -> 为缺失表现的 source 实例化 catalog 中的 ECS prefab
   -> 写 PresentationSource / PresentationNodeState / PresentationRelationState / LocalTransform
   -> 不读取 Tree / Graph / Body
   -> 不写 Domain facts
```

后续独立接入：

```text
Relation public read-only facts / Behavior result
-> BehaviorPresentationEmissionSystem
-> BehaviorPresentationCueBridgeSystem
-> 同一组 presentation view / cue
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
Presentation materialization system 只 EntityManager.Instantiate catalog 中的 ECS prefab
不运行时创建 Mesh
不运行时复制 Material
不使用 GameObject.Instantiate
```

GPU instancing 预留：

```text
同类 node 使用同一个 Mesh / Material
不同实例只改 LocalTransform 和少量 per-instance presentation data
后续颜色、选中、高亮、失败闪烁等走 material property component 或 cue 系统
```

## Risks / Trade-offs

- Risk: 第一版没有真实 Relation / Behavior 上游，容易误以为表现链路已经完成端到端。
  - Mitigation: 文档和测试明确第一版只验证 materialization；真实 emission / bridge 后续单独接入。

- Risk: 表现 cue 和长期状态混淆。
  - Mitigation: spec 明确 cue 只表示瞬时表现意图，长期状态必须来自 presentation view 和 materialized state。

- Risk: 烘焙 prefab catalog 太早绑定具体美术资源。
  - Mitigation: 第一版只要求最小 node / relation prefab 槽位，具体 mesh / material 可以使用测试资源。

- Risk: 后续 Behavior emission 扫描方式可能不是最终性能路径。
  - Mitigation: 本 change 不实现真实 emission；等 Relation Protocol 和 Behavior Runtime 稳定后再按实际性能需求设计。

## Manual Verification

第一版实现后建议手动验证：

```text
1. 在 Sandbox SubScene 中放入 PresentationPrefabCatalogAuthoring，并绑定 node / relation ECS prefab。
2. 用测试 bootstrap 或 EditMode 测试手动创建 BehaviorPresentationNodeView(A)。
3. 推进一次表现系统，确认生成 node presentation entity。
4. 修改 node view 的 GridPosition，再推进一次表现系统，确认 presentation entity 位置更新。
5. 手动创建 BehaviorPresentationRelationView(A-B)，确认生成 relation presentation entity。
6. 手动创建 PresentationDisplacementCue / PresentationDestroyingCue / PresentationDestroyedCue。
7. 确认 cue 只驱动表现状态或反馈，不写任何 Domain fact。
8. 删除 PresentationPrefabCatalog 后推进，确认系统等待且不会创建 GameObject proxy 或独立渲染路径。
```

## Open Questions

- 第一版 node / relation 的测试 prefab 使用什么具体 mesh / material 由实现阶段决定；spec 只要求通过 Baker 提供 ECS prefab 引用。
- scoped body debug view 第一版复用 relation prefab，还是使用独立 debug prefab，需要实现阶段在不新增渲染路径的前提下确认。
