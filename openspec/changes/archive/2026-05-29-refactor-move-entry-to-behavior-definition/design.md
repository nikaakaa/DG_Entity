## Context

当前有两条 Move 进入方式：

```text
配置行为路径：
BehaviorStartRequest(DefinitionId = 3001)
-> BehaviorProgramRuntimeAdvanceSystem
-> BehaviorRequest(Move)

旧真实入口路径：
RuntimeWorldEditor / Debug PlayerControl
-> 直接创建 BehaviorRequest(Move)
```

两条路径现在并不等价：

```text
旧硬编码 MoveRequest:
Actor = actor
Target = actor
RequestTypeId = MoveRequest
Priority = 1
MoveDirection = 本次输入方向

当前配置 VM 发出的 MoveRequest:
Actor = runtime.Owner
Target = Entity.Null
RequestTypeId = MoveRequest
Priority = 0
没有 MoveDirection
```

因此不能直接把真实入口切到 `BehaviorStartRequest`。必须先让配置 VM 发出的 Move request 对 MovePush 管线等价。

## Goals

- Move 的真实调试 / 玩家入口最终只启动 `尝试移动` 行为定义。
- 配置行为发出的第一个 Move request 与旧入口 Move request 在 MovePush 管线视角等价。
- 方向、actor、target 等本次执行值保持运行时数据，不进入 Excel 静态配置。
- 迁移后真实入口不再保留直接创建 Move request 的并行路径。
- Move / Push 现有 declaration、resolver、Movement Reducer、Plan Arbitration、Commit、Result Lifecycle 聚合点保持不变。

## Non-Goals

- 不新增第二套行为入口。
- 不新增 EventBus、隐藏队列、独立 motion path 或新的 Move 执行系统。
- 不把 direction、target entity、blocker、winner、当前格查询结果写进配置表。
- 不把 Move / Push 模块改成通用输入槽框架。
- 不重构 resolver、reducer、plan arbitration 或 commit。
- 不改变 MovePush ready-tick push 语义。

## Decisions

### 1. 配置只描述控制流

`尝试移动` 配置继续只表达：

```text
0 WaitRequest(移动请求)
1 BranchOnLastResult
2 Finish
3 WaitRequest(推动请求)
4 Fail
```

运行时方向不进配置表。配置中的 priority 允许表达请求优先级，因为它是 step 的静态调度参数，不是本次输入值。

### 2. 启动请求携带运行时输入

真实入口创建 `BehaviorStartRequest(DefinitionId = 3001)`，并在同一个启动请求实体上携带 MovePush 运行时输入。实现阶段优先复用现有 `MoveDirection`，避免先引入通用输入槽抽象。

`BehaviorStartRequestSystem` 创建 runtime 时，将允许的启动输入复制到 runtime entity。`BehaviorProgramRuntimeAdvanceSystem` 在 `WaitRequest(移动请求)` 创建 request 时，再把 runtime 上的输入复制到 request entity。

这不是新入口，只是把同一次行为启动的运行时输入转交给该行为发出的 request。

### 3. VM 发出的 Move request 默认 target 为 owner

当前 Move 旧入口语义是 `Actor = actor` 且 `Target = actor`。为保持迁移等价，配置行为发出的 Move request 必须以 runtime owner 作为 actor 和 target。这个默认只约束本 change 的 Move 迁移，不把 target 写入配置。

### 4. 真实入口迁完后不保留直发 MoveRequest

Runtime World Editor 和 Debug PlayerControl 的用户操作入口迁移后，不得继续直接创建 `BehaviorRequest(Move)`。Move 管线单元测试仍可直接构造 Move request，因为那些测试验证的是 MovePush 模块和聚合点，不是用户入口。

### 5. 入口命令绑定也来自静态配置

Runtime World Editor / Debug PlayerControl 只保留稳定的 `调试移动` command id。该 command 通过 Excel / Luban 生成的 command binding catalog 解析到：

```text
调试移动
-> behaviorId = 尝试移动
-> runtimeInputSlotId = 网格位移输入
-> requestId = 移动请求
-> targetBindingId = Owner目标
```

这段配置只表达“入口命令启动哪个行为、运行时输入交给哪个 request、target 如何从 owner 绑定”。方向值、actor 实体、target 实体、blocker、winner、当前格查询结果仍是运行时数据，不进入配置表。`targetBindingId` 使用 IdRegistry 显式分配数字，不用 enum 扩展业务分支。

## Risks / Trade-offs

- 风险：把 `MoveDirection` 复制逻辑放进 VM 会让 VM 知道 MovePush 细节。
  - Mitigation：实现阶段可以把复制逻辑限定在一个小的运行时输入转交系统或 helper 中，并用测试约束 VM 不读取配置表之外的 MovePush 模块内部流程；不在本 change 泛化输入槽框架。
- 风险：迁移入口后旧测试仍期待 `CreateMoveRequest` 返回 Move request。
  - Mitigation：先改测试语义为“入口创建行为启动请求，并在 full tick 后出现标准 Move request”；MovePush 管线内部测试保留直接 request 构造。
- 风险：`add-behavior-program-static-config-tables` 未手动确认前直接迁移会混淆验收。
  - Mitigation：本 change 的 implementation 依赖上一 change 的生成链路和 catalog 已可用；执行时先确认相关生成物存在并通过自动测试。

## Migration Plan

1. 用测试刻画旧硬编码 Move request 和配置行为 Move request 的差异。
2. 更新 `尝试移动` 配置，将 Move step priority 调整为 1，并重新生成 catalog。
3. 实现启动请求运行时输入转交，使配置行为发出的 Move request 带 `Target = owner` 和 `MoveDirection`。
4. 验证配置行为发出的 Move request 进入现有 MovePush declaration、resolver、Movement Reducer、Plan Arbitration、Commit、Result Lifecycle。
5. 将 Runtime World Editor / Debug PlayerControl 真实入口迁移为创建 `BehaviorStartRequest(3001)`。
6. 删除或改名真实入口里的直接 Move request 创建 helper，避免继续作为用户入口使用。
7. 更新 Path 文档和手动验证步骤。
