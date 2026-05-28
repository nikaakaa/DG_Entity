## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 specs、相关 Path 文档，确认 Body / Relation / GE / Behavior 边界。
- [x] 1.2 创建 change `add-body-source-grant-foundation`。
- [x] 1.3 编写 `proposal.md`，明确多来源 BodySource grant 基座、GE adapter、同 tick 编排和 Movement tag 分层。
- [x] 1.4 编写 `design.md`，记录 grant/resolution、edge 分离、system order、RuntimeWorldEditor 输入真相和迁移策略。
- [x] 1.5 编写 `relation-protocol`、`relation-body`、`gameplay-effect`、`gameplay-pipeline-contract`、`behavior-move-push`、`runtime-folder-layout` spec deltas。
- [x] 1.6 运行 `openspec validate add-body-source-grant-foundation --strict --no-interactive`。
- [x] 1.7 等用户批准后再进入实现。

## 2. Relation Protocol BodySource Grant

- [x] 2.1 新增 scoped `BodySourceGrant<TScope>` 数据，包含 source entity 与 grant key。
- [x] 2.2 新增 scoped grant request / release request 数据。
- [x] 2.3 为 `RigidBodyScopeTag` 和 `HealthBodyScopeTag` 注册 closed generic grant 相关组件。
- [x] 2.4 新增 grant request 系统，在 ActiveGameplay 授权 tick 创建或更新 grant。
- [x] 2.5 新增 release request 系统，在 ActiveGameplay 授权 tick 移除匹配 grant。
- [x] 2.6 新增 scoped grant resolution 系统，按 `Source + TScope` 聚合 grant。
- [x] 2.7 resolution 在需要新增最终 source 时提交 `BodySourceDeclareRequest<TScope>`。
- [x] 2.8 resolution 在最后一个 grant 消失且最终 source 仍存在时提交 `BodySourceRevokeRequest<TScope>`。
- [x] 2.9 保留现有 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 底层命令和测试。

## 3. Gameplay Tag Abstraction And Relation Body Adapter

- [x] 3.1 新增或迁移 `Service/Gameplay/Tag` 抽象目录。
- [x] 3.2 将 `GameplayTagId`、`OwnedGameplayTag`、`GameplayTagViewQuery` 等通用 tag 类型 / 查询放在 `Service/Gameplay/Tag` 下。
- [x] 3.3 确认 `Service/Gameplay/Tag` 不定义 `BodySource.Rigid`、`Port.*`、`Movement.*` 等 concrete marker。
- [x] 3.4 新增 `Service/Gameplay/Relation/RigidBody` 目录。
- [x] 3.5 新增 `Service/Gameplay/Relation/HealthBody` 目录。
- [x] 3.6 新增 `RigidBody/Tags/RigidBodyRelationTags.cs`，定义 `BodySource.Rigid` 和 `Port.{Right/Down/Left/Up}` 精确 marker id。
- [x] 3.7 新增 `HealthBody/Tags/HealthBodyRelationTags.cs`，定义 `BodySource.Health` 精确 marker id。
- [x] 3.8 新增 `GameplayRigidBodyRelationAdapterSystem`，读取 `OwnedGameplayTag`。
- [x] 3.9 当 target 拥有 `BodySource.Rigid` 时，adapter 提交 `BodySourceGrantRequest<RigidBodyScopeTag>`。
- [x] 3.10 当 target 不再拥有 `BodySource.Rigid` 且此前由该 adapter 授予时，adapter 提交 release request。
- [x] 3.11 当相邻 target 拥有互补 `Port.*` tag 时，同一个 RigidBody adapter 提交 `GraphCreateRequest + HardEdgeTag`。
- [x] 3.12 为 `BodySource.Health` 实现映射到 `HealthBodyScopeTag`。
- [x] 3.13 确认 adapter 不直接写 `BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`、`BodyMember`、`GraphEdge` 或 `GridPosition`。

## 4. Gameplay Relation 编排

- [x] 4.1 新增或调整 `GameplayRelationAdapterSystemGroup`。
- [x] 4.2 确保 GE view rebuild 早于 RigidBody / HealthBody relation adapter。
- [x] 4.3 确保 RigidBody / HealthBody relation adapter 与 BodySource resolution 早于 Relation Protocol source command systems。
- [x] 4.4 确保 RigidBody adapter 创建 hard graph request 后，Relation Graph / Body lifecycle 能在 Behavior resolver 前落地。
- [x] 4.5 补测试证明 GE 同 tick 授予 `BodySource.Rigid` 与互补 `Port.*` 时，Behavior resolver 前能读到更新后的 `Body<RigidBodyScopeTag>`。

## 5. Movement Tag 语义查询

