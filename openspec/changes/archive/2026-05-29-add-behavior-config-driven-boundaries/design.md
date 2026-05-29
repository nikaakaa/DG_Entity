## Context

当前代码已经具备三条关键事实：

```text
BehaviorDefinition / BehaviorStep / BehaviorResultTransition
-> VM 可以按配置 step 推进、发 request、等待 result、按 result branch

MovePush request declaration
-> 通过硬编码 RequestTypeId 判断补 typed input 与 resolver contract

Movement Reducer / Solve / Plan Build + Plan Arbitration + Commit
-> 先聚合同 Body movement 输入，再把 final plan 交给统一仲裁和提交
```

用户目标不是“碰撞配表”，也不是只把 `1001 = Move`、`1002 = Push` 改成配置表。目标是明确行为配置驱动的完整边界：配置可以表达行为流程、request 接入、模块输入、最终后果形态，但不能绕过现有管线的两个聚合点。

## Goals

- 明确行为配置的最高层归属：配置聚合成 VM 可读的 `BehaviorDefinition`，由 VM 负责流程编排。
- 明确 request declaration 的配置边界：`RequestTypeId` 到 resolver / claim / typed input / module adapter input 的映射在 declaration stage 落地。
- 明确同一作用对象的多输入聚合由 module reducer / solver 负责。
- 明确跨对象、跨模块的最终后果聚合由统一 Plan / Arbitration / Commit 负责。
- 明确 MovePush 当前自动 downstream PushRequest 与未来 VM 配置 branch 的 ownership 决策点。

## Non-Goals

- 不在本 proposal 阶段写 C# 实现代码。
- 不把 Movement Reducer 泛化为通用 Aggregator。
- 不新增 runtime mutable handler registry、reflection scan、EventBus 或私有队列。
- 不新增第二套 Plan、Commit、ResultLifecycle 或 TickPipeline。
- 不在本 change 实现 Rotate、Rope、Damage、Tag、Relation 或完整 GE apply。
- 不要求立即移除 Move / Push 的硬编码 request id。

## Decisions

### Decision: 行为配置只拥有 VM 编排

行为配置最终聚合为 VM 可读数据：

```text
BehaviorDefinition
BehaviorStep
BehaviorResultTransition
BehaviorTagPolicy buffers
后续 approved config source / baked entity / blob reference
```

VM 可以根据配置：

```text
推进 step
创建 BehaviorRequest
等待 BehaviorResult
记录 BehaviorLastResult
按 ResultKind / ReasonMatchMode / ReasonId branch
等待 tick
finish / fail
```

VM 不可以根据配置：

```text
直接写 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy
直接写 ActiveGameplayEffect / OwnedGameplayTag / GameplayModifierAggregate
直接创建 final BehaviorResult
直接跳过 request declaration / resolver / consequence / plan / commit
```

### Decision: 第一版配置来源对齐 Luban 到 ECS/baked runtime definition

后续配置会接 Luban，因此第一版实现不走长期 ScriptableObject-like runtime 数据，也不把测试内 builder 当正式配置来源。第一版边界应面向：

```text
Luban / 生成配置
-> build/editor/baking 或等价导入步骤
-> ECS entity / buffer / blob reference
-> BehaviorDefinition / BehaviorStep / BehaviorResultTransition
```

测试内 builder 只作为 EditMode 测试工具，用来构造同等 runtime definition 数据；它不代表正式配置来源，也不成为运行时配置入口。

Runtime hot path 只消费已准备好的 ECS / blob runtime data，不解析 Luban 原始表、文本、反射 metadata 或 editor object。

### Decision: Request declaration 配置属于 request stage

`RequestTypeId` 是配置和模块 adapter 的连接点，但它不是 VM 私有语义。

后续配置化方向是：

```text
RequestTypeId
-> typed request input requirement
-> resolver strategy / scope / edge filter declarations
-> optional claim / policy declarations
-> module adapter input declaration
```

这些映射必须在 `BehaviorRequestDeclarationSystemGroup` 或等价 approved declaration stage 落地。VM core 仍只创建 `BehaviorRequest` envelope，不需要知道 Move / Push、Rotate、Rope 或其他具体模块。

### Decision: 第一版不落地 request declaration 配置 adapter

request declaration 配置的长期方向仍是：

```text
RequestTypeId
-> resolver strategy
-> resolver scope
-> typed movement input / module adapter input
```

但第一版实现不落地 request declaration 配置 adapter。原因是现有 MovePush 已经拥有 `BehaviorMoveRequestDeclarationSystem` / `BehaviorPushRequestDeclarationSystem`，如果本 change 再新增一个配置型 declaration system，会让同一 request declaration 出现两个并行入口。

