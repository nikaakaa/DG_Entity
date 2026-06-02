## 1. OpenSpec 收敛

- [x] 1.1 确认 `add-snake-tendon-follow-link` 当前状态，决定本 change 是后续实施还是与该 change 合并实施。
- [x] 1.2 阅读 `openspec/AGENTS.md`、`openspec/project.md` 和相关 specs。
- [x] 1.3 确认 change id 为 `refactor-snake-link-to-forced-adjacency-constraint`。
- [x] 1.4 编写 proposal / design / tasks / spec deltas。
- [x] 1.5 运行 `openspec validate refactor-snake-link-to-forced-adjacency-constraint --strict --no-interactive`。

## 2. Relation Graph 命名迁移

- [x] 2.1 新增 `ForcedAdjacencyConstraintEdgeTag`。
- [x] 2.2 将 Graph lifecycle 的 approved edge tag 复制 / retag 支持从旧 snake tag 迁移到新 tag。
- [x] 2.3 确认新 edge tag 不存储方向、leader、follower、距离求解状态、request id 或 presentation state。
- [x] 2.4 更新 Graph lifecycle 测试：创建强制相邻约束 edge。
- [x] 2.5 更新 Graph lifecycle 测试：销毁强制相邻约束 edge 仍走 DeferredDestroy。
- [x] 2.6 清理旧 `CreateRequest_CreatesDirectedSnakeTendonEdge` 这类 directed / snake 命名。

## 3. Relation Protocol 入口迁移

- [x] 3.1 新增或更新 `RelationCrud` 用法，创建 `ForcedAdjacencyConstraintEdgeTag` 的 GraphCreateRequest。
- [x] 3.2 确认 Relation Protocol 不检查 GameplayEffect、Ropeable、port 或 movement 状态。
- [x] 3.3 添加测试：创建强制相邻约束 request 只写 GraphCreateRequest 和 edge tag。
- [x] 3.4 添加测试：删除强制相邻约束 edge 只创建 GraphDestroyRequest。
- [x] 3.5 添加测试：同 endpoint 多个强制相邻约束允许进入 request path，exact duplicate 由 helper 跳过或拒绝。

## 4. Movement 模块迁移

- [x] 4.1 将目录 `SnakeTendonFollow` 迁移为 `ForcedAdjacencyConstraint`。
- [x] 4.2 将 `BehaviorSnakeTendonFollow*` 组件和 DTO 重命名为 `BehaviorForcedAdjacencyConstraint*`。
- [x] 4.3 将 `BehaviorSnakeTendonFollowSystem` 重命名为 `BehaviorForcedAdjacencyConstraintSystem`。
- [x] 4.4 将 `BehaviorSnakeTendonDistanceValidationSystem` 重命名为 `BehaviorForcedAdjacencyDistanceValidationSystem`。
- [x] 4.5 将 `BehaviorMovementContributionSourceKind.SnakeTendonFollow` 重命名为 `ForcedAdjacencyConstraint`。
- [x] 4.6 确认系统只读取 `GraphEdge + ForcedAdjacencyConstraintEdgeTag`，不再读取旧 snake tag 作为正式路径。
- [x] 4.7 确认求解逻辑保持：endpoint -> Body、旧格传递、侧向携带、post-solve distance = 1。
- [x] 4.10 将 cycle 处理从直接 terminal 改为识别单一 simple cycle core。
- [x] 4.11 为 simple cycle core 提取稳定有序 Body 列表。
- [x] 4.12 校验 cycle root 必须在 cycle core 上。
- [x] 4.13 校验 root direction 是否指向 cycle core 上相邻 Body 的旧格，用于选择 cyclic shift 或 component translation。
- [x] 4.14 根据 root direction 选择 cycle shift 方向。
- [x] 4.15 为 cycle core 每个 Body 生成 cyclic shift direction 和 final cell reservation。
- [x] 4.16 先把 cycle core final cells 写入本次 reservedCells。
- [x] 4.17 从 cycle core Body 向非 cycle 外枝继续现有 old-cell / carry 传播。
- [x] 4.18 确认外枝 old-cell target 被 cycle core reserved 时回退为 carry parent direction。
- [x] 4.19 确认 carry 后仍冲突时 terminal / invalid。
- [x] 4.20 实现 root direction 不匹配相邻旧格时 simple cycle connected component 按 root direction 整体平移。
- [x] 4.21 确认 component translation 为除 root 外所有 Body 生成同方向 contribution，并写入本次 final cell reservation。
- [x] 4.22 实现直接外枝 root 推动相邻 cycle Body 进入环内旧格时生成 cycle shift。
- [x] 4.22.1 为非 cycle 外枝路径提取唯一 root -> cycle core 牵引路径，记录路径 Body、anchor Body 与 cycle entry Body。
- [x] 4.22.2 校验牵引路径中没有分叉、多个 cycle 入口、同路径多 root 或不可用 Body。
- [x] 4.22.3 复用现有 old-cell / carry 规则为牵引路径生成 reservations 和 contribution。
- [x] 4.22.4 在牵引路径触达 cycle entry 后，优先尝试让 entry 进入环内相邻旧格并生成 cyclic shift。
- [x] 4.22.5 在 entry 不能进入相邻旧格但可稳定同方向携带时，支持牵引路径 fallback translation。
- [x] 4.22.6 确认多入口牵引路径、分叉牵引路径、多 cycle、chord cycle 或需全局搜索的图 deterministic invalid。
- [x] 4.22.7 允许唯一牵引路径之外挂在 cycle core 上的被动外枝继续由 cycle motion / fallback translation 带动。
- [x] 4.22.8 牵引路径 fallback translation 使用牵引路径末端 anchor motion direction，而不是固定使用 root direction。
- [x] 4.23 确认 cycle 支持仍只输出 `BehaviorMovementContribution` / terminal / trace，不写 authority facts 或新建并行 solver。
- [x] 4.24 确认仍不写 `GridPosition`、`BodyMember`、`GraphEdge`、Plan、Result 或 Presentation authority facts。
- [x] 4.25 将日志前缀迁移为 `[DEBUG-forced-adjacency]`，保留同等诊断字段。

