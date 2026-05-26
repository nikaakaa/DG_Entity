# Design: Body Motion Input v0

## Context
当前行为链路已经具备 request、resolver、claim、consequence plan、plan arbitration、commit 和 result lifecycle。Move / Push v1 在 `BehaviorRigidBodyGridDisplacementResolveSystem` 中完成方向读取、Body member 收集、blocker 检查、pushable 判断、下游 PushRequest 创建、plan/effect/conflict key 生成和 terminal 写入。

该结构对第一条业务链路足够，但对多来源运动输入不够。爆炸、技能击退、风场、传送带和碰撞挤压都应先汇聚到同一 Body 的运动输入，再统一求解。若继续让每个 request 单独生成 final displacement plan，Plan Arbitration 只能做 winner / reject，无法表达同向增强、反向抵消或 Body 级约束求解。

## Goals
- 在 Service / Behavior 内新增一个窄范围 Body Motion Input 聚合点。
- Move / Push 先产 Body motion input，再统一求解成现有 grid displacement plan。
- 保持 Commit 作为 `GridPosition` 唯一写入口。
- 保持 Presentation / Debug 只读事实或创建标准 request / tick driver。
- 避免提前引入通用 GE、Modifier、payload registry、EventBus 或独立 Motion 队列。

## Non-Goals
- 不实现通用 GE / GameplayEffect 框架。
- 不实现 Attribute、Tag、Relation、Lifecycle 的通用效果系统。
- 不实现爆炸、风场、传送带、碰撞挤压的生产逻辑。
- 不实现多格距离、旋转、torque、绳子、迭代刚体接触求解。
- 不在本 change 中删除整个 Claim Arbitration capability。
- 不改变 Commit 写权威事实的边界。

## Decisions
- Decision: 第一版使用具体 `BodyMotionInput` 概念，而不是通用 GE / Modifier 抽象。
  - Reason: 当前真实需求只涉及 Body 运动输入。提前做通用抽象会混杂架构语言和实现，增加未验证复杂度。
- Decision: Body Motion Input 属于 Service / Behavior Plan 前半段，不是 Domain 权威事实。
  - Reason: 它只表达当前 tick 的行为后果输入，不可跨 tick 成为事实来源。
- Decision: Motion 求解输出仍复用现有 consequence plan / grid displacement effect / conflict key / commit。
  - Reason: 先插入缺失的聚合点，避免同时重命名所有 plan/commit 契约造成大范围 churn。
- Decision: Move / Push 的 ready-tick push 语义保持不变。
  - Reason: 当前第一条业务链路和调试入口已经围绕 downstream standard `PushRequest` 验证。
- Decision: `MotionSlot` / `CurrentGridCell` 不再作为 Body motion 输入能否产生的概念前置。
  - Reason: 多个运动来源必须能先汇聚到同一 Body。是否最终移动由 Motion 求解和 final plan conflict 处理。

## Proposed Flow
```text
BehaviorRequest(Move/Push)
-> request declaration writes direction and resolver contract
-> resolver outputs Body / members
-> BodyMotionInput producer writes current tick input
-> BodyMotionAggregation groups inputs by Body + tick
-> BodyMotionGridSolve reads aggregate + GridPosition + GridSpatialIndex + Body members
-> existing BehaviorConsequencePlan / BehaviorGridDisplacementEffect / BehaviorPlanConflictKey
-> existing Plan Arbitration
-> existing Commit writes GridPosition
```

## Body Motion Input v0 Semantics
- Key: `Body + Tick`
- Required source data: source request, request id, body, direction, strength, source kind, priority / stable ordering data.
- Supported directions: cardinal grid directions only unless existing direction input already allows diagonal; ambiguous multi-axis合成在 v0 中必须显式失败或不产出 displacement。
- v0 aggregation:
  - 同向输入合成强度。
  - 反向输入抵消强度。
  - 抵消后为 0 时不生成 grid displacement plan，并以明确 terminal / diagnostic 表达。
  - 垂直方向同时出现时不猜测斜向或轴选择，先以明确 unresolved / blocked / failed 路径处理。
  - 最终每个 Body 在一个 tick 最多生成一格 grid displacement plan。

## Migration Strategy
1. 先新增 Body Motion Input 数据和只读测试，不改变 Commit。
2. 增加 Move / Push -> BodyMotionInput producer，并用测试证明不直接写 authority facts。
3. 增加聚合系统和 v0 合成规则。
4. 增加 grid solve 系统，将 aggregate 转成现有 grid displacement plan。
5. 迁移 Move / Push 测试到新链路。
6. 收敛旧 `BehaviorRigidBodyGridDisplacementResolveSystem` 中的 Move / Push 直接求解职责，避免双路径。

## Risks / Trade-offs
- Risk: 旧 Claim Arbitration specs 仍描述 Claim 在 Consequence 之前。
  - Mitigation: 本 change 只修改 Move / Push 运动后果链路的语义，不一次删除 Claim capability；spec delta 明确 Motion input generation 不由 exclusive `MotionSlot` 阻断。
- Risk: 新增 Body Motion Input 与现有 consequence plan 命名并存造成理解成本。
  - Mitigation: Path 文档必须解释 Body Motion Input 是 Plan 前半段输入，现有 grid displacement effect 是求解后的 final plan output。
- Risk: ready-tick push 与同 tick motion aggregation 混淆。
  - Mitigation: v0 保持 push propagation 仍通过 standard downstream PushRequest；本 change 只让单个 ready tick 内的 motion 输入先聚合再求解。

## Open Questions
- v0 中垂直方向同时输入时，结果应标记为 `Blocked`、`Failed` 还是新增更精确的 terminal reason？
- 抵消为 0 时是否应产生成功但无位移结果，还是 blocked / neutralized 结果？
- Body Motion Input 是否需要持久化 aggregate 组件用于调试，还是只在系统内部聚合并通过测试覆盖？
