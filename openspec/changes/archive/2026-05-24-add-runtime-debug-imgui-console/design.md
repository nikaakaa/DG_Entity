## Context

项目当前已经有清晰的 TickPipeline、EntityLifecycle、GridSpatialIndex、BehaviorPresentationNodeEmission 和 PresentationMaterialization 边界。调试需求来自 Play Mode 中需要快速创建一个可表现的 grid entity、推进管线、查看 source entity 与 presentation entity 状态。

危险点是：如果调试工具直接在 UI 代码中写 Domain fact、创建 Presentation entity 或自行维护长期缓存，它会在系统未定型时变成第二条实现路径。第一版必须把调试能力限制为 Development-only，并把写操作收敛为很窄的 debug request。

## Goals / Non-Goals

Goals:

- 提供 Unity IMGUI / `OnGUI` 运行时面板，支持 Play Mode 中调试。
- 能创建最小 grid node 测试 entity：`GridPosition + GridPresenceTag + StableEntityId`。
- 能查看当前 World 的 tick、entity 可用性、关键组件和表现链路摘要。
- 能通过 `TickDriverRequest` 请求 `Cleanup`、`ActiveGameplay + AdvanceSimulation`、`Commit` 等授权管线。
- 能通过 `EntityLifecycle.TryRequestDestroy` 请求销毁已选 entity。
- 确保普通发布包不启用调试 UI 和调试写入口。

Non-Goals:

- 不引入第三方 Dear ImGui / ImGui.NET 包。
- 不实现 Tree / Graph / Body / BehaviorRuntime 的编辑器。
- 不直接修改 `GridPosition` 作为移动编辑能力；后续如需移动，单独走 debug move request 或既有 Behavior Commit 路径。
- 不创建 Presentation entity、GameObject proxy、EventBus、独立 resolver 或独立长期缓存。
- 不直接写 `SimulationTick`、`TickPipelineEvent`、`PendingDestroy`、Tree、Graph、Body、BehaviorRuntime 或 Presentation view。
- 不把 IMGUI 面板做成正式玩家 UI。

## Decisions

- Decision: 第一版使用 Unity 内置 IMGUI / `OnGUI`。
  - Reason: 满足快速调试，不新增包依赖，不改变渲染或 UI 技术栈。
  - Alternatives considered: Dear ImGui / ImGui.NET。需要额外 package 和渲染集成，当前没有必要。

- Decision: 调试面板放在 Presentation / Debug 下，但写入口通过 debug request 和专用系统执行。
  - Reason: IMGUI 是表现/工具入口；真正写 ECS 世界的逻辑需要可测试、可排序、可被边界约束。
  - Alternatives considered: 在 MonoBehaviour 里直接 `EntityManager.CreateEntity`。实现快，但会绕开 ECS 系统顺序和测试边界。

- Decision: `RuntimeDebugSpawnGridEntityRequest` 只创建 grid node 最小事实。
  - Reason: 当前最需要的是验证 Grid -> node view emission -> Presentation materialization。Tree / Graph / Body 还在演进，不能被 debug 工具提前固化。
  - Alternatives considered: 一个万能 spawn 表单。会迫使当前未定模型提前定义编辑语义。

- Decision: tick 控制只创建 `TickDriverRequest`。
  - Reason: `TickDriverRequest` 已经是输入、固定频率、调试工具的外部管线请求契约。
  - Alternatives considered: 直接创建 `TickPipelineRequest` 或写 `SimulationTick`。这会绕过 driver 收敛和 tick 事实边界。

- Decision: 销毁操作只通过 `EntityLifecycle.TryRequestDestroy`。
  - Reason: 调试入口不能绕过 PendingDestroy / DeferredDestroy / destroy event 窗口。
  - Alternatives considered: UI 直接 `DestroyEntity`。会破坏现有生命周期规则。

- Decision: inspector 每帧即时查询，第一版不维护跨帧 entity snapshot cache。
  - Reason: 避免 debug cache 被误用为事实来源。面板显示的是当前 World 的即时读数。
  - Alternatives considered: 建长期 snapshot entity 或 ScriptableObject cache。后续如需历史记录，需要单独设计。

## Risks / Trade-offs

- Risk: IMGUI 面板在大世界中即时遍历 entity 有性能压力。
  - Mitigation: 第一版限制显示数量、支持简单过滤，并只在面板启用时查询。

- Risk: Debug spawn 会被误认为正式实体创建路径。
  - Mitigation: 类型命名使用 `RuntimeDebug*`，路径放在 `Presentation/Debug`，并用 Editor / Development Build guard 限制。

- Risk: 直接创建 grid facts 仍然是写 Domain fact。
  - Mitigation: 该写入只用于 Development-only 调试切片，spec 明确它不是玩法创建入口，不生成 Tree / Graph / Body / Behavior fact。

- Risk: 后续需要更强编辑能力。
  - Mitigation: 移动、关系创建、Body source、Behavior runtime 操作必须按能力单独 proposal，不能混入第一版。

## Migration Plan

1. 增加 runtime debug console spec 与 Path 文档。
2. 新增 Development-only debug request 组件和消费系统。
3. 新增 IMGUI MonoBehaviour / Authoring，显示只读信息并创建 debug request。
4. 增加 EditMode 测试覆盖请求语义、边界和 guard。
5. 手动 Play Mode 验证从 spawn 到 presentation materialization 的完整调试链路。

## Open Questions

- 第一版是否只显示默认 World，还是允许从所有 World 中选择？建议先允许选择当前默认 World，并在 UI 中显示 World 名称。
- 第一版 StableEntityId 是否由 debug 系统本地递增生成？建议使用 Development-only singleton 记录下一个 debug stable id，避免外部输入重复。
- 第一版是否需要“移动 entity”按钮？建议不做，等既有移动 / commit 语义稳定后单独审批。
