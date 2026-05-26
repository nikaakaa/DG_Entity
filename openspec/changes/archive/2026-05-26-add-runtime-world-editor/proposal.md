# Change: 添加 Runtime World Editor

## Why

当前运行时调试入口已经能做 Move / Push playtest，但还不像旧项目 `D:\Unity_Project_1\DG` 的运行时编辑器那样支持在 Play Mode 中直接做布局编辑：选择、框选、palette 放置、复制、移动、删除、保存和加载结构。

这次变更要把 Runtime World Editor 从 MovePush 专用小工具推进为旧 DG 风格的通用布局编辑器骨架，同时继续遵守 DG_Entity 的统一链路边界：删除走 EntityLifecycle，表现走现有 Presentation，调试布局移动只限 debug fixture，不扩展成第二套正式移动系统。

## What Changes

- 新增 `runtime-world-editor` capability，定义 Editor / Development Build only 的通用运行时布局编辑器。
- 第一阶段使用 IMGUI，不引入第三方 UI，不迁移旧项目 `ClientMapWorld`、`network submitter` 或 `RuntimeEffectStore`。
- 支持旧 DG 风格 palette：Blocker、Ball、Conveyor、PortConnector、RotatePivot。
- 支持鼠标 hover、单选、Shift 追加选择、矩形框选、右键上下文菜单、快捷键、ghost preview。
- 支持 selection copy / debug fixture move / delete request。
- 支持 debug layout document 保存、加载和在 hover cell 放置。
- 修正 debug 场景相机：复刻旧 DG 的正交棋盘观感，但对齐当前项目 `PresentationMaterializationSystem` 的 XZ 表现平面。
- `RuntimeDebugConsole` 继续提供 tick / destroy 等底层调试 primitive；Runtime World Editor 在其上提供布局编辑体验。
- 增加 Unity TestFramework EditMode 测试和手动端到端验证步骤。

## Impact

- Affected specs:
  - `runtime-world-editor`
  - `runtime-debug-console`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs`
  - `Client/DG_ECS_Client/Assets/Scenes/Sandbox/MovePushDebug.unity`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs`
- Affected docs:
  - `docs/Goal/Presentation/runtime-world-editor-goal.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
  - `docs/Path/Presentation/runtime-debug-imgui-console-path.md`
  - `docs/Path/Presentation/presentation-layer-path.md`

## Clarifications

- 通用布局编辑器的 `Move Here` 只允许移动带 `RuntimeDebugFixtureTag` 的 debug layout fixture，属于编辑器调试 fixture 重排，不是正式行为移动。
- 正式玩法移动仍必须走 `BehaviorRequest(Move)`、Resolver、Plan、Commit。
- 删除操作只创建 debug destroy request，再进入 EntityLifecycle / DeferredDestroy。
- Layout 文件只描述调试布局输入，不能成为当前 world 权威事实。
- 如果未来需要正式玩家可用移动、撤销、关系编辑、网络同步或权限系统，必须另开 OpenSpec，不在本变更里绕路实现。
