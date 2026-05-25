## Context

Behavior Service 当前已经有以下已完成链路：

```text
BehaviorRuntime
-> BehaviorRequest
-> Resolver output
-> Claim Candidate
-> Claim Arbitration
-> BehaviorAcceptedClaimIntent 或 BehaviorRequestTerminal
-> Request / Result Lifecycle
```

这些模块目前主要通过 ECS 组件连接，这是正确方向。但实现仍存在几个会阻碍后续改层的点：

```text
Runtime 生成 request 时没有独立 request declaration / build 层。
Resolver concrete scope / edge filter 仍容易需要中心系统知道具体类型。
Claim Candidate 中心系统写死 resolved output 到 claim 资源的映射。
BehaviorAcceptedClaimIntent 缺少后续 pending / resolved 生命周期边界。
Payload、Scope、GridCell、Motion Resolve、TagPolicy 等概念仍有语义待校准。
```

## Goals / Non-Goals

Goals:

- 用 DOTS 适合的方式建立接口契约：组件契约、system group、泛型约束和 closed generic system。
- 保证新增 resolver strategy 不修改 Runtime / Claim / Arbitration。
- 保证新增 scope / group / cache declaration 不修改中心 resolver validation。
- 保证新增 claim mapper 不修改 Resolver / Arbitration。
- 保证 Runtime 只依赖 `BehaviorRequest` envelope。
- 给 accepted intent 增加明确的下游生命周期语义。
- 补上 EditMode 测试证明模块扩展不影响其他层。

Non-Goals:

- 不实现 BehaviorExecutionPolicy / Gate / Interrupt。
- 不实现 Rule Resolve / Consequence Resolve。
- 不实现 Commit / Trace。
- 不实现完整 GameplayTag / GameplayEffect。
- 不引入运行时反射 registry、事件总线或独立并行行为入口。
- 不把 group / cache 变成权威事实。

## Decisions

### Decision: DOTS 接口形态

本项目的 Behavior Service 接口不采用运行时 C# interface 虚调用作为主边界。接口以以下方式表达：

```text
输入组件契约
输出组件契约
SystemGroup 阶段
泛型约束
closed generic concrete system
EditMode 契约测试
```

允许使用无状态 static helper 或泛型 helper 复用代码；这些 helper 不能成为新的权威事实来源、runtime registry 或事件分发路径。

### Decision: Runtime 只创建 request envelope

Runtime 只负责推进执行状态并创建 `BehaviorRequest`。RequestTypeId 后续来自配置表，Request Build / Declaration 阶段负责根据配置补齐：

```text
target 选择
resolver strategy marker
scope / group / cache declaration
edge filter marker
claim mapping 配置
priority / params
```

Runtime 不直接依赖 resolver strategy、claim resource 或 arbitration 具体类型。

### Decision: Resolver 中心只校验声明计数

Resolver 中心 validation 只判断：

```text
strategy count
scope / group / cache declaration count
edge filter count
```

新增 concrete scope、group、cache、edge filter 或 strategy 时，通过新增 declaration system 和 strategy system 接入。中心 validation 不硬编码 `RigidBodyScopeTag`、`HealthBodyScopeTag`、`HardEdgeTag`、`HealthEdgeTag` 等具体类型。

### Decision: Claim mapping 独立于 arbitration

Claim mapping 负责把 resolver output 和 request 配置转成 `BehaviorClaimCandidate`。Claim Arbitration 只裁决已有 candidate，不知道 candidate 来自 body、member、edge、grid、tag 或 attribute。

第一版可以保留现有 resource kind，但必须把“映射规则可配置 / 可扩展”作为接口边界。

### Decision: 本 change 不重命名 BehaviorVm tick flag

`TickPipelineFlags.BehaviorVm` 当前授权整个 Behavior Service 阶段，包括 Runtime、Request / Result Lifecycle、Resolver、Claim Mapping 和 Claim Arbitration。

