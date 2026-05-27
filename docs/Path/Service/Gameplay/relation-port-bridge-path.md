# GE Port Relation Bridge 路径

## 目的

GE Port Relation Bridge 是 `Service/Gameplay/RelationBridge` 下的批准翻译点，用于把 GE granted tag 派生出的方向 port 状态翻译成 Relation Protocol graph edge create request。

它解决：

```text
Port GE spec
-> GameplayEffectApplyRequest
-> ActiveGameplayEffect
-> OwnedGameplayTag
-> GameplayRelationPortBridgeSystem
-> RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()
-> GraphLifecycleSystem
-> GraphEdge + HardEdgeTag
-> RigidBodyLifecycleSystem
-> Body<RigidBodyScopeTag>
```

它不把 port 做成 GE 核心模型，不直接写 `GraphEdge`、`BodyMember`、`BodyDirtyTag<TScope>`、`GridPosition`、`BehaviorRequest` 或 Presentation state。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Effect/Components/GameplayTagViewQuery.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Port/GameplayPortCatalog.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/RelationBridge/GameplayRelationPortBridgeSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayEffectTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayRelationPortBridgeTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：bridge、port catalog 与 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：bridge 代码位于 `Service/Gameplay/RelationBridge`，port 具体玩法 catalog 位于 `Service/Gameplay/Port`，遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：bridge 只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 时扫描和提交 request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：bridge 是 GE view 到 Relation Protocol command 的 adapter，不拥有权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：bridge 只读 `OwnedGameplayTag`，并通过 `GameplayTagViewQuery` 做精确 tag 查询。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：bridge 通过 `RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()` 提交 Graph create request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：bridge 读取当前可用 `GraphEdge + HardEdgeTag`，避免同一 unordered endpoint pair 重复创建。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：bridge 只创建 HardEdge request，组合体仍由 Rigid Body lifecycle 根据 `HardEdgeTag` 合并。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：手动验证入口通过 Runtime World Editor 施加 port GE，而不是编辑器直接写 Graph。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：端到端验证要求 GE port 组合体仍走 Move / Push 的标准 resolver、movement、plan 和 commit 链路。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Pipeline contract 依赖本路径作为 GE relation tag / intent 到 Relation Protocol command 的已落地 adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 port GE 调试入口依赖本路径在后续 ActiveGameplay tick 中把 GE port view 翻译为正式 Relation request。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 的 GE port 组合体 E2E 验证依赖本路径生成 HardEdge，再由 Body lifecycle 形成 `Body<RigidBodyScopeTag>`。

## 当前 port catalog

```text
GameplayPortTagIds.Right
GameplayPortTagIds.Down
GameplayPortTagIds.Left
GameplayPortTagIds.Up

GameplayPortEffectSpecIds.Right
GameplayPortEffectSpecIds.Down
GameplayPortEffectSpecIds.Left
GameplayPortEffectSpecIds.Up
```

`PortEffectSpecRegistration.Register()` 注册四个无限 duration 的普通 GE spec，每个 spec 只授予一个方向 port tag，不包含 modifier，不创建 behavior request，不写 Relation / Body / Grid。

## 当前匹配规则

```text
A 有 Port.Right，B 在 A + (1, 0)，B 有 Port.Left -> HardEdge(A, B)
A 有 Port.Left，B 在 A + (-1, 0)，B 有 Port.Right -> HardEdge(A, B)
A 有 Port.Up，B 在 A + (0, 1)，B 有 Port.Down -> HardEdge(A, B)
A 有 Port.Down，B 在 A + (0, -1)，B 有 Port.Up -> HardEdge(A, B)
```

Bridge 扫描当前带 `OwnedGameplayTag + GridPosition + GridPresenceTag` 的可用 entity，按 entity id 稳定排序。创建请求前会检查：

```text
endpoint 可用
两端相邻
方向互补
当前没有可用 GraphEdge + HardEdgeTag 连接同一 unordered endpoint pair
当前没有 pending GraphCreateRequest + HardEdgeTag 连接同一 unordered endpoint pair
```

