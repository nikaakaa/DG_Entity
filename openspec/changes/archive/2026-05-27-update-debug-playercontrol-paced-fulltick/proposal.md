# Change: Debug PlayerControl 按节拍持续推进 Full Tick 联动

## Why
当前 `MovePushDebugPlayerControl` 在玩家输入后通过后续 Unity `Update` 尽快补发少量 Full Tick，让 ready-tick PushRequest 可用，但这更像“补几次 follow-up”，不是“联动链自己按逻辑节拍继续动”。

这次变更先不引入正式逻辑时钟，也不修改核心 TickPipeline。测试场景继续使用 Full Tick，但只要 Move / Push 链路里还有未终结请求，就按配置节拍持续推进，直到链路自然结束。

## What Changes
- 将 Debug PlayerControl 的自动联动推进从固定次数 follow-up 改为 pending-chain runner。
- 玩家输入成功创建 MoveRequest 和首个 auto Full Tick 后，启动 Move / Push 链路 runner。
- runner 只要发现仍有未终结 Move / Push 请求，就按配置间隔创建下一次 Full Tick。
- 默认测试场景使用 `0.5s` Full Tick 链路节拍。
- 不再使用 `3` 次 follow-up 预算作为停止条件；停止条件是没有未终结 Move / Push 请求。
- runner 仍只创建 `TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)`，不直接写 `SimulationTick`、`TickPipelineEvent` 或 `GridPosition`。
- 不改变 Runtime World Editor 手动 `Full Tick` 按钮：点击一次仍只创建一次 Full Tick 请求。

## Impact
- Affected specs: `runtime-debug-console`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs`
  - `Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlayerControlTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
  - `docs/Path/Presentation/debug-player-control-path.md`
