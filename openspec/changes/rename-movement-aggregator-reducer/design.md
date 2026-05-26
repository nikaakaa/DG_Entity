## Context

当前行为链路中，Move / Push producer 先写 `BehaviorMovementContribution`，`BehaviorMovementAggregatorSystem` 再按同 tick / 同 Body 聚合 contribution，随后 `BehaviorMovementSolveSystem` 读取 Grid / Body facts 产出 movement outcome，`BehaviorMovementPlanBuildSystem` 把 `CanMove` outcome 转成 final grid displacement plan。

名字上的问题是：`Aggregator` 在 UE / GAS 语境里通常接近 Attribute / Modifier 叠加与求值概念；但当前代码并没有 GameplayEffectSpec、modifier channel、attribute aggregator、tag aggregator 或 ActiveEffect 生命周期。继续叫 Movement Aggregator 会让“movement 归约点”和“未来 GE 聚合器”挤在同一个词里。

## Goals / Non-Goals

- Goal: 把当前 movement-only 归约机制命名为 `MovementContributionReducer`，降低与 GE / GAS Aggregator 的概念冲突。
- Goal: 明确 reducer 的层级位置：Service / Behavior / Consequence Resolve 内部的 Movement 子模块。
- Goal: 保护未来 GE 空间：GE 需要单独 proposal，并通过 Effect / Modifier / Attribute / Tag / typed plan / Commit 接入。
- Goal: 维持现有 movement 行为、测试覆盖和手动验证路径。
- Non-Goal: 不实现 GE、Attribute、Tag、ActiveEffect、通用 aggregator 框架或独立 Motion 层。
- Non-Goal: 不拆出 terminal 处理系统，不改变 Neutralized / Unresolved terminal 行为。

## Decisions

### Decision: 使用 MovementContributionReducer

`MovementContributionReducer` 比 `MovementInputReducer` 更贴近当前数据契约：输入实体 buffer 是 `BehaviorMovementContribution`，系统做的是 deterministic reduce，而不是读取任意 input 或玩家输入。

后续 apply 阶段应优先采用以下命名：

```text
BehaviorMovementAggregatorSystem -> BehaviorMovementContributionReducerSystem
BehaviorMovementAggregate -> BehaviorMovementReduction
BehaviorMovementAggregateSource -> BehaviorMovementReductionSource
BehaviorMovementAggregateGenerated -> BehaviorMovementReductionGenerated
BehaviorMovementAggregateStatus -> BehaviorMovementReductionStatus
```

如果实施中发现全量 struct 重命名会造成过大 churn，可以先重命名系统、测试和文档，同时在 tasks 中明确保留旧数据名为兼容债务；但默认目标是概念和类型一起收敛。

### Decision: reducer 仍在 Consequence Resolve 内部

Reducer 不是 Plan Arbitration，也不是 Commit。它发生在 final consequence plan 之前，只把多个 movement contribution 归约为一个 movement outcome。`CanMove` outcome 再由 plan build 生成 `BehaviorConsequencePlan`、`BehaviorGridDisplacementEffect` 和 `BehaviorPlanConflictKey`。

```text
MovePush / future Movement producers
-> MovementContribution
-> MovementContributionReducer
-> MovementSolve
-> MovementPlanBuild / MovePush blocked handler
-> Plan Arbitration
-> Commit
```

### Decision: GE 只作为未来输入来源或规则来源，不占当前 reducer

未来 GE 可以影响 Rooted、MoveSpeed、PushPower、PushWeight 或 tag / attribute fact，但不能直接把当前 movement reducer 改成 GE Aggregator。GE 接入至少需要先定义：

```text
GameplayEffectSpec / ActiveGameplayEffect
Modifier / Attribute / GameplayTag authority
Effect execution 或 rule producer
typed plan / Commit 写事实边界
```

GE 派生出的 movement 参数可以被 producer 或 rule 读取，然后产生 `BehaviorMovementContribution` 或影响 solve 输入；这不等于 GE 自己成为 MovementContributionReducer。

### Decision: v0 保留 terminal 混合点

当前 reducer 对 Neutralized / Unresolved 会 terminal source request。这确实混合了“归约”和“请求收口”两个职责，但它没有写权威事实，也没有绕过 request-result lifecycle。为了保持本 change 小而清楚，先只把它命名为 v0 接受债务。

后续如果需要更干净的职责拆分，应单独 proposal 引入 `MovementOutcomeTerminalSystem` 或等价 terminal owner，并补测试证明 reducer 只输出 reduction / outcome。

## Risks / Trade-offs

- Risk: 类型大面积重命名可能引入 Unity asmdef / meta / using 引用错误。Mitigation: apply 阶段按文件组拆小任务，先改 Core，再改 MovePush，再改 tests，并运行相关 EditMode 测试。
- Risk: 只改文档不改类型会继续造成源码级混淆。Mitigation: tasks 默认包含代码类型重命名；如实施时需要分阶段，必须在 tasks 和最终说明中标出剩余债务。
- Risk: 新 capability `behavior-movement-reducer` 与未归档的 `add-movement-aggregator` 有语义重叠。Mitigation: 本 proposal 明确作为后续命名修正；归档时应让当前 specs 只保留 reducer 命名，不继续保留 aggregator capability。

## Migration Plan

1. 更新 specs，把 movement-only 聚合语义改成 reducer 语义，并明确 GE 不在本 change 内。
2. 重命名 runtime Core 系统和相关 component 类型，保持 DOTS system ordering 与行为语义不变。
3. 更新 MovePush producer 的 `UpdateBefore`、测试 fixture 和断言命名。
4. 更新 Path / Goal 文档和双向依赖，把 `behavior-movement-aggregator-path.md` 迁移为 reducer 命名。
5. 运行 Unity EditMode 测试、OpenSpec 校验和 Path dependency checker 或等价双向依赖检查。

## Open Questions

- 默认采用 `MovementContributionReducer`。如果实施前用户明确要求 `MovementInputReducer`，只改命名，不改行为范围。
