## 1. Spec 和边界确认
- [ ] 1.1 确认本 change 只做 Body Motion Input v0，不实现通用 GE / Modifier 框架。
- [ ] 1.2 确认 Move / Push ready-tick downstream PushRequest 语义保持不变。
- [ ] 1.3 确认 `GridPosition` 仍只由 Commit 写入。
- [ ] 1.4 确认 Presentation / Debug 不写 motion result。
- [ ] 1.5 等待 `refactor-behavior-claim-boundary` 完成并重新评估本 change 是否仍需要 Body Motion Input；在此之前不实现本 change。

## 2. 数据契约
- [ ] 2.1 新增 Body motion input 组件，包含 request id、source request、body、direction、strength、source kind、tick、排序数据。
- [ ] 2.2 新增 Body motion aggregate 或等价聚合结果组件 / 缓冲。
- [ ] 2.3 新增 Body motion solve 标记，避免同 tick 重复处理。
- [ ] 2.4 保持现有 consequence plan / grid displacement effect / conflict key 可作为求解输出。

## 3. Move / Push 输入生产
- [ ] 3.1 Move request declaration 后产生 Body motion input。
- [ ] 3.2 Push request declaration 后产生 Body motion input。
- [ ] 3.3 输入生产只读取 resolver 输出与 direction，不查 blocker。
- [ ] 3.4 输入生产不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember` 或 `PendingDestroy`。
- [ ] 3.5 输入生产不依赖 exclusive `MotionSlot` 才能表达 Body motion input。

## 4. 聚合规则
- [ ] 4.1 按 Body + current tick 收集 Body motion inputs。
- [ ] 4.2 同向输入合成强度。
- [ ] 4.3 反向输入抵消强度。
- [ ] 4.4 抵消为 0 时走明确 terminal / diagnostic 路径，不生成 displacement plan。
- [ ] 4.5 垂直方向同时输入时走明确 unresolved 路径，不猜测斜向。
- [ ] 4.6 一个 Body 每 tick 最多产出一个 v0 aggregate。

## 5. Grid 求解输出
- [ ] 5.1 Body motion grid solve 读取 aggregate、Body members、GridPosition 和 GridSpatialIndex。
- [ ] 5.2 目标格为空时生成现有 grid displacement consequence plan。
- [ ] 5.3 目标格有不可推动 blocker 时不生成 displacement plan，并写明确 blocked terminal。
- [ ] 5.4 目标格有 pushable blocker 时创建标准 downstream PushRequest。
- [ ] 5.5 downstream PushRequest 不在当前 request 中递归求解。
- [ ] 5.6 求解输出声明 write、occupancy、move-target conflict keys。

## 6. 旧职责收敛
- [ ] 6.1 收敛 `BehaviorRigidBodyGridDisplacementResolveSystem` 中 Move / Push 直接生成 displacement 的职责，避免双路径。
- [ ] 6.2 保留或迁移非 Move / Push 的窄测试规则，确保现有 consequence plan 测试有明确来源。
- [ ] 6.3 明确 Claim Arbitration 在本 change 后不是 Move / Push 运动输入聚合点。

## 7. EditMode 测试
- [ ] 7.1 测试 Move 产生 Body motion input。
- [ ] 7.2 测试 Push 产生 Body motion input。
- [ ] 7.3 测试同 Body 同 tick 同向输入合成。
- [ ] 7.4 测试同 Body 同 tick 反向输入抵消。
- [ ] 7.5 测试抵消为 0 不生成 displacement plan。
- [ ] 7.6 测试目标空格时 aggregate 生成 displacement plan 并由 Commit 移动。
- [ ] 7.7 测试不可推动 blocker 仍 blocked。
- [ ] 7.8 测试 pushable blocker 仍创建 ready-tick PushRequest。
- [ ] 7.9 测试 Commit 仍是唯一 `GridPosition` 写入口。
- [ ] 7.10 测试 Presentation / Debug 入口不直接写移动结果。

## 8. 文档
- [ ] 8.1 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [ ] 8.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [ ] 8.3 递归检查并更新上下游 Path 双向依赖。
- [ ] 8.4 如新增长期 Motion 子模块，补充对应 Goal / Path。

## 9. 验证
- [ ] 9.1 运行相关 EditMode 测试。
- [ ] 9.2 运行 `openspec validate add-body-motion-input-v0 --strict --no-interactive`。
- [ ] 9.3 手动验证 MovePushDebug Empty Move：点击 Move Right / Full Tick 后 actor 移动一格。
- [ ] 9.4 手动验证 MovePushDebug Push Box：第一 tick 创建 downstream PushRequest，第二 tick box 移动。
- [ ] 9.5 手动验证 MovePushDebug Blocked：actor 不移动且 request blocked。
