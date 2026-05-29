## 1. 准备与边界确认

- [x] 1.1 阅读 `proposal.md`、`design.md` 和本 `tasks.md`，确认本 change 只优化 materialization 查找热路径。
- [x] 1.2 确认不修改 `BehaviorPresentationNodeEmissionSystem` 的 eligible 条件。
- [x] 1.3 确认不新增相机裁剪、屏幕可见集合、chunk streaming、长期 registry 或 GameObject proxy。
- [x] 1.4 确认当前 `PresentationMaterializationSystem` 没有运行时逐 entity 复制 Material 的问题，避免把材质策略混入本 change。

## 2. 代码实现

- [x] 2.1 在 `PresentationMaterializationSystem` 内新增本帧局部 node presentation 索引构建逻辑。
- [x] 2.2 让 node view materialization 使用 source 索引查找现有 presentation。
- [x] 2.3 创建新的 node presentation 后，立即写入 `PresentationSource` 并更新本帧索引。
- [x] 2.4 新增本帧局部可用 node view source set。
- [x] 2.5 让 stale node cleanup 使用 source set 判断是否保留 presentation。
- [x] 2.6 为 relation presentation 构建本帧 source edge 索引。
- [x] 2.7 让 relation view materialization 使用 source edge 索引并在创建后更新索引。
- [x] 2.8 为 `PresentationBodyDebugState<RigidBodyScopeTag>` 构建本帧 source body 索引。
- [x] 2.9 为 `PresentationBodyDebugState<HealthBodyScopeTag>` 构建本帧 source body 索引。
- [x] 2.10 让 body debug view materialization 使用对应 scope 的 source body 索引并在创建后更新索引。
- [x] 2.11 优化 destroyed cue 清理，避免每个 cue 都重复创建 query 并全量扫描全部 presentation。
- [x] 2.12 保持 `PresentationBodyAnimationOwnership` 存在时不覆盖 node presentation transform 的行为。
- [x] 2.13 保持 Presentation 不写 Domain / Service / Relation 权威事实。

## 3. EditMode 自动测试

- [x] 3.1 添加测试：大量 node view 已有 presentation 时，materialization 复用现有 presentation，不创建重复 entity。
- [x] 3.2 添加测试：大量 node view 缺少 presentation 时，materialization 为每个 source 创建一个 presentation。
- [x] 3.3 添加测试：同一 source 在同一帧出现重复 view 时，只创建一个 node presentation，且最终 state 按现有遍历语义更新。
- [x] 3.4 添加测试：stale node presentation 在 source 不可用或没有可用 view 时被清理。
- [x] 3.5 添加测试：有可用 node view 的 presentation 不会被 stale cleanup 误删。
- [x] 3.6 添加测试：relation view 复用 source edge 对应的 presentation，不重复创建。
- [x] 3.7 添加测试：rigid body debug view 复用 source body 对应的 presentation，不重复创建。
- [x] 3.8 添加测试：health body debug view 复用 source body 对应的 presentation，不重复创建。
- [x] 3.9 添加测试：destroyed cue 会删除同 source 的 node、relation、body debug presentation。
- [x] 3.10 添加边界测试：materialization 不写 `GridPosition`、`GraphEdge`、`BodyMember`、`BehaviorRequest`、`BehaviorResult`、`DestroyRequest` 或 `PendingDestroy`。
- [x] 3.11 添加测试：带 `PresentationBodyAnimationOwnership` 的 node presentation 不被 materialization 覆盖 transform。

## 4. 文档

- [x] 4.1 更新 `docs/Path/Presentation/presentation-layer-path.md`，记录 materialization 使用本帧临时索引。
- [x] 4.2 在 Path 文档中明确本帧索引不是长期缓存或权威事实。
- [x] 4.3 在 Path 文档中明确屏幕外 tile 可见性 / interest set 不属于本 change。
- [x] 4.4 检查相关 Path 双向依赖是否需要更新；如无需更新，在实现总结中说明。

## 5. 验证

- [x] 5.1 使用 UnityMCP 运行相关 EditMode 测试；禁止使用 batchmode。
- [x] 5.2 至少运行 `PresentationSystemTests`。
- [x] 5.3 至少运行 `BehaviorPresentationEmissionTests`。
- [x] 5.4 如新增测试放在其他 fixture，运行对应 fixture。
- [x] 5.5 运行 `openspec validate refactor-presentation-materialization-hot-path --strict --no-interactive`。
- [ ] 5.6 手动打开 `MovePushDebug`，准备约 200 个屏幕内 tile 和约 1k 个屏幕外逻辑 tile。
- [ ] 5.7 在 Unity Profiler 中对比 `PresentationMaterializationSystem` 优化前后的主线程耗时。
- [ ] 5.8 手动验证可见 tile、Move / Push 表现、body translate / rebound、cleanup 后 stale presentation 行为保持一致。
- [ ] 5.9 在完成并确认 5.1 到 5.8 后，将本 checklist 全部更新为 `- [x]`。
