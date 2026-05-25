# Change: 增加运行时 IMGUI 调试控制台

## Why

当前 ECS 行为、Grid、Presentation 链路还在快速确定边界，但调试时已经需要在 Play Mode 中创建少量测试 entity、推进 tick、查看组件和表现状态。直接在临时代码里散落 `EntityManager.CreateEntity` 或手改事实，容易把调试入口变成未批准的平行系统。

需要一个 Development-only 的 IMGUI 调试控制台，把“加测试 entity、查信息、发 tick、请求销毁”收敛到明确的调试入口，并继续尊重 TickPipeline、EntityLifecycle 和 Presentation 只消费 view / cue 的边界。

## What Changes

- 新增 Runtime Debug Console 能力，第一版使用 Unity IMGUI / `OnGUI`，不引入第三方 IMGUI 包。
- 新增 Development-only 的 IMGUI 面板，用于选择 World、查看 tick、筛选 entity、查看关键组件摘要。
- 新增 `RuntimeDebugSpawnGridEntityRequest`，通过调试系统创建带 `GridPosition + GridPresenceTag + StableEntityId` 的测试 entity。
- 新增 `RuntimeDebugDestroyEntityRequest`，通过 `EntityLifecycle.TryRequestDestroy` 请求销毁目标 entity。
- IMGUI 面板的 tick 按钮只创建 `TickDriverRequest`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。
- 第一版只支持 grid node 调试实体，不创建 Tree / Graph / Body / BehaviorRuntime / Presentation entity。
- 第一版只读展示 `BehaviorPresentationNodeView`、`PresentationSource`、`PresentationNodeState` 等表现链路状态，不直接创建 presentation view 或 presentation entity。
- 调试能力只在 Editor 或 Development Build 可用，普通发布包不启用。

## Impact

- Affected specs: `runtime-debug-console`
- Affected docs:
  - `docs/Path/Presentation/runtime-debug-imgui-console-path.md`
  - `docs/Path/Infrastructure/Tick/simulation-tick-path.md`
  - `docs/Path/Infrastructure/Destroy/deferred-destroy-path.md`
  - `docs/Path/Presentation/presentation-layer-path.md`
  - `docs/Path/Build/runtime-folder-layout-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/RuntimeDebugConsoleComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugGridEntitySpawnSystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Authoring/RuntimeDebugImGuiConsoleAuthoring.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeDebugConsoleTests.cs`
- Validation:
  - Unity EditMode tests for debug spawn / destroy / tick request / read-only inspection boundaries
  - Manual Play Mode validation with IMGUI panel
  - Path dependency checker
  - `openspec validate add-runtime-debug-imgui-console --strict --no-interactive`
