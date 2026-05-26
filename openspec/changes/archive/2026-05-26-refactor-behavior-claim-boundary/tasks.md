## 1. Scope 确认
- [x] 1.1 确认本 change 先瘦身 Claim / Consequence / Commit 边界，不实现 Body Motion Input。
- [x] 1.2 确认本 change 不实现通用 GE / Modifier。
- [x] 1.3 确认 Move / Push ready-tick PushRequest 语义保持不变。
- [x] 1.4 确认 `GridPosition` 仍只由 Commit 写入。

## 2. Claim 数据契约
- [x] 2.1 选择显式 claim requirement 表达方式：直接由 declaration / mapper 写 `BehaviorClaimCandidate`。
- [x] 2.2 未新增 `BehaviorClaimRequirement`；沿用 `BehaviorClaimCandidate` 的 request id、resource kind、resource entity、resource cell、priority、stable sort 数据。
- [x] 2.3 保留现有 `BehaviorClaimResourceKind` v0 枚举，不在本 change 扩展完整 resource key 模型。
- [x] 2.4 明确无显式 claim 的 request 不等于 ClaimFailed。

## 3. Claim Candidate 瘦身
- [x] 3.1 移除从 `BehaviorResolvedBody` 默认生成 `ActionSlot` / `MotionSlot` 的行为。
- [x] 3.2 移除从 `BehaviorResolvedMember` 默认生成 `CurrentGridCell` / `RotationSlot` 的行为。
- [x] 3.3 移除从 `BehaviorResolvedEdge` 默认生成 `TagWrite` 的行为，除非 request 显式声明该资源。
- [x] 3.4 让 claim candidate 只根据显式 requirement / declaration 生成候选。
- [x] 3.5 声明了 claim 但无法生成候选时才写 `ClaimFailed` terminal。
- [x] 3.6 无 claim requirement 的 request 标记为 claim stage complete 或由 arbitration 跳过，不写 terminal。

## 4. Claim Arbitration 调整
- [x] 4.1 Claim Arbitration 只处理已生成候选的 request。
- [x] 4.2 有候选且冲突时仍 deterministic winner / loser。
- [x] 4.3 loser 仍写 `BehaviorRequestTerminal(ArbitrationFailed)` 并走 request-result lifecycle。
- [x] 4.4 无候选 request 不获得 `BehaviorAcceptedClaimIntent`，也不被 rejected。
- [x] 4.5 保留 `BehaviorAcceptedClaimIntent` 作为显式资源锁 winner 记录，不作为事实。

## 5. Consequence Resolve 调整
- [x] 5.1 Move / Push consequence rule 不再要求 `BehaviorAcceptedClaimIntent` 才能生成 plan。
- [x] 5.2 Consequence rule 仍要求 request 未 terminal、ready gate 通过、resolver 成功、stage filter 通过。
- [x] 5.3 Consequence rule 仍只写 plan / effect / conflict key / terminal / downstream PushRequest。
- [x] 5.4 Consequence rule 不写 `GridPosition`、Tree、Graph、Body、Destroy、tag authority facts 或 `BehaviorResult`。
- [x] 5.5 明确 `BehaviorRigidBodyGridDisplacementResolveSystem` 是 Move / Push grid consequence rule，不是通用 Motion 聚合点。

## 6. Commit 调整
- [x] 6.1 移除 Commit 对 `BehaviorAcceptedClaimIntent` 的硬校验。
- [x] 6.2 Commit 只提交 Plan Arbitration 已接受的 current tick grid displacement plan。
- [x] 6.3 Commit 仍校验 request id、plan id、tick、target 可用、from-cell 匹配、effect count > 0。
- [x] 6.4 Commit 仍拒绝同 request 多个 accepted grid plans。
- [x] 6.5 Commit 不提交 proposed / rejected / non-arbitrated plan。

## 7. EditMode 测试
- [x] 7.1 测试 resolved body 不再自动生成 `MotionSlot`。
- [x] 7.2 测试 resolved member 不再自动生成 `CurrentGridCell`。
- [x] 7.3 测试显式 claim requirement 可以生成 candidate。
- [x] 7.4 测试显式 claim 冲突仍 deterministic winner / loser。
- [x] 7.5 测试无 claim requirement 的 request 不被 ClaimFailed。
- [x] 7.6 测试 Move 到空格不依赖 accepted intent 也能生成 plan 并由 Commit 移动。
- [x] 7.7 测试两个同 tick Move 请求不会在 Claim 阶段因默认 `MotionSlot` 提前裁掉。
- [x] 7.8 测试两个同 tick 冲突 displacement plan 仍由 Plan Arbitration 选 deterministic winner。
- [x] 7.9 测试 Commit 不需要 accepted intent 但仍需要 accepted plan。
- [x] 7.10 测试 proposed / rejected / non-arbitrated plan 不会被 Commit 提交。
- [x] 7.11 测试 Commit 失败仍不写 partial `GridPosition`。
- [x] 7.12 测试 Move / Push blocked 和 downstream PushRequest 语义保持不变。

## 8. 文档
- [x] 8.1 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`。
- [x] 8.2 更新 `docs/Path/Service/Behavior/behavior-commit-path.md`。
- [x] 8.3 更新 `docs/Path/Service/Behavior/move-push-business-path.md`。
- [x] 8.4 更新 Claim 相关 Path / Goal，如当前没有独立 Path 则在 behavior runtime / arbitration 文档中补充。
- [x] 8.5 递归检查并同步上下游 Path 双向依赖。
- [x] 8.6 标注 `add-body-motion-input-v0` 需要等待本 change 完成后重新评估。

## 9. 验证
- [x] 9.1 运行相关 EditMode 测试。
- [x] 9.2 运行 `openspec validate refactor-behavior-claim-boundary --strict --no-interactive`。
- [x] 9.3 手动验证 MovePushDebug Empty Move：actor 仍通过标准 tick / plan / commit 移动一格。
- [x] 9.4 手动验证 MovePushDebug Push Box：第一 tick 创建 downstream PushRequest，第二 tick box 通过自己的 request 移动。
- [x] 9.5 手动验证 MovePushDebug Blocked：actor 不移动且 request blocked。
- [x] 9.6 手动验证 Entity Debugger 中 Move / Push request 不再必须携带 `BehaviorAcceptedClaimIntent` 才能进入 plan / commit。