本 change 不把该 flag 改名为 `BehaviorService`，也不拆更细 tick phase。原因是 tick flag rename 会影响 Tick、Runtime、Resolver、Claim、Lifecycle 和测试全链路，收益主要是命名更准确，容易把模块化契约重构扩大成全局迁移。

后续如果要改名为 `BehaviorService` 或拆分更细授权阶段，单独走 rename / tick phase change。

### Decision: 本 change 保留 BehaviorClaimResourceKind enum

本 change 保留 `BehaviorClaimResourceKind`，先把 resolver output 到 claim candidate 的映射从中心系统职责中抽出为 claim mapping 契约。

`ResourceTypeId` / configurable resource key 是长期方向，但迁移会同时影响 candidate、accepted intent、arbitration key、测试和后续 rule resolve，属于资源锁模型升级，不混入本次模块化契约 change。

### Decision: 本 change 拆出 Priority，Payload 不再承担 priority

`Payload` 当前已经实际承担 priority 语义，这是接口污染。本 change 将 `BehaviorRequest` / `BehaviorStep` 的 priority 语义拆成明确字段，例如 `Priority` 或 `RequestPriority`，claim candidate 从明确 priority 字段读取。

完整 params 系统暂不实现，只在 request declaration / config 方向预留。`Payload` 可以临时保留为 legacy / param 占位，但不能继续作为 priority 来源。

### Decision: 本 change 不重命名 BehaviorPropagationResolver

本 change 不把 `BehaviorPropagationResolver` 大规模重命名为 `BehaviorTargetResolver`。该 rename 会影响文件名、类型名、测试名和 OpenSpec 历史语义，容易掩盖本次目标。

本 change 只拆清职责：中心 declaration validation、resolver strategy 和 target resolver 扩展接口。后续如果确认不做多跳 propagation traversal，再单独走 rename change。

### Decision: Accepted intent 不是最终结果

`BehaviorAcceptedClaimIntent` 表示资源锁裁决通过，后续仍要进入 Rule Resolve / Commit。它不能创建成功 `BehaviorResult`，不能写权威事实，也不能作为 Presentation 事实来源。

本 change 只补清晰状态和测试边界，不实现后续 Rule Resolve。

## Risks / Trade-offs

- Trade-off: 模块化会增加系统数量和测试数量，但减少后续跨层改动。
- Risk: 过早抽象导致概念漂移。缓解：本 change 只抽已完成链路的接口，不实现 TagPolicy / Rule Resolve / Commit。
- Risk: 继续保留 enum resource kind 会限制扩展。缓解：本 change 记录长期 ResourceTypeId 方向，但代码可先保持最小兼容。
- Risk: 文件拆分和 system group 调整可能改变 Unity 更新顺序。缓解：新增真实系统顺序 EditMode 测试。

## Migration Plan

1. 盘点已完成 Behavior Service 组件契约和系统顺序。
2. 新增或调整 Behavior Service system group / 子阶段，先保持行为不变。
3. 抽出 request declaration / resolver declaration / claim mapping 的扩展接口。
4. 用 test-only strategy / scope / claim mapper 证明新增模块不改旧层。
5. 修正 `Payload` / `RequestId` / accepted intent 等已知接口风险，不引入新玩法。
6. 更新 Goal / Path 文档和测试清单。

## Resolved Questions

- `BehaviorVm` tick flag 本 change 不改名；文档和测试明确它当前授权整个 Behavior Service 阶段。
- `BehaviorClaimResourceKind` 本 change 不迁移到 `ResourceTypeId`；先保留 enum 并抽出 claim mapping 契约。
- `Payload` 本 change 拆出明确 `Priority` / `RequestPriority`；完整 params 系统只预留，不实现。
- `BehaviorPropagationResolver` 本 change 不重命名；先拆 declaration validation 与 resolver strategy 扩展接口。
