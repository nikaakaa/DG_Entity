## 1. 前置确认
- [x] 1.1 读取�?change �?`proposal.md`、`design.md`、`tasks.md` �?spec delta�?- [x] 1.2 确认用户已批准本 proposal，且可以进入实现阶段�?- [x] 1.3 运行 `openspec show grid-spatial-index --type spec`，确认修改的是现�?capability�?- [x] 1.4 确认�?change 不实�?dirty chunk、terrain chunk、双缓冲、cell entity authority 或新的事实写入路径�?
## 2. 数据边界
- [x] 2.1 定义 `GridSpatialIndexBuildInput`，只包含构建索引所需 unmanaged 字段�?- [x] 2.2 定义 builder 入口，接�?input 列表、chunk size 和目�?Native 容器�?- [x] 2.3 确认 builder 不访�?`EntityManager`�?- [x] 2.4 确认 builder 不读取或写入 `GridPosition`、`GridPresenceTag`、`GridBlockerTag` �?ECS 事实组件�?- [x] 2.5 保持 `GridSpatialIndexReadOnly` 查询 API 不变�?
## 3. 系统重构
- [x] 3.1 �?`GridSpatialIndexBuildSystem` 中保�?TickEnd 授权判断�?- [x] 3.2 �?ECS fact 扫描拆为 collect input 阶段�?- [x] 3.3 collect 阶段继续跳过 PendingDestroy / 不可�?entity�?- [x] 3.4 collect 阶段继续跳过缺少 `StableEntityId` �?queryable entity�?- [x] 3.5 collect 阶段继续处理缺少 `GridLayer` 时使�?0�?- [x] 3.6 collect 阶段继续�?`GridBlockerTag` 转成 blocker 标记�?- [x] 3.7 build 阶段通过 builder 写入 cell occupants、chunk occupants �?cell summary�?- [x] 3.8 publish 阶段更新 `GridSpatialIndexState.Version`、`OccupantCount`、`CellCount`�?
## 4. 容器生命周期
- [x] 4.1 将每�?rebuild �?dispose / new 改为 clear + capacity 复用�?- [x] 4.2 当新输入数量超过现有容量时，安全扩容或重建容器�?- [x] 4.3 保持 `OnDestroy` 只释放已创建�?persistent 容器�?- [x] 4.4 确认空输�?rebuild 后旧索引数据被清空�?
## 5. EditMode 测试
- [x] 5.1 新增 builder 级测试：输入记录可以生成 cell occupant、chunk occupant �?summary�?- [x] 5.2 新增 builder 级测试：blocker summary 不需要枚�?occupants�?- [x] 5.3 新增系统级测试：小容�?rebuild 后再大容�?rebuild 数据完整�?- [x] 5.4 新增系统级测试：大容�?rebuild 后空 rebuild 会清空旧数据�?- [x] 5.5 复跑现有 `GridSpatialIndexTests`，确认查询、排序、负坐标、PendingDestroy 和不�?`GridPosition` 语义不变�?
## 6. 文档更新
- [x] 6.1 更新 `docs/Path/Domain/Grid/grid-spatial-index-path.md` 当前流程，记�?collect input -> builder -> publish�?- [x] 6.2 更新 Path 的当前系统说明，说明本次�?job-ready 边界，不是已迁移 Burst�?- [x] 6.3 递归检�?`被谁依赖` �?Behavior / Presentation 相关 Path，确认外部依赖不需要修改�?
## 7. 自动验证
- [x] 7.1 运行 Unity EditMode 测试 `GridSpatialIndexTests`�?- [x] 7.2 运行 Unity EditMode 测试 `BehaviorConsequencePlanTests`�?- [x] 7.3 运行 Unity EditMode 测试 `BehaviorCommitTests`�?- [x] 7.4 运行 `openspec validate refactor-grid-spatial-index-job-boundary --strict --no-interactive`�?- [x] 7.5 运行 `openspec validate --all --strict --no-interactive`�?
## 8. 手动端到端验�?- [x] 8.1 在测�?world 或调试场景创建三�?entity：角色、传送带、空岛块�?- [x] 8.2 三者都添加 `GridPosition + GridPresenceTag + StableEntityId`�?- [x] 8.3 只给角色添加 `GridBlockerTag`�?- [x] 8.4 推进包含 `ActiveGameplay` �?`Cleanup` �?TickPipelineEvent，确认按 cell 查询三者都能返回�?- [x] 8.5 查询 blocker，确认只有角色阻挡，`HasAnyBlocker` 来自 summary�?- [x] 8.6 修改角色 `GridPosition` 后，在索引重建前确认旧快照不变�?- [x] 8.7 再次运行 GridSpatialIndex build 后，确认�?cell 能查询到角色�?- [x] 8.8 确认没有新增 terrain chunk、cell entity authority、movement resolve、commit、Presentation �?EventBus 路径�?
## 9. 完成收尾
- [x] 9.1 确认所有任务真实完成后，再�?checklist 改为 `- [x]`�?- [x] 9.2 最终说明列出数据边界、运行过的测试、手动验证方式和未实现范围�?
