## Context

当前代码中已经存在多组 system group：

```text
BehaviorRequestDeclarationSystemGroup
BehaviorTagPolicySystemGroup
BehaviorResolverDeclarationSystemGroup
BehaviorResolverStrategySystemGroup
BehaviorClaimMappingSystemGroup
BehaviorClaimArbitrationSystem
BehaviorConsequenceResolveSystemGroup
BehaviorPlanArbitrationSystemGroup
BehaviorCommitSystemGroup
BehaviorRequestResultLifecycleSystem
```

这些 group 对 DOTS 排序和扩展有用，但不是全部都应该成为架构主层。主层过多会让后续 change 在“新增功能”时误以为可以新建一条同级路径，例如独立 Motion 层、独立 tag/effect 写入层、独立 result output 或绕过 plan / commit 的提交入口。

本 change 只收敛阶段边界和命名解释，不实现 push、params、tag effect，也不做大规模类型重命名。

## Goals / Non-Goals

Goals:

- 明确 Behavior Service 的主链路。
- 明确哪些 system group 是内部 stage。
- 明确 Claim 与 Plan 的冲突职责。
- 明确 TagPolicy 是 request gate / execution policy，不是权威 GameplayTag 层。
- 保持现有 DOTS system group 可以继续表达排序和扩展点。
- 为后续 request params、命名重构和 push chain 建立前置边界。

Non-Goals:

- 不实现 push chain。
- 不删除 `BehaviorClaimMappingSystemGroup`。
- 不删除 `BehaviorRequestDeclarationSystemGroup`。
- 不重命名 `TickPipelineFlags.BehaviorVm`。
- 不重命名 `BehaviorPropagationResolver`。
- 不把 `Payload / Param0` 迁移到完整 params 系统。
- 不实现完整 GameplayTag / Effect / Attribute 系统。
- 不修改 `add-behavior-consequence-plan-v0` 的 conflict key 实现范围。

## Decisions

- Decision: Behavior Service 主链路收敛为七个主阶段。
  - Reason: Runtime / Request、Resolver、Claim Arbitration、Consequence Resolve、Plan Arbitration、Commit、Result Lifecycle 分别有不同输入输出和不同权威边界。其它 group 更适合作为这些 module 内部 stage。

- Decision: `BehaviorRequestDeclarationSystemGroup` 属于 Runtime / Request module 内部。
  - Reason: 它解释 request type、补 resolver marker、scope / group / cache、claim mapper 标记和 typed input。它不解析目标、不生成 claim、不求解后果、不写事实。

- Decision: Resolver declaration / count reset 属于 Resolver module 内部。
  - Reason: 这些系统只校验 strategy / scope / edge filter 声明数量，属于 Resolver Interface 的实现细节，不是行为主层。

- Decision: `BehaviorClaimMappingSystemGroup` 属于 Claim Arbitration module 内部 candidate build stage。
  - Reason: 它的输出是 `BehaviorClaimCandidate`，不是 accepted intent。winner / loser 仍由 Claim Arbitration 统一处理。

- Decision: Claim 只处理执行资源锁，Plan 处理已求解后果冲突。
  - Reason: 目标格、写 `GridPosition`、MoveTarget、affected target 等必须在 consequence resolve 后才确定，因此应通过 `BehaviorPlanConflictKey` 进入 Plan Arbitration。Claim 可以保留 ActionSlot / MotionSlot 等尝试权资源。

- Decision: `GridCell` claim 不再作为目标格冲突模型。
  - Reason: 当前 `GridCell` candidate 读取 member 当前 `GridPosition`，它不能代表目标格、push chain 或 multi-effect plan 的占用冲突。目标格冲突由 Plan conflict key 表达。

- Decision: `BehaviorTagPolicySystemGroup` 属于 Runtime / Request module 的 request gate / execution policy stage。
  - Reason: 当前 `BehaviorTagPolicyObservedTag` 是最小可测试视图，不是权威 GameplayTag 存储。TagPolicy 可以阻止 request 或发 interrupt control request，但不能 grant / remove 权威 tag。

- Decision: 本 change 只做边界收敛，不做 rename。
  - Reason: `BehaviorVm`、`BehaviorPropagationResolver`、`BehaviorResolveScope<TScope>` 的命名问题真实存在，但 rename 会影响大量文件、测试和 Path 文档，应该在 Consequence Plan 收口和本边界 change 之后单独处理。

## Target Mental Model

```text
Runtime / Request
  - Program advance
  - Request build / declaration
  - Request gate / execution policy

Resolver
  - Declaration validation
  - Strategy execution
  - Resolved output

Claim Arbitration
  - Candidate build
  - Exclusive winner selection

Consequence Resolve
  - Rule resolve
  - Plan / effect generation
  - Conflict key generation

Plan Arbitration
  - Read conflict keys
  - Accept / reject plans

Commit
  - Revalidate
  - Write authoritative facts

Result Lifecycle
  - Terminal request -> BehaviorResult
  - Result cleanup / consumption
```

## Risks / Trade-offs

- Risk: 只改文档和测试命名会让旧 group 名继续存在。
  - Mitigation: 本 change 明确旧 group 可以作为 DOTS 排序 stage 继续存在，但文档和测试不再把它们称为主层。

- Risk: Claim 和 Plan 的职责收敛可能暴露现有 `GridCell` claim 语义不准确。
  - Mitigation: 本 change 不立即删除 `GridCell`，但要求文档和测试明确它不是目标格冲突模型；后续资源锁模型 change 再迁移。

- Risk: TagPolicy 被降级后，完整 GameplayTag / Effect 的实现入口不明显。
  - Mitigation: 明确完整 tag/effect 必须作为权威 fact 或 Commit / Effect 系统接入，不能让 Policy gate 成为事实来源。

## Migration Plan

1. 等 `add-behavior-consequence-plan-v0` 完成、测试、归档。
2. 更新 modular contract spec，定义主链路和内部 stage 归属。
3. 更新 claim candidate / tag policy spec，收窄 Claim 与 TagPolicy 的职责。
4. 更新 Goal / Path 文档，把内部 stage 从主层图中降级。
5. 更新或新增 EditMode 测试，验证：
   - request declaration 不解析目标、不生成 claim、不写事实；
   - claim mapping 只生成 candidate；
   - claim 不处理目标格 plan conflict；
   - tag policy 只 gate request / interrupt runtime，不写权威 tag；
   - plan conflict key 是目标格 / 写入冲突入口。
6. 运行相关 EditMode 测试和 OpenSpec 校验。

## Open Questions

暂无。若实现时需要删除 system group、重命名 tick flag、重命名 resolver、迁移 params 或删除 claim resource kind，必须另开 change。
