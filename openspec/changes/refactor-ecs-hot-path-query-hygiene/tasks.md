## 1. 准备与边界确认

- [x] 1.1 阅读本 change 的 `proposal.md`、`design.md` 和 `tasks.md`。
- [x] 1.2 确认用户批准后再进入实现阶段。
- [x] 1.3 阅读 `ScopedBodySourceDirtySystem.cs`，记录当前 source / body / dirty query 创建点。
- [x] 1.4 阅读 `ScopedBodyLifecycleSystem.cs`，记录当前 source / body / edge / dirty / owner-index-dirty query 创建点。
- [x] 1.5 阅读 `ScopedBodyMemberOwnerIndexSystem.cs`，记录当前 owner / body / dirty query 创建点。
- [x] 1.6 阅读 Movement reducer / solve / plan build / MovePush downstream 系统，记录 `SimulationTick` 和候选 query 创建点。
- [x] 1.7 确认本 change 不实现 Body 局部 rebuild、不调整系统顺序、不新增分帧调度器。

## 2. Relation Body 测试

- [x] 2.1 增加或复用 EditMode 测试：`RigidBodySourceDirtySystem` 在 source coverage mismatch 时仍标记 dirty。
- [x] 2.2 增加或复用 EditMode 测试：`RigidBodySourceDirtySystem` 在稳定 coverage 下不标记 dirty。
- [x] 2.3 增加或复用 EditMode 测试：`RigidBodyLifecycleSystem` 仍处理 merge。
- [x] 2.4 增加或复用 EditMode 测试：`RigidBodyLifecycleSystem` 仍处理 split。
- [x] 2.5 增加或复用 EditMode 测试：`RigidBodyMemberOwnerIndexSystem` rebuild 后 owner 正确。
- [x] 2.6 增加测试或断言：Relation Body 热路径系统不在 helper 中重复创建 dirty marker query。

## 3. Movement Consequence 测试

- [x] 3.1 增加或复用 EditMode 测试：Movement reducer 同 tick 同向 contribution 输出不变。
- [x] 3.2 增加或复用 EditMode 测试：Movement solve blocker / pushable 结果不变。
- [x] 3.3 增加或复用 EditMode 测试：Plan build 的 source association 与 terminal 时机不变。
- [x] 3.4 增加或复用 EditMode 测试：MovePush blocked-by-pushable 多 source / 多 blocker 场景仍正确 dedupe PushRequest。
- [x] 3.5 增加测试或断言：MovePush downstream 同一 update 新建 PushRequest 后，后续 dedupe 可见该 request。

## 4. Relation Body 实现

- [x] 4.1 在 `ScopedBodySourceDirtySystem<TScope>` 中缓存 tick / source / body / dirty marker queries。
- [x] 4.2 在 `ScopedBodySourceDirtySystem<TScope>` 中移除 `HasCoverageMismatch` 内的一次性 `CreateEntityQuery`。
- [x] 4.3 在 `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 中缓存 dirty / source / body / edge / owner-index-dirty queries。
- [x] 4.4 在 `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 中复用缓存 query 清理 dirty tag 和标 owner-index dirty。
- [x] 4.5 在 `ScopedBodyMemberOwnerIndexSystem<TScope>` 中缓存 owner / body / dirty marker queries。
- [x] 4.6 确认 Relation Body 输出的 `BodyMember`、Body lifecycle event、`BodyMemberOwner<TScope>` 与现有测试语义一致。

## 5. Movement Consequence 实现

- [x] 5.1 在 Movement reducer / solve / plan build 系统中缓存 `SimulationTick` query 和主要 subject query。
- [x] 5.2 把 `ReadSimulationTick` 改为复用缓存 query 或每个 update 一次读取后传参。
- [x] 5.3 在 `BehaviorMovePushBlockedByPushableSystem` 中缓存 solve outcome query、push request dedupe query、SimulationTick query。
- [x] 5.4 在 MovePush downstream 中把 PushRequest dedupe 候选预收集到当前 update 的 NativeList。
- [x] 5.5 新建 PushRequest 后同步追加到当前 dedupe 候选，保证同 update 后续 source 可见。
- [x] 5.6 确认 ready tick、dedupe key、causality sample、trace 和 source terminal 语义不变。

## 6. Graph / Grid 基础卫生

- [x] 6.1 在 `GraphLifecycleSystem` 中缓存 create / retag / destroy request queries。
- [x] 6.2 在 `GraphIncidentIndexBuildSystem` 中缓存 incident buffer query 和 graph edge query。
- [x] 6.3 在 `GraphIncidentIndexDirtyFromDestroySystem` 中缓存 destroy event query 和 graph edge query。
- [x] 6.4 在 `GridSpatialIndexBuildSystem` 中缓存 grid input query。
- [x] 6.5 检查 `GraphIncidentIndexDirty` / `GridSpatialIndexDirty` helper 是否仍被热路径重复调用；必要时让调用系统使用缓存 dirty query。

## 7. 文档更新

- [x] 7.1 更新 `docs/Path/Domain/Relation/body-path.md`，记录 query hygiene 只改变实现习惯，不改变 Body dirty / lifecycle 语义。
- [x] 7.2 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，记录 Movement consequence query / dedupe 候选复用。
- [x] 7.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，说明本 change 不改变 TickPipeline 授权和系统顺序。

## 8. 验证

- [x] 8.1 运行 `openspec validate refactor-ecs-hot-path-query-hygiene --strict --no-interactive`。
- [x] 8.2 通过 UnityMCP 运行 EditMode 测试 `BodyLifecycleSystemTests`，禁止 batchmode。
- [x] 8.3 通过 UnityMCP 运行 EditMode 测试 `BehaviorMovePushTests`，禁止 batchmode。
- [x] 8.4 通过 UnityMCP 运行 EditMode 测试 `BehaviorConsequencePlanTests`，禁止 batchmode。
- [x] 8.5 通过 UnityMCP 运行 EditMode 测试 `MovePushDebugPlaytestTests` 或同等端到端测试，禁止 batchmode。
- [ ] 8.6 手动端到端验证：在 `MovePushDebug` 中使用同一 layout 对比 tick 高峰，确认 `RigidBodySourceDirtySystem`、Movement reducer / solve / downstream 的 profiler marker 不因 query 创建和 dedupe 重复扫描产生额外高峰。
- [ ] 8.7 手动端到端验证：连续多次 Move / Push 后，确认 PushRequest dedupe、ready tick 推进、source terminal 和 trace 与改造前一致。
- [ ] 8.8 所有自动测试和手动验证完成后，再将本 checklist 全部更新为 `- [x]`。
