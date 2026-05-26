## 1. 前置确认
- [x] 1.1 确认本 change 已被用户批准后再实现代码。
- [x] 1.2 确认 `add-body-motion-input-v0` 与本 change 的重叠处理方式：废弃、归档为 abandoned，或重写为本 change 的子任务。
- [x] 1.3 确认本 change 不实现 GE / Attribute / Tag / ActiveEffect 系统。
- [x] 1.4 确认本 change 不新增 EventBus、独立 Motion 层、Motion 队列或 Commit 旁路。
- [x] 1.5 确认 `GridPosition` 仍只由 Commit 写入。
- [x] 1.6 确认 Debug / Presentation 只创建标准 request 或 tick driver，不写 movement result。

## 2. 数据契约
- [x] 2.1 新建 `Service/Behavior/Consequence/Movement/Core/Components` 文件夹，放置 Movement 共享数据契约。
- [x] 2.2 新增 Movement contribution 数据，记录 source request、resolved Body、direction、strength、source kind、tick、priority 和 stable sort key。
- [x] 2.3 新增 contribution generated 标记，避免同一 request 同 tick 重复产出。
- [x] 2.4 新增 Movement aggregate 数据或等价 buffer，表达 subject body、最终 direction、strength、status、tick 和 representative source。
- [x] 2.5 新增 aggregate generated / solved 标记，避免同一 aggregate 重复求解。
- [x] 2.6 新增 Movement solve outcome 数据，表达 CanMove、BlockedByObstacle、BlockedByPushable、Neutralized、Unresolved 或 Invalid 等抽象结果。
- [x] 2.7 保持 Core 数据不引用 Move / Push 具体 request type。
- [x] 2.8 如需要 source kind，使用可扩展 id 或 enum v0，但不能让 Core 反向依赖 MovePush 实现。
- [x] 2.9 保持现有 `BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorPlanConflictKey` 作为最终 plan 输出。
- [x] 2.10 不新增跨 tick movement authority fact。

## 2A. Request/Core 抽象边界清理
- [x] 2A.1 新建 `Service/Behavior/Request/MovePush/Components` 文件夹，放置 MovePush 具体 request 契约。
- [x] 2A.2 将 `BehaviorMovePushRequestTypes` 从 `Request/Core/Components` 迁移到 `Request/MovePush/Components`。
- [x] 2A.3 将 `BehaviorMovePushSourceKind` 从 `Request/Core/Components` 迁移到 `Request/MovePush/Components`，或改成 MovePush 私有 source id。
- [x] 2A.4 将 `BehaviorPushRequestInput` 从 `Request/Core/Components` 迁移到 `Request/MovePush/Components`。
- [x] 2A.5 将 `BehaviorPushRequestDedupeKey` 从 `Request/Core/Components` 迁移到 `Request/MovePush/Components`。
- [x] 2A.6 将 `BehaviorPushCausalitySample` 从 `Request/Core/Components` 迁移到 `Request/MovePush/Components`。
- [x] 2A.7 确认 `Request/Core/Components/BehaviorRequestComponents.cs` 只保留 `BehaviorRequestId`、`BehaviorRequestTypeId`、`BehaviorRequest`、`BehaviorRequestDeclaration`、ready tick gate 和 stage filter 等通用契约。
- [x] 2A.8 新建 `Service/Behavior/Request/MovePush/Systems` 文件夹，放置 Move / Push request declaration systems。
- [x] 2A.9 将 `BehaviorMoveRequestDeclarationSystem` 从 `Request/Core/Systems` 迁移到 `Request/MovePush/Systems`。
- [x] 2A.10 将 `BehaviorPushRequestDeclarationSystem` 从 `Request/Core/Systems` 迁移到 `Request/MovePush/Systems`。
- [x] 2A.11 确认 Move / Push declaration systems 仍运行在 `BehaviorRequestDeclarationSystemGroup`。
- [x] 2A.12 确认 Move / Push declaration systems 只补 request declaration、typed input 和 resolver contract，不产生 contribution、plan、result，也不写权威事实。
- [x] 2A.13 确认 `Request/Core` 不引用 `BehaviorMovePushRequestTypes`、`BehaviorPushRequestInput`、`BehaviorGridDisplacementInput`、`MoveDirection` 或 `RigidBodyScopeTag`。

## 3. System group / 顺序
- [x] 3.1 新建 `Service/Behavior/Consequence/Movement/Core/Systems` 文件夹，放置 Aggregator、solve outcome 和 plan build。
- [x] 3.2 新建 `Service/Behavior/Consequence/Movement/MovePush/Systems` 文件夹，放置 Move / Push contribution producer 和 pushable outcome handler。
- [x] 3.3 在 `BehaviorConsequenceResolveSystemGroup` 内安排 Move / Push contribution producer。
- [x] 3.4 在 contribution producer 后安排 Movement Aggregator。
- [x] 3.5 在 Movement Aggregator 后安排 Movement solve outcome 系统。
- [x] 3.6 在 Movement solve outcome 后安排 Core plan build 和 MovePush blocked-by-pushable handler。
- [x] 3.7 确认 Movement plan build 仍在 Plan Arbitration 前运行。
- [x] 3.8 确认 MovePush blocked-by-pushable handler 不在 Core 中运行。
- [x] 3.9 确认 Commit 仍在 Plan Arbitration 后运行。
- [x] 3.10 增加或更新系统组顺序 EditMode 测试。

