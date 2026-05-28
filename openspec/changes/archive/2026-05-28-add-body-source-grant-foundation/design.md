## Context

当前 Relation Body 已经是泛型 scope 视图：

```text
Body<RigidBodyScopeTag>
Body<HealthBodyScopeTag>
```

`RigidBodyScopeTag` 通过 `HardEdgeTag` 合并，用于移动、旋转、推动、传力等行为作用单位；`HealthBodyScopeTag` 通过 `HealthEdgeTag` 合并，用于后续生命值 / 伤害归属等作用单位。同一个 entity 可以同时进入多个 scope。

现在的问题不在 Body lifecycle，而在 BodySource 输入：外部只有 `DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 最终命令。GE tag、debug fixture、authoring、未来数据配置都可能同时声明同一个 entity 是某 scope 的 source。如果任意来源在消失时直接 `RevokeBodySource<TScope>`，就会误删其它仍然有效的来源。

## Goals / Non-Goals

Goals:

- 把 BodySource 输入拆成多来源 grant，再统一 resolution 到 Relation Protocol declare / revoke。
- 保持 `BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`、`BodyMember`、`BodyMemberOwner<TScope>` 的权威写入仍归 Relation Protocol / Relation Body。
- 让 GE gameplay tag 可以精确控制 BodySource，例如 `BodySource.Rigid` / `BodySource.Health`，但只能通过 adapter 生成 grant 输入。
- 明确 edge 仍由 Relation Graph 语义表达，不把 source grant 和 edge 创建混成同一个系统。
- 支持同 tick 编排：GE view 更新后，RigidBody / HealthBody relation adapter 与 Relation lifecycle 在 Behavior resolver 前完成。
- 为 Movement 语义查询预留正式入口，使 `Movement.TranslationLocked`、`Movement.Pushable` 等不再混在 DOTS `*Tag` 命名里。

Non-Goals:

- 不实现完整可配置 tag 层级、模糊匹配、父级匹配或 tag query expression。
- 不实现 Attribute / Damage / Health commit。
- 不让 GE core 生命周期系统直接写 Relation 或 Body 事实。
- 不在本 change 清理所有旧 `PushableTag` 使用；只建立兼容迁移边界。
- 不合并当前 `refactor-runtime-world-editor-layout-ge-generic` change。

## Decisions

### Decision: BodySource grant 是中间贡献，不是最终 Body 事实

新增 scoped grant 语义：

```text
BodySourceGrant<TScope>(Source, GrantKey)
BodySourceGrantRequest<TScope>(Source, GrantKey)
BodySourceReleaseRequest<TScope>(Source, GrantKey)
```

`GrantKey` 表示来源身份，例如 static fixture、debug fixture、GE BodySource.Rigid、authoring。resolution 只根据同一 `Source + TScope` 是否还存在任意 grant 来提交最终 declare / revoke。

Grant entity 可以是持久贡献状态，但它不等于 `BodySourceTag<TScope>`，也不让 Body lifecycle 直接读取。

### Decision: Relation Protocol 底层命令保留

`RelationCrud.DeclareBodySource<TScope>` / `RevokeBodySource<TScope>` 继续存在，仍只创建 request，不直接写 `BodySourceTag<TScope>`。

高层来源默认走 grant：

```text
Gameplay / Debug / Authoring
-> BodySourceGrantRequest<TScope> 或 BodySourceReleaseRequest<TScope>
-> Grant 状态
-> Resolution
-> DeclareBodySource<TScope> / RevokeBodySource<TScope>
-> BodySourceTag<TScope>
```

内部底层测试仍可覆盖 command 和 lifecycle；长期 gameplay 入口不应绕过 grant 直接抢最终 source。

### Decision: GameplayTag 到 Relation 的映射按 Body scope 放在 Service/Gameplay/Relation

GameplayTag 抽象和具体 marker 分开：

```text
Service/Gameplay/Tag
-> GameplayTagId
-> OwnedGameplayTag
-> GameplayTagViewQuery
```

这一层只表达“tag id / owned tag view / 精确查询”这些通用 interface，不放 `BodySource.Rigid`、`Port.Right`、`Movement.Pushable` 这类具体 marker。

GE core 只负责 active effect 生命周期和 view rebuild；它可以写共享 tag view，但不拥有具体 marker catalog：

```text
ActiveGameplayEffect
OwnedGameplayTag
GameplayModifierAggregate
```

具体 tag catalog 放在对应 Body scope 的 adapter 模块：

```text
Service/Gameplay/Relation/RigidBody/Tags/RigidBodyRelationTags.cs
Service/Gameplay/Relation/HealthBody/Tags/HealthBodyRelationTags.cs
Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs
```

第一版只需要精确 tag。Source tag 表达 BodySource 意图；port tag 仍是上层应用 marker，只是当前由 RigidBody relation adapter 消费为 `HardEdgeTag` graph request：

```text
BodySource.Rigid
BodySource.Health
Port.Right
Port.Left
Port.Up
Port.Down
```

Adapter 读取 `OwnedGameplayTag`：

```text
BodySource.Rigid -> BodySourceGrantRequest<RigidBodyScopeTag>
Port.* -> RelationCrud.CreateEdge(...).WithEdgeTag<HardEdgeTag>()
BodySource.Health -> BodySourceGrantRequest<HealthBodyScopeTag>
```

这些 concrete tag catalog 是实现层，只给对应 adapter / query 消费。RigidBody adapter 不写 `BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`、`BodyMember` 或 `GraphEdge`。

### Decision: edge 仍是独立 Relation 语义

BodySource 决定 entity 是否有资格进入某个 scope；edge 决定符合 source 资格的 entity 如何连通成 Body。

```text
HardEdgeTag -> RigidBodyScopeTag 读取
HealthEdgeTag -> HealthBodyScopeTag 读取
```

Port 是上层应用 marker，当前由 rigid body relation adapter 当作 edge marker 消费，不是并列玩法层，也不是底层 Relation 概念：

```text
OwnedGameplayTag(Port.Right / Port.Left)
-> RelationCrud.CreateEdge(A, B).WithEdgeTag<HardEdgeTag>()
-> GraphLifecycleSystem
-> RigidBodyLifecycleSystem
```

如果未来需要 Health link，则新增对应 tag catalog / bridge，创建 `HealthEdgeTag` graph request。

### Decision: 同 tick 编排需要显式系统顺序

目标顺序：

```text
GameplayEffectApply / Lifecycle / ViewRebuild
   -> GameplayRelationAdapterSystemGroup
   -> GameplayRigidBodyRelationAdapterSystem
   -> GameplayHealthBodyRelationAdapterSystem
   -> GameplayBodySourceResolutionSystem
