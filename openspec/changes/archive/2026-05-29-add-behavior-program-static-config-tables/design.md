## Context

当前行为 VM 已经有稳定的 runtime 执行数据：

```text
BehaviorDefinition
BehaviorStep
BehaviorResultTransition
BehaviorDefinitionConfigWriter
BehaviorDefinitionValidator
BehaviorProgramRuntimeAdvanceSystem
```

这些数据能表达 step 推进、发 request、等待 result、按 last result 分支、jump、finish 和 fail。当前缺口不是 VM 执行语义，而是这些定义还没有从正式 Excel / Luban 表源生成。

`add-behavior-static-config-tables` 已经把 request declaration 表源接入，并把生成物从 `Pipeline` 挪到 `Service/Behavior/StaticConfig`。VM 控制流表源也应沿用同一个边界：配置实例归 `StaticConfig`，主管线只消费稳定 runtime 数据。

## Goals

- 用 Excel 表表达行为定义、step 和 result transition。
- 用 Luban schema 表达表结构、类型、引用和基础校验。
- 用 `IdRegistry` 显式分配 `BehaviorDefinitionId`，不使用 hash。
- 让外部启动行为使用 `BehaviorDefinitionId`，不直接传 runtime `Entity`。
- 由 `StaticConfig` bootstrap 预创建 `BehaviorDefinition` entity 和 buffer。
- 让 `BehaviorProgramRuntimeAdvanceSystem` 继续只读 `BehaviorDefinition`、`BehaviorStep`、`BehaviorResultTransition`。
- 不让 VM hot path 解析 Excel、Luban JSON、字符串 id、反射 metadata 或 editor object。

## Non-Goals

- 不实现新行为树解释器。
- 不新增 resolver、claim、movement reducer、plan arbitration 或 commit 聚合点。
- 不配置运行时方向、target entity、blocker、winner 或本次执行数值。
- 不把 Move / Push 当成 VM 抽象本身。
- 不让配置直接写 resolver output、contribution、plan、result、transient event 或权威事实。
- 不把 `Pipeline/Runtime` 变成生成配置实例目录。

## 表里会配什么

第一版 VM 控制流表只配“这条行为怎么走流程”。

### `BehaviorDefinition.xlsx`

一行表示一个行为定义。

```text
behaviorId: ref IdRegistry(BehaviorDefinition)
runtimeMaxStepsPerTick: int
enabled: bool
desc: string
```

例子：

```text
behaviorId = 尝试移动
runtimeMaxStepsPerTick = 16
enabled = true
```

### `BehaviorProgramStep.xlsx`

一行表示某个行为里的一个 step。step 用编号，不用额外 `stepId`。

```text
behaviorId: ref IdRegistry(BehaviorDefinition)
stepIndex: int
op: BehaviorStepAdvanceMode
requestId: ref IdRegistry(RequestType), 仅 WaitRequest 使用
priority: int
waitTicks: uint
resultContinuationDelayTicks: uint
targetStepIndex: int, Jump 或 Branch fallback 使用
branchFallbackMode: BehaviorBranchFallbackMode
desc: string
```

例子：

```text
behaviorId | stepIndex | op                 | requestId | targetStepIndex | fallback
尝试移动   | 0         | WaitRequest        | 移动请求  |                 |
尝试移动   | 1         | BranchOnLastResult |           | 4               | JumpToTarget
尝试移动   | 2         | Finish             |           |                 |
尝试移动   | 3         | WaitRequest        | 推动请求  |                 |
尝试移动   | 4         | Fail               |           |                 |
```

生成器必须校验：

```text
同一个 behaviorId 下 stepIndex 从 0 开始且连续
stepIndex 不能重复
WaitRequest 必须有 requestId
非 WaitRequest 不得有 requestId
Jump 的 targetStepIndex 必须存在
Branch fallback 为 JumpToTarget 时 targetStepIndex 必须存在
Finish / Fail 不得携带 requestId 或 targetStepIndex
```

### `BehaviorResultTransition.xlsx`

一行表示某个 Branch step 按 result 跳到哪个 step。

```text
behaviorId: ref IdRegistry(BehaviorDefinition)
fromStepIndex: int
resultClassId: BehaviorResultClassId
reasonMatchMode: BehaviorResultReasonMatchMode
reasonId: ref IdRegistry(ResultReason), Exact 时使用，Any 时可为空
nextStepIndex: int
desc: string
```

例子：

