# Runtime Folder Layout 路径

## 目的

记录 AOT runtime 代码的当前目录布局，让目录优先表达四层架构、模块边界和授权写入路径，而不是按 DOTS 的 Component / System 技术形态分层。

当前顶层结构固定为：

```text
Runtime/AOT
  Infrastructure
  Domain
  Service
  Presentation
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/DG_ECS_Client.ECS.asmdef
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation
```

## 当前结构

```text
Runtime/AOT
  Infrastructure
    Math
    Tick
      Components
      Systems
    Event
      Components
      Systems
    Destroy
      Components
      Systems

  Domain
    Core
      Components
    Grid
      Components
      Systems
    Relation
      Tree
        Components
        Systems
      Graph
        Components
        Systems
      Body
        Components
        Systems
      Protocol
        Components
        Systems

  Service
    Behavior
      Pipeline
        Runtime
        Request
        Policy
        Resolver
        Claim
        Consequence
        Plan
        Commit
        Result
        Presentation
        Systems
      Modules
        Movement
          Core
          Grid
            Components
            Systems
          Semantics
            Components
            Tags
          MovePush
            Request
              Components
              Systems
            Consequence
              Systems
    Gameplay
      Effect
        RuntimeData
        Spec
        Systems
          Core
        StaticConfig
          Generated
        Trigger
          Systems
        Migration
        Debug
      Tag
      Relation
        RigidBody
          Tags
          Migration
          Systems
        HealthBody
          Tags
          Migration
          Systems

  Presentation
    Materialization
      Components
      Systems
    Debug
      Components
      Systems
      Authoring
      MonoBehaviours
    PrefabCatalog
      Authoring
      Bakers
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：目录布局需要保持 `DG_ECS_Client.ECS` 程序集身份和测试程序集引用稳定。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTick 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\math-utility-path.md：Runtime Math Utility 当前代码路径遵守 AOT 四层目录布局，并位于 `Infrastructure/Math`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Transient Event 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Grid Spatial Index 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Relation Tree 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Relation Graph 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Relation Body 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 约束 Service/Gameplay、Service/Behavior、Domain/Relation 和 Presentation 的连接方式，并遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 位于 `Service/Gameplay/Contract`，不放入 GE lifecycle、Domain Relation 或 concrete Movement module。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Effect`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Gameplay Tag 共享抽象当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Tag`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Relation/RigidBody`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Relation/HealthBody`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation Layer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug Utility 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 位于 `Runtime/AOT/Presentation/Debug/MonoBehaviours`，遵守 AOT 四层目录布局。

## 边界规则

```text
Infrastructure 提供 tick / event / lifecycle / destroy 等基础设施。
Domain 写权威领域事实，例如 GridPosition、TreeChild、GraphEdge、BodySourceTag<TScope>、BodyMember。
Service 读取领域事实并产生请求、解析、规则求解、计划、仲裁和提交。
Presentation 只读事实、view 和 cue，维护表现状态。
```

Behavior 当前把稳定主链路放在 `Service/Behavior/Pipeline`，把具体行为族放在 `Service/Behavior/Modules`。`Pipeline` 拥有 Runtime / Request / Policy / Resolver / Claim / Consequence / Plan / Commit / Result / Systems 等统一契约；`Modules` 只能作为具体行为族的 adapter / producer / handler 接入共享 Pipeline，不能新增私有 Commit、私有 ResultLifecycle、Motion queue、EventBus 或独立 TickPipeline 入口。读取 `GridPosition`、`BehaviorGridDisplacementEffect` 等具体事实或 effect 的 presentation adapter 属于 `Modules/Movement/Grid`，不放在 `Pipeline` 下。

`Modules/<Family>/<Stage>` 子目录只表示 concrete adapter 挂入共享 stage 的位置，例如 `Modules/Movement/MovePush/Request` 和 `Modules/Movement/MovePush/Consequence`。这些子目录不是新的 top-level pipeline。共享 helper 只有在业务无关、非权威时才允许放回 `Pipeline`，例如 `Pipeline/Resolver/Systems/Declaration/BehaviorResolverContractWriter.cs` 只写 resolver marker / scope contract，不引用 MovePush、Rotate 或 Rope 的具体 request type。

Movement 当前保留：

```text
Service/Behavior/Modules/Movement/Core
Service/Behavior/Modules/Movement/Grid
Service/Behavior/Modules/Movement/Semantics
Service/Behavior/Modules/Movement/MovePush
```

`Semantics` 放运动语义读取边界，例如 `MovementCapabilityQuery` 与 `MovementGameplayTags`。它可以读取 GE tag view 或旧兼容事实，但不能成为 GE aggregator，也不能写 Grid / Relation / Behavior authority。

旧 `Domain/Ability/Components/AbilityComponents.cs` 已拆除，不再作为移动输入、push 兼容 tag、debug 玩家输入 source、rope / facing / push 参数的混合容器。当前保留类型按消费者归属：

```text
Service/Behavior/Modules/Movement/MovePush/Request/Components/BehaviorMovePushRequestComponents.cs
  GridDirection / MoveDirection