## 4. Move / Push contribution producer
- [x] 4.1 将 Move / Push contribution producer 放在 `Consequence/Movement/MovePush/Systems`。
- [x] 4.2 Move request resolved rigid body 后产出 Movement contribution。
- [x] 4.3 Push request resolved push subject 后产出 Movement contribution。
- [x] 4.4 producer 只读取 request、direction、resolver output、priority 和 stable sort 数据。
- [x] 4.5 producer 不读取 blocker，不生成 final plan，不创建 downstream PushRequest。
- [x] 4.6 producer 不要求默认 `MotionSlot` / `CurrentGridCell` claim winner。
- [x] 4.7 缺少 direction 时沿用 request terminal failed 路径。
- [x] 4.8 diagonal direction 在 v0 明确 failed 或 unsupported，不偷偷斜向移动。
- [x] 4.9 producer 只依赖 `Consequence/Movement/Core` contribution 契约，不依赖 Aggregator 具体实现细节。

## 5. Movement Aggregator v0
- [x] 5.1 将 Movement Aggregator 系统放在 `Consequence/Movement/Core/Systems`。
- [x] 5.2 Aggregator 只读取 `Consequence/Movement/Core` contribution 契约，不读取 Move / Push request type。
- [x] 5.3 按 resolved Body + current tick 收集 Movement contribution。
- [x] 5.4 同向 cardinal contribution 合成 strength。
- [x] 5.5 反向 cardinal contribution 抵消 strength。
- [x] 5.6 抵消为 0 时不生成 displacement plan。
- [x] 5.7 抵消为 0 时给所有相关 source request 写明确 terminal / diagnostic。
- [x] 5.8 垂直轴同时存在时不猜 diagonal，不按 query 顺序选 winner。
- [x] 5.9 垂直轴冲突时给相关 source request 写明确 terminal / diagnostic。
- [x] 5.10 每个 Body 每 tick 最多产出一个 v0 Movement aggregate。
- [x] 5.11 Aggregator 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember` 或 `PendingDestroy`。
- [x] 5.12 Aggregator 不创建 `BehaviorRequest(Push)`，不引用 `BehaviorMovePushRequestTypes`。

## 6. Movement solve outcome 与 plan build
- [x] 6.1 将 Movement solve outcome 系统放在 `Consequence/Movement/Core/Systems`。
- [x] 6.2 读取 Movement aggregate、resolved members、GridPosition 和 GridSpatialIndex。
- [x] 6.3 目标格为空时产出 `CanMove` outcome。
- [x] 6.4 命中不可推动外部 blocker 时产出 `BlockedByObstacle` outcome，并写 blocked terminal 或明确 diagnostic。
- [x] 6.5 命中 pushable blocker 时只产出 `BlockedByPushable` outcome，不创建 PushRequest。
- [x] 6.6 自身旧格不作为 blocker。
- [x] 6.7 缺少 GridSpatialIndex 或 member GridPosition 时产出 failed / invalid outcome 并沿用 failed terminal 路径。
- [x] 6.8 将 Movement plan build 系统放在 `Consequence/Movement/Core/Systems`。
- [x] 6.9 `CanMove` outcome 生成一个 `GridDisplacement` plan。
- [x] 6.10 每个 moved member 生成一个 `BehaviorGridDisplacementEffect`。
- [x] 6.11 每个 effect 生成 WriteGridPosition / OccupyGridCell / MoveTarget conflict key。
- [x] 6.12 Core solve / plan build 不创建 `BehaviorRequest(Push)`，不设置 `PushRequestCreated` terminal。

## 6A. MovePush blocked-by-pushable handler
- [x] 6A.1 将 blocked-by-pushable handler 放在 `Consequence/Movement/MovePush/Systems`。
- [x] 6A.2 handler 读取 `BlockedByPushable` outcome。
- [x] 6A.3 handler 创建 ready-tick downstream PushRequest。
- [x] 6A.4 downstream PushRequest 不在当前 request 内递归求解 displacement。
- [x] 6A.5 source request 在创建 downstream PushRequest 后沿用 Succeeded / PushRequestCreated 语义。
- [x] 6A.6 handler 不生成 final GridDisplacement plan，不写 `GridPosition`。

## 7. 旧职责收敛
- [x] 7.1 停止让 `BehaviorRigidBodyGridDisplacementResolveSystem` 同时承担 contribution、aggregation 和 final plan 生成。
- [x] 7.2 将直接 plan 生成逻辑迁移到 `Consequence/Movement/Core/Systems` 下的 Movement plan build 或等价系统。
- [x] 7.3 将 Move / Push 具体业务迁移到 `Consequence/Movement/MovePush`，避免继续散落在通用 Consequence 文件夹根部。
- [x] 7.4 保留 `Consequence` 作为非 movement 后果求解边界，不把所有 Consequence 都改名为 Movement。
- [x] 7.5 确保没有旧 direct Move / Push plan 路径与 Movement Aggregator 并存。
- [x] 7.6 确保 Plan Arbitration 仍只读取 final plan conflict key，不读取 contribution 来猜 winner。
- [x] 7.7 确保 Claim Candidate / Claim Arbitration 不恢复默认 movement 互斥。

## 8. EditMode 自动测试
- [x] 8.1 测试 Move 产出 Movement contribution。
- [x] 8.2 测试 Push 产出 Movement contribution。
- [x] 8.3 测试 contribution producer 不生成 final displacement plan。
- [x] 8.4 测试同 Body 同 tick 同向 contribution 合成。
- [x] 8.5 测试同 Body 同 tick 反向 contribution 抵消。
- [x] 8.6 测试抵消为 0 不生成 displacement plan。
- [x] 8.7 测试垂直轴冲突不生成 diagonal 或 query-order winner。
- [x] 8.8 测试 aggregate 命中空格后生成现有 GridDisplacement plan。
- [x] 8.9 测试 aggregate 命中不可推动 blocker 后 blocked。
- [x] 8.10 测试 Core 命中 pushable blocker 只产出 `BlockedByPushable` outcome，不创建 PushRequest。
- [x] 8.11 测试 MovePush handler 消费 `BlockedByPushable` 后创建 ready-tick PushRequest。
- [x] 8.12 测试 downstream PushRequest 仍重新经过标准 pipeline。
- [x] 8.13 测试 Core 不引用 `BehaviorMovePushRequestTypes` 或等价 MovePush 具体类型。
- [x] 8.14 测试 `Request/Core` 源码不包含 MovePush request type、PushRequest input / dedupe / causality、Move / Push declaration systems。
- [x] 8.15 测试 Move / Push declaration systems 位于 MovePush 具体模块且仍挂在 `BehaviorRequestDeclarationSystemGroup`。
- [x] 8.16 测试 Move / Push declaration systems 只写 request declaration、typed input 和 resolver contract，不产生 contribution、plan、result 或权威事实。
- [x] 8.17 测试 Commit 仍是唯一 `GridPosition` 写入入口。
- [x] 8.18 测试两个最终 plan 的目标格冲突仍由 Plan Arbitration 处理。
- [x] 8.19 测试无默认 `MotionSlot` 时多个 movement 来源不会在 Claim 阶段被剔除。
- [x] 8.20 测试 Debug / Presentation 入口不直接写 movement result。

## 9. 文档
- [x] 9.1 更新 `docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md`。
- [x] 9.2 更新 `docs/Goal/Service/Behavior/move-push-business-goal.md`。
- [x] 9.3 更新 `docs/Goal/layered-implementation-roadmap.md`。
- [x] 9.4 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 9.5 更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [x] 9.6 如新增 Movement Path 文档，补充 `依赖了谁` / `被谁依赖`。
- [x] 9.7 在 Path 文档中记录 `Service/Behavior/Consequence/Movement/Core` 与 `Service/Behavior/Consequence/Movement/MovePush` 的抽象 / 实现分离。
- [x] 9.8 在 Path 文档中记录 `Service/Behavior/Request/Core` 与 `Service/Behavior/Request/MovePush` 的抽象 / 实现分离。
- [x] 9.9 递归检查并更新所有受影响 Path 双向依赖。
- [x] 9.10 运行 Path link checker 并修复错误。

## 10. 验证
- [x] 10.1 运行相关 Unity TestFramework EditMode 测试。
- [x] 10.2 运行 `openspec validate add-movement-aggregator --strict --no-interactive`。
- [x] 10.3 运行 `openspec validate --all --strict --no-interactive`；如其他活跃 change 导致失败，记录原因。
- [x] 10.4 手动验证 MovePushDebug Empty Move：Actor 前方空格时 Full Tick 后 Actor 移动一格。
- [x] 10.5 手动验证 MovePushDebug Push Box：第一 tick 创建 downstream PushRequest，后续 ready tick 推动 PushBox。
- [x] 10.6 手动验证 MovePushDebug Blocked：Actor 前方 Wall 时 request blocked 且不移动。
- [x] 10.7 手动验证同 tick 两个同向 movement 来源不会被 Claim 默认剔除，并由 Movement Aggregator 合成。
- [x] 10.8 手动验证同 tick 两个反向 movement 来源抵消后不产生位移。
