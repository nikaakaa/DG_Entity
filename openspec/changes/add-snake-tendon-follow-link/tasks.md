## 1. OpenSpec 收敛

- [x] 1.1 阅读 `openspec/AGENTS.md`、`openspec/project.md` 和相关 specs / active changes。
- [x] 1.2 确认本 change 依赖 `add-movement-rope-constraint-contract`，不修改其未归档任务状态。
- [x] 1.3 定义 `behavior-movement-snake-tendon-follow` delta。
- [x] 1.4 定义 `relation-graph` delta。
- [x] 1.5 定义 `relation-protocol` delta。
- [x] 1.6 定义 `runtime-world-editor` delta。
- [x] 1.7 运行 `openspec validate add-snake-tendon-follow-link --strict --no-interactive`。
- [x] 1.8 获得用户明确批准后才进入实现。

## 2. Relation Graph 蛇腱边事实

- [x] 2.1 新增 `SnakeTendonEdgeTag` 或等价 edge tag。
- [x] 2.2 确认 `GraphEdge.EndpointA` 表示 leader，`EndpointB` 表示 follower。
- [x] 2.3 扩展 Graph lifecycle，让 create request 上的 `SnakeTendonEdgeTag` 落到 edge。
- [x] 2.4 确认 Graph lifecycle 不写蛇腱求解状态、上一格、目标格、blocked 或 unresolved。
- [x] 2.5 新增 EditMode 测试：`GraphCreateRequest + SnakeTendonEdgeTag` 创建有向蛇腱边。
- [x] 2.6 新增 EditMode 测试：`GraphDestroyRequest` 删除蛇腱边仍走 DeferredDestroy / lifecycle。

## 3. Relation Protocol 蛇腱入口

- [x] 3.1 扩展或复用 `RelationCrud.CreateEdge(leader, follower).WithEdgeTag<SnakeTendonEdgeTag>()` 用法。
- [x] 3.2 新增 helper 或 utility：查找 leader 的 outgoing 蛇腱边。
- [x] 3.3 确认外部入口只创建 `GraphCreateRequest` / `GraphDestroyRequest`，不直接写 `GraphEdge`。
- [x] 3.4 在 RWE 入口防止同一 leader 创建多个 outgoing 蛇腱。
- [x] 3.5 新增 EditMode 测试：Relation Protocol 创建蛇腱 create request。
- [x] 3.6 新增 EditMode 测试：已有 outgoing 蛇腱时创建被跳过或返回失败。
- [x] 3.7 新增 EditMode 测试：Relation Protocol 删除蛇腱只创建 destroy request。

## 4. Movement 蛇腱跟随求解

- [x] 4.1 新增 Movement module 系统，运行在 `BehaviorMovementContributionReducerSystem` 前。
- [x] 4.2 收集 current tick `BehaviorMovementContribution` 快照。
- [x] 4.3 收集 `GraphEdge + SnakeTendonEdgeTag` 快照。
- [x] 4.4 收集 endpoint 当前 `GridPosition` / 可用性快照。
- [x] 4.5 从 leader 当前格和 proposed movement 推导 follower 目标格。
- [x] 4.6 follower 已在 leader 上一格时不生成 correction。
- [x] 4.7 follower correction 为 cardinal 单步时生成 `BehaviorMovementContribution`。
- [x] 4.8 follower correction 为斜向、超过一格或无效时输出 terminal / trace，不生成部分 correction。
- [x] 4.9 支持 A->B->C 链式传播，并保留 root request / causality。
- [x] 4.10 对 cycle、预算耗尽和冲突输出 deterministic unresolved。
- [x] 4.11 确认系统不写 `GridPosition`、`GraphEdge`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation state。
- [x] 4.12 新增 EditMode 测试：A 移动一格时 B 跟随到 A 的旧格。
- [x] 4.13 新增 EditMode 测试：A->B->C 连续跟随。
- [x] 4.14 新增 EditMode 测试：B 已在 A 旧格时不重复生成 correction。
- [x] 4.15 新增 EditMode 测试：非单步 correction unresolved。
- [x] 4.16 新增 EditMode 测试：cycle / 预算耗尽 unresolved。
- [x] 4.17 新增 EditMode 测试：墙阻挡 follower 时相关 movement 不部分提交。
- [x] 4.18 新增 EditMode 回归测试：leader 转弯时 follower 可进入 leader 旧格，movement solve 不把同 request 腾出的格子当作静态 blocker。
- [x] 4.19 新增蛇腱 cohesive external movement 语义：外力或 debug move 打在非头节点时，整条蛇腱连通组件同向移动，不把蛇腱写成专用 Snake entity。
- [x] 4.20 新增 EditMode 测试：中段被外力移动时，上游和下游都收到同向 movement contribution。
- [x] 4.21 新增 EditMode 测试：已分离蛇腱再次移动时不因历史距离过大 terminal request，而是整组件同向移动。
- [x] 4.22 新增 EditMode 测试：cohesive movement 任一段被墙阻挡时不部分提交。

## 5. Runtime World Editor 点击链接

