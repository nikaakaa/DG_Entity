# Change: Add Body Source Grant Foundation

## Why

当前 `BodySourceTag<TScope>` 已经是多 scope Body 的正式成员资格事实，但外部来源只有 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 这种最终命令。随着 GE tag、debug fixture、authoring、port 组合和后续玩法状态都可能让同一个 entity 进入 `RigidBodyScopeTag` 或 `HealthBodyScopeTag`，直接 revoke 最终 BodySource 会误删其它来源，形成新的分裂链路。

需要新增一个小的 BodySource grant 基座，让不同来源先贡献“某 entity 应进入某 Body scope”的意图，再由统一 resolution 决定是否提交 Relation Protocol declare / revoke。这样 `Body<TScope>` 仍由 Relation Body lifecycle 生成，GE / GameplayTag 只能通过 adapter 影响 source 或 edge 请求。

## What Changes

- 新增 scoped `BodySourceGrant<TScope>` / grant request / release request 语义，用于表示多来源贡献，不直接替代 `BodySourceTag<TScope>`。
- 新增 scoped BodySource grant resolution：同一 entity 只要还有任意有效 grant，就保持对应 `BodySourceTag<TScope>`；最后一个 grant 消失时才提交 revoke。
- 保留 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 作为 Relation Protocol 底层命令，但把 GE / debug / authoring 等高层入口收口到 grant，而不是直接抢写最终 source。
- 新增或迁移共享 GameplayTag 抽象目录：`Service/Gameplay/Tag` 只放 `GameplayTagId`、`OwnedGameplayTag`、`GameplayTagViewQuery` 等通用 tag 类型与查询，不放具体玩法 marker。
- 新增 Gameplay RigidBody / HealthBody relation adapter：读取 `OwnedGameplayTag` 中的精确 tag，例如 `BodySource.Rigid` / `BodySource.Health`，提交对应 scope 的 grant / release 输入。
- 明确 port 只是上层应用 marker：`Port.Right` / `Port.Left` 这类 tag 由 RigidBody relation adapter 当作 edge marker 消费并翻译成 `HardEdgeTag` graph request，不新增并列的 Port relation 层。
- 明确 edge 仍按 Relation Graph 语义处理：`HardEdgeTag` 合并 `RigidBodyScopeTag`，`HealthEdgeTag` 合并 `HealthBodyScopeTag`。
- 新增同 tick 编排要求：GE view rebuild、Gameplay relation adapters、Relation Protocol command/lifecycle、Behavior resolver/movement 的顺序必须让同 tick 的 GE body source / upper-level edge marker 变化能在 Behavior 读取前落地。
- 为 Movement 引入语义读取方向：`Movement.TranslationLocked`、`Movement.Pushable` 等应通过 Movement query 读取 GE view 或兼容旧事实，不再把 `PushableTag` 当作长期唯一语义。
- 更新 runtime folder layout，新增 `Service/Gameplay/Relation/RigidBody` 与 `Service/Gameplay/Relation/HealthBody`，其中 RigidBody adapter 消费 source marker 与当前 port edge marker，不再新增 `PortBridge` 并列层。

## Impact

- Affected specs:
  - `relation-protocol`
  - `relation-body`
  - `gameplay-effect`
  - `gameplay-pipeline-contract`
  - `behavior-move-push`
  - `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Components/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/Systems/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - Path docs under `docs/Path/Domain/Relation`、`docs/Path/Service/Gameplay`、`docs/Path/Service/Behavior`、`docs/Path/Presentation`

## Out Of Scope

- 不实现 Attribute、Damage、Heal、Cost、Cooldown、Granted Ability 或 GameplayCue。
- 不把 GE core 改成知道 `RigidBodyScopeTag` / `HealthBodyScopeTag`。
- 不让 GameplayTag 直接写 `BodySourceTag<TScope>`、`BodyMember`、`GraphEdge` 或 `GridPosition`。
- 不移除现有 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 底层命令。
- 不在当前 RuntimeWorldEditor layout GE generic change 中实现本基座；两个 change 需要保持独立。
