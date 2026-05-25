## Context

当前源码里的行为主链路已经没有明显的事实写入分裂：Claim 只产出候选和 accepted intent，Consequence Resolve 产出 plan / effect / conflict key，Plan Arbitration 只仲裁 plan，Commit 才写 `GridPosition`，Result Lifecycle 才创建结果。

但三个遗留点会让后续实现重新滑回分裂路径：

- `BehaviorClaimResourceKind.GridCell` 实际锁的是 member 当前 `GridPosition`，名字却容易被理解为目标格占用冲突。
- `BehaviorRigidBodyGridDisplacementResolveSystem` 在缺少 `BehaviorGridDisplacementInput` 时仍从 `BehaviorRequest.Payload` 推导方向，导致 request envelope 继续承担行为参数语义。
- `BehaviorRequestDeclarationSystemGroup`、`BehaviorTagPolicySystemGroup`、`BehaviorClaimMappingSystemGroup` 这些名字仍像主层，而不是主阶段内的内部 stage。

## Goals / Non-Goals

Goals:

- 让 claim resource 名字表达“当前格资源锁”，不再暗示目标格 plan conflict。
- 让 grid displacement 只读取显式 typed input，不再读取 legacy payload 参数。
- 让内部 system group 名字表达 stage 归属，降低它们被当作独立主层的可能。
- 保持现有行为主链路和 DOTS 排序，不新增行为入口、事件分发、缓存或提交路径。

Non-Goals:

- 不实现完整 params 系统。
- 不实现 push、rebound、rope、rotate。
- 不把 claim resource enum 迁移成完整 `ResourceTypeId` / 配置化资源锁模型。
- 不重命名 `TickPipelineFlags.BehaviorVm`。
- 不重命名 `BehaviorPropagationResolver`。
- 不修改 Presentation 或 Debug spawn 路径。

## Decisions

- Decision: `GridCell` claim 改名为 `CurrentGridCell`。
  - Reason: 当前实现读取的是 member 当前 `GridPosition.Value`，不是 consequence resolve 后的目标格。目标格、写入和 MoveTarget 冲突继续由 `BehaviorPlanConflictKey` 表达。

- Decision: grid displacement v0 必须有 `BehaviorGridDisplacementInput`。
  - Reason: `Payload` 已经不再作为 priority，继续让它当方向参数会让 request envelope 变成隐式 params 层。缺少 typed input 时应终止为 `MissingDirection`。

- Decision: system group 只做命名重构，不改变实际排序。
  - Reason: 目标是减少层级误读，而不是删除 DOTS 扩展点。旧 group 名称不保留别名，避免同一 stage 出现两套可用入口。

## Risks / Trade-offs

- Risk: 改名会触及较多测试和 `UpdateInGroup` 引用。
  - Mitigation: 只改 Service / Behavior 和相关 EditMode 测试，不改行为数据流。

- Risk: 移除 payload fallback 会让只设置 `Payload` 的测试或临时用法失败。
  - Mitigation: 所有 grid displacement 测试改为显式添加 `BehaviorGridDisplacementInput`；新增失败测试证明 payload 不再被读取。

- Risk: 删除旧 group 名称可能影响未搜索到的本地扩展系统。
  - Mitigation: 使用 `rg` 全库扫描引用，统一更新；本项目内不保留旧名，避免分裂入口。

## Migration Plan

1. 重命名 claim resource kind 并更新 candidate / arbitration / tests。
2. 移除 grid displacement payload fallback，并更新 consequence plan 测试。
3. 重命名内部 system group，并更新所有 `UpdateInGroup` / `UpdateAfter` / `UpdateBefore` 和测试创建逻辑。
4. 更新 Goal / Path 文档与双向依赖说明。
5. 运行相关 EditMode 测试、Path dependency checker、OpenSpec strict validate。

## Open Questions

暂无。
