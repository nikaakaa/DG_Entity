## Context

现在玩法已经开始依赖 GE state view、Relation adapter 和 Movement semantic query：

```text
GE spec / apply request
-> ActiveGameplayEffect
-> OwnedGameplayTag / GameplayModifierAggregate
-> Relation adapter / Movement semantic query / Rope capability query
-> Relation Protocol 或 Behavior Movement pipeline
```

这条链路本身是对的，但公开接口还不够明确。玩法实现如果直接散落读取 `OwnedGameplayTag`、`GameplayModifierAggregate`、legacy ECS tag 或 GE static id，就会慢慢变成“谁方便谁读”，后续加 Attribute / Damage / Cooldown 时很容易分裂。

## Goals

- 定义一个很薄的 Gameplay Contract Surface，作为玩法代码优先依赖的语义接口层。
- 让 GE tag view、modifier view、legacy ECS tag、Relation marker 和 Movement marker 的职责分类明确。
- 保持当前 ECS 权威事实 owner 不变。
- 允许短期兼容读取 legacy `PushableTag`、`RopeableTag`、旧 Port alias，但只能藏在 contract query / adapter 后面。
- 为后续玩法内容提供稳定推进方式：先定义 marker id / contract query，再接入具体 adapter 或 module。

## Non-Goals

- 不实现 Attribute、Damage、Heal、Cost、Cooldown。
- 不新增完整 GAS `AbilitySystemComponent`。
- 不新增第二套 tag authority 或 marker registry。
- 不把 `OwnedGameplayTag` 变成权威事实。
- 不把 legacy ECS tag 变成长期玩法入口。
- 不改变 Relation Protocol、Body lifecycle、Movement reducer 或 Commit 的 authority owner。
- 不在 proposal 阶段写实现代码。

## Decisions

### Decision: Contract Surface 是薄入口，不是新管线

Gameplay Contract Surface 只提供公开语义入口，例如：

```text
GameplayEffect command helper -> 创建 GameplayEffectApplyRequest / GameplayEffectRemoveRequest
Gameplay semantic tag query -> 精确读取 OwnedGameplayTag
Gameplay modifier query -> 精确读取 GameplayModifierAggregate
Movement capability query -> 读取 Movement marker / 兼容 tag
Relation intent adapter -> 读取 Relation marker 并提交 Relation Protocol input
```

它不拥有 tick，不创建 EventBus，不缓存跨 tick 状态，不写权威事实。

### Decision: 分清四类数据

```text
公开语义契约
-> 对外暴露的 query / command / marker catalog

派生视图
-> OwnedGameplayTag / GameplayModifierAggregate
-> 来源是 ActiveGameplayEffect + spec provider

兼容事实
-> PushableTag / RopeableTag / GameplayPort* alias
-> 只在迁移 query 内读取

权威事实
-> ActiveGameplayEffect / GridPosition / GraphEdge / BodySourceTag<TScope> / BodyMember / BehaviorResult
-> 仍由原 owner 写入
```

### Decision: Concrete marker catalog 靠近消费方

共享 `GameplayTagId` 只表达 id 类型，不表达业务含义。

```text
Relation marker -> Service/Gameplay/Relation/<Scope>/Tags
Movement marker -> Service/Behavior/Modules/Movement/Semantics/Tags
Rope marker -> RopeConstraint semantic boundary 或统一 Movement semantic catalog
GE core -> 不定义 concrete marker
```

如果一个 marker 被多个玩法模块消费，应先定义明确 owner，而不是放入 GE core。

### Decision: 后续玩法读取 contract query，不直接读 GE internals

新玩法模块不应该直接扫描：

```text
ActiveGameplayEffect
ActiveGameplayEffectGrantedTag
OwnedGameplayTag buffer
GameplayModifierAggregate buffer
PushableTag
RopeableTag
GameplayEffectStaticSpecRegistry
```

它应依赖 approved query / command / adapter。例外只能是该 query / adapter 的内部实现，且必须有测试证明没有写权威事实。

### Decision: 兼容入口必须有迁移标签

`PushableTag`、`RopeableTag`、`GameplayPortTagIds`、`PortEffectSpecRegistration` 可以短期保留，但需要文档和测试标注为 compatibility only。

长期玩法数据来源应是：

```text
GE generated spec provider
-> ActiveGameplayEffect
-> OwnedGameplayTag / GameplayModifierAggregate
-> approved contract query / adapter
```

### Decision: 对外 command helper 只创建 request

GE apply/remove helper 如果实现，只能创建 request：

```text
Apply(target, spec, source, instigator) -> GameplayEffectApplyRequest
Remove(activeEffect) -> GameplayEffectRemoveRequest
```

它不能直接创建 `ActiveGameplayEffect`，不能运行 view rebuild，也不能跳过 TickPipeline。

## Risks / Trade-offs

- 风险：Contract Surface 被做成新的大平台。
  - 缓解：只允许薄 query / command / adapter facade，不新增系统组或 authority state。
- 风险：过早迁移所有 legacy tag 影响玩法推进。
  - 缓解：允许 compatibility query 暂时读取 legacy facts，但禁止新玩法直接依赖。
- 风险：marker catalog owner 争议。
  - 缓解：按消费方归属；跨模块 marker 需要单独 owner 文档。
- 风险：已有 active changes 较多，直接改现有 specs 容易冲突。
  - 缓解：本 change 新增独立 capability，并在实现时只做小步迁移。

## Migration Plan

1. 新增 Contract Surface 代码目录和 Path 文档。
2. 把 GE apply/remove request 创建收口到可选 helper。
3. 把 semantic tag / modifier 读取收口到 query。
4. 调整 Movement / Rope query，确保 legacy ECS tag 读取只在 query 内部。
5. 把 Ropeable marker 从 `GameplayEffectStaticIds` 直接引用中解耦到明确的 Movement/Rope marker catalog。
6. 标注旧 Port alias 和 static registry 为测试 / 迁移入口。
7. 增加 EditMode contract tests 验证公开入口只创建 request / 只读 view / 不写权威事实。

## Open Questions

- `Ropeable` 长期应该归入通用 Movement marker catalog，还是 RopeConstraint 自己的 marker catalog？推荐先归入 RopeConstraint semantic boundary，等多个模块都消费时再提升到 Movement shared marker。
- 是否第一版就新增 `GameplayEffectCommands` helper？推荐做，因为它能快速降低直接创建 request 的散落度。
- 是否第一版就移除 `PushableTag` / `RopeableTag`？推荐不移除，只标注 compatibility only，并通过 query 隔离。
