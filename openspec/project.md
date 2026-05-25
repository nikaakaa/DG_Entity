# Project Context

## Purpose

DG_Entity 是一个 Unity ECS 玩法架构项目，目标是建立可测试、可分层、可逐步扩展的实体行为系统。

当前核心方向：

```text
先做权威事实
再做结构关系
再做请求和仲裁
再做行为后果求解与提交计划
再做 VM
再做网络预留
```

OpenSpec 只描述一次从当前状态到目标状态的变更。当前已经实现的长期事实在 `openspec/specs`，目标语义在 `docs/Goal`，当前实现路径在 `docs/Path`。

## Tech Stack

- Unity
- Unity Entities / ECS
- Unity Collections
- Unity Mathematics
- Unity TestFramework EditMode tests
- OpenSpec

项目主路径：

```text
Client/DG_ECS_Client
```

ECS 运行时代码主要位于：

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation
```

测试主要位于：

```text
Client/DG_ECS_Client/Assets/Tests/EditMode
```

## Project Conventions

### Language

用户沟通、OpenSpec proposal / tasks / design、Goal / Path 文档默认使用中文。OpenSpec 标准标题、requirement/scenario 格式、change id、capability id、C# 类型名保持英文。

### Code Style

- 生成代码尽量不写注释。
- 关键复杂处只写少量解释性注释。
- 保持 Unity ECS unmanaged component 约束。
- 优先沿用现有组件、系统组、测试工具和命名方式。
- 不为了单个需求引入未批准的新抽象或并行管线。

### Architecture Patterns

ECS 代码和文档按四层组织：

```text
Infrastructure
Domain
Service
Presentation
```

文档含义：

```text
Goal = 目标语义、边界、验收方向
Path = 当前实现路径、依赖链、实际流程、测试清单
OpenSpec = 从当前状态到目标状态的一次变更
```

关键边界：

```text
Infrastructure 提供 Tick、EntityLifecycle、TransientEvent 等基础设施。
Domain 持有和更新领域事实。
Service 负责行为请求、解析、仲裁、计划。
Presentation 只读事实和事件 cue，不写 Domain 权威事实。
Commit 或具体规则系统才写权威事实。
```

不要绕过现有系统额外做分裂路径。以下行为需要先通过 OpenSpec 批准：

```text
新增事件分发路径
绕过 TickPipeline 消费玩法请求
绕过 EntityLifecycle / DeferredDestroy 销毁实体
新增长期缓存或权威事实来源
新增行为入口、Scope 模型、Resolver 或仲裁层
新增 Presentation 渲染路径或 GameObject proxy
```

## Domain Context

当前核心关系模型：

```text
Tree = Boundary
Graph = Propagation
Body = Action Unit
```

当前行为作用域决策：

```text
行为侧声明 Scope / 传播视图 / 边过滤规则
Resolver 按 Scope 读取 Tree / Relation Graph / Body / Contact 等视图
Body 是行为、传力、push、位移面对的作用单位
Subject / Target 是请求入口字段，不是独立领域层
Commit 或具体规则系统才写权威事实
```

当前重要 Path：

```text
docs/Path/Build/ecs-assembly-reference-path.md
docs/Path/Infrastructure/Tick/simulation-tick-path.md
docs/Path/Infrastructure/Event/transient-event-path.md
docs/Path/Infrastructure/Destroy/deferred-destroy-path.md
docs/Path/Domain/Relation/tree-path.md
docs/Path/Domain/Relation/relation-graph-path.md
docs/Path/Domain/Relation/body-path.md
docs/Path/Service/Behavior/behavior-vm-runtime-path.md
```

长期路线参考：

```text
docs/Goal/layered-implementation-roadmap.md
```

## OpenSpec Workflow Rules

- 新能力、架构变化、行为变化、性能 / 安全策略变化必须先建 OpenSpec change。
- Bug fix、错字、格式、注释、非破坏配置可以直接修。
- 实现前必须确认 proposal 已被用户批准。
- `tasks.md` 要拆得很细，代码、测试、文档、验证分开列。
- 每个实现 change 必须包含 Unity TestFramework EditMode 测试任务。
- 每个实现 change 必须包含手动端到端验证步骤，让用户明确怎么验证。
- 所有 delta requirement 必须至少有一个 `#### Scenario:`。
- 完成实现后，确认每个任务真实完成，再把 checklist 改成 `- [x]`。
- 用户明确说已经测试并 archive 时，按已验证处理，直接归档对应 change。

常用命令：

```text
openspec list
openspec list --specs
openspec validate <change-id> --strict --no-interactive
openspec validate --all --strict --no-interactive
openspec archive <change-id> --yes
```

## Testing Strategy

- 实现代码必须配套 Unity 自带 TestFramework 的 EditMode 测试。
- 自动测试优先覆盖接口语义、失败路径、边界条件、系统组 / Tick flag 行为。
- 手动端到端验证必须写入 `tasks.md` 或相关 `design.md` / Path 文档。
- 如果无法运行 Unity 测试，必须在回复中说明原因，并给出用户可执行的验证步骤。

## Documentation Rules

实现或架构变更完成后必须更新相关 Path 文档。

Path 文档必须维护双向依赖：

```text
依赖了谁 = 当前文档直接读取、调用、复用或受约束的 Path
被谁依赖 = 直接依赖当前文档的 Path
```

修改 Path 时要递归检查上下游，保证双方同时更新。新增模块原则上同时补 Goal 和 Path；如果只是临时测试切片，必须在 Path 中明确它不是长期领域层。

OpenSpec change 归档后，如果 capability 已成为当前事实，必须保证：

```text
openspec/specs 中有当前 requirement
docs/Path 中有当前实现路径
相关 Goal / Path 依赖链没有断裂
```

## Important Constraints

- 不要新增未批准的分裂路径。
- 不要把派生 cache 当权威事实。
- 不要让 Presentation 写 Domain 事实。
- 不要让请求、Resolver 或 VM 直接写权威事实。
- 不要跳过 TickPipeline 偷偷消费玩法请求。
- 不要跳过 DeferredDestroy / EntityLifecycle 直接销毁领域实体。
- 不要把 `Subject` 固化成独立领域层；它当前只是请求入口字段 / 窄测试切片命名。

## Git Workflow

当前没有强制分支策略。修改前注意工作区可能已有用户改动，不要回滚未由自己创建的变更。

## External Dependencies

当前主要依赖 Unity 包和 OpenSpec CLI。第三方依赖、新 Unity package 或渲染方案变更必须通过 OpenSpec proposal 明确影响、测试和手动验证方式。
