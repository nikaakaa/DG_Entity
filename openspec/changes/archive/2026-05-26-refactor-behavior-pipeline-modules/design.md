## Context
The current Behavior Service pipeline is stabilizing:

```text
Runtime / Request
-> Resolver
-> Claim
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
```

This pipeline is expected to change less often than concrete behavior modules. Future work is more likely to add or adjust behavior families such as Movement, Damage, TagEffect, RelationChange, SpawnDestroy, Wind, Conveyor, or GE movement modifiers.

The current folder layout still encourages stage-first navigation. For example, MovePush is split across Request and Consequence folders, while Movement Core and MovePush implementation live under Consequence. This makes a concrete behavior family hard to inspect as one unit.

## Goals
- Separate stable Behavior Pipeline from concrete Behavior Modules.
- Improve locality for behavior families without creating private pipelines.
- Make it clear where future behavior modules should live.
- Preserve current ECS system order, TickPipeline flags, and authority boundaries.
- Keep Commit and Result Lifecycle unified.

## Non-Goals
- 不改变运行语义。
- 不实现新行为功能。
- 不新增 Motion 层、Motion queue、EventBus、private Commit 或 private ResultLifecycle。
- 不重命名 `TickPipelineFlags.BehaviorVm`。
- 不把 Modules 变成独立 ECS world 或独立 request entry。

## Proposed Layout

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/
  Pipeline/
    Runtime/
    Request/
    Policy/
    Resolver/
    Claim/
    Consequence/
    Plan/
    Commit/
    Result/
    Presentation/
    Systems/

  Modules/
    Movement/
      Core/
        Components/
        Systems/
      Grid/
        Components/
        Systems/
      MovePush/
        Request/
          Components/
          Systems/
        Consequence/
          Systems/
      Wind/
      Conveyor/

    Damage/
    TagEffect/
    RelationChange/
    SpawnDestroy/
```

## Decisions

### Decision: Pipeline owns stable execution contracts
`Pipeline` contains contracts and systems that define the standard Behavior Service route. Concrete behavior modules may consume these contracts but must not fork them.

Examples:

```text
BehaviorRuntime
BehaviorRequest
BehaviorResult
BehaviorResolveResult
BehaviorClaimCandidate
BehaviorConsequencePlan
BehaviorPlanConflictKey
BehaviorCommitApplied
BehaviorServiceSystemGroups
request-result lifecycle systems
```

### Decision: Modules own behavior-family adapters
Concrete behavior families live under `Modules`. A module may contain stage-specific subfolders such as `Request`, `Consequence`, `Presentation`, or `Tests`, but those folders are local adapters into the shared Pipeline.

Example:

```text
Modules/Movement/MovePush/Request
-> MovePush request type id
-> PushRequest input / dedupe / causality
-> Move / Push declaration systems

Modules/Movement/MovePush/Consequence
-> MovePush contribution producer
-> Pushable outcome handler
```

### Decision: Movement Core and Grid implementation are separated inside the Movement module
`Modules/Movement/Core` contains movement-family abstraction contracts:

```text
BehaviorMovementContribution
BehaviorMovementAggregate
BehaviorMovementSolveOutcome
BehaviorMovementAggregatorSystem
```

`Modules/Movement/Grid` contains grid-body movement implementation:

```text
BehaviorGridMovementSolveSystem
BehaviorGridMovementPlanBuildSystem
```

This makes clear that grid movement solve is not a universal behavior abstraction.

### Decision: Modules cannot own Commit or ResultLifecycle bypasses
Modules can produce requests, contributions, outcomes, plans, effects, conflict keys, diagnostics, or terminals through approved contracts. They cannot introduce:

```text
MovePushCommit
DamageCommit
WindResultLifecycle
ModuleEventBus
private Motion queue
direct GridPosition write
direct BehaviorResult creation
```

### Decision: Type renames are secondary to path migration
Path migration should preserve behavior first. Type renames such as `BehaviorMovementSolveSystem` -> `BehaviorGridMovementSolveSystem` may be included only when tests and references can be updated safely. Otherwise, keep type names and document planned rename.

## Risks / Trade-offs
- 风险：大规模路径迁移造成 Unity `.meta` GUID 丢失。缓解：同步移动 `.meta`，优先使用 Unity / MCP 或精确 PowerShell move，不重建文件。
- 风险：与活跃 change 冲突。缓解：实施前确认 `refactor-behavior-module-boundaries` 和 `fix-movement-plan-source-results` 状态。
- 风险：Pipeline / Modules 被误解为两个运行管线。缓解：spec 和 Path 明确 Modules 只是 adapter 归属，不新增执行入口。
- 风险：测试路径断言大量变化。缓解：先改 Movement 模块测试，再改 broader modular contract tests。

## Migration Plan
1. 完成或协调活跃 behavior boundary changes。
2. 新建 `Pipeline` 和 `Modules` 目录。
3. 先迁移 Movement 相关代码到 `Modules/Movement`。
4. 再迁移稳定 Behavior stage 代码到 `Pipeline`。
5. 更新测试路径断言和 system group ordering tests。
6. 更新 Path / Goal 文档和双向依赖。
7. 运行 EditMode 测试和 OpenSpec validate。
