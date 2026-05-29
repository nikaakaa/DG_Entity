## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、相关 specs、相关 Path 文档，确认 Pipeline / Modules / Resolver / MovePush 边界。
- [x] 1.2 创建 change `refactor-behavior-module-adapter-boundaries`。
- [x] 1.3 编写 `proposal.md`，明确稳定主管线与 module adapter 拆分目标。
- [x] 1.4 编写 `design.md`，记录 Pipeline 目录职责、Module adapter 职责、resolver contract helper 和后续 Rotate / Rope 扩展模式。
- [x] 1.5 编写 `behavior-service-modular-contracts`、`behavior-move-push`、`behavior-propagation-resolver`、`runtime-folder-layout` spec deltas。
- [x] 1.6 运行 `openspec validate refactor-behavior-module-adapter-boundaries --strict --no-interactive`。
- [x] 1.7 等用户批准后再进入实现。

## 2. Resolver Contract Helper

- [x] 2.1 新增 `BehaviorResolverContractWriter` 或等价无状态 helper。
- [x] 2.2 提供 `RequireTargetScopedBody<TScope>(EntityManager, Entity requestEntity)`。
- [x] 2.3 helper 只写 `BehaviorResolveWithTargetScopedBody` 与 `BehaviorResolveScope<TScope>`。
- [x] 2.4 helper 不读取 MovePush / Rotate / Rope request type。
- [x] 2.5 helper 不写 `BehaviorResolveResult`、resolver output、terminal、plan 或权威事实。

## 3. MovePush Declaration 拆分

- [x] 3.1 修改 `BehaviorMoveRequestDeclarationSystem` 使用 resolver contract helper。
- [x] 3.2 修改 `BehaviorPushRequestDeclarationSystem` 使用 resolver contract helper。
- [x] 3.3 保留 MovePush request type、push input、dedupe、causality 在 MovePush module 内。
- [x] 3.4 确认 `Request/Core` 不引用 MovePush、Movement input、RigidBody scope。
- [x] 3.5 确认 `Pipeline` 稳定 stage 不引用 MovePush request type。

## 4. Module Adapter Boundary Tests

- [x] 4.1 新增或更新 EditMode 测试：MovePush declaration 通过通用 resolver contract helper 写 target-scoped rigid body contract。
- [x] 4.2 新增或更新 EditMode 测试：helper 不产生 resolver output / terminal / plan / authority fact。
- [x] 4.3 新增或更新 EditMode 测试：`Request/Core` 无 MovePush 具体实现。
- [x] 4.4 新增或更新 EditMode 测试：`Pipeline` 稳定 stage 无 MovePush request type 依赖。
- [x] 4.5 新增或更新 EditMode 测试：MovePush 系统仍只挂批准的 request / consequence 子阶段。

## 5. Documentation

- [x] 5.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，说明 Pipeline 稳定 stage 不承载具体业务 adapter。
- [x] 5.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，说明 MovePush 是 module adapter，不是主管线。
- [x] 5.3 更新 `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`，说明 Movement Grid / Core 是 typed Movement module，不是后续 Rotate / Rope 默认归属。
- [x] 5.4 更新 `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`，说明未来 Rotate / Rope 必须通过 typed module contract 和 shared plan / commit 接入。
- [x] 5.5 更新 `docs/Path/Build/runtime-folder-layout-path.md`，记录 module adapter 目录约定。
- [x] 5.6 运行 Path 双向依赖检查。

## 6. Validation

- [x] 6.1 运行 `openspec validate refactor-behavior-module-adapter-boundaries --strict --no-interactive`。
- [x] 6.2 运行相关 EditMode 测试：`BehaviorServiceModularContractTests`、`BehaviorMovePushTests`、`BehaviorPropagationResolverTests`、`BehaviorConsequencePlanTests`。
- [x] 6.3 如果 Unity 测试无法运行，记录原因和用户可执行的验证命令。
- [x] 6.4 手动验证：阅读 `BehaviorServiceSystemGroups.cs`，确认后续新增 Rotate / Rope 不需要修改主阶段顺序。
- [x] 6.5 手动验证：阅读 MovePush declaration，确认具体业务只写 typed input 和通用 resolver contract。
- [x] 6.6 完成后只 stage 本 change 相关文件。
- [x] 6.7 完成后创建 git commit。