-> Relation Protocol command systems
-> Graph lifecycle
-> Body dirty / lifecycle / member owner index
-> Behavior resolver / movement
```

如果现有系统组无法保证该顺序，实现时必须通过已批准 system group / update attribute 调整，不能靠调用顺序或手动 Full Tick 作为长期语义。

### Decision: Movement tag 使用精确语义词

不用“免疫”。第一版命名：

```text
Movement.TranslationLocked
Movement.Pushable
```

`Movement.TranslationLocked` 表示不能平移；如果 Body 内任意 member 拥有该 tag，第一版 `CanTranslate(body)` 返回 false。后续可独立扩展为 anchor-only、权重阈值、可断裂 edge 等规则。

`PushableTag` 作为旧输入只在兼容期被 Movement 语义查询读取：

```text
CanBePushed = HasOldPushableTag || HasOwnedGameplayTag(Movement.Pushable)
```

长期不再新增新的 C# `*Tag` 表达玩法能力。

### Decision: RuntimeWorldEditor 的静态 fixture 和 GE 状态分开

RuntimeWorldEditor 的 layout 真相仍应是：

```text
Kind
Direction
ActiveSpecIds
```

`Kind` 负责静态 fixture 输入，`ActiveSpecIds` 负责 GE 状态输入。加载时通过 grant / GE apply / Relation Protocol 重新落地 BodySource、GE view、edge 和 Body，不保存 `OwnedGameplayTag`、`BodyMember`、`GraphEdge`、`BodyMemberOwner` 这种派生或权威运行时结果。

## Risks / Trade-offs

- 风险：grant/resolution 引入一个新中间层，可能看起来比直接 declare/revoke 复杂。
  Mitigation：仅在多来源 BodySource 上使用；底层 command 保留，测试覆盖多来源 release 不误删。
- 风险：同 tick 编排可能碰到现有 TickPipeline / system group 顺序限制。
  Mitigation：spec 明确顺序和测试；无法同 tick 时必须停下补充设计，不用临时二次 Full Tick 作为语义。
- 风险：`PushableTag` 迁移期间存在双读。
  Mitigation：双读集中到 Movement 语义查询，不让 solve 系统到处判断旧组件和 GE tag。

## Migration Plan

1. 新增 BodySource grant / release / resolution 数据和系统。
2. 让 static/debug fixture 通过 grant 表达 source，而不是长期直接 declare/revoke。
3. 新增或迁移共享 `Service/Gameplay/Tag` 抽象目录。
4. 新增 GE RigidBody / HealthBody relation adapter，读取 `BodySource.Rigid` / `Port.*` / `BodySource.Health`。
5. 调整 system order，验证 GE apply 后同 tick 可形成 source、edge 和 Body。
6. 新增 Movement 语义查询，兼容 `PushableTag` 和 `Movement.Pushable`。
7. 更新 RuntimeWorldEditor 创建 fixture、Path 文档和测试。

## Open Questions

- 第一版 static/debug fixture 的 `GrantKey` 是否固定为代码常量，还是先用 enum-like 数值常量？
- `Movement.Pushable` 的 spec 注册是否放在本 change，还是只建立 query 和 catalog，具体 GE spec 留给后续 gameplay config change？
