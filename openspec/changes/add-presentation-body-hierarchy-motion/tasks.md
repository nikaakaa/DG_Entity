## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、`presentation-layer` 当前 spec 和相关 active changes。
- [x] 1.2 创建 `add-presentation-body-hierarchy-motion` change。
- [x] 1.3 编写 proposal，明确目标是 Presentation-only 组合体动画模块。
- [x] 1.4 编写 design，说明 bridge 解耦、root 层级、成员相对静止和回弹语义。
- [x] 1.5 编写 `presentation-layer` capability delta。
- [x] 1.6 运行 `openspec validate add-presentation-body-hierarchy-motion --strict --no-interactive`。
- [x] 1.7 等用户批准后再开始实现。

## 2. Animation Input Contract

- [x] 2.1 新建 `Presentation/Animation` 目录。
- [x] 2.2 新建 `PresentationBodyMotionKind` enum，包含 `Translate` 和 `Rebound`。
- [x] 2.3 新建 `PresentationBodyMotionCue`。
- [x] 2.4 新建 `PresentationBodyMotionMember` buffer。
- [x] 2.5 新建 `PresentationBodyMotionCueConsumed` 或等价消费标记。
- [x] 2.6 cue 携带 `StartTick` / `EndTick` 或等价 tick window。
- [x] 2.7 确认 cue 不包含 Domain 权威写入字段。
- [x] 2.8 确认 cue 成员必须由 bridge 显式写入，Presentation animation system 不推导成员。

## 3. Animation Runtime State

- [x] 3.1 新建 `PresentationBodyAnimationRoot`。
- [x] 3.2 新建 `PresentationBodyAnimationMember`。
- [x] 3.3 新建 `PresentationBodyAnimationOwnership`。
- [x] 3.4 新建 `PresentationBodyAnimationCompleted` 或等价完成标记。
- [x] 3.5 新建 `PresentationBodyAnimationTimingConfig`。
- [x] 3.6 配置包含 `SecondsPerTick`、`TranslateDurationTicks`、`ReboundDurationTicks`、`ReboundDistanceCells`。
- [x] 3.7 第一版用 ECS singleton / authoring 写入 timing config，不新增配置表路径。
- [x] 3.8 测试 fixture 可使用 `SecondsPerTick = 0.02f`、translate 6 ticks、rebound 5 ticks、`ReboundDistanceCells = 0.25f` 作为推荐默认输入。
- [x] 3.9 记录 root 的 elapsed seconds、duration seconds、start tick、end tick、from origin、to origin、direction、motion kind、easing。
- [x] 3.10 记录 member 的 presentation entity、source entity、local offset、final grid position。
- [x] 3.11 确认 runtime state 只存在于 Presentation 层。

## 4. Sampler

- [x] 4.1 新建纯函数 `PresentationBodyMotionSampler`。
- [x] 4.2 实现 progress clamp。
- [x] 4.3 复用 `RuntimeEasing` 计算 eased progress。
- [x] 4.4 实现 `Translate` root offset。
- [x] 4.5 实现 `Rebound` root offset，距离来自配置参数。
- [x] 4.6 为未来旋转保留 root pose 输出结构。
- [x] 4.7 确认 sampler 不读取 ECS world。
- [x] 4.8 确认 sampler 不持有硬编码动画秒数。

## 5. Animation System

- [x] 5.1 新建 `PresentationBodyAnimationSystem`。
- [x] 5.2 在 tick / presentation 更新阶段消费未消费的 `PresentationBodyMotionCue`。
- [x] 5.3 根据 timing config 和 cue tick window 计算 duration seconds。
- [x] 5.4 根据 cue 创建 animation root entity。
- [x] 5.5 为每个 cue member 找到对应 presentation entity。
- [x] 5.6 创建成员 local offset，成员挂到 root 下。
- [x] 5.7 播放期间只移动 root。
- [x] 5.8 `Translate` 结束后释放成员并对齐最终 presentation pose。
- [x] 5.9 `Rebound` 结束后释放成员并回到原 presentation pose。
- [x] 5.10 动画完成后清理 root / ownership / consumed cue。
- [x] 5.11 确认系统不写 `GridPosition`、`BodyMember`、`GraphEdge`、`TreeChild`、`BehaviorResult`。

## 6. Materialization Coordination

