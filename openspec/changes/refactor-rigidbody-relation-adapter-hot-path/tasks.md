## 1. 准备与边界确认

- [x] 1.1 阅读 `proposal.md`、`design.md` 和本任务清单。
- [x] 1.2 确认本 change 已获得用户批准后再开始改代码。
- [x] 1.3 阅读 `GameplayRigidBodyRelationAdapterSystem.cs` 当前实现，标出 grant、port、edge 去重的重复扫描位置。
- [x] 1.4 阅读 `GameplayRigidBodyRelationAdapterTests.cs`、`GameplayBodyRelationAdapterTests.cs`，确认现有语义测试覆盖。

## 2. EditMode 回归测试

- [x] 2.1 新增测试：多个相邻 tile 带互补 port 时，只为相邻互补 pair 提交 hard edge request。
- [x] 2.2 新增测试：同一 endpoint pair 从双向 port 分支命中时，同一 tick 只提交一个 `GraphCreateRequest + HardEdgeTag`。
- [x] 2.3 新增测试：已存在 `GraphEdge + HardEdgeTag` 时不提交重复 request。
- [x] 2.4 新增测试：pending `GraphCreateRequest + HardEdgeTag` 时不提交重复 request。
- [x] 2.5 新增测试：adapter 在多 tile 场景中仍不直接写 `GraphEdge`、`BodyMember`、`BodyDirtyTag<RigidBodyScopeTag>`、`GridPosition` 或 `BehaviorRequest`。
- [x] 2.6 新增测试：`BodySource.Rigid` grant request 仍只在没有 adapter-owned grant / pending grant request 时提交。
- [x] 2.7 新增测试：缺失 `BodySource.Rigid` 时只释放 adapter-owned grant，不释放其他 key。

## 3. RigidBody Adapter 热路径重构

- [x] 3.1 在 adapter update 内新增本帧 collect 阶段，采样可用 `OwnedGameplayTag + GridPosition + GridPresenceTag` candidate。
- [x] 3.2 在 collect 阶段为 candidate 采样 rigid source / 四方向 port tag 状态，避免同一 entity 重复读取 tag buffer。
- [x] 3.3 建立本帧 cell 索引，用于相邻 cell 查找。
- [x] 3.4 采样 adapter-owned `BodySourceGrant<RigidBodyScopeTag>`，建立 source lookup。
- [x] 3.5 采样 adapter-owned pending `BodySourceGrantRequest<RigidBodyScopeTag>`，建立 source lookup。
- [x] 3.6 采样 adapter-owned pending `BodySourceReleaseRequest<RigidBodyScopeTag>`，建立 source lookup。
- [x] 3.7 采样当前可用 `GraphEdge + HardEdgeTag`，建立 unordered endpoint pair lookup。
- [x] 3.8 采样 pending `GraphCreateRequest + HardEdgeTag`，加入同一个 unordered endpoint pair lookup。
- [x] 3.9 将 source grant submit 改为查本帧 grant / pending grant lookup。
- [x] 3.10 将 release missing grants 改为查本帧 tag 状态和 pending release lookup。
- [x] 3.11 将 port edge submit 改为按四方向查相邻 cell candidate，不再扫描全部 candidate。
- [x] 3.12 创建 hard edge request 后，立即把 unordered pair 加入本帧 pair lookup，防止同 tick 重复提交。
- [x] 3.13 保持 adapter 写入口只通过 `RelationCrud` 提交 request，不直接写 Relation / Body / Grid / Behavior authority facts。

## 4. 文档更新

- [x] 4.1 更新 `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md`，记录 adapter 使用本帧临时索引。
- [x] 4.2 在 Path 中明确本帧临时索引不是持久 cache，不是 authority source。
- [x] 4.3 在 Path 中明确本 change 不引入局部 Body dirty、Graph 增量维护或新的 relation layer。
- [x] 4.4 检查 `docs/Path/Domain/Relation/relation-graph-path.md` 和 `docs/Path/Domain/Relation/body-path.md` 是否需要同步说明；无语义变化则记录为无需更新。

## 5. 验证

- [x] 5.1 运行 `openspec validate refactor-rigidbody-relation-adapter-hot-path --strict --no-interactive`。
- [x] 5.2 通过 UnityMCP 运行 EditMode 测试 `GameplayRigidBodyRelationAdapterTests`。
- [x] 5.3 通过 UnityMCP 运行 EditMode 测试 `GameplayBodyRelationAdapterTests`。
- [x] 5.4 通过 UnityMCP 运行相关 MovePush 组合体验证测试，至少覆盖 `MovePushDebugPlaytestTests` 中 rigid adapter 组合体链路。
- [x] 5.5 UnityMCP 已连接并完成测试，未触发“无法连接时让用户手动运行”的降级路径。
- [ ] 5.6 手动端到端验证：在 `MovePushDebug` 中放置 80 个带 rigid source / port 的 tile，Full Tick 后记录 `GameplayRigidBodyRelationAdapterSystem`、`RigidBodyGraphDirtySystem`、`GameplayRelationUpdateSystemGroup` profiler 耗时。
- [ ] 5.7 手动端到端验证：确认组合体移动仍通过标准 Body / Movement / Plan / Commit 链路，不产生第二套 Motion path。
- [ ] 5.8 所有验证完成后再将本 checklist 改为 `- [x]`。
