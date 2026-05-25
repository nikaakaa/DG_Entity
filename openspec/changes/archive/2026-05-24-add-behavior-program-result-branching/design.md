## Context

当前行为程序运行时已经有：

```text
BehaviorDefinition + BehaviorStep buffer
BehaviorRuntime + BehaviorStackFrame
BehaviorWaitRequest
BehaviorResultResolveSystem
BehaviorProgramRuntimeAdvanceSystem
```

当前 result resume 的边界仍是最小版：

```text
Succeeded -> runtime 回 Running / WaitingForTick
非 Succeeded -> runtime Failed
```

这能证明 request / result 回链，但不能表达 GA 技能流程中的结果分支。例如同一个 `Blocked` result 对不同 GA 可能意味着：

```text
进入 PushRequest 分支
进入 ReboundRequest 分支
直接 Fail
进入 recovery step
```

这些分支如果写进后果求解或 request 类型，会让后果系统知道行为脚本下一步，破坏现有分层。

## Goals / Non-Goals

Goals:

- 在 Behavior Program Runtime 内增加最小 result branch 控制流。
- 让 GA 配置可以表达 `Succeeded / Blocked / Rejected / Failed` 等 result 后的下一步。
- 保持运行时控制流为纯数据、Burst-friendly、可配置、可测试。
- 不让 request、resolver、claim、consequence resolve 或 commit 承载 GA 下一步逻辑。
- 保持 runtime / world step budget 对 jump / branch 生效。

Non-Goals:

- 不实现完整 VM 字节码。
- 不实现通用 if 表达式、局部变量、函数调用、并行子行为、WaitAny / WaitAll。
- 不实现 AI 行为树、selector、decorator、blackboard。
- 不实现完整行为编辑器；本 change 只提供编辑器未来可生成的数据结构。
- 不实现新的 world fact 写入、consequence resolve 或 commit。

## Decisions

### Decision: 控制流属于 Behavior Program Runtime

`BehaviorResult` 只表示世界对 request 的最终回答。GA 下一步由 `BehaviorProgramRuntimeAdvanceSystem` 根据 runtime 上的 last result 和 definition 上的 transition 配置决定。

因此控制流不放在：

```text
Resolver
Claim Candidate
Claim Arbitration
Behavior Consequence Resolve
Commit
Presentation
```

### Decision: ResultResolve 只交还结果

`BehaviorResultResolveSystem` 负责：

```text
匹配 BehaviorWaitRequest
验证 result 可用
记录 BehaviorLastResult 或等价数据
消费 result
让 runtime 回 Running 或 WaitingForTick
```

它不负责决定 `Blocked` 是否进入 push、fail 或 recovery。该决定留给 Program Runtime 的 branch step。

### Decision: 第一版只做 result branch 和 jump

第一版最小控制语义：

```text
BranchOnLastResult
Jump
Finish
Fail
```

已有 `SameTick / NextTick / WaitTicks / WaitRequest` 继续保留或做兼容迁移。实现时可以选择在现有 `BehaviorStepAdvanceMode` 上增加枚举，也可以引入更准确的 `BehaviorStepOp`，但必须保持 OpenSpec 定义的边界。

### Decision: 使用数字 ReasonId 做热路径匹配

运行时分支匹配使用：

```text
ResultKind
ReasonId
```

`FixedString Reason` 只作为调试 / Trace 文本。`ReasonId = 0` 表示 any reason。这样避免在运行时热路径上依赖字符串匹配，后续也更容易 Burst/job 化。

### Decision: transition 是 definition 配置的一部分

推荐数据模型：

```text
BehaviorLastResult
  RequestId
  ResultKind
  ReasonId
  Tick

BehaviorResultTransition
  FromStepIndex
  ResultKind
  ReasonId(0 = any)
  NextStepIndex
```

transition 挂在 `BehaviorDefinition` 或等价定义数据上。runtime 只保存最近一次匹配结果，不把 transition 复制到 runtime。

## Risks / Trade-offs

- Trade-off: Runtime 复杂度增加。收益是新增 GA 流程可以通过配置组合，不把分支散进多个规则系统。
- Risk: 配置循环导致同 tick 无限推进。缓解：复用并测试 runtime 级和 world 级 step budget。
- Risk: transition 越界导致无效 StepIndex。缓解：运行时校验越界并进入 Failed，测试覆盖。
- Risk: `Reason` 文本和 `ReasonId` 不一致。缓解：运行时只认 `ReasonId`，文本仅调试；后续配置生成器负责映射。
- Risk: 当前 `BehaviorStepAdvanceMode` 同时承担 step op 和 result continuation，继续扩展会命名混乱。缓解：实现可以保守兼容，但文档中明确后续应收敛为 step op + continuation 的清晰模型。

## Migration Plan

1. 增加 last result / transition 数据。
2. 调整 result resolve：非 `Succeeded` 不再固定让 runtime `Failed`，而是记录 result 后回到 Program Runtime。
3. 增加 branch / jump step 推进。
4. 保持未使用 branch 的旧线性测试可继续通过；没有 transition 时走 default 或失败策略。
5. 补充 EditMode 测试覆盖 result branch、默认分支、越界、预算和世界事实边界。
6. 更新 Path 文档和手动验证步骤。

## Open Questions

- `ReasonId` 的枚举 / 配置来源是否先用 ushort 常量，还是马上接入统一 result reason registry？
- 当前 `BehaviorResult.Kind` 是否需要保留 `Blocked` 作为 branch kind，还是 tag gate 等策略失败也统一映射到 `Rejected`？本 change 先不改变现有 `BehaviorResultKind`。