- [x] 5.1 新增 `Service/Behavior/Modules/Movement/Semantics` 目录。
- [x] 5.2 新增 `Semantics/Tags/MovementGameplayTags.cs`，定义 `Movement.TranslationLocked` 和 `Movement.Pushable`。
- [x] 5.3 新增 `MovementCapabilityQuery` 或等价 helper，封装 `CanTranslate` 和 `CanBePushed`。
- [x] 5.4 `CanTranslate(body)` 第一版规则：任意 body member 拥有 `Movement.TranslationLocked` 时返回 false。
- [x] 5.5 `CanBePushed(entity/body)` 兼容旧 `PushableTag` 和新 `Movement.Pushable`。
- [x] 5.6 修改 Movement solve 只通过 Movement 语义查询判断 pushable / translation locked。

## 6. RuntimeWorldEditor / Fixture 输入

- [x] 6.1 RuntimeWorldEditor 创建 Actor / PushBox / Wall 时，通过 BodySource grant 入口表达静态 `RigidBodyScopeTag` source。
- [x] 6.2 RuntimeWorldEditor 不直接把 GE gameplay tag 派生视图写成 layout 真相。
- [x] 6.3 PushBox 的可推动语义通过 Movement query 兼容旧 `PushableTag`，并为后续 `Movement.Pushable` GE spec 留入口。
- [x] 6.4 确认 layout `ActiveSpecIds` 仍由 `refactor-runtime-world-editor-layout-ge-generic` change 单独处理。

## 7. EditMode Tests

- [x] 7.1 测试单个 grant 产生 `BodySourceDeclareRequest<TScope>` 并最终 materialize Body。
- [x] 7.2 测试两个不同 grant 指向同一 source 时，释放其中一个不会 revoke 最终 BodySource。
- [x] 7.3 测试最后一个 grant 释放后才创建 `BodySourceRevokeRequest<TScope>`。
- [x] 7.4 测试 `BodySource.Rigid` GE tag 通过 adapter 形成 `Body<RigidBodyScopeTag>`。
- [x] 7.5 测试 `BodySource.Health` GE tag 通过 adapter 形成 `Body<HealthBodyScopeTag>`。
- [x] 7.6 测试 GE adapter 不直接写 Relation / Body / Grid 权威事实。
- [x] 7.7 测试 `HardEdgeTag` 只合并 Rigid body，`HealthEdgeTag` 只合并 Health body。
- [x] 7.8 测试 GE port + BodySource.Rigid 在同 tick 形成刚体组合体。
- [x] 7.9 测试 `Movement.TranslationLocked` 使包含该 member 的 rigid body 平移被阻止。
- [x] 7.10 测试 `Movement.Pushable` 与旧 `PushableTag` 都能被 `MovementCapabilityQuery` 识别。

## 8. Documentation

- [x] 8.1 更新 `docs/Path/Domain/Relation/body-path.md`，记录 BodySource grant / resolution 与最终 Body lifecycle 的关系。
- [x] 8.2 更新 `docs/Path/Domain/Relation/relation-protocol-path.md`，记录 grant 输入、底层 declare/revoke 和同 tick顺序。
- [x] 8.3 新增或更新 `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md`。
- [x] 8.4 新增或更新 `docs/Path/Service/Gameplay/Relation/health-body-relation-adapter-path.md`。
- [x] 8.5 更新 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`，说明 GE tag 影响 BodySource 必须通过 adapter。
- [x] 8.6 更新 `docs/Path/Service/Behavior/move-push-business-path.md` 与 `behavior-movement-reducer-path.md`，记录 Movement 语义查询。
- [x] 8.7 更新 `docs/Path/Build/runtime-folder-layout-path.md`，记录新增目录。
- [x] 8.8 运行 Path 双向依赖检查。

## 9. Validation

- [x] 9.1 运行 `openspec validate add-body-source-grant-foundation --strict --no-interactive`。
- [x] 9.2 运行相关 EditMode 测试：Relation Protocol、Body lifecycle、Gameplay Effect、Gameplay Relation Bridge、Behavior MovePush、Movement Reducer、RuntimeWorldEditor。
- [x] 9.3 如果 Unity 测试无法运行，记录原因和用户可执行的测试命令：Unity MCP 可用，已运行相关 EditMode 测试。
- [x] 9.4 手动验证：在 RuntimeWorldEditor 中创建 Actor / PushBox / Wall，确认它们通过 grant 形成 Rigid Body。
- [x] 9.5 手动验证：给相邻两个 fixture 同 tick 施加 `BodySource.Rigid` 与互补 `Port.*` GE，Full Tick 后确认组合体移动为一个 rigid body。
- [x] 9.6 手动验证：给组合体任意 member 施加 `Movement.TranslationLocked`，确认整个 rigid body 平移被阻止但 Body 没有被拆掉。
- [x] 9.7 完成后只 stage 本 change 相关文件。
- [x] 9.8 完成后创建 git commit。
