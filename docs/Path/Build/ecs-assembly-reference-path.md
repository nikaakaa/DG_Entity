# ECS Assembly Reference 路径

## 目的

记录 ECS 运行时程序集和 EditMode 测试程序集的显式包引用，保证 Unity 编译器、Entities SourceGen、Burst 和 Unity TestFramework 能稳定解析依赖。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/DG_ECS_Client.ECS.asmdef
Client/DG_ECS_Client/Assets/Tests/EditMode/DG_ECS_Client.EditMode.Tests.asmdef
```

## 依赖了谁

- 无

## 被谁依赖
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：Runtime Folder Layout 需要保持 `DG_ECS_Client.ECS` 程序集身份和测试程序集引用稳定。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-contract-surface-path.md：Contract Surface 运行时代码和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：TransientEventTag、事件创建入口、事件清理系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Grid 组件、GridSpatialIndex 系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Tree 组件和系统位于 `DG_ECS_Client.ECS` 程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：GraphEdge 组件、图索引系统和 EditMode 测试需要位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 组件和系统位于 `DG_ECS_Client.ECS` 程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTick 组件、推进系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\math-utility-path.md：RuntimeEasing 和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Relation Body 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation 组件、Authoring、Baker、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug 组件、系统、MonoBehaviour 和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl、Runtime debug MonoBehaviour 和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 组件、Service 系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Movement RopeConstraint 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Forced Adjacency Constraint 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 的 EditMode contract tests 位于 ECS 测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 组件、系统和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：GameplayTagId、OwnedGameplayTag 和查询 helper 位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter、tag catalog 和 EditMode 测试位于 ECS 运行时与测试程序集。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\health-body-relation-adapter-path.md：Gameplay HealthBody relation adapter、tag catalog 和 EditMode 测试位于 ECS 运行时与测试程序集。

## 当前约束

```text
DG_ECS_Client.ECS asmdef 显式引用 Unity.Burst。
DG_ECS_Client.ECS asmdef 显式引用 Unity.Collections。
DG_ECS_Client.ECS asmdef 显式引用 Unity.Entities。
DG_ECS_Client.ECS asmdef 显式引用 Unity.Mathematics。
引用 Unity.Entities 的 asmdef 必须显式引用 Unity.Collections。
EditMode 测试 asmdef 跟随运行时程序集声明同一组 ECS 基础包引用。
```

## 验证方式

```text
1. Unity Console 不再出现 DC0061 / CS0012 Unity.Collections 引用错误。
2. 运行 Unity TestFramework 的 EditMode 测试，测试程序集能被发现并执行。
```
