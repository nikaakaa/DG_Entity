## Context

当前 Move / Push 已经从 Request/Core 和 Movement/Core 中拆出，但阅读代码时仍会看到三类摩擦：

```text
1. 具体业务 declaration 直接手写通用 resolver marker / scope marker。
2. Consequence 子阶段命名是稳定骨架，但 MovePush 是第一个也是唯一 adapter，容易被误解成主管线。
3. 后续 Rotate / Rope 如果直接复制 MovePush declaration + producer + handler，Pipeline 会继续被业务语义牵着走。
```

本 change 只做边界收敛，不改行为语义。

## Goals

- 稳定 Behavior Pipeline 主阶段：后续能力默认不改 `BehaviorServiceSystemGroups.cs`。
- 让 module adapter 的职责更清楚：声明输入、产出 typed contribution / outcome / downstream request。
- 把通用 resolver 目标策略声明抽成可复用 helper / seam，减少业务模块重复手写。
- 给组合体旋转、绳子链接保留同一扩展模式。

## Non-Goals

- 不实现 Rotate / Rope。
- 不把 Movement Reducer 泛化为通用 aggregator。
- 不引入 runtime registry / reflection scan / event bus。
- 不把模块执行改成 C# interface dispatch。
- 不处理 Burst/job 热路径改造；该方向属于 `refactor-dots-burst-friendly-hot-paths`。

## Decisions

### Decision: Pipeline 只拥有稳定 stage 与共享契约

`Pipeline` 目录可以保存：

```text
Request envelope / gate
Resolver marker / output / strategy group / declaration validation
Claim candidate / arbitration
Consequence ready marker / shared writer
Plan data / arbitration / source propagation
Commit
ResultLifecycle
Trace
```

它不能保存：

```text
MovePush request id
Rotate request id
Rope request id
具体业务 typed input
具体业务 downstream request handler
具体业务 contribution producer
```

### Decision: Module adapter 挂 stage，不拥有 stage

每个 module 可以有本地 `Request`、`Consequence`、`Presentation` 等子目录，但它们只是“挂到共享 stage 的 adapter”。

```text
Modules/Movement/MovePush/Request -> BehaviorRequestDeclarationSystemGroup
Modules/Movement/MovePush/Consequence -> BehaviorConsequence*SystemGroup
未来 Modules/Rotation/Request -> 同一个 declaration stage
未来 Modules/Rope/Consequence -> 同一个 consequence stage
```

module 不创建自己的 TickPipeline、Commit、ResultLifecycle。

### Decision: 通用 resolver contract helper 放在 Resolver seam

MovePush 当前需要：

```text
BehaviorResolveWithTargetScopedBody
BehaviorResolveScope<RigidBodyScopeTag>
```

未来 Rotate / Rope 也会常用这个组合。可以新增无状态 helper，例如：

```text
BehaviorResolverContractWriter.RequireTargetScopedBody<TScope>(EntityManager, requestEntity)
```

helper 只写通用 resolver marker，不知道 MovePush / Rotate / Rope request type，不读业务输入，不写 resolver output。

### Decision: 后续 Rotate / Rope 只能新增 typed module contracts

后续组合体旋转应类似：

```text
Rotation request declaration
-> Rotation contribution / solve outcome
-> Rotation plan effect / conflict key
-> shared Plan Arbitration
-> shared Commit 或独立 approved typed Commit
```

绳子链接应类似：

```text
Rope relation facts / resolver edge strategy
-> Rope constraint module
-> movement contribution / constraint outcome / downstream request
-> shared Plan / Commit
```

如果需要新增 plan effect 或 typed commit，必须单独 OpenSpec。

## Risks / Trade-offs

- 风险：只移动文件夹但不收紧契约，会变成表面整理。
  - 缓解：增加 EditMode 边界测试，断言 Pipeline 不引用 MovePush，MovePush 只挂批准 stage。
- 风险：helper 过度抽象。
  - 缓解：只抽一个已出现且明确会复用的 resolver contract writer，不做 registry。
- 风险：和 `refactor-dots-burst-friendly-hot-paths` 冲突。
  - 缓解：本 change 只处理模块边界和 helper，热路径 decider/job 拆分留给该 change。

## Migration Plan

1. 新增 resolver contract writer。
2. MovePush declaration 改用 writer。
3. 如果目录命名仍让人误解，将 MovePush 具体代码移到更明确的 adapter 子目录，不改变系统组。
4. 补边界测试。
5. 更新 Path 双向依赖。

## Open Questions

- 是否现在就移动 MovePush 到 `Modules/Movement/MovePush/Adapters/...`，还是先只抽 helper 和测试约束？
- 是否把 Movement Grid solve / plan build 视为 `Modules/Movement/Grid` 的通用 movement module，还是后续 Rotation 独立建 `Modules/Rotation/Grid`？
