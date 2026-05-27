# Change: 增加 GE Port 到 Relation 组合体桥接

## Why

组合体端到端测试需要验证完整玩法链路：port 不是编辑器旁路直接连边，而是一种具体 Gameplay Effect 授予的玩法 tag 状态，再由 Relation bridge 翻译为正式 Relation Protocol 请求，最终通过 Graph / Body / MovePush 既有系统落地。

当前 GE v0 已能产生 `OwnedGameplayTag` 派生视图，但还没有读取 GE port tag 并提交 Relation Protocol command 的桥接层；Runtime World Editor 也只能保存 port metadata，不能通过 GE 施加 port 状态。

## What Changes

- 保持 GE 核心通用：只补必要的 `OwnedGameplayTag` 只读查询 helper，不把 port 做成 GE 核心概念。
- 新增具体 Port GE catalog / debug spec：使用普通 GE granted tag 表达实体拥有某个方向的临时 port。
- 新增 `Service/Gameplay/RelationBridge` 桥接路径：读取 GE `OwnedGameplayTag`、`GridPosition` 与当前 `GraphEdge`，匹配相邻互补 port 后提交 `RelationCrud.CreateEdge(a, b).WithEdgeTag<HardEdgeTag>()`。
- Runtime World Editor 增加调试入口：给选中 debug fixture 施加指定方向的 port GE，而不是直接写 `GraphEdge` 或 `BodyMember`。
- 组合体 E2E 继续复用现有 `GraphLifecycleSystem`、`GraphIncidentIndexBuildSystem`、`RigidBodyLifecycleSystem`、Move / Push resolver / movement / plan / commit 链路。
- 增加 EditMode 测试和手动端到端验证步骤，覆盖 GE apply、bridge request、Graph / Body 落地、组合体 Move 阻挡与移动。

## Impact

- Affected specs:
  - `gameplay-effect`
  - `relation-protocol`
  - `runtime-world-editor`
  - `behavior-move-push`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/RelationBridge/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs:
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
  - `docs/Path/Service/Gameplay/*relation-bridge*.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Relation/body-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`

## Non-Goals

- 不让 GE 直接写 `GraphEdge`、`BodyMember`、`BodyDirtyTag<TScope>` 或 `BehaviorRequest`。
- 不新增第二套 port 连接权威事实，不新增 EventBus、独立连接缓存或编辑器直连边路径。
- 不把 port 变成 GE 核心模型；port 只是一个具体 GE granted tag 语义。
- 不在本 change 中把 GE 扩展成完整 GAS；stack、immunity、attribute、cost、cooldown、periodic executor、triggered executor 仍需后续独立 OpenSpec。
- 不实现正式装备 socket、复杂多格 prefab、网络同步、连接动画、断开策略、自动拆边或 GE 过期后的 edge 回收。
- 不把 `HardEdgeTag` 改名；刚性组合体仍使用当前 Relation / Body 已批准的 `HardEdgeTag -> RigidBodyScopeTag` 映射。
