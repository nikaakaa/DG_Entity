## Context

当前行为配置驱动已经形成：

```text
Excel / Luban / IdRegistry
-> generated static catalog
-> BehaviorDefinition / BehaviorProgramStep / CommandBinding
-> BehaviorStartRequest
-> Program Runtime
-> standard BehaviorRequest
-> declaration / resolver / module reducer / plan arbitration / commit / result lifecycle
```

问题不在主链路，而在两个边界仍带具体 MovePush 知识：

```text
Pipeline/Runtime/Program/BehaviorRuntimeRequestInputTransfer
-> 直接复制 MoveDirection

StaticConfig/Components/BehaviorCoreStaticIds
-> 暴露 GridDisplacementInput
-> 暴露 TargetScopedRigidBodyResolver
```

这会让新增行为输入时继续打开 Pipeline 或 Core static config，违背“新增行为主要改配置和模块”的方向。

## Goals

- Program Runtime 不引用 `MoveDirection`、`BehaviorPushRequestInput`、Movement contribution、plan effect 或具体 Commit。
- typed runtime input 的复制由模块 adapter 或生成侧 adapter 承担。
- Core static ids 只保留真正通用的 `None` / stable target binding 类 id。
- Movement / RigidBody 具体 id 归 MovePush / Movement 模块声明或 generated catalog。
- Move 行为结果与现有测试语义保持不变。

## Non-Goals

- 不把所有输入都做成无类型 blob。
- 不把运行时方向写进 Excel。
- 不新增 EventBus、隐藏队列、私有 TickPipeline 或第二条 request path。
- 不在本 change 中处理 ResultReason 模块化、Debug command 泛化或非 movement commit。

## Decisions

### Decision: 用模块 adapter 承担 typed input transfer

Program Runtime 仍负责创建 request envelope 和等待 request result，但不直接复制具体 typed input。它只调用一个受控的 runtime input transfer seam，或让该 seam 由模块侧 adapter / generated adapter 实现。

MovePush adapter 负责：

```text
BehaviorStartRequest + MoveDirection
-> BehaviorRuntime 持有可转交的 Move runtime input
-> 匹配 RequestTypeId = Move 时
-> emitted BehaviorRequest(Move) 获得 MoveDirection
```

adapter 不能解析目标、不能聚合 movement、不能创建 downstream Push、不能写 authoritative facts。

### Decision: Core static ids 不拥有业务 id

`BehaviorCoreStaticIds` 只保留：

```text
NoneInput
NonePolicy
NoneClaimResource
```

以及确认为跨行为通用的 target binding 等 id。Movement / RigidBody 相关 id 应从模块静态声明、IdRegistry、generated catalog 或模块常量读取。

### Decision: 第一版不要求全生成 input transfer

长期可以由 Excel / Luban 描述 input slot 到 typed adapter 的绑定并生成 adapter catalog。第一版只要求 MovePush 的 adapter 离开 Pipeline，并且有测试证明新增 typed input 不再需要改 Program Runtime core。

## Risks / Trade-offs

- 如果 adapter seam 设计过宽，会变成新的 runtime handler registry。实现时必须保持 ECS data / static catalog / concrete system 风格，不引入反射扫描或运行时可变注册表。
- 如果 id 移动过猛，可能影响已有生成器和测试。实现应先保留数字值不变，只移动所有权和引用位置。
- 如果直接删除旧常量导致迁移风险过大，可以短期保留 obsolete 测试 oracle，但生产运行时不得继续通过 Core static id 读取 Movement / RigidBody 业务 id。

## Validation Strategy

- EditMode 测试证明 Program Runtime hot path 不引用 `MoveDirection`。
- EditMode 测试证明 Move 的 runtime direction 仍能从 start request 转交到 emitted Move request。
- EditMode 测试证明非 Move request 不会因为 runtime 上有 Move 输入而收到 Move input。
- EditMode 测试证明 generated declaration catalog 仍能解析 Movement / RigidBody 数字 id，且数字 id 来自 `IdRegistry`。
- 手动验证 Runtime World Editor / Debug PlayerControl Move 仍然通过 `尝试移动` 行为进入标准 Move request，并完成空格移动、撞墙失败、PushBox downstream push。
