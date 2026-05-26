# Runtime Debug Utility 璺緞

## 鐩殑

Runtime Debug Utility 鏄?Editor / Development Build only 鐨勮皟璇?primitive 闆嗗悎銆傛棫 `RuntimeDebugImGuiConsole`銆乣RuntimeDebugImGuiConsoleAuthoring`銆乣MovePushDebugPlaytestConsole` 鍦烘櫙 UI 宸插垹闄わ紱褰撳墠淇濈暀鐨勬槸鍙敱 Runtime World Editor 鍜屾祴璇曞鐢ㄧ殑闈欐€?helper銆乨ebug request 缁勪欢鍜?debug ECS 绯荤粺銆?
瀹冭В鍐筹細

```text
鍒涘缓 TickDriverRequest
鍒涘缓 RuntimeDebugSpawnGridEntityRequest
鍒涘缓 RuntimeDebugDestroyEntityRequest
鍙妫€鏌?entity / grid / presentation state
閫氳繃 EntityLifecycle 璇锋眰閿€姣?entity
```

瀹冧笉瑙ｅ喅锛?
```text
涓嶄繚鐣欑嫭绔?IMGUI debug console UI
涓嶄繚鐣?MovePushDebugPlaytestConsole UI
涓嶇洿鎺ュ啓 SimulationTick / TickPipelineEvent / PendingDestroy
涓嶇洿鎺ュ垱寤?Presentation entity
涓嶅垱寤?GameObject proxy銆丒ventBus銆佺嫭绔?resolver 鎴栭暱鏈熶簨瀹炵紦瀛?```

## 褰撳墠浠ｇ爜璺緞

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/RuntimeDebugUtility.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/RuntimeDebugConsoleComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugGridEntitySpawnSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeDebugConsoleTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Runtime Debug 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Runtime Debug 代码位于 `Runtime/AOT/Presentation/Debug`，遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Runtime Debug Utility 只通过 `TickDriverRequest` 请求 TickPipeline，不直接写 tick 事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Debug destroy 只通过 `EntityLifecycle.TryRequestDestroy` 创建 `DestroyRequest`，不直接 `DestroyEntity` 或写 `PendingDestroy`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Debug spawn 只创建最小 `GridPosition + GridPresenceTag + StableEntityId` 调试 entity，后续索引和表现仍走现有 Grid / Presentation 链路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Inspection 只读 `BehaviorPresentationNodeView`、`PresentationSource` 和 `PresentationNodeState`，不创建 presentation view 或 presentation entity。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 复用 Runtime Debug Utility 的 tick / destroy / inspection primitive。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 遵守 Runtime Debug Utility 的 tick primitive 边界，不直接写 tick facts。
## 褰撳墠缁勪欢

```text
RuntimeDebugSpawnGridEntityRequest
RuntimeDebugDestroyEntityRequest
RuntimeDebugStableIdCounter
RuntimeDebugFixtureTag
```

## 褰撳墠绯荤粺鍜?helper

```text
RuntimeDebugUtility
RuntimeDebugGridEntitySpawnSystem
RuntimeDebugEntityDestroySystem
```

`RuntimeDebugGridEntitySpawnSystem` 娑堣垂 `RuntimeDebugSpawnGridEntityRequest`锛屽彧鍒涘缓鏈€灏?grid source entity銆俙RuntimeDebugEntityDestroySystem` 杩愯鍦?`TickCommitSystemGroup`锛屾帓鍦?`DeferredDestroySystem` 涔嬪墠锛屾妸 debug destroy request 杞垚 EntityLifecycle 鐨?`DestroyRequest`銆?
## 娴嬭瘯娓呭崟

```text
RuntimeDebugUtilityTests
RuntimeWorldEditorTests
MovePushDebugPlaytestTests
```
## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Runtime Debug 组件、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Runtime Debug 代码位于 `Runtime/AOT/Presentation/Debug`，遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Runtime Debug Utility 只通过 `TickDriverRequest` 请求 TickPipeline，不直接写 tick 事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Debug destroy 只通过 `EntityLifecycle.TryRequestDestroy` 创建 `DestroyRequest`，不直接 `DestroyEntity` 或写 `PendingDestroy`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Debug spawn 只创建最小 `GridPosition + GridPresenceTag + StableEntityId` 调试 entity，后续索引和表现仍走现有 Grid / Presentation 链路。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Inspection 只读 `BehaviorPresentationNodeView`、`PresentationSource` 和 `PresentationNodeState`，不创建 presentation view 或 presentation entity。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 复用 Runtime Debug Utility 的 tick / destroy / inspection primitive。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 遵守 Runtime Debug Utility 的 tick primitive 边界，不直接写 tick facts。
