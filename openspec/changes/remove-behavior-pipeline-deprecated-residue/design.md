## Context
当前 Behavior Service 已经按主链路运行：

```text
Runtime / Request
-> Resolver
-> Claim
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
```

`Payload` 曾经作为早期 request / step 上的整数占位存在，但现在 priority 已经是显式字段，movement direction 已经由 `BehaviorGridDisplacementInput` / MovePush typed input 表达，request declaration 也不再暴露 `Param0`。继续保留 `Payload` 会制造一个没有合法语义但仍可被写入的参数旁路。

Movement Aggregator 已被重新命名为 Movement Contribution Reducer。active code/spec/path 中继续出现 Aggregator 词时，会和未来 GE / Attribute / Tag Aggregator 语义冲突。

另外，已有 console warning 指向部分 `UpdateBefore` / `UpdateAfter` 声明无效。排序声明如果和真实 group 关系不一致，会让文档和测试看起来有保障，但 Unity 实际没有采用该约束。

## Goals / Non-Goals
- Goals:
  - 删除 active request envelope 和 runtime step 上的 legacy `Payload`。
  - 让 request 参数只能通过明确 typed component 或未来批准的参数系统表达。
  - 清理 active 代码、测试、Path、Goal、current specs 中的旧 Aggregator 残留。
  - 清理无效或冗余排序声明，并用测试验证真实主链路顺序。
  - 保持 Move / Push 现有 v0 行为等价。
- Non-Goals:
  - 不实现结构化 Trace。
  - 不实现 GE / Attribute / Tag Aggregator。
  - 不实现 MovementPermission、PushWeight、AtomicPushChain 或 PushBackfill。
  - 不拆 Movement Reducer 的 Neutralized / Unresolved terminal owner；只继续记录为 v0 债务。
  - 不新增 EventBus、Channel、独立 Motion 层、私有 Commit 或私有 ResultLifecycle。

## Decisions
- Decision: `BehaviorRequest.Payload` 和 `BehaviorStep.Payload` 一起移除。
  - Reason: 如果只删 request payload，step payload 会成为继续恢复 legacy request payload 的隐形入口。
  - Alternative: 保留 step payload 为未来参数占位。拒绝，因为未来参数需要 typed input 或独立批准的配置参数系统，不应复用无类型整数。

- Decision: 测试从“payload 不被使用”改为“payload 不存在且 typed input 才有效”。
  - Reason: 当前风险不是 payload 被错用，而是 payload 字段存在本身继续诱导错用。

- Decision: Aggregator 词只在历史 archive 或明确说明 GE 未来 Aggregator 时保留。
  - Reason: active Movement 代码和当前 spec/path 应统一使用 reducer/reduction，避免和 GE 语义混线。

- Decision: 排序清理只修正真实生命周期顺序和 Unity warning，不改变主链路阶段语义。
  - Reason: 这是 hygiene，不应趁机引入新阶段或重排业务含义。

## Risks / Trade-offs
- Risk: 测试或 debug helper 曾经用 payload 作为便利占位，删除后会出现较多编译点。
  - Mitigation: 逐个 request 构造 helper 改为只填 envelope 字段，并补充编译级 EditMode 测试。
- Risk: 排序属性改动可能影响 current tick request / result lifecycle。
  - Mitigation: 使用真实 `TickServiceSystemGroup` 或等价 group-order harness 验证 Runtime request emission、downstream terminal、result lifecycle、cleanup 的顺序。
- Risk: Goal 文档存在编码异常，直接大范围重写会扩大变更。
  - Mitigation: 只替换必要残留文本；如果局部编码不可安全编辑，则在 Path 文档记录当前事实，并把 Goal 清理列为单独人工检查项。

## Migration Plan
1. 删除 request / step payload 字段和所有赋值点。
2. 更新 tests/helpers，移除 payload 构造和断言。
3. 更新 specs/path/goal 中 active legacy payload 描述。
4. 清理 active Aggregator 残留，只保留 archive 历史记录和 GE 未来语义说明。
5. 清理 ordering attributes，并运行相关 EditMode 测试。
6. 更新 Path 双向依赖和验证命令。
