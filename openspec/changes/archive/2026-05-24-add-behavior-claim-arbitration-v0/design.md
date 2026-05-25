## Context

arbitration 的输入是 claim candidate，不是 resolver candidate。它只处理真实共享资源上的冲突，不把父子关系、request 类型或 resolver strategy 当成互斥依据。

当前已有 request-result lifecycle，所以下游失败统一通过 terminal request 回到 `BehaviorResult`，arbitration 不直接唤醒 runtime。

## Goals / Non-Goals

Goals:

- 定义 claim arbitration v0。
- 消费 claim candidate 并确定性选出 winner / loser。
- 输出 accepted intent 和 rejected request。
- 把 rejected request 接入 request-result lifecycle。
- 保持排序不依赖 ECS query 顺序。

Non-Goals:

- 不做 motion resolve。
- 不做 commit。
- 不做 tag gate / interrupt。
- 不做复杂 merge / queue / additive 规则。
- 不新增独立结果分发路径。

## Decisions

### Decision: 冲突只发生在共享资源上

只有指向同一资源 key 的 exclusive claim candidate 会互斥。父子关系、body 成员关系、resolver strategy、request type 本身不直接产生互斥。

### Decision: v0 只做 Exclusive 仲裁

第一版只支持：

```text
priority 高者优先
priority 相同用 StableEntityId
StableEntityId 相同用 RequestId / sequence
```

复杂资源共享留到后续 OpenSpec。

### Decision: 败者进入 result 生命周期

arbitration 给败者 request 添加 `BehaviorRequestTerminal(ArbitrationFailed)`，由 request-result lifecycle 统一创建 `BehaviorResult`。arbitration 不直接销毁 request，不直接恢复 runtime。

## Risks / Trade-offs

- Trade-off: v0 规则简单，暂不表达共享、合并、排队。收益是确定性明确、可先打通行为链。
- Risk: candidate 粒度如果不正确，arbitration 结果会失真。缓解：arbitration 不回头解析世界，只依赖 candidate 合约；发现粒度问题先修 candidate change。

## Migration Plan

1. 定义 accepted / rejected 输出。
2. 按资源 key 聚合 claim candidate。
3. 实现 deterministic exclusive winner。
4. 给 loser request 标记 `ArbitrationFailed` terminal。
5. 增加 EditMode 测试和文档。
