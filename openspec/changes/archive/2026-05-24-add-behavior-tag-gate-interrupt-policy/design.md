## Context

当前行为运行时可以通过 `BehaviorControlRequest(Interrupt)` 进入 Interrupted，但缺少统一规则来说明哪些状态会 block、哪些状态能 interrupt、哪些策略 tag 由行为临时 grant/remove。

本 change 只做 policy 层定义，不把 tag policy 变成权威世界 tag，也不做完整 GAS。

## Goals / Non-Goals

Goals:

- 定义统一 tag policy 词表。
- 允许 behavior definition 或 request 携带 tag policy。
- 让 lifecycle、arbitration、runtime 能读取同一份策略。
- 保持 policy 可测试、可组合、可追踪。

Non-Goals:

- 不实现完整 gameplay tag 存储系统。
- 不实现 effect 系统。
- 不实现完整 interrupt 状态机。
- 不实现 tag commit 写入。
- 不绕过现有 request-result lifecycle。

## Decisions

### Decision: 四类语义分开命名

第一版采用四类独立语义：

```text
GrantedTags
BlockedByTags
InterruptByTags
RemovedTags
```

不要把它们混成一个含义不清的 enum。

### Decision: policy 可以贯穿 request

request 可以携带 tag policy，使 resolver / claim / arbitration / lifecycle 读取同一份约束。definition 也可以提供默认 policy，但落到执行链时仍要能在 request 上追踪来源。

### Decision: tag policy 不是权威事实

tag policy 是规则描述。真正世界 tag 的 grant / remove 仍要由后续 commit 或专门规则系统写入。当前层不能直接写 GameplayTag 事实。

## Risks / Trade-offs

- Trade-off: 多一层策略描述。收益是阻止、授予、打断、移除的语义清晰。
- Risk: 现在扩成完整 tag / effect 系统会拖重链路。缓解：第一版只做 policy 边界和最小读取点。

## Migration Plan

1. 定义 tag policy 数据结构。
2. 明确 policy 挂在 behavior definition 和 request 的最小方式。
3. 让 lifecycle / arbitration / runtime 读取 policy，但不写权威 tag 事实。
4. 增加 EditMode 测试。
5. 更新 Goal / Path 文档。