- [x] 5.1 新增 RWE 蛇腱工具状态：idle / pending leader。
- [x] 5.2 新增按钮或工具入口启用蛇腱链接模式。
- [x] 5.3 第一次点击可用 tile 时记录 pending leader。
- [x] 5.4 第二次点击不同 tile 时提交 leader->follower 蛇腱 create request。
- [x] 5.5 点击已有 outgoing 蛇腱的 leader 时提交 destroy request 并清空 pending。
- [x] 5.6 cancel / Escape 清空 pending，不写 ECS facts。
- [x] 5.7 RWE inspection 显示 selected entity 的 outgoing / incoming 蛇腱摘要。
- [x] 5.8 RWE overlay 绘制蛇腱方向线，只读 snapshot。
- [x] 5.9 新增一键蛇腱测试场景：A-B-C 和至少一个 wall 阻挡用例。
- [x] 5.10 新增 EditMode 测试：两次点击创建 create request，RWE 不直接写 `GraphEdge`。
- [x] 5.11 新增 EditMode 测试：再次点击 leader 删除 outgoing 蛇腱，RWE 不直接 destroy edge。
- [x] 5.12 新增 EditMode 测试：cancel 清空 pending 且不产生 request。

## 6. 文档更新

- [x] 6.1 新增 `behavior-movement-snake-tendon-follow-path.md`。
- [x] 6.2 更新 `behavior-movement-reducer-path.md`，记录蛇腱 correction 仍走 reducer。
- [x] 6.3 更新 `relation-graph-path.md`，记录 `SnakeTendonEdgeTag` 和方向语义。
- [x] 6.4 更新 `relation-protocol-path.md`，记录蛇腱 create / delete entry。
- [x] 6.5 更新 `runtime-world-editor-path.md`，记录两次点击调试入口。
- [x] 6.6 递归检查 Path 文档 `依赖了谁` / `被谁依赖` 双向链接。

## 7. Unity MCP 自动测试

- [x] 7.1 通过 Unity MCP 运行 `GraphLifecycleSystemTests` 相关蛇腱测试。
- [x] 7.2 通过 Unity MCP 运行 `RelationProtocolSystemTests` 相关蛇腱测试。
- [x] 7.3 通过 Unity MCP 运行新增或扩展的 `BehaviorSnakeTendonFollowTests`。
- [x] 7.4 通过 Unity MCP 运行 `RuntimeWorldEditorTests` 相关蛇腱入口测试。
- [x] 7.5 如果 Unity MCP 未连接，停止并让用户运行；禁止 batchmode。
- [x] 7.6 通过 Unity MCP 运行 `BehaviorMovePushTests` / `BehaviorRopeConstraintTests`，确认同 request co-moving 规则没有破坏推箱和绳子回归面。
- [x] 7.7 通过 Unity MCP 运行蛇腱 cohesive movement 与 movement transient cleanup 回归测试。

## 8. 手动端到端验证

- [ ] 8.1 打开 MovePushDebug 或等价 debug scene。
- [ ] 8.2 用 RWE 放置 A、B、C 三个可移动 tile。
- [ ] 8.3 启用蛇腱链接工具，点击 A 再点击 B，确认 A->B 链接可见。
- [ ] 8.4 点击 B 再点击 C，确认 B->C 链接可见。
- [ ] 8.5 控制 A 移动一格并 Full Tick，确认 B 进入 A 旧格，C 进入 B 旧格。
- [ ] 8.6 在 B 或 C 的目标格放 Wall，确认相关 movement 不部分提交。
- [ ] 8.7 再次点击已有 outgoing 蛇腱的 leader，确认链接删除且 overlay 消失。
- [ ] 8.8 全程确认 port GE / 4 向 port 不参与蛇腱链接。

## 9. Final Validation

- [x] 9.1 运行 `openspec validate add-snake-tendon-follow-link --strict --no-interactive`。
- [x] 9.2 确认已完成的实现、自动测试和文档任务真实完成后，才把对应 checklist 改为 `- [x]`；手动端到端验证项保留未勾选，等待用户在 Unity 场景内确认。

## 10. 动画回归诊断

- [x] 10.1 诊断蛇腱转弯时表现层把同一 applied plan 的混合方向位移合成单个 animation root，导致看起来像整组一起 push。
- [x] 10.2 调整 `BehaviorPresentationBodyMotionBridgeSystem`，让 `Translate` cue 按 `BehaviorGridDisplacementEffect.ToCell - FromCell` 分组，同方向合并、不同方向拆成多个 cue。
- [x] 10.3 新增 EditMode 测试：混合方向 displacement 会投影为多个 `PresentationBodyMotionCue`。
- [x] 10.4 新增 EditMode 测试：混合方向 displacement 被 animation system 消费后会生成多个 `PresentationBodyAnimationRoot`。
- [x] 10.5 更新 Presentation / MovePush Path，记录 Body motion bridge 的按方向分组语义。
- [x] 10.6 通过 Unity MCP 运行 `PresentationBodyAnimationTests`、`BehaviorSnakeTendonFollowTests`、`BehaviorMovePushTests`、`BehaviorRopeConstraintTests`。
