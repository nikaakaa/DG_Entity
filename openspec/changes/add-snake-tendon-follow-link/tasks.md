## 1. OpenSpec 收敛

- [x] 1.1 阅读 `openspec/AGENTS.md`、`openspec/project.md`、`snake-link-business-redesign.md` 和当前 change 文件。
- [x] 1.2 将 `proposal.md` 从单向 follow 改为无向 SnakeLink Body scope。
- [x] 1.3 将 `design.md` 改为引用无向 SnakeLink 设计。
- [x] 1.4 将 `behavior-movement-snake-tendon-follow` delta 改为无向 Body graph 蛇行传播。
- [x] 1.5 将 `relation-graph` delta 改为无向 SnakeLink edge fact。
- [x] 1.6 将 `relation-protocol` delta 改为无向、多连接、无 one outgoing 限制。
- [x] 1.7 将 `runtime-world-editor` delta 改为无向点击、检查、overlay、layout persistence。
- [x] 1.8 运行 `openspec validate add-snake-tendon-follow-link --strict --no-interactive`。

## 2. Movement 数据结构收敛

- [x] 2.1 将 `BehaviorSnakeTendonFollowEdgeSnapshot` 的 `Leader` / `Follower` 字段改为无向 endpoint A / B。
- [x] 2.2 保留 `SnakeTendonEdgeTag` 落地名，但在 movement 代码中按 SnakeLink 语义处理。
- [x] 2.3 确认 endpoint 归一到 `RigidBodyScopeTag` Body；单 tile 作为自己的 Body。
- [x] 2.4 确认同 Body 内 SnakeLink 不生成 movement contribution。
- [x] 2.5 保留或扩展 terminal detail，覆盖 same component conflict、invalid separated edge、endpoint unavailable、endpoint cannot translate。

## 3. Movement 求解实现

- [x] 3.1 收集 current tick 非 SnakeLink source movement contribution，只处理 `DrivesLinkedMovement`。
- [x] 3.2 构建 endpoint -> Body 快照。
- [x] 3.3 构建无向 Body adjacency，支持多连接和分叉。
- [x] 3.4 从每个 root Body 做 BFS / DFS 收集 connected Body set。
- [x] 3.5 为 connected set 内除已拥有同 request / 对应方向输入的 Body 外追加蛇行或侧向携带 `BehaviorMovementContribution`。
- [x] 3.6 对同一 component 内不同方向或不同 request root movement 输出 terminal / conflict。
- [x] 3.7 环按 visited set 稳定结束，v1 触达时 terminal / invalid，不做轮转或刚体平移。
- [x] 3.8 scope 外 Pushable blocker 保持现有 MovePush downstream request 语义，不提前 terminal。
- [x] 3.9 post-solve distance validation 按无向 endpoint 计算最终 Manhattan distance = 1。
- [x] 3.10 已分离 edge 被触达时 terminal / unresolved，不通过同方向平移隐藏。
- [x] 3.11 保持 SnakeLink system 不写 `GridPosition`、`BodyMember`、`GraphEdge`、Plan、Result 或 Presentation authority state。
- [x] 3.12 保留 `[DEBUG-snake-tendon]` 日志，并改为 root / body-edge / component / conflict / distance 的无向术语。

## 4. Runtime World Editor 实现

- [x] 4.1 将 pending leader 语义改为 pending endpoint。
- [x] 4.2 两次点击不同 endpoint 时通过 Relation Protocol 创建无向 SnakeLink relation。
- [x] 4.3 取消同一 endpoint 只能有一个 outgoing 的限制。
- [x] 4.4 点击已存在的 unordered endpoint pair 时提交 destroy request。
- [x] 4.5 inspection 显示 SnakeLink neighbors，而不是 outgoing follower / incoming leader。
- [x] 4.6 overlay 绘制无向线。
- [x] 4.7 layout save 保存 unordered endpoint offsets。
- [x] 4.8 layout place 仍通过 Relation Protocol 重建 SnakeLink relation，不直接写 Graph authority。

## 5. EditMode 自动测试

