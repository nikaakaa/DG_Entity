## Context
Move / Push v1 的业务链路已经存在，Runtime World Editor 可以摆 `Actor / PushBox / Wall` 并通过按钮发 Move request。新的缺口不是规则系统，而是一个最小玩家式输入桥：让调试场景里挂上 PlayerControl 后，可以用键盘驱动 Actor。

## Goals
- 用最小 Debug PlayerControl 验证 Move / Push 手感。
- 输入层只创建标准 `BehaviorRequest(Move)` 和可选 Full Tick request。
- 继续复用 Runtime World Editor 创建的 `Actor / PushBox / Wall` 调试 fixture。
- 保证 Actor 的真实位移只来自现有 Behavior / Plan / Commit。

## Non-Goals
- 不实现正式 tile。
- 不实现 GE。
- 不实现 MovementPermission。
- 不实现 Input System package 依赖。
- 不实现连续移动、按住重复、动画、相机跟随或正式玩家系统。

## Decisions
- `MovePushDebugPlayerControl` 放在 `Presentation/Debug/MonoBehaviours`，并用 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 限定为调试入口。
- 第一版控制目标通过 ECS 查询选择：优先使用显式 `ControlledActor`；未设置时选择当前 World 中第一个 `RuntimeWorldEditorEntityMetadata.Kind == Actor` 且满足 `CanCreateMoveRequest` 的实体。
- 输入映射使用 UnityEngine `Input.GetKeyDown`：方向键和 WASD。
- 默认 `AutoFullTickAfterMove = true`，便于用户按一下键就能看到 Move / Push 业务链路前进一步；测试仍覆盖关闭自动 tick 时只创建 Move request。
- 控制器创建 Move request 后只调用 `RuntimeWorldEditorUtility.CreateFullTickRequest`，不直接写 tick fact 或移动结果。
- Setup 菜单只把 PlayerControl 挂到现有 `MovePushDebugConsole` 调试对象，不新增正式 gameplay 对象。

## Risks / Trade-offs
- 自动 Full Tick 会让“按键”同时创建 request 和驱动 pipeline，看起来比按钮调试更像玩家输入；Path 和测试必须说明它仍然只是创建 `TickDriverRequest`，结果仍由 pipeline 产生。
- 自动选择第一个 Actor 适合最小调试，但不适合正式多玩家或多可控实体；正式选择规则后续单独 OpenSpec。

## Manual Verification
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 用 Runtime World Editor 放置 `Actor(0,0)`。
4. 确认 `MovePushDebugConsole` 上有 `MovePushDebugPlayerControl`，且 `AutoFullTickAfterMove` 打开。
5. 按 `D` 或右方向键，确认 Actor 通过标准 Full Tick 到 `(1,0)`。
6. 放置 `PushBox(2,0)`，再按 `D`，确认第一下让 MoveRequest terminal 为 `PushRequestCreated` 且箱子不动。
7. 再按 `D` 或点 Full Tick，确认 PushBox 从 `(2,0)` 到 `(3,0)`，Actor 按当前 v1 语义不跟随箱子补位。
8. 用 `Wall` 替代 PushBox，确认按方向键后 MoveRequest blocked。
9. 全程确认没有 GE、没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit。