## 5. Runtime World Editor 迁移

- [x] 5.1 将 `RuntimeWorldEditorSlot.SnakeTendon` 重命名为强制相邻约束 slot。
- [x] 5.2 将点击创建 / 删除工具改为强制相邻约束文案和 helper 名。
- [x] 5.3 确认创建 / 删除仍通过 Relation Protocol request，不直接写 Graph authority。
- [x] 5.4 将 overlay / inspection 改为强制相邻约束术语。
- [x] 5.5 将测试场景 helper 改名为强制相邻约束测试场景。
- [x] 5.6 新增 layout 字段 `ForcedAdjacencyRelations`。
- [x] 5.7 保存新 layout 时只写 `ForcedAdjacencyRelations`。
- [x] 5.8 放置新 layout 时通过 Relation Protocol 重建强制相邻约束 edge。
- [x] 5.9 读取旧 `SnakeTendonRelations`、`LeaderOffset*`、`FollowerOffset*` 作为兼容输入。

## 6. EditMode 自动测试

- [x] 6.1 将 `BehaviorSnakeTendonFollowTests` 迁移为 `BehaviorForcedAdjacencyConstraintTests`。
- [x] 6.2 覆盖直线旧格传递。
- [x] 6.3 覆盖中段侧向 Push 携带移动。
- [x] 6.4 覆盖分叉和预定目标格冲突回退。
- [x] 6.5 覆盖 simple cycle root 指向顺向相邻旧格时生成 cyclic shift。
- [x] 6.6 覆盖 simple cycle root 指向逆向相邻旧格时生成反向 cyclic shift。
- [x] 6.7 覆盖 root direction 不指向 cycle 相邻旧格时 simple cycle component 整体平移。
- [x] 6.7.1 覆盖 simple cycle component 平移时外枝也按 root direction 平移。
- [x] 6.8 覆盖 cycle core 外枝 old-cell target 被 core reserved 时回退 carry。
- [x] 6.9 覆盖外枝 carry target 仍冲突时 terminal / invalid。
- [x] 6.10 覆盖直接外枝 root 推动 simple cycle core 时生成 cyclic shift。
- [x] 6.10.1 覆盖唯一非 cycle 外枝链触达 simple cycle core 时形成牵引环。
- [x] 6.10.2 覆盖唯一外枝链触发牵引环 cyclic shift。
- [x] 6.10.3 覆盖唯一外枝链触发牵引环同方向平移 fallback。
- [x] 6.10.4 覆盖牵引路径上 old-cell target 被 cycle core reserved 时回退 carry。
- [x] 6.10.5 覆盖分叉外枝路径触达 simple cycle core 时 terminal / invalid。
- [x] 6.10.6 覆盖多入口外枝路径触达 simple cycle core 时 terminal / invalid。
- [x] 6.10.7 覆盖 simple cycle core 同时带右上牵引外枝和左下被动外枝时，右上 root 向下触发顺时针 cyclic shift。
- [x] 6.10.8 覆盖同一复杂牵引环中右上 root 向右时，fallback 使用 anchor motion direction 并保持被动外枝距离为 1。
- [x] 6.11 覆盖带 chord / 多 cycle component terminal / invalid。
- [x] 6.12 覆盖 RigidBody endpoint 归一。
- [x] 6.13 覆盖同 Body 内 edge 忽略。
- [x] 6.14 覆盖 Pushable blocker 仍走 MovePush downstream request。
- [x] 6.15 覆盖 wall blocker 阻止整体提交。
- [x] 6.16 覆盖已分离 edge 被触达时 terminal。
- [x] 6.17 覆盖不同 root conflict 和同 request 同方向去重。
- [x] 6.18 覆盖系统不写 Grid / Graph / Body / Plan / Result / Presentation authority facts。
- [x] 6.19 更新 RuntimeWorldEditorTests 的强制相邻约束创建、删除、inspect、overlay、layout 保存和旧 layout 读取兼容。
- [x] 6.20 更新 Movement Reducer / MovePush 相关回归测试中的旧 snake 命名。