因此本 change 只实现 Runtime / Program 层的数据驱动：配置生成 `BehaviorDefinition`、`BehaviorStep` 和 `BehaviorResultTransition`，Runtime 只发 `BehaviorRequest` envelope 并按 result branch。Move / Push 的 resolver contract、scope 和 typed input 仍由现有 MovePush declaration 负责。

后续如果要配置化 request declaration，必须单独 OpenSpec 决定：

```text
方案 A：配置 catalog 替换现有模块声明入口
方案 B：配置只作为 authoring / baking 输入，生成现有 typed input / request authoring 数据
```

不能让配置 declaration adapter 与现有模块 declaration 长期并行。

### Decision: 第一个聚合点是 module reducer / solver

同一作用对象、同一模块语义下的多输入先由 typed reducer / solver 聚合。例如 Movement：

```text
多个 movement contribution
-> Movement Contribution Reducer
-> Movement Solve Outcome
-> CanMove / Blocked / Neutralized / Unresolved
```

后续 Attribute、Tag、Damage、Relation、Destroy 或 GE 聚合如果需要类似能力，必须定义自己的 typed reducer 或 authority boundary，不能复用 Movement Reducer 作为通用 Aggregator。

### Decision: 第二个聚合点是 Plan + Arbitration + Commit

各模块只产出非权威 final plan / typed effect / conflict key：

```text
Movement final GridDisplacement effect
未来 Damage effect
未来 Tag operation effect
未来 Relation intent effect
未来 Destroy intent effect
```

所有 final consequence 必须进入统一 Plan 上下文，再由 Plan Arbitration 做跨对象、跨模块冲突选择，最后由对应 Commit 写权威事实。

配置不能创建私有提交路径，也不能让模块按配置直接写权威事实。

### Decision: MovePush downstream push ownership 必须单一

当前事实：

```text
BlockedByPushable outcome
-> BehaviorMovePushBlockedByPushableSystem
-> 创建 ready tick PushRequest
-> source request terminal = Succeeded / PushRequestCreated
```

第一版保持方案 A：MovePush 自动 propagation 继续作为 downstream push 的 owner。

```text
BlockedByPushable outcome
-> MovePush handler 创建 ready tick PushRequest
-> source request terminal = Succeeded / PushRequestCreated
-> VM 可以按 PushRequestCreated result 做后续 branch
```

第一版不让 VM 配置显式 branch 再发同一个 PushRequest。也就是说，配置可以观察 `PushRequestCreated` 结果并决定后续 step，但不能和 MovePush handler 同时拥有 downstream PushRequest emission。

如果未来配置要表达：

```text
Move step
-> BranchOnLastResult(Blocked / Pushable)
-> Push step
```

则 `BlockedByPushable -> PushRequest` 不能同时由 MovePush handler 自动发和 VM branch 再发。后续实现必须选择其中一种 ownership：

```text
方案 A：保持 MovePush 自动 propagation，VM 只按 PushRequestCreated result branch。
方案 B：MovePush 只输出 result / context，VM 配置显式发 Push step。
```

本 change 采用方案 A；方案 B 需要后续单独 OpenSpec 或本 change 的明确修订。

## Risks / Trade-offs

- 风险：把 request declaration 配置误放进 VM core，导致 VM 依赖具体模块。
  - 缓解：spec 要求 VM 只创建 request envelope，declaration stage 才补具体 resolver / typed input。
- 风险：配置直接生成 final effect，绕过 module reducer / solver。
  - 缓解：spec 要求同一作用对象多输入必须先进入 typed reducer / solver。
- 风险：配置直接提交事实，绕过 Plan / Commit。
  - 缓解：spec 要求 final effect 必须经 Plan Arbitration 和 Commit。
- 风险：MovePush 自动 push 和 VM branch push 双发。
  - 缓解：spec 明确 downstream push ownership 必须单一。

## Migration Plan

1. 先补 OpenSpec 边界和任务清单。
2. 实现阶段优先增加面向 Luban 的只读配置 catalog / baked definition 到 ECS definition 的测试切片。
3. 不增加 request declaration 配置 adapter；保留 MovePush 当前声明入口，避免同一 request declaration 并行双入口。
4. 用测试证明 Runtime 配置边界不依赖 MovePush 私有类型；Runtime 只创建 request envelope 和按 result branch。
5. 保持 MovePush 自动 downstream push ownership；VM 配置只 branch `PushRequestCreated` result，不重复发 PushRequest。
6. 实现完成后更新 Path 双向依赖，并运行相关 EditMode 测试。

## Confirmed Decisions

- 第一版配置来源面向 Luban，落地为 ECS/baked runtime definition 或等价 runtime data；测试 builder 只做测试工具。
- 第一版 MovePush downstream push ownership 保持自动 propagation；VM 配置只消费 `PushRequestCreated` result 做 branch，不重复发 PushRequest。
- 第一版不落地 request declaration 配置 adapter；resolver / scope / typed movement input / claim / policy 的配置化后续单独扩展。
