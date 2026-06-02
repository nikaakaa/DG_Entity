# Goal 文档结构

Goal 文档按 ECS 代码的四个层级归档：

```text
Infrastructure -> Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure
Domain         -> Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain
Service        -> Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service
Presentation   -> Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation
```

`docs/Path` 使用同一套层级。一个模块原则上对应一个 Goal 文档和一个 Path 文档：

```text
Goal = 目标语义、边界、验收方向
Path = 当前实现路径、依赖链、实际流程、测试清单
OpenSpec = 从当前状态到目标状态的一次变更
```

跨层 roadmap 保留在 `docs/Goal/layered-implementation-roadmap.md`，但它不能替代模块文档。模块边界以四层目录中的模块文档为准。

当前行为作用域决策：

```text
Body 是行为、传力、push、位移面对的作用单位
单个可作用实体和组合刚体都应解析为 Body
Tree 管 ownership / 保存边界 / 删除边界
Graph 管 relation edge / 传播路径 / 连接事实
Subject 不作为独立领域层存在
行为侧产生 request / intent，resolver 把目标解析到 Body / Tree / Graph 需要的视图
Commit 或具体规则系统才写权威事实
```

当前 Presentation 目标：

```text
docs/Goal/Presentation/runtime-world-editor-goal.md
```

当前 Domain 目标：

```text
docs/Goal/Domain/Grid/grid-spatial-index-goal.md
docs/Goal/Domain/Relation/tree-entity-goal.md
docs/Goal/Domain/Relation/relation-graph-goal.md
docs/Goal/Domain/Relation/body-goal.md
```

当前 Infrastructure 目标：

```text
docs/Goal/Infrastructure/math-utility-goal.md
```

当前 Gameplay Service 目标：

```text
docs/Goal/Service/Gameplay/gameplay-pipeline-contract-goal.md
docs/Goal/Service/Gameplay/Effect/gameplay-effect-goal.md
```

当前 Behavior Service 目标：

```text
docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md
docs/Goal/Service/Behavior/behavior-vm-arbitration-goal.md
docs/Goal/Service/Behavior/behavior-pipeline-static-config-goal.md
docs/Goal/Service/Behavior/move-push-business-goal.md
docs/Goal/Service/Behavior/behavior-forced-adjacency-constraint-goal.md
```
