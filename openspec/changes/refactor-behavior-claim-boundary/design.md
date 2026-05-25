# Design: Behavior Claim 边界瘦身

## Context
当前链路已经能跑通 Move / Push：

```text
BehaviorRequest
-> request declaration
-> resolver
-> claim candidate
-> claim arbitration
-> consequence resolve
-> plan arbitration
-> commit
-> result lifecycle
```

问题不在层数本身，而在部分层的接口过浅：Claim Candidate 自动从 resolver 输出推断资源，Claim Arbitration 产出 `BehaviorAcceptedClaimIntent`，后续 Consequence 与 Commit 又把 accepted intent 当作硬前置。这样 Claim 同时承担了“行为许可”“运动 winner”“commit 许可”的影子职责。

这会阻碍后续多来源运动。比如爆炸、击退、风场、传送带、队友挤压都应先进入后果求解或计划冲突表达；如果它们在 Claim 阶段因为 `MotionSlot(body)` 被提前裁掉，就没有机会合成或抵消。

## Goals
- 让 Claim 只表达显式资源占用，不自动脑补运动资源。
- 让目标格、写事实、MoveTarget 等已求解后果冲突继续归 Plan Conflict Key。
- 让 Consequence Resolve / Plan Arbitration / Commit 形成完整后果链路，而不是反复依赖 accepted intent。
- 保持 Move / Push 第一条业务链路可用。
- 保持 `GridPosition` 仍只由 Commit 写入。
- 不新增 Body Motion Input、GE、Modifier、EventBus、独立 Motion 队列或新的事实写入路径。

## Non-Goals
- 不实现 Body Motion Input。
- 不实现通用 GE / Modifier。
- 不实现新的资源锁模型或可配置资源表。
- 不实现同 tick 运动合成 / 抵消。
- 不删除 Claim Arbitration 整个 capability。
- 不改变 ready-tick PushRequest 语义。
- 不把 Presentation / Debug 变成事实写入方。

## Decisions
- Decision: Claim Candidate 只从显式 claim declarations 或 request 业务语义产生资源候选。
  - Reason: Resolver 输出说明“解析到了什么”，不等于“这个行为必须锁哪些资源”。自动映射会把业务策略隐藏在通用系统里。
- Decision: `MotionSlot` / `CurrentGridCell` 继续作为 v0 resource kind 保留，但不再由 Move / Push 默认 mapper 自动生成。
  - Reason: 保留测试和未来显式资源锁能力，同时移除当前最阻碍运动聚合的默认抢占。
- Decision: Consequence Resolve 可以处理无 accepted intent 的 Move / Push request，但必须仍通过 ready gate、tag gate、resolver 成功和 stage filter。
  - Reason: Move / Push 当前的真实冲突在 blocker / plan conflict / commit 校验中，不应由 claim intent 伪装成必要事实。
- Decision: Commit 只要求 accepted consequence plan，不再要求 accepted claim intent。
  - Reason: Commit 的可信输入是 Plan Arbitration 接受的 plan 和 effect；accepted intent 只是前置许可，不是事实，也不是 commit plan 的组成部分。
- Decision: 本 change 只瘦身边界，不引入新聚合点。
  - Reason: 在 Claim 仍提前裁掉 motion 的情况下加 Body Motion Input 会变成名义聚合。

## Proposed Flow
瘦身后 Move / Push v1 仍走现有请求链路：

```text
BehaviorRequest(Move/Push)
-> request gate / tag gate
-> request declaration writes direction and resolver contract
-> resolver outputs Body / members
-> optional explicit Claim Arbitration
-> MovePush consequence rule reads direction, body, members, grid index
-> BehaviorConsequencePlan + BehaviorGridDisplacementEffect + BehaviorPlanConflictKey
-> Plan Arbitration
-> Commit writes GridPosition
-> Result Lifecycle
```

显式 claim 的请求仍可走：

```text
request declaration writes claim requirements
-> claim candidate builds BehaviorClaimCandidate
-> claim arbitration writes BehaviorAcceptedClaimIntent or terminal loser
-> downstream rule may read claim result if that concrete rule requires it
```

但默认 Move / Push 不靠 `MotionSlot` 才能进入 consequence。

## Migration Strategy
1. 新增显式 claim requirement / declaration 的最小数据契约，或复用现有测试 mapper 的显式输入方式。
2. 改造 Claim Candidate：没有显式 claim requirement 时不从 resolver output 自动生成候选。
3. 调整 Claim Arbitration：无候选请求不再被 claim 层默认失败；claim 层只处理有候选的请求。
4. 调整 Consequence Resolve：Move / Push 不依赖 accepted intent，但仍跳过 terminal、未 ready、resolver failed 的 request。
5. 调整 Commit：移除 accepted intent 校验，改为只校验 accepted plan、tick、from-cell、target 可用和单 accepted plan。
6. 更新测试，证明 Move / Push 仍可端到端移动，且两个相反方向请求不会被 claim 默认 `MotionSlot` 提前 winner。
7. 更新 Path 文档，递归同步 Claim、Consequence、Commit、Move / Push 的依赖关系。

## Risks / Trade-offs
- Risk: 去掉 Commit 对 accepted intent 的校验后，错误系统可能绕过 Claim 直接造 accepted plan。
  - Mitigation: accepted plan 只能由 Plan Arbitration 标记；测试覆盖 proposed plan 不提交、未 arbitrated plan 不提交、Commit 仍不执行 consequence resolve。
- Risk: Claim 无候选不失败后，原来依赖 ClaimFailed 的测试语义改变。
  - Mitigation: 将“无显式 claim”视为无需 claim；只有声明了 claim 但无法生成候选时才 ClaimFailed。
- Risk: Move / Push 暂时不被 `MotionSlot` 限流，多个同 tick 请求会进入 Plan Arbitration。
  - Mitigation: 这是本 change 的目标；最终 winner 仍由 plan conflict key deterministic 选择，后续运动合成另开 change。
- Risk: `BehaviorAcceptedClaimIntent` 短期仍存在。
  - Mitigation: 它保留为显式资源锁 winner 的非权威记录，但不再是所有 Consequence / Commit 的全局前置。

## Open Questions
- 显式 claim requirement 第一版是否直接使用 `BehaviorClaimCandidate` 作为 request declaration 输出，还是新增 `BehaviorClaimRequirement` 再由 mapper 转 candidate？
- Move / Push 是否仍需要默认 `ActionSlot(body)`，还是第一版完全不声明 claim，把冲突都交给 plan arbitration？
- `BehaviorRigidBodyGridDisplacementResolveSystem` 是否在本 change 中重命名为 Move / Push consequence rule，还是只先改职责和文档，避免大范围文件 churn？

