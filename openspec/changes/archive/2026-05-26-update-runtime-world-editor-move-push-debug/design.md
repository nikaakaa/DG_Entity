## Context
Move / Push v1 已经通过标准 `BehaviorRequest`、Resolver、Plan、Commit 和 ready tick PushRequest 运行。缺口在调试入口：旧 MovePush playtest console 是独立 UI，Runtime World Editor 又还停留在旧 palette 和布局 fixture 语义，导致最小业务链路不能在一个入口里验证。

## Goals
- Runtime World Editor 成为 Move / Push 最小手动调试入口。
- 调试 UI 只提交标准行为请求和 tick driver request，不直接写 Move / Push 结果。
- PushBox 在 grid spatial index 中必须先是 blocker，再由 `PushableTag` 表达可推动。
- 删除旧场景 UI 分叉，只保留可复用的静态 debug utility。
- 保持当前 v1 分 tick 推箱语义，不做 Actor 跟随箱子的 PushBackfill。

## Non-Goals
- 不做 GE。
- 不做正式 tile。
- 不做 MovementPermission。
- 不新增 EventBus、独立 motion queue、独立 presentation proxy 或绕过 TickPipeline 的入口。

## Decisions
- `RuntimeWorldEditorEntityKind.Ball` 作为旧布局兼容名解析为 `PushBox`，保存新布局时写 `PushBox`。
- `Actor`、`PushBox`、`Wall` 作为 development-only debug fixture 可以在创建时写入最小 body membership，用于让 Move / Push resolver 能读到刚摆放的实体。
- `Move selected` 使用 Runtime World Editor 自己的 debug runtime id 创建 `BehaviorRequest(Move)`，request sequence 从当前 ECS world 中同 runtime id 的请求递增。
- `Full Tick` 使用 `ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation`，`Presentation Tick` 使用 `ActiveGameplay | AdvanceSimulation`，`Cleanup Tick` 使用 `Cleanup`。
- 旧 IMGUI console 的 helper 迁移为纯静态 `RuntimeDebugUtility`，不保留旧 MonoBehaviour UI。

## Risks / Trade-offs
- 直接创建 debug body membership 是一个调试 fixture 写入，不是正式 gameplay 写入；Path 文档必须标注它仅限 Runtime World Editor 的最小调试切片。
- 删除旧 UI 类会让历史场景上对应 MonoBehaviour 变成 missing script；setup 菜单需要清理 missing scripts。

## Manual Verification
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 用 Runtime World Editor 放置 `Actor(0,0)`、`PushBox(1,0)`。
4. 选中 Actor，点 `Move Right`，确认只出现标准 MoveRequest，实体不移动。
5. 点 `Full Tick` 一次，确认 MoveRequest terminal 为 `PushRequestCreated`，出现 PushRequest，Actor 和 PushBox 都不动。
6. 再点 `Full Tick` 一次，确认 PushBox 从 `(1,0)` 到 `(2,0)`，Actor 仍在 `(0,0)`。
7. 用 `Wall(1,0)` 替代 PushBox，确认 MoveRequest blocked。
8. Actor 前方留空，确认 Full Tick 后 Actor 到 `(1,0)`。
9. 全程确认没有 GE、没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit。
