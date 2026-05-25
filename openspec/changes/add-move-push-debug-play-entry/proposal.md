# Change: 添加 Move/Push 调试播放入口

## Why

当前 Move / Push 已有自动测试闭环，但普通 Play 还不能从 BootStrap 直接进入可点击验证场景。需要补一条热更壳场景入口，让用户可以一键配置并在 Play Mode 中观察 MoveRequest、PushRequest、Commit 和 Presentation 状态。

## What Changes

- 新增 BootStrap 热更壳场景加载器，普通 Play 从 `BootStrap` 跳转到 `MovePushDebug`。
- 新增 Move / Push 调试 IMGUI 面板和场景 helper，用现有 ECS 组件创建测试事实、标准 MoveRequest 和 TickDriverRequest。
- 新增 Editor 菜单 `DG Entity/Debug/Setup Move Push Playtest`，一键修复 BootStrap、测试场景、表现 prefab 和 Build Settings。
- 新增 EditMode 测试和手动验证步骤，确认调试入口不绕过 TickPipeline、Plan Arbitration、Commit 或 Presentation 输入契约。

## Impact

- Affected specs: `runtime-debug-console`, `presentation-layer`, `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/BootStrap`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug`
  - `Client/DG_ECS_Client/Assets/Game/Editor`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Affected docs:
  - `docs/Path/Presentation/runtime-debug-imgui-console-path.md`
  - `docs/Path/Presentation/presentation-layer-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
