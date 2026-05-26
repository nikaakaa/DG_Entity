## Context
当前 Behavior Service 的有效链路已经是：

```text
Runtime / Request
-> Request Gate / Declaration
-> Resolver
-> Claim Candidate / Claim Arbitration
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
-> Runtime Result Branch
```

已有 `refactor-behavior-claim-boundary` 正在把 Claim 从默认 Motion / CurrentGridCell 推断中瘦身，已有 `refactor-behavior-param0-boundary` 正在移除 legacy Param0 暴露口。本 change 不重复实现这些语义，而是把目录和模块边界改到和已批准方向一致。

## Goals
- 让目录名、system group 名、Path 文档和 OpenSpec 能直接表达主阶段职责。
- 让 Claim 表示显式行动资格 / 资源锁，不再被目录名误导成所有仲裁。
- 让 Plan 表示后果计划、冲突 key 和 plan arbitration，不再藏在 Consequence 目录下。
- 让 early rejection 只发生在非法 request、policy gate、resolver failure、显式 claim loss 等资格失败上。
- 让 Move / Push / Damage / ApplyEffect 等后续规则都通过 Rule / Plan / Commit seam 接入。
- 为未来 GE 预留 `Effect` 或 `GameplayEffect` 模块位置，但不落地事实模型。

## Non-Goals
- 不实现 GE / Modifier / Attribute / Effect lifecycle。
- 不实现 Body Motion Input。
- 不改变 Move / Push ready-tick downstream PushRequest 语义。
- 不新增 EventBus、独立 Motion 队列、独立 result entity 或新的 request 入口。
- 不重命名 `TickPipelineFlags.BehaviorVm`。
- 不改变 resolver、claim、plan、commit 的业务结果，除非为了保持命名迁移后的等价测试。

## Decisions
- Decision: `Arbitration` 目录重命名为 `Claim`。
  - Reason: 当前目录承载的是 `BehaviorClaimCandidate`、`BehaviorClaimArbitration` 和 `BehaviorAcceptedClaimIntent`，不是 Plan Arbitration 或全局仲裁。
- Decision: 新增或迁移 `Plan` 目录承载 plan data、plan conflict key 和 plan arbitration。
  - Reason: Plan Arbitration 是主阶段，和 Consequence Resolve 同级；长期把它放在 Consequence 下会让规则求解与计划冲突裁决混杂。
- Decision: Consequence / Rule 模块只负责把有效 request 求解为 plan / terminal / approved downstream request。
  - Reason: 规则模块不写权威事实，不选择 plan winner，不恢复 runtime。
- Decision: GE 只做目录与文档预留，不创建 runtime components。
  - Reason: GE 会引入 tag、attribute、duration、modifier、lifecycle 和 commit 语义，必须单独 OpenSpec。
- Decision: system group 类型重命名分两步做。
  - Reason: 文件夹改名可以保持类型名以减少 churn；`BehaviorRuntimeRequestDeclarationSystemGroup` 等类型名如果重命名，需要同步所有 `UpdateBefore/After`、测试和文档，适合作为明确任务而非顺手改。

## Proposed Module Layout
建议实现后 Behavior Service 目录表达为：

```text
Service/Behavior/Runtime
Service/Behavior/Request
Service/Behavior/Policy
Service/Behavior/Resolver
Service/Behavior/Claim
Service/Behavior/Consequence
Service/Behavior/Plan
Service/Behavior/Commit
Service/Behavior/Presentation
Service/Behavior/Systems
```

第一步保留 `Consequence` 目录名，只把 `Plan` 拆出。`Consequence` 表示规则 / 后果求解 stage，`Plan` 表示 plan data、effect、conflict key 和 plan arbitration stage。未来如果需要把 `Consequence` 重命名为 `Rule`，另开更小的目录命名 change。

`BehaviorRuntimeRequestDeclarationSystemGroup` 在本 change 中重命名为 `BehaviorRequestDeclarationSystemGroup`，因为它是 Request Declaration stage，不是 Runtime 主体。

GE 只在文档中预留 seam，不创建 `EffectReserved`、`Effect` 或 `GameplayEffect` 空目录，避免空目录被误当成已批准运行时模块。

## Early Rejection vs Arbitration
早期剔除只允许处理：

```text
ready tick 未到
tag / policy gate blocked
cooldown / cost 等已批准 gate blocked
resolver strategy / scope / target 失败
显式 claim requirement 无候选
显式 claim 资源锁输掉
```

不得早期剔除：

```text
目标格占用
多个 plan 写同一 GridPosition
多个 plan 占同一目标格
MoveTarget 冲突
push / rebound / rope 传播后果
damage immune / GE modifier 后的最终效果
Commit from-cell 校验失败
```

这些必须通过 Rule / Plan / Commit 给出 terminal 和 Result。

## Migration Plan
1. 完成 `refactor-behavior-claim-boundary` 和 `refactor-behavior-param0-boundary` 的剩余验证或至少确认没有冲突。
2. 迁移 `Arbitration` 目录到 `Claim`，保持类型名不变，先确保编译和测试不变。
3. 将 Plan 组件和 `BehaviorPlanArbitrationSystem` 迁移到 `Plan` 目录；必要时保留类型名。
4. 评估是否将 `BehaviorConsequenceResolveSystemGroup`、`BehaviorPlanArbitrationSystemGroup`、`BehaviorRuntimeRequestDeclarationSystemGroup` 做命名迁移。
5. 更新测试路径、asmdef 引用、Path / Goal 文档和 OpenSpec 当前事实。
6. 运行 EditMode 测试和 Path link checker。

## Risks / Trade-offs
- Risk: Unity `.meta` 路径迁移造成 GUID 丢失。
  - Mitigation: 迁移文件夹时同步移动 `.meta`，优先使用 Unity / MCP 或 PowerShell 精确移动，不重建文件。
- Risk: 目录迁移与活跃 change 冲突。
  - Mitigation: 先完成或 rebase `refactor-behavior-claim-boundary`、`refactor-behavior-param0-boundary`，实现任务中检查活跃 change。
- Risk: “预留 GE”被误读为可实现 GE。
  - Mitigation: proposal、spec 和 tasks 明确本 change 不创建 GE runtime component 或 fact path。
- Risk: 只改目录不改类型名，短期仍有旧命名。
  - Mitigation: tasks 将类型名重命名单独列出，允许在编译风险可控时推进；否则保留类型名但文档标注迁移计划。

## Resolved Decisions
- Consequence 目录暂时保留，只拆出 Plan 目录。
- `BehaviorRuntimeRequestDeclarationSystemGroup` 在本 change 中重命名为 `BehaviorRequestDeclarationSystemGroup`。
- GE 只写入文档预留，不创建空目录。