## 7. 文档更新

- [x] 7.1 将 `behavior-movement-snake-tendon-follow-path.md` 迁移为强制相邻约束 Path 文档。
- [x] 7.2 更新 `behavior-movement-reducer-path.md` 中的 module、source kind、系统顺序和边界。
- [x] 7.3 更新 `move-push-business-path.md`，移除 leader / follower 和 snake 术语，并记录 simple cycle 平移 fallback 由 Forced Adjacency Constraint 决定。
- [x] 7.4 更新 `behavior-structured-trace-path.md`。
- [x] 7.5 更新 `relation-graph-path.md`。
- [x] 7.6 更新 `relation-protocol-path.md`。
- [x] 7.7 更新 `runtime-world-editor-path.md`。
- [x] 7.8 检查 Path 双向依赖，保证 `依赖了谁` 和 `被谁依赖` 同步。

## 8. Unity MCP 自动测试

- [x] 8.1 通过 Unity MCP 运行 `BehaviorForcedAdjacencyConstraintTests`。
- [x] 8.2 通过 Unity MCP 运行 Runtime World Editor 强制相邻约束相关测试。
- [x] 8.3 通过 Unity MCP 运行 Graph lifecycle 和 Relation Protocol 相关测试。
- [x] 8.4 通过 Unity MCP 运行 MovePush / Movement Reducer 相关回归测试。
- [x] 8.5 如果 Unity MCP 未连接，停止并让用户运行；禁止 batchmode。

## 9. 手动端到端验证

- [ ] 9.1 打开 MovePushDebug 或等价 debug scene。
- [ ] 9.2 用 RWE 创建 A--B--C 强制相邻约束链。
- [ ] 9.3 Move / Push 端点并转弯，确认后续 Body 进入前一 Body 旧格。
- [ ] 9.4 侧向 Push 中段 Body，确认相邻 Body 按同方向携带且不分离。
- [ ] 9.5 创建四节点 simple cycle，从环上节点朝相邻旧格移动，确认环本体按 cyclic shift 位移。
- [ ] 9.6 在 simple cycle 某个节点挂外枝，重复 9.5，确认外枝不能抢环本体 reserved cell，必要时回退为 carry parent direction。
- [ ] 9.7 让 simple cycle 环上节点朝非相邻旧格方向移动，确认整个 connected component 按 root direction 平移。
- [ ] 9.7.1 给 simple cycle 挂外枝后重复 9.7，确认外枝同方向平移且不分离。
- [ ] 9.8 创建 8 点 simple cycle，并用三段唯一外枝链连接到其中一个 cycle Body。
- [ ] 9.8.1 从外枝链末端发起 Move / Push，确认 cycle core 不再 `unsupported-cycle`，而是作为牵引环参与移动。
- [ ] 9.8.2 调整方向让外枝链触发牵引环 cyclic shift，确认环本体按顺序位移。
- [ ] 9.8.3 调整方向让外枝链触发同方向平移 fallback，确认牵引路径和环本体不分离。
- [ ] 9.8.4 给牵引路径增加第二个入口或分叉，确认 request terminal / invalid，不做全局搜索。
- [ ] 9.8.5 在同一 8 点 cycle 上额外挂左下被动外枝，从右上外枝末端向下推，确认环顺时针位移且被动外枝随挂点保持距离 1。
- [ ] 9.8.6 在 9.8.5 布局中从右上外枝末端向右推，确认结果与复杂牵引环样例二一致。
- [ ] 9.9 创建 RigidBody endpoint，再连接外部 tile，确认移动作用到整个 Body。
- [ ] 9.10 制造 Pushable blocker，确认先走 downstream PushRequest，不出现半成品提交。
- [ ] 9.11 制造 wall blocker，确认整个相关 movement failed / blocked。
- [ ] 9.12 保存并重新放置包含多个强制相邻约束的 layout，确认新字段可重建关系。
- [ ] 9.13 放置旧 `SnakeTendonRelations` layout，确认兼容读取后重建为强制相邻约束。
- [ ] 9.14 在 Unity Console 查看 `[DEBUG-forced-adjacency]`，确认日志能解释 root、component、edge、cycle、traction path、reserved cell、blocked、terminal / distance reason。

## 10. Final Validation

- [x] 10.1 运行 `openspec validate refactor-snake-link-to-forced-adjacency-constraint --strict --no-interactive`。
- [x] 10.2 确认没有未批准的 Snake 和 ForcedAdjacency 双求解路径。
- [ ] 10.3 确认所有实现、测试、文档和手动验证任务真实完成后，再把 checklist 改为 `- [x]`。
