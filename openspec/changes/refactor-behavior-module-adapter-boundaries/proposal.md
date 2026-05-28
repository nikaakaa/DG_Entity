# Change: Refactor Behavior Module Adapter Boundaries

## Why

当前 Behavior 管线已经拆成 `Pipeline` 与 `Modules`，但 Move / Push 的 request declaration、consequence producer、downstream handler 仍让阅读者感觉具体业务混在主管线里。后续组合体旋转、绳子链接、拉拽、约束等能力如果继续复制这套写法，会让稳定 pipeline 被不断修改，形成“每加一个行为就改主管线”的分裂风险。

需要把 Behavior pipeline 明确收敛为稳定 stage 骨架，把具体业务只作为 module adapter 挂到已批准的 stage seam；同时把通用 resolver 目标策略和 resolver contract helper 放到 Resolver 可复用目录，避免 MovePush、Rotate、Rope 各自重复声明 target-scoped-body 等通用解析目标策略。

## What Changes

- 明确 `Service/Behavior/Pipeline` 只保存稳定 stage、共享数据契约、共享 writer / propagator / lifecycle，不保存 MovePush、Rotate、Rope 等具体业务适配逻辑。
- 明确 `Service/Behavior/Modules/<Family>` 只保存具体业务 adapter：request declaration、typed input、contribution producer、outcome handler、debug helper；它们只通过 ECS 组件和已批准 system group 接入主管线。
- 为通用 resolver request setup 增加可复用 helper / strategy seam：例如 target-scoped-body resolver marker + scope marker 的声明辅助可以被 MovePush、Rotate、Rope 复用，但 helper 不知道具体 request type。
- 收紧 MovePush：保留 MovePush request type、push input、dedupe、causality、downstream PushRequest 创建在 MovePush module 内；从 Pipeline 文档和测试中移除“MovePush 是主管线一部分”的表达。
- 为后续组合体旋转和绳子链接预留模块化模式：新增能力只能新增自己的 module adapter 和 typed contracts，不修改现有 pipeline 主阶段顺序，不新增 private Commit / ResultLifecycle / TickPipeline。
- 不改变当前 Move / Push 行为语义，不实现旋转、绳子、AtomicPushChain、PushBackfill、Attribute、完整 GA 或新的 GE executor。

## Impact

- Affected specs:
  - `behavior-service-modular-contracts`
  - `behavior-move-push`
  - `behavior-propagation-resolver`
  - `runtime-folder-layout`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Systems/BehaviorServiceSystemGroups.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Resolver/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/**`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/**`
  - EditMode tests under `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
  - Path docs under `docs/Path/Service/Behavior`

## Out Of Scope

- 不新增旋转 module。
- 不新增 Rope relation / Rope movement constraint module。
- 不重命名 `BehaviorVm` tick flag。
- 不改 Commit 写入规则。
- 不新增 EventBus、Motion queue、private behavior pipeline、private ResultLifecycle 或 private Commit。
- 不处理当前未完成 GE / layout / BodySource grant change 的收口。