Service/Behavior/Modules/Movement/Semantics/Components/MovementSemanticCompatibilityComponents.cs
  PushableTag

Presentation/Debug/Components/DebugPlayerInputComponents.cs
  PlayerControllerBodySource
```

`PushWeight`、`PushPower`、`RopeableTag`、`Facing` 与 `FacingDirection` 当前没有批准消费者，不保留运行时定义；后续 push 参数、rope relation、rotation / facing authority 需要单独 OpenSpec change。

Gameplay 当前保留：

```text
Service/Gameplay/Effect
Service/Gameplay/Tag
Service/Gameplay/Relation
```

`Effect` 是 GE 生命周期和派生视图路径，按 seam 拆为 `RuntimeData`、`Spec`、`StaticConfig/Generated`、`Systems/Core`、`Trigger`、`Migration` 与 `Debug`。`RuntimeData` 放 GE runtime request / active state / derived view data；`Spec` 与 `StaticConfig/Generated` 表达生产配置 provider / generated catalog；`Systems/Core` 只放 apply / lifecycle / view rebuild；`Trigger` 是 GE-to-Behavior start 的唯一聚合点；`Migration` 只保留旧测试 / 迁移 registry；`Debug` 只放 Runtime World Editor 菜单和诊断 helper。

`Tag` 只放共享 tag 抽象：`GameplayTagId`、`OwnedGameplayTag`、`GameplayTagViewQuery`。它不定义 `BodySource.Rigid`、`Port.Right`、`Movement.Pushable` 这类具体 marker。

具体 marker catalog 必须靠近消费方：

```text
Service/Gameplay/Relation/RigidBody/Tags/RigidBodyRelationTags.cs
Service/Gameplay/Relation/HealthBody/Tags/HealthBodyRelationTags.cs
Service/Behavior/Modules/Movement/Semantics/Tags/MovementGameplayTags.cs
```

`Service/Gameplay/Relation/RigidBody` 负责把 `BodySource.Rigid` 与 `Port.*` GE tag view 翻译为 Relation Protocol source grant / hard edge request。`Service/Gameplay/Relation/HealthBody` 负责把 `BodySource.Health` GE tag view 翻译为 HealthBody source grant。`Tags` 放具体 marker id 和对应 spec id，`Migration` 只保留旧 C# registration helper，`Systems` 放 adapter system。它们不是 Domain/Relation 子模块，不写 `GraphEdge`、`BodyMember` 或 `GridPosition`。

已删除的旧路径：

```text
Service/Gameplay/Port
Service/Gameplay/RelationBridge
docs/Path/Service/Gameplay/relation-port-bridge-path.md
```

port 现在只是 RigidBody relation adapter 消费的上层 marker，不再有并列 Port relation 层。

HotUpdate 当前只作为未来装载边界预留。它可以在未来提供配置、规则表、VM 指令数据和表现配置，但不能绕过 AOT 的 Request / Resolver / Claim / Plan / Commit / Domain Fact 链路直接写权威事实。

## 验证方式

```text
1. Unity Project 窗口中 `Runtime/AOT` 顶层只包含 Infrastructure / Domain / Service / Presentation。
2. `Runtime/AOT` 下不以 ECS/Component、ECS/System、ECS/Authoring、ECS/Baker 作为主要入口。
3. `Service/Behavior` 下保留 `Pipeline` 和 `Modules` 两个运行时代码入口。
4. `Service/Behavior/Modules/Movement` 下包含 Core / Grid / Semantics / MovePush。
5. `Service/Gameplay` 下包含 Effect / Tag / Relation。
6. `Service/Gameplay/Tag` 下只包含共享 tag 抽象，不包含 concrete marker catalog。
7. `Service/Gameplay/Relation/RigidBody` 和 `Service/Gameplay/Relation/HealthBody` 分别包含自己的 Tags / Systems。
8. 不存在 `Service/Gameplay/Port` 或 `Service/Gameplay/RelationBridge` 作为运行时并列路径。
9. `DG_ECS_Client.ECS` 程序集名保持不变，EditMode 测试程序集仍能引用运行时代码。
10. 确认 `Runtime/AOT/Domain/Ability` 不再存在，`MoveDirection` 位于 MovePush request，legacy `PushableTag` 位于 Movement semantics compatibility，`PlayerControllerBodySource` 位于 Presentation debug input。
11. 运行 `RuntimeFolderLayout` 相关 EditMode 断言和 Path link checker。
```