```text
behaviorId | fromStepIndex | resultClassId | reasonMatchMode | reasonId | nextStepIndex
尝试移动   | 1             | Succeeded     | Any             |          | 2
尝试移动   | 1             | Blocked       | Exact           | Pushable | 3
尝试移动   | 1             | Rejected      | Any             |          | 4
尝试移动   | 1             | Failed        | Any             |          | 4
```

生成器必须校验：

```text
fromStepIndex 必须存在且 op 必须是 BranchOnLastResult
nextStepIndex 必须存在
同一 behaviorId + fromStepIndex + resultClassId + Exact reasonId 不能重复
同一 behaviorId + fromStepIndex + resultClassId 不能有多个 Any transition
Exact 必须有 reasonId
Any 不依赖 reasonId，且运行时不把 reasonId = 0 当隐式 wildcard
```

## Id 与 enum 使用规则

保留 enum 的仅限稳定 VM 指令集：

```text
BehaviorStepAdvanceMode
BehaviorBranchFallbackMode
BehaviorResultReasonMatchMode
```

`ResultClassId` 保留为 VM 控制流稳定大类：

```text
Succeeded
Failed
Rejected
Blocked
Interrupted
```

可扩展业务概念必须走 id：

```text
BehaviorDefinitionId
RequestTypeId
ResultReasonId
ModuleId
ResolverContractId
PolicyId
ClaimResourceId
```

## Runtime 接入边界

启动行为时，外部不再直接传 `BehaviorDefinition` entity，而是传稳定 id：

```text
BehaviorStartRequest(BehaviorDefinitionId)
```

`StaticConfig` 负责：

```text
BehaviorGeneratedDefinitionCatalog
-> BehaviorGeneratedDefinitionBootstrapSystem
-> 创建 BehaviorDefinition entity
-> 写 BehaviorDefinition / BehaviorStep / BehaviorResultTransition
-> 写 BehaviorDefinitionId 到 entity
-> 建立 BehaviorDefinitionId -> Entity lookup
```

`BehaviorStartRequestSystem` 负责：

```text
读取 BehaviorStartRequest.DefinitionId
查找已预创建的 BehaviorDefinition entity
找到则创建 runtime
找不到则确定性失败或记录诊断，并销毁 start request
```

`BehaviorProgramRuntimeAdvanceSystem` 不应知道 Excel、Luban、JSON 或字符串 id。它继续只读 `BehaviorDefinitionRef.Definition` 指向的 runtime definition entity。

## 目录边界

生成配置实例放在：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig
```

不要放在：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline
```

`Pipeline/Runtime` 只保留稳定 VM 组件、控制系统、执行系统、validator 和共享 writer，不承载具体生成表实例。

## Validation Strategy

工具层：

```text
重复 behaviorId 失败
重复 stepIndex 失败
stepIndex 断号失败
引用不存在的 requestId / reasonId 失败
id kind 不匹配失败
transition target 越界失败
transition from 非 BranchOnLastResult 失败
重复 Exact / Any transition 失败
```

Unity EditMode：

```text
生成 definition catalog 能创建 BehaviorDefinition entity
StartRequest 通过 BehaviorDefinitionId 启动 runtime
未知 BehaviorDefinitionId 不创建 runtime，并走确定性失败/诊断路径
配置的 WaitRequest step 只发标准 BehaviorRequest envelope
配置的 BranchOnLastResult 按 ResultClassId + ReasonMatchMode + ReasonId 跳转
生成配置不在 Pipeline 目录下
VM 不读取 Excel / Luban JSON / 反射 metadata
VM 控制流不写权威世界事实
```

手动端到端：

```text
打开 Excel，确认一个行为定义只配 definition、step 和 transition
运行生成脚本，确认 generated catalog 数字 id 来自 IdRegistry
在 Unity 启动该 behaviorId，确认 runtime 创建并发出 Move request
投递不同 BehaviorResult，确认 BranchOnLastResult 跳到对应 step
确认 resolver、reducer、Plan Arbitration、Commit 仍走现有聚合点
确认 Pipeline 目录不出现生成的 definition catalog
```

## Risks / Trade-offs

- 风险：启动系统为了兼容旧测试同时支持 entity 和 id，形成两条生产路径。
  - Mitigation：实现阶段可以短期迁移测试，但生产路径只保留 `BehaviorDefinitionId -> definition entity` lookup；旧 direct entity 入口不得作为并行运行时路径保留。
- 风险：step 表用编号后插入 step 需要改 transition。
  - Mitigation：第一版接受这个成本，换来表结构简单、runtime 结构一致和校验直接。
- 风险：预创建所有 definition entity 增加少量启动成本。
  - Mitigation：第一版行为数量小，边界清楚优先；后续如有性能数据再考虑 lazy / blob 化。
