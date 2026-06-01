# Gameplay HealthBody Relation Adapter 路径

## 目的

Gameplay HealthBody Relation Adapter 是 Service/Gameplay 下的 approved adapter，用于把 GE 派生的 `BodySource.Health` tag 翻译为 `HealthBodyScopeTag` 的 BodySource grant 输入。它只处理 health body source 资格，不消费 rigid port marker，也不创建 graph edge。

当前 Health Body 仍只是 Relation Body 并行 scope 验证路径，不实现 Health commit、伤害结算或生命值权威事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/HealthBody/Tags/HealthBodyRelationTags.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/HealthBody/Systems/GameplayHealthBodyRelationAdapterSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：HealthBody relation adapter 代码和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：adapter 位于 `Service/Gameplay/Relation/HealthBody`，concrete marker catalog 靠近消费方。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：adapter 只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay` 时读取 GE tag view 并提交 grant / release 输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：adapter 只把 Gameplay State View 翻译为 approved Relation Protocol input，不拥有权威事实。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：adapter 只读 GE rebuild 后的 `OwnedGameplayTag` 派生视图。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：adapter 通过 `GameplayTagViewQuery` 做精确 tag 查询。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：adapter 通过 `GameplaySemanticQuery` 读取 `BodySource.Health`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：adapter 通过 `RelationCrud.GrantBodySource<HealthBodyScopeTag>` / `ReleaseBodySource<HealthBodyScopeTag>` 提交输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Health Body lifecycle 仍是最终 `Body<HealthBodyScopeTag>` 的 materialize 路径。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖本路径作为 GE health body intent 到 Relation Protocol input 的落地 adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 依赖本 adapter 作为 scoped BodySource grant 的 Service/Gameplay 调用方之一。

## 当前 marker

```text
HealthBodyRelationTagIds.BodySourceHealth
HealthBodyRelationEffectSpecIds.BodySourceHealth
```

`BodySource.Health` 生产 GE spec 已进入 generated catalog。`HealthBodyRelationEffectSpecRegistration.Register()` 仅保留在 `Relation/HealthBody/Migration` 作为旧测试 / 迁移兼容入口，注册无限 duration 的普通 GE spec，只授予 `BodySource.Health` tag，不写 Relation / Body / Grid / Behavior 事实。

## 当前流程

```text
OwnedGameplayTag(BodySource.Health)
-> GameplayHealthBodyRelationAdapterSystem
-> RelationCrud.GrantBodySource<HealthBodyScopeTag>(source, adapterGrantKey)
-> HealthBodySourceGrantRequestSystem
-> BodySourceGrant<HealthBodyScopeTag>
-> HealthBodySourceGrantResolutionSystem
-> BodySourceDeclareRequest<HealthBodyScopeTag>
-> HealthBodySourceCommandSystem
-> BodySourceTag<HealthBodyScopeTag>
-> HealthBodySourceDirtySystem / HealthBodyLifecycleSystem
-> Body<HealthBodyScopeTag>
```

tag 消失时，adapter 只释放自己 grant key；其他 grant key 不受影响。最后一个 grant 消失后，resolution 才通过 Relation Protocol 底层 revoke request 移除最终 source。

adapter grant key 固定为 `412001`，只代表 `GameplayHealthBodyRelationAdapterSystem` 这一个来源。它不能释放 Runtime World Editor、RigidBody adapter、authoring 或其他未来来源的 grant。`BodySource.Health` 只影响 `HealthBodyScopeTag` source 资格，不会推导 rigid source、rigid port 或 movement 语义。

adapter 执行细节：

```text
1. 扫描带 OwnedGameplayTag 的 entity。
2. 跳过 EntityLifecycle.CanUse 为 false 的 target。
3. target 拥有 BodySource.Health 时，如果没有 adapter-owned grant / pending grant request，则提交 HealthBody grant request。
4. 扫描 adapter-owned BodySourceGrant<HealthBodyScopeTag>。
5. source 不再拥有 BodySource.Health 且没有 pending release request 时，只提交 adapter key 的 release。
```

HealthBody adapter 不读取 `Port.*`，不根据 `HardEdgeTag` 推断 health body source，也不创建 `HealthEdgeTag`。如果未来需要 GE health link，需要新增 health relation tag catalog 和 adapter 逻辑，不能把 rigid port 规则复用到 health scope。

当前 HealthBody adapter 是 source-only adapter。Health body 的连通仍只来自 `HealthEdgeTag` 这类 Relation Graph 权威 edge fact；本 adapter 不创建 edge，也不把多个拥有 `BodySource.Health` 的 entity 自动合成一个 Health Body。

## 设计边界

adapter 可以读：

```text
TickPipelineEvent
OwnedGameplayTag
BodySourceGrant<HealthBodyScopeTag>
BodySourceGrantRequest<HealthBodyScopeTag>
BodySourceReleaseRequest<HealthBodyScopeTag>
EntityLifecycle.CanUse
```

adapter 可以写：

```text
BodySourceGrantRequest<HealthBodyScopeTag>
BodySourceReleaseRequest<HealthBodyScopeTag>
```

adapter 不能写：

```text
BodySourceTag<HealthBodyScopeTag>
BodyDirtyTag<HealthBodyScopeTag>
BodyMember
BodyMemberOwner<HealthBodyScopeTag>
GraphEdge
GridPosition
BehaviorRequest
Presentation state
```

## 测试清单

```text
HealthBodySourceGameplayTagMaterializesHealthBodyOnly
HardEdgeMergesOnlyRigidBodyAndHealthEdgeMergesOnlyHealthBody
AdapterDoesNotDirectlyWriteAuthorityFacts
```

## 手动端到端验证

```text
1. 在测试 world 中创建一个可用 entity。
2. 注册并施加 `HealthBodyRelationEffectSpecIds.BodySourceHealth`。
3. 推进 ActiveGameplay tick。
4. 确认 entity 获得 `BodySourceTag<HealthBodyScopeTag>` 并进入一个 `Body<HealthBodyScopeTag>`。
5. 确认 entity 没有获得 `BodySourceTag<RigidBodyScopeTag>`。
6. 移除该 GE 或清空 tag view 后推进 ActiveGameplay，确认只释放 HealthBody adapter grant，不影响其他 scope。
7. 给同一 entity 同时保留另一个 HealthBody grant key，移除 `BodySource.Health` 后确认最终 `BodySourceTag<HealthBodyScopeTag>` 仍存在。
8. 释放最后一个 HealthBody grant 后再推进 ActiveGameplay，确认最终 source 才被 revoke。
```
