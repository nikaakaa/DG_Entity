## Context

当前 GE 的事实链路已经成立：

```text
GameplayEffectApplyRequest
-> GameplayEffectApplySystem
-> ActiveGameplayEffect
-> GameplayEffectViewRebuildSystem
-> OwnedGameplayTag / GameplayModifierAggregate
```

当前 GE 的主要出口也已经存在：

```text
GE state / view -> GameplayEffectTriggerAdapterSystem -> BehaviorStartRequest
GE tag view -> GameplayRigidBodyRelationAdapterSystem / GameplayHealthBodyRelationAdapterSystem -> Relation Protocol input
GE tag / modifier view -> GameplaySemanticQuery / MovementCapabilityQuery / RopeConstraintCapabilityQuery
```

问题不是缺能力，而是结构还不够深：调用方需要知道太多历史位置和过渡名字，维护者也需要同时记住哪些 registry 是正式源、哪些只是测试/迁移源。

## Goals

- 让 `Service/Gameplay/Effect` 一眼能区分 core lifecycle、runtime data、static config、provider、trigger adapter。
- 让 production GE spec 只从 generated provider / catalog 进入 runtime，测试/迁移 registry 不再像正式配置源。
- 让 Trigger Adapter 的聚合点在目录、类型名、测试和文档里都显式。
- 让 Relation Adapter 的 marker catalog、adapter system、debug/menu helper 各自职责清晰，不让 GE core 知道 concrete relation marker。
- 让 folder layout 与 `gameplay-pipeline-contract` 阶段语言一致。
- 保持当前 runtime 行为、ECS system ordering、component shape 和 authority ownership 不变。

## Non-Goals

- 不实现 Attribute、Damage、Heal、Cost、Cooldown、Stack / Refresh / Replace、Immunity、Dispel、GameplayCue。
- 不把 `GameplayModifierAggregate` 升级为 Attribute current value。
- 不让 GE core 创建 `BehaviorRequest` 或执行 VM。
- 不让 Trigger Adapter 直接创建 `BehaviorRequest`、写 `BehaviorResult` 或写 world authority facts。
- 不让 Relation Adapter 直接写 `GraphEdge`、`BodyMember`、`BodySourceTag<TScope>` 或 `BodyDirtyTag<TScope>`。
- 不新增 EventBus、hidden queue、runtime mutable handler registry、reflection scheduler 或第二套 TickPipeline。
- 不在未批准情况下移除现有测试/迁移兼容入口。

## Decisions

### Decision: GE 目录按 seam 编排，而不是按 ECS 形态堆叠

目标结构表达为：

```text
Service/Gameplay/Effect
  Components 或 RuntimeData：GE core runtime data
  Spec 或 Config：runtime provider interface / generated catalog adapter
  Systems/Core：apply / lifecycle / view rebuild
  Trigger：trigger binding / trigger adapter / trigger emission
  Testing 或 Migration：C# registry 等测试/迁移入口
```

实际实现可以根据现有 asmdef 和 Unity meta 成本细化，但目录必须能回答：

```text
谁拥有 ActiveGameplayEffect？
谁提供配置？
谁是 trigger 聚合点？
谁只是测试/迁移入口？
```

### Decision: 生产配置源优先 generated provider

`GameplayEffectGeneratedStaticCatalog` / `GameplayEffectSpecProvider` 是生产配置入口。`GameplayEffectStaticSpecRegistry` 如果继续保留，必须满足：

```text
只用于 EditMode 测试或迁移兼容
不作为 Runtime World Editor 新配置首选路径
目录、文件名或类型名明确表达 Test / Migration
测试覆盖 generated provider 优先级
```

Relation port / body source GE 的 C# registration 也必须被标注为迁移兼容；生产方向是进入 GE 表源。

### Decision: Trigger Adapter 是唯一 GE-to-Behavior 聚合点

Trigger Adapter 不属于 core lifecycle。它的职责是：

```text
读取 active effect / derived view / generated trigger binding
collect candidates
按 policy / deterministic key dedupe 或 budget
创建标准 BehaviorStartRequest
```

它不能：

```text
创建 BehaviorRequest
执行 Behavior VM
写 ActiveGameplayEffect
写 Grid / Graph / Body / Presentation authority
```

### Decision: Relation Adapter 是 GE-to-Relation 聚合点

Concrete relation marker catalog 靠近 adapter，例如 `Service/Gameplay/Relation/RigidBody` 和 `HealthBody`。GE core 只知道 `GameplayTagId` 和 view，不知道 `BodySource.Rigid`、`Port.*`、`HealthBodyScopeTag`。

RigidBody adapter 可以读 port / rigid source tag，并提交 approved Relation Protocol / BodySource grant input；HealthBody adapter 只处理 health body source，不复用 rigid port 规则。

### Decision: 文件拆分以职责和 locality 为准

优先拆分这些混合职责：

```text
GE runtime ids / requests / active effect / view data
GE trigger ids / binding / emission data
GE spec model / provider
GE test or migration registry
Relation marker ids
Relation GE spec migration registration
RWE menu catalog
Diagnostics
System group definitions
```

拆分不应引入新 namespace 语义要求、C# interface dispatch、runtime registry 或跨 tick cache。

## Risks / Trade-offs

- 风险：纯目录重排容易变成大面积 churn。
  - 缓解：先按任务细粒度迁移，保留类型名和系统顺序，EditMode 测试证明行为不变。
- 风险：把 registry 标为测试/迁移后，现有 RWE port 调试入口可能暂时仍依赖它。
  - 缓解：先标注并集中兼容入口，再通过后续任务迁移到表源；不在同一步删除入口。
- 风险：Trigger Adapter 文件夹独立后被误认为第二套行为 pipeline。
  - 缓解：spec 和 Path 明确它只是 Adapter / Bridge 聚合点，输出仍是标准 `BehaviorStartRequest`。
- 风险：Relation adapter 内部 collect / decide / apply 拆分被误认为新 authority。
  - 缓解：decider 只输出 intent，apply 仍通过 RelationCrud 提交 request。

## Migration Plan

1. 先新增或调整目录与文件，保持 public 类型名和 ECS component shape 不变。
2. 移动 system group 到更符合 `Gameplay/Systems` 或 `Relation` 语义的位置，保持 update attributes 不变。
3. 拆分 GE core runtime data 与 trigger data，保持类型名不变。
4. 拆分 generated provider、test/migration registry、relation spec registration、menu catalog、diagnostics。
5. 运行 UnityMCP EditMode 测试，确认系统顺序和行为不变。
6. 更新 Path 文档与 runtime-folder-layout spec 对应描述。

## Open Questions

- `GameplayEffectStaticSpecRegistry` 是否在本 change 中只重命名/移动，还是同时迁移现有 Relation port / Health / Rigid C# registration 到 GE 表源？
  - 推荐：先移动并标注 test/migration；如果范围可控，再迁移 Relation body source / port specs 到表源。
- `GameplayEffectTriggerAdapterSystem` 是否放在 `Effect/Trigger/Systems`，还是放到 `Service/Gameplay/Adapter/Trigger`？
  - 推荐：放在 `Effect/Trigger`，因为它仍以 GE state/view 为输入，但文档明确它不是 core lifecycle。