- [x] 5.1 新增或改写测试：直线链 root move 转弯时按旧格蛇行。
- [x] 5.2 新增或改写测试：中段 Body 被侧向 Push 时上下游作为杆一起移动。
- [x] 5.3 新增测试：分叉多连接中主链蛇行、侧向分支携带移动。
- [x] 5.4 新增测试：环触达时 terminal / invalid，不轮转且不死循环。
- [x] 5.4.1 新增测试：端点被 Push 时仍按旧格蛇行，不因 Push 变成刚体平移。
- [x] 5.5 新增测试：RigidBody endpoint 归一到整个 Body。
- [x] 5.6 新增测试：同 Body 内 SnakeLink 忽略。
- [x] 5.7 新增测试：scope 外 Pushable blocker 创建 downstream PushRequest，不部分提交。
- [x] 5.8 新增测试：wall blocker 阻止整个 scope。
- [x] 5.9 新增测试：已分离 edge 被触达时 terminal / unresolved。
- [x] 5.10 新增测试：同 component 多 root 不同方向 conflict。
- [x] 5.11 新增测试：同 request 同方向重复 contribution 去重。
- [x] 5.12 新增边界测试：SnakeLink system 不写 Grid / Graph / BodyMember / Plan / Result / Presentation authority facts。
- [x] 5.13 更新 RWE 测试：允许一个 endpoint 创建多个 SnakeLink。
- [x] 5.14 更新 RWE 测试：点击已存在 unordered pair 删除对应 link。
- [x] 5.15 更新 RWE 测试：inspection / overlay / layout 使用无向语义。

## 6. 文档更新

- [x] 6.1 更新 `behavior-movement-snake-tendon-follow-path.md` 为无向 SnakeLink 当前实现路径。
- [x] 6.2 更新 `behavior-movement-reducer-path.md`，记录 SnakeLink contribution 仍走 reducer，co-moving scope 仍由 solve/plan/commit 裁决。
- [x] 6.3 更新 `relation-graph-path.md`，记录 `SnakeTendonEdgeTag` 当前按无向 SnakeLink edge fact 解读。
- [x] 6.4 更新 `relation-protocol-path.md`，记录多连接和无 one outgoing 限制。
- [x] 6.5 更新 `runtime-world-editor-path.md`，记录 pending endpoint、无向 overlay、layout persistence。
- [x] 6.6 检查 Path 文档直接依赖的双向链接。

## 7. Unity MCP 自动测试

- [x] 7.1 通过 Unity MCP 运行 `BehaviorSnakeTendonFollowTests`。
- [x] 7.2 通过 Unity MCP 运行 `RuntimeWorldEditorTests` 的 SnakeLink 相关测试。
- [x] 7.3 通过 Unity MCP 运行 `BehaviorMovePushTests` 和 `BehaviorRopeConstraintTests` 相关回归面。
- [x] 7.4 通过 Unity MCP 运行 full EditMode tests。
- [x] 7.5 读取 Unity Console，确认无编译错误，并确认 `[DEBUG-snake-tendon]` 仍存在。

## 8. 手动端到端验证

- [ ] 8.1 打开 MovePushDebug 或等价 debug scene。
- [ ] 8.2 用 RWE 放置 A、B、C、D，创建 A--B、B--C、B--D。
- [ ] 8.3 Move / Push 链条端点并转弯，确认后续节点进入前一节点旧格。
- [ ] 8.3.1 侧向 Push 中段链条，确认相邻身体按同方向携带移动且不分离。
- [ ] 8.4 对四节点环做一次 Push，确认本次 request terminal / invalid，不提交刚体平移或轮转。
- [ ] 8.5 创建 RigidBody endpoint，再通过 SnakeLink 连接外部 tile，确认移动作用到整个 Body。
- [ ] 8.6 制造 Pushable blocker，确认走 downstream PushRequest，不出现半成品提交。
- [ ] 8.7 制造 wall blocker，确认整个 scope failed / blocked。
- [ ] 8.8 保存并重新放置包含多个 SnakeLink 的 layout，确认关系重建成功。
- [ ] 8.9 在 Unity Console 查看 `[DEBUG-snake-tendon]`，确认日志能解释 root、component、edge、blocked、terminal / distance reason。

## 9. Final Validation

- [x] 9.1 再次运行 `openspec validate add-snake-tendon-follow-link --strict --no-interactive`。
- [ ] 9.2 确认所有代码、测试、文档任务真实完成后，再把 checklist 改成 `- [x]`。
- [ ] 9.3 明确告知用户自动测试结果和手动端到端验证步骤。
