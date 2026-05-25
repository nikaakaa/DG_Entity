# DG_Entity Agent Instructions

## 工作语言

面向用户的说明、OpenSpec proposal / tasks / design、Goal / Path 文档默认使用中文。代码命名、OpenSpec capability id、change id、Unity 类型名保持英文。

## 项目入口

开始任何任务前先判断任务类型：

- 新能力、架构变化、行为变化、性能 / 安全策略变化：先读 `openspec/AGENTS.md`、`openspec/project.md`、相关 `openspec/specs/*/spec.md` 和活跃 `openspec/changes/*`。
- 实现现有 OpenSpec change：先读该 change 的 `proposal.md`、`design.md`、`tasks.md`，按任务顺序逐项完成。
- 文档或架构检查：先读 `docs/Goal/README.md`，再读相关 Goal / Path 文档。

不要绕开当前体系额外开一条实现路径；如果实现需要新增系统边界、事件分发、缓存、请求入口或渲染路径，而 OpenSpec / Goal / Path 没有批准，先停下来补提案或向用户确认。

## OpenSpec 工作流

- OpenSpec 文件内容除格式关键字外用中文写。
- change id 使用英文 kebab-case，优先 `add-`、`update-`、`remove-`、`refactor-` 开头。
- `tasks.md` 要拆到很细的任务粒度，代码、测试、文档、验证分别列出。
- 每个 capability delta 必须有 `#### Scenario:`。
- 实现前必须确认 proposal 已被用户批准。
- 完成实现后，只有在真实完成所有任务后才能把 checklist 改成 `- [x]`。
- 用户说已经 archive / 已测试时，按已验证处理，直接归档对应 change；归档后运行 OpenSpec 校验。

## 实现规则

- 这是 Unity ECS 项目，主项目在 `Client/DG_ECS_Client`。
- 生成代码尽量不要写注释；关键复杂处只写少量解释性注释。
- 不要为了临时需求新增未批准的分裂路径，例如新的 EventBus、独立渲染 proxy、绕过 TickPipeline 的事实写入、绕过 EntityLifecycle 的销毁。
- 权威事实写入必须尊重当前分层：基础设施提供 tick / lifecycle / transient event，Domain 写领域事实，Service 产生行为请求 / 解析 / 仲裁，Presentation 只读事实和事件 cue。
- Commit 或具体规则系统才写权威事实；请求、Resolver、缓存和表现层不能偷偷成为权威来源。
- 保持模块化编程然后对模块外明确接口

## 测试与验证

- 实现代码必须配套 Unity 自带 TestFramework 的 EditMode 测试。
- OpenSpec change 的 `tasks.md` 必须包含自动测试和手动端到端验证步骤。
- 完成实现后至少运行相关 EditMode 测试；如果无法运行，要明确告诉用户原因和需要用户怎么验证。
- 手动端到端验证不替代自动测试，但必须写清楚让用户怎么验。

## 文档体系

文档分三层：

```text
Goal = 目标语义、边界、验收方向
Path = 当前实现路径、依赖链、实际流程、测试清单
OpenSpec = 从当前状态到目标状态的一次变更
```

`docs/Goal` 和 `docs/Path` 按 ECS 四层组织：

```text
Infrastructure
Domain
Service
Presentation
```

实现或修改架构后必须更新相关 Path 文档。所有 Path 文档要维护双向依赖：

- `依赖了谁`：当前文档直接读取、调用、复用或受约束的 Path。
- `被谁依赖`：直接依赖当前文档的 Path。

修改一个 Path 后，要递归检查上下游文档，保证引用双方同时更新。新增模块原则上同时补 Goal 和 Path；如果只是临时测试切片，要在 Path 中明确它不是长期领域层。

## 当前关键架构决策

```text
行为侧声明 Scope / 传播视图 / 边过滤规则
Resolver 按 Scope 读取 Tree / Relation Graph / RelationGroup / Contact 等视图
Group 是派生执行集合，不是默认行为入口
Subject / Target 是请求入口字段，不是独立领域层
Commit 或具体规则系统才写权威事实
```

Layer 顺序以 `docs/Goal/layered-implementation-roadmap.md` 为准：先权威事实，再结构关系，再请求和仲裁，再运动求解，再 VM 和网络预留。

<!-- OPENSPEC:START -->
# OpenSpec Instructions

These instructions are for AI assistants working in this project.

Always open `@/openspec/AGENTS.md` when the request:
- Mentions planning or proposals (words like proposal, spec, change, plan)
- Introduces new capabilities, breaking changes, architecture shifts, or big performance/security work
- Sounds ambiguous and you need the authoritative spec before coding

Use `@/openspec/AGENTS.md` to learn:
- How to create and apply change proposals
- Spec format and conventions
- Project structure and guidelines

Keep this managed block so 'openspec update' can refresh the instructions.

<!-- OPENSPEC:END -->
