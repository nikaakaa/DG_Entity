## Context

当前行为管线已经具备 Runtime / Request、Declaration、Resolver、Claim、Consequence、Plan Arbitration、Commit 和 Result Lifecycle 的主链路。
`add-behavior-config-driven-boundaries` 已明确 VM 配置只能发 request、等待 result 并按 result branch，不得绕过模块 reducer / solver、Plan Arbitration 或 Commit。

新的问题是：未来所有行为都会走配置驱动，但配置必须是静态数据，不能携带运行时值；行为管线抽象不能被 Move / Push 等具体实例污染；同时同一个对象可能被多种行为作用，最终冲突不能藏在某个模块内部。

## Goals

- 定义行为静态配置和运行时输入的分离边界。
- 定义模块拥有静态声明、构建 / 烘焙汇总统一 catalog 的边界。
- 定义 request declaration catalog 的第一版语义范围。
- 定义稳定 id 与 enum 的使用边界。
- 定义 ResultClassId / ResultReasonId 的配置分支边界。
- 明确同一对象多种 final effect 的仲裁位置。
- 明确新增行为不改主管线，只改配置，必要时新增模块策略 / typed module。

## Non-Goals

- 不实现完整 Luban 导入器。
- 不实现完整配置编辑器。
- 不把运行时方向、目标、伤害数值等值写进静态配置。
- 不配置模块内部 reducer / solver 算法。
- 不新增 EventBus、隐藏队列、私有 TickPipeline、私有 Commit 或私有 ResultLifecycle。
- 不把 Move / Push 作为行为管线抽象。
- 不迁移与本 change 无关的业务 enum；本 change 涉及的 Result 语义不做桥接，直接迁移到 id。
- 不实现 Damage / Tag / Attribute / Relation 等新业务模块。

## Decisions

### Decision: 静态配置只描述契约

静态配置描述 `RequestTypeId`、`InputSlotId`、`ResolverContractId`、`ScopeId`、`PolicyId`、`ClaimResourceId`、`ModuleId`、`ResultClassId`、`ResultReasonId`、`PlanKindId`、`EffectKindId`、`ConflictKeyId` 等稳定 id。

静态配置不保存本次执行的方向、目标 entity、数值、当前 blocker、winner 或临时查询结果。运行时值由 request source 写入。

### Decision: Declaration 只校验和翻译

Request Declaration catalog 只说明 request type 进入 declaration stage 时应该具备哪些输入槽、resolver contract、policy、claim 和模块归属。

Declaration 系统可以写标准声明组件和 typed contract，但不能创建 contribution、plan、result、downstream request 或权威事实，也不能主动计算运行时方向、目标或伤害数值。

### Decision: 模块拥有静态声明

每个模块拥有自己的静态声明，例如它支持哪些 request type、需要哪些 input slot、产出哪些 typed contribution / final effect、使用哪些 result reason 和 conflict key。

构建 / 烘焙阶段将模块声明汇总成统一 catalog。运行时行为管线只消费 catalog，不通过中心 switch 或业务 enum 认识所有具体行为。

### Decision: 业务扩展点使用稳定 id

enum 只用于长期稳定的管线控制流。业务扩展点使用稳定 id。

`ResultClassId` 可以表达极少数管线级粗分类；`ResultReasonId` 表达具体原因。新增结果原因必须是 id，不扩大中心 enum。
本 change 涉及到的现有 result enum 语义必须直接迁移为 `ResultClassId` / `ResultReasonId`。旧 result enum 不作为兼容输出、branch 条件或并行事实来源保留，避免形成双轨结果路径。

### Decision: 聚合点分层

聚合点按职责分层：

```text
Claim Arbitration
-> 显式独占执行资源冲突

Module Reducer / Solver
-> 同一业务模块内的同类输入聚合

Plan Arbitration / Final Object Effect Arbitration
-> 同一对象 / fact 上跨模块、跨作用类型的最终冲突和共存判断

Commit
-> 唯一写权威事实
```

同类输入聚合可以在模块里。跨模块、跨作用类型、同一对象最终会发生什么，不能成为某个具体模块的私有裁决。

### Decision: 第一版验证使用测试切片，不把样例当抽象

第一版实现可以使用 test-only request type 或极小 tracer bullet 来证明 catalog 能生成既有 declaration 契约，并证明 Runtime 不知道具体模块。
该样例只用于验收，不进入管线抽象。

## Risks / Trade-offs

- 风险：静态配置字段一次性设计过大。
  - Mitigation：第一版只落最小 catalog 字段，其他字段先在 spec 中明确边界，不急于实现。
- 风险：catalog 变成第二条 declaration 路径。
  - Mitigation：catalog 只能在既有 declaration stage 生成既有 ECS 契约，不新增主阶段或私有入口。
- 风险：对象级最终仲裁被误解为新增主层。
  - Mitigation：将它定义为 Plan Arbitration 的职责扩展或 approved final arbitration seam，不新增绕过 Plan / Commit 的并行管线。
- 风险：直接迁移 result enum 会触碰现有 result 生命周期、VM 分支和测试。
  - Mitigation：迁移范围只限本 change 涉及的 result 语义；实现时不新增桥接组件、兼容输出或并行 result 路径，用 EditMode 测试覆盖旧语义迁移后的行为。

## Resolved Questions

- 第一版实现选择现有 Move / Push request 做最小 catalog 验证，不引入 test-only request type，也不把 Move / Push 推广成行为管线抽象。
- final object effect conflict key 第一版已在数据结构中覆盖 `FactKindId + EffectKindId`，并继续保留现有 `KeyKind + TargetEntity / TargetCell` 匹配字段。
