# Gameplay Tag 路径

## 目的

Gameplay Tag 路径保存 Service/Gameplay 下的共享 tag 抽象：tag id、owned tag 派生视图和精确 tag 查询。它只表达通用读取契约，不定义 `BodySource.Rigid`、`Port.Right`、`Movement.Pushable` 这类具体玩法 marker。

具体 marker catalog 必须靠近消费方：

```text
Service/Gameplay/Relation/RigidBody/Tags/RigidBodyRelationTags.cs
Service/Gameplay/Relation/HealthBody/Tags/HealthBodyRelationTags.cs
Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/GameplayTagComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag/GameplayTagViewQuery.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayEffectTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Gameplay Tag 组件和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：共享 tag 抽象位于 `Service/Gameplay/Tag`，不放入 GE core lifecycle 或具体 Relation adapter。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Owned tag 是 Gameplay State View，只能被 approved adapter / query 读取后翻译成已批准输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：GameplaySemanticQuery 复用精确 `OwnedGameplayTag` 查询规则作为公开语义读取入口。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：GE view rebuild 写入 `OwnedGameplayTag` 派生视图，并由 `GameplayTagViewQuery` 提供精确只读查询。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：RigidBody adapter 读取 `OwnedGameplayTag` 中的 `BodySource.Rigid` 与 `Port.*` marker。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：HealthBody adapter 读取 `OwnedGameplayTag` 中的 `BodySource.Health` marker。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖本路径确认 Owned tag 是只读派生视图，不是 authority source。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 依赖本路径说明共享 tag abstraction 与公开语义 query 的区别。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement semantic query 通过 `GameplayTagViewQuery` 读取 `Movement.TranslationLocked` 与 `Movement.Pushable`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 通过 Movement semantic query 间接读取 `Movement.Pushable`，不在业务系统里直接比较 GE spec id。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor inspection 只读 `OwnedGameplayTag` 展示 port 状态。

## 当前组件

```text
GameplayTagId
OwnedGameplayTag
```

`GameplayTagId` 当前是精确数值 id。`OwnedGameplayTag` 是 target 上的派生 view buffer，`Count > 0` 表示当前 target 拥有该精确 tag。它不是源事实；源事实仍是 `ActiveGameplayEffect` 加 spec provider 中的 granted tag 数据。

## 当前查询

```text
GameplayTagViewQuery.HasTag(Entity target, GameplayTagId tag)
```

查询规则：

```text
target 不存在或没有 OwnedGameplayTag -> false
存在 exact tag 且 Count > 0 -> true
不做父级 / 前缀 / 层级匹配
不修改 OwnedGameplayTag / ActiveGameplayEffect
```

## 设计边界

```text
Service/Gameplay/Tag 不定义 concrete marker catalog
Service/Gameplay/Tag 不知道 Relation Body scope 类型
Service/Gameplay/Tag 不写 Relation Protocol request
Service/Gameplay/Tag 不写 Behavior request / plan / commit
Service/Gameplay/Tag 不作为 GE lifecycle source authority
```

## 测试清单

```text
GameplayTagViewQuery_ExactTagDoesNotMatchParentLikeTag
GameplayEffectTagView_CountsSharedGrantedTags
GameplayEffectTagView_RemovingOneEffectKeepsRemainingContribution
```

## 手动端到端验证

```text
1. 在测试 world 或 Runtime World Editor 中给 target 施加一个授予 tag 的 GE。
2. 推进 ActiveGameplay tick。
3. 确认 target 上生成 `OwnedGameplayTag(Tag, Count)`。
4. 用 `GameplayTagViewQuery.HasTag(target, exactTag)` 返回 true。
5. 用相同前缀但不同 id 的 tag 查询返回 false。
6. 确认查询过程没有创建 Relation / Behavior / Grid / Presentation 权威事实。
```