- [x] 6.1 在 `PresentationMaterializationSystem` 中识别 animation ownership。
- [x] 6.2 对被动画接管的 presentation entity，不直接覆盖当前播放 transform。
- [x] 6.3 对没有动画 ownership 的 entity，保持现有跳格 materialization 行为。
- [x] 6.4 动画释放后下一次 materialization 能正常对齐最终 node view。

## 7. Service Bridge

- [x] 7.1 新建 `BehaviorPresentationBodyMotionBridgeSystem`。
- [x] 7.2 对 commit 成功的 grid displacement plan 投影 `Translate` cue。
- [x] 7.3 translate cue 使用 request / plan 的 tick window；缺少窗口时至少用当前 tick 到下一 tick。
- [x] 7.4 cue 显式写入所有被同一 plan 移动的成员。
- [x] 7.5 对 `BlockedByObstacle` outcome 投影 `Rebound` cue。
- [x] 7.6 对 `BlockedByPushable` outcome 投影 `Rebound` cue。
- [x] 7.7 rebound cue 使用当前 tick 和配置回弹 tick window。
- [x] 7.8 防止同一 tick、同一 request、同一 body 重复投影 cue。
- [x] 7.9 确认 bridge 只写 Presentation cue，不写权威事实。

## 8. EditMode Tests

- [x] 8.1 新建 `PresentationBodyAnimationTests`。
- [x] 8.2 测试 sampler 的 translate root offset。
- [x] 8.3 测试 sampler 的 rebound 前探再回原点。
- [x] 8.4 测试 duration seconds 从 cue tick window 和 `SecondsPerTick` 算出。
- [x] 8.5 测试 rebound duration 从 `ReboundDurationTicks * SecondsPerTick` 算出。
- [x] 8.6 测试 rebound distance 来自配置。
- [x] 8.7 测试 Body translate 只移动 root，成员 local offset 保持不变。
- [x] 8.8 测试 Body rebound 结束后成员回到原 presentation pose。
- [x] 8.9 测试 animation ownership 存在时 materialization 不抢写成员 transform。
- [x] 8.10 测试 animation 结束释放 ownership 后 materialization 可重新对齐。
- [x] 8.11 测试 Presentation animation system 不读取 `BodyMember` 推导成员。
- [x] 8.12 测试 Presentation animation system 不写 Domain / Service 权威事实。
- [x] 8.13 测试 bridge 从 commit 成功 plan 投影 translate cue。
- [x] 8.14 测试 bridge 从 blocked obstacle 投影 rebound cue。
- [x] 8.15 测试 bridge 从 blocked pushable 投影 rebound cue。
- [x] 8.16 测试重复 bridge 输入不会生成重复 cue。
- [x] 8.17 保持既有 `PresentationSystemTests` 和 `BehaviorPresentationEmissionTests` 通过。

## 9. Documentation

- [x] 9.1 更新 `docs/Path/Presentation/presentation-layer-path.md`。
- [x] 9.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，说明 blocked 表现回弹不改变 Move / Push v1 权威规则。
- [x] 9.3 递归检查 `docs/Path/Infrastructure/Tick/simulation-tick-path.md` 是否需要补充动画系统更新顺序。
- [x] 9.4 递归检查 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md` 是否需要补充 bridge 解耦说明。
- [x] 9.5 运行 Path 双向依赖检查。

## 10. Validation

- [x] 10.1 运行 `openspec validate add-presentation-body-hierarchy-motion --strict --no-interactive`。
- [x] 10.2 运行相关 Unity EditMode 测试。
- [x] 10.3 如果 Unity 测试无法运行，记录原因和用户可执行验证命令。
- [x] 10.4 手动验证：在 MovePushDebug 中移动空格，确认 Body 成员作为整体平移，成员相对偏移不变。
- [x] 10.5 手动验证：撞 Wall，确认 Body 前探回弹且最终格子不变。
- [x] 10.6 手动验证：撞 PushBox，确认源 Body 前探回弹，后续 PushRequest 按现有跨 tick 规则处理。
- [x] 10.7 手动验证：动画过程中 presentation 不写 `GridPosition`，最终位置仍以 Commit 为准。
- [x] 10.8 完成后只 stage 本 change 相关文件。
- [x] 10.9 完成后创建 git commit。