## 当前 Tick 节奏

当前 `GraphLifecycleSystem` 在 `TickDomainSystemGroup`，`GameplayEffectSystemGroup` 在 `TickServiceSystemGroup`，因此完整链路需要至少两个 ActiveGameplay tick：

```text
Tick N:
GameplayEffectApplySystem
-> GameplayEffectViewRebuildSystem
-> GameplayRelationPortBridgeSystem
-> 产生 GraphCreateRequest + HardEdgeTag

Tick N+1:
GraphLifecycleSystem
-> GraphEdge + HardEdgeTag
-> TickEnd Graph incident / Rigid Body lifecycle
-> Body<RigidBodyScopeTag> 合并
```

这不是第二套队列；只是现有 TickPipeline 分组顺序的结果。测试和手动验证都固定为先确认 GE view / GraphCreateRequest，再推进一次 Full Tick 让 Graph / Body 落地。

## 设计边界

Bridge 可以读：

```text
TickPipelineEvent
OwnedGameplayTag
GridPosition
GridPresenceTag
GraphEdge
HardEdgeTag
GraphCreateRequest
EntityLifecycle.CanUse
```

Bridge 可以写：

```text
GraphCreateRequest + HardEdgeTag request entity
```

Bridge 不能写：

```text
GraphEdge
BodyMember
BodyDirtyTag<TScope>
GridPosition
BehaviorRequest
Presentation state
persistent port connection cache
```

## 当前未实现

```text
GE 过期后的自动断边
port provenance / edge ownership
多格 prefab / 装备 socket
连接动画
性能索引或增量扫描
网络同步
```

这些能力需要独立 OpenSpec。

## 测试清单

```text
PortGameplayEffectApply_GrantsOwnedPortTag
PortGameplayEffectApply_DoesNotCreateRelationBodyOrBehaviorFacts
PortGameplayEffectApply_WaitsWithoutActiveGameplay
GameplayTagViewQuery_ExactTagDoesNotMatchParentLikeTag
Bridge_RightLeftAdjacentCreatesHardEdgeRequestOnly
Bridge_MatchesAllCardinalComplementaryDirections
Bridge_NonAdjacentPortsDoNotCreateRequest
Bridge_NonComplementaryPortsDoNotCreateRequest
Bridge_MissingGridPresenceDoesNotCreateRequest
Bridge_PendingDestroyEndpointDoesNotCreateRequest
Bridge_ExistingHardEdgePreventsDuplicateRequest
Bridge_PendingHardEdgeRequestPreventsDuplicateRequest
ApplyPortGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly
Inspection_ReadsOwnedPortTagsAndHardEdgesWithoutWritingFacts
GePortBridgeCompositeMovesTogetherThroughStandardMovePushPipeline
GePortBridgeCompositeMoveBlockedByWall
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. Runtime World Editor 放置 `Actor(0,0)` 与 `PushBox(1,0)`。
4. 选中 Actor，点击 `Apply Port Right GE`。
5. 选中 PushBox，点击 `Apply Port Left GE`。
6. 点击 `Full Tick`，确认 selected inspection 中 owned port tag 出现；此 tick 可产生 GraphCreateRequest。
7. 再点击 `Full Tick`，确认 hard edge 数量增加，Rigid Body 合并。
8. 选中 Actor，点击 `Move Right`，再点击 `Full Tick`。
9. 确认 Actor 到 `(1,0)`，PushBox 到 `(2,0)`，且没有通过 PushRequest 伪装组合体移动。
10. 在组合体前方放 `Wall(2,0)`，重复移动，确认 Actor / PushBox 都不移动，MoveRequest blocked。
11. 全程确认 Runtime World Editor 没有直接写 `GraphCreateRequest`、`GraphEdge`、`BodyMember`、`GridPosition` 或 `BehaviorRequest` 之外的 Move button 标准请求。
```
