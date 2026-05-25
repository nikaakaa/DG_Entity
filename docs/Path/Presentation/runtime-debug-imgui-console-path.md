# Runtime Debug IMGUI Console 路径

## 目的

Runtime Debug IMGUI Console 是 Editor / Development Build only 的运行时调试入口。

它解决：

```text
Play Mode 中快速创建最小 grid 调试 entity
Play Mode 中通过 MovePushDebug 创建 Move / Push 最小 playtest 事实
Play Mode 中发起 tick 管线请求
Play Mode 中查看 entity、Grid、node view 和 node presentation 状态
Play Mode 中通过 EntityLifecycle 请求销毁 entity
```

它不解决：

```text
不做正式玩家 UI
不引入第三方 Dear ImGui / ImGui.NET
不编辑 Tree / Graph / BehaviorRuntime
不直接写 SimulationTick / TickPipelineEvent / PendingDestroy
不直接创建 Presentation entity
不创建 GameObject proxy、EventBus、独立 resolver 或长期事实缓存
不新增第二套表现 proxy 或 debug-only 渲染路径
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/RuntimeDebugConsoleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugGridEntitySpawnSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Authoring/RuntimeDebugImGuiConsoleAuthoring.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugScenario.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestConsole.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestInspection.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/MovePushDebugPlaytestComponents.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeDebugConsoleTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Runtime Debug 组件、系统、MonoBehaviour 和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Runtime Debug 代码位于 `Runtime/AOT/Presentation/Debug`，遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：IMGUI 面板只通过 `TickDriverRequest` 请求 Cleanup / ActiveGameplay / Commit 管线，不直接写 tick 事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Debug destroy 只通过 `EntityLifecycle.TryRequestDestroy` 创建 `DestroyRequest`，不直接 `DestroyEntity` 或写 `PendingDestroy`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Debug spawn 只创建最小 `GridPosition + GridPresenceTag + StableEntityId` 调试 entity，后续索引和表现仍走现有 Grid / Presentation 链路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：MovePushDebug playtest 只创建最小 `RigidBodyScopeTag` body / member owner 测试事实，供已批准 Move / Push resolver 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：MovePushDebug 的 `Move Right` 只创建标准 `BehaviorRequest(Move)` 和 `MoveDirection`，`Full Tick` 只创建 `TickDriverRequest`，行为结果仍由 Move / Push 链路提交。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：面板只读 `BehaviorPresentationNodeView`、`PresentationSource` 和 `PresentationNodeState`，不创建 presentation view 或 presentation entity。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 复用 Runtime Debug IMGUI Console 的 debug destroy request 边界，不创建第二套销毁调试入口。

## 当前组件

```text
RuntimeDebugSpawnGridEntityRequest
RuntimeDebugDestroyEntityRequest
RuntimeDebugStableIdCounter
RuntimeDebugFixtureTag
```

这些组件只在 `UNITY_EDITOR || DEVELOPMENT_BUILD` 下编译。

## 当前系统

```text
RuntimeDebugGridEntitySpawnSystem
RuntimeDebugEntityDestroySystem
RuntimeDebugImGuiConsole
RuntimeDebugImGuiConsoleAuthoring
MovePushDebugScenario
MovePushDebugPlaytestConsole
MovePushDebugPlaytestInspection
MovePushDebugPlaytestSetup
```

`RuntimeDebugGridEntitySpawnSystem` 消费 `RuntimeDebugSpawnGridEntityRequest`，创建一个 source entity，并写入：

```text
GridPosition
GridPresenceTag
StableEntityId
可选 GridBlockerTag
可选 RuntimeDebugFixtureTag
```

`RuntimeDebugEntityDestroySystem` 消费 `RuntimeDebugDestroyEntityRequest`，调用：

```text
EntityLifecycle.TryRequestDestroy(EntityManager, target, "RuntimeDebug", out _)
```

`RuntimeDebugImGuiConsole` 使用 Unity IMGUI / `OnGUI` 绘制面板。按钮只创建请求或读取当前 ECS 状态。

`MovePushDebugScenario` 是本 change 批准的 playtest helper。它可以创建 actor / box / blocker 的最小 Grid、Pushable 和 RigidBody 测试事实，但不能直接写移动结果、Presentation view、Presentation state、SimulationTick 或 TickPipelineEvent。
`MovePushDebugPlaytestInspection` 只读当前 ECS 状态，把 actor / box / blocker、MoveRequest、PushRequest、ready tick、terminal result、BehaviorPresentationNodeView 和 PresentationNodeState 翻译为面板上的下一步与 PASS / WAIT。它不写 GridPosition、不创建请求、不创建 Presentation entity。

## 当前流程

```text
IMGUI Spawn 按钮
-> RuntimeDebugSpawnGridEntityRequest
-> RuntimeDebugGridEntitySpawnSystem
-> GridPosition + GridPresenceTag + StableEntityId source entity
-> 后续 TickEnd 授权
-> BehaviorPresentationNodeEmissionSystem
-> BehaviorPresentationNodeView
-> PresentationMaterializationSystem
-> PresentationSource / PresentationNodeState
```

```text
IMGUI Tick 按钮
-> TickDriverRequest
-> SimulationTickDriverSystem
-> TickPipelineRequest
-> SimulationTickSystem
-> TickPipelineEvent
```

```text
MovePushDebug Setup Push Box
-> GridPosition + GridPresenceTag + GridBlockerTag + StableEntityId
-> PushableTag(box)
-> BodyTag / BodyTag<RigidBodyScopeTag> + BodyMember + BodyMemberOwner<RigidBodyScopeTag>
-> Presentation tick
-> BehaviorPresentationNodeEmissionSystem
-> BehaviorPresentationNodeView
-> PresentationMaterializationSystem
-> PresentationSource / PresentationNodeState
```

```text
MovePushDebug Move Right / Full Tick
-> BehaviorRequest(Move) + MoveDirection
-> TickDriverRequest
-> 现有 TickPipeline / BehaviorVm / Plan Arbitration / Commit
-> BehaviorPresentationNodeEmissionSystem
-> PresentationMaterializationSystem
```

```text
MovePushDebug 验收向导
-> MovePushDebugPlaytestInspection 只读 ECS 状态
-> 面板显示下一步、预期结果、PASS / WAIT
-> 用户按提示点击 Move Right / Full Tick
-> 结果仍由现有 TickPipeline / Behavior / Presentation 链路产生
```

```text
IMGUI Request Destroy 按钮
-> RuntimeDebugDestroyEntityRequest
-> RuntimeDebugEntityDestroySystem
-> EntityLifecycle.TryRequestDestroy
-> DestroyRequest
-> DeferredDestroySystem 在 Cleanup 阶段标记 PendingDestroy 并延迟销毁
```

## 设计边界

```text
Runtime Debug Console 是调试工具，不是正式 gameplay spawn 或编辑入口
IMGUI 层不直接创建 source entity，只创建 RuntimeDebug*Request
IMGUI 层不直接写 GridPosition、SimulationTick、PendingDestroy 或 Presentation state
RuntimeDebug spawn 只写最小 Grid 调试事实，不创建 Tree / Graph / Body / BehaviorRuntime / Presentation view
MovePushDebug setup 只作为 playtest fixture 写最小 Body / Pushable 测试事实，不作为正式实体创建协议
MovePushDebug action 只创建标准 BehaviorRequest / TickDriverRequest，不写 GridPosition 移动结果
Debug destroy 不直接 DestroyEntity
Inspector 每次绘制读取当前 ECS 状态，不维护权威 snapshot cache
MovePushDebugPlaytestInspection 只读 ECS 状态，只把状态翻译成用户可理解的下一步和验收结果
可见节点必须来自 `BehaviorPresentationNodeView -> PresentationMaterializationSystem`，不能新增 GameObject proxy 或 debug-only 渲染路径
```

第一版允许 Development-only debug spawn 写 `GridPosition + GridPresenceTag + StableEntityId`，但该路径只用于调试从 Grid 到 node presentation 的最小链路，不代表正式实体创建协议。

## 当前问题

```text
普通 RuntimeDebugConsole 没有移动 entity 的 debug request
没有 Tree / Graph / Body / BehaviorRuntime 编辑能力
没有历史记录或多帧 diff
World 选择第一版依赖 DefaultGameObjectInjectionWorld
```

## 下一步

```text
1. 如需移动调试 entity，单独设计 debug move request 或复用已批准 Behavior Commit 路径。
2. 如需 Relation / Body 调试编辑，按各自 public request protocol 单独 OpenSpec。
3. 如需历史记录，单独设计只读 trace / snapshot，不作为权威事实来源。
```

## 测试清单

```text
RuntimeDebugSpawnGridEntity_CreatesGridPresenceEntity
RuntimeDebugSpawnGridEntity_AssignsStableEntityId
RuntimeDebugSpawnGridEntity_ConsumesRequest
RuntimeDebugSpawnGridEntity_DoesNotWriteRelationBodyBehaviorOrPresentationFacts
RuntimeDebugDestroyEntity_CreatesDestroyRequestThroughEntityLifecycle
RuntimeDebugDestroyEntity_SkipsPendingDestroyTarget
RuntimeDebugDestroyEntity_DoesNotDestroyTargetDirectly
RuntimeDebugTickButton_CreatesTickDriverRequest
RuntimeDebugInspector_ReadsPresentationNodeStateWithoutWritingFacts
MovePushDebugPlaytest_SetupMenu_ConfiguresPresentationCatalogThroughSubScene
MovePushDebugPlaytest_MoveRight_CreatesStandardMoveRequestWithoutMovingActor
MovePushDebugPlaytest_FullTick_CreatesTickDriverRequestOnly
MovePushDebugPlaytest_Inspection_GuidesPushBoxFlowWithoutWritingFacts
MovePushDebugPlaytest_Inspection_GuidesBlockedFlow
```

## 手动端到端验证

```text
1. 在测试场景挂载 RuntimeDebugImGuiConsoleAuthoring。
2. 进入 Play Mode，确认 IMGUI 面板显示 World 名称和 SimulationTick。
3. 输入 grid x / y，点击 Spawn。
4. 点击 Active Step 或 Cleanup，让现有 TickPipeline 运行。
5. 在面板中搜索或选择新 source entity，确认显示 GridPosition + GridPresenceTag + StableEntityId。
6. 配置 PresentationPrefabCatalogAuthoring 和 node prefab 后，推进 ActiveGameplay / Commit / Cleanup tick。
7. 确认 source entity 获得 BehaviorPresentationNodeView。
8. 确认面板显示指向该 source 的 PresentationSource / PresentationNodeState。
9. 点击 Request Destroy，确认只产生 DestroyRequest，并由 Cleanup 流程进入 PendingDestroy / 延迟销毁。
10. 确认过程中没有直接创建 Tree / Graph / Body / BehaviorRuntime / Presentation entity 的调试绕路。
11. 运行 `DG Entity/Debug/Setup Move Push Playtest`，确认 `MovePushDebug` 通过 `MovePushDebugPresentationSubScene` 持有 `PresentationPrefabCatalogAuthoring`，而不是在主场景中保留一份普通 catalog 摆设。
12. Play `BootStrap` 后进入 `MovePushDebug`，面板应显示“1. 选择一个测试场景 / 2. 下一步 / 3. 执行动作 / 4. 验收状态”。
13. 点击 `推箱子`，等待或点击 `刷新可视化 tick`，直到验收状态显示“可见 node 来自 Presentation”。
14. 点击 `Move Right`，确认验收状态显示已创建标准 MoveRequest。
15. 点击一次 `Full Tick`，确认面板显示第一帧只创建 PushRequest，actor 和 box 不直接移动。
16. 再点击一次 `Full Tick`，确认面板显示 box 通过自己的 PushRequest 移动到 `(2, 0)`。
17. 直接点击 `被阻挡` 重置到 blocked 场景，再点 `Move Right` 和 `Full Tick`，确认面板显示 request blocked 且 actor 留在 `(0, 0)`。
18. `Cleanup Tick` 只用于推进清理管线，不是清空当前测试场景；切换场景按钮会重建测试 fixture。
```
