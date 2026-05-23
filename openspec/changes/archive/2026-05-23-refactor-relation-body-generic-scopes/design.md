## Context

当前 Relation Body 第一版实现把所有可作用实体放在一套非泛型 Body 视图中：

```text
BodySourceTag
BodyDirtyTag
BodyTag
SingleEntityBodyTag
HardBodyTag
BodyMember
```

这可以表达单体 Body 和 `GraphEdge + HardEdgeTag` 连通形成的 HardBody，但无法表达同一个 entity 在不同行为语义下同时属于不同 Body。

已确认的新目标：

```text
T = 行为作用最小单元语义
Body<TScope> = 某个 scope 下 materialized 出来的作用单位
同一个 entity 在同一个 TScope 下最多属于一个 Body
同一个 entity 可以同时属于不同 TScope 的 Body
```

第一版需要至少两个 scope 来验证模型：

```text
RigidBodyScopeTag
HealthBodyScopeTag
```

## Goals / Non-Goals

Goals:

- 用编译期泛型组件表达 Body scope。
- 让 Behavior 后续显式消费 `Body<TScope>`，但不让 Body lifecycle 依赖 Service / Behavior 程序集。
- 保留 `BodyMember` 为非泛型 buffer，scope 由 body entity 上的泛型 tag 表达。
- 按 scope 隔离 source、dirty、graph propagation、lifecycle reconcile 和 transient events。
- 第一版实现 `RigidBodyScopeTag` 和 `HealthBodyScopeTag` 两个 concrete scope。
- 通过 Unity TestFramework EditMode 测试覆盖跨 scope 成员重复、同 scope 唯一归属、source 截断、dirty 隔离、事件 scope 识别和旧非泛型路径删除。

Non-Goals:

- 不实现 Behavior VM resolver。
- 不实现 BodyMember displacement request / solver / commit。
- 不实现真实 Health commit、伤害结算、生命值共享或 Health 权威事实写入；`HealthBodyScopeTag` 第一版只用于验证泛型并行 Body 视图和 `HealthEdgeTag` 传播。
- 不迁移 Presentation cue 到 Body result。
- 不新增 runtime scope registry 或 reflection-based scope registration。
- 不把 edge tag 当作 Body scope。
- 不把 Graph lifecycle 改成 Body dirty 的拥有者。
- 不重命名 `HardEdgeTag` 为 `RigidEdgeTag`；如需重命名，另开 OpenSpec。

## Decisions

### Decision: Scope 类型放在 Domain 公共 Body 契约

采用：

```text
RigidBodyScopeTag
HealthBodyScopeTag
```

这些类型由行为需求提出，但定义放在 Domain / Relation / Body 的公共组件契约中。

理由：

- Body lifecycle 属于 Domain，不能反向依赖 Service / Behavior 程序集。
- Behavior 后续可以消费 scope 类型并声明 resolver 目标。
- 避免新增分裂路径或行为层私有 Body 类型。

### Decision: 泛型组件表达并行 Body 视图

目标组件：

```text
BodyTag
BodyTag<TScope>
BodySourceTag<TScope>
BodyDirtyTag<TScope>
BodyMember
```

`BodyTag` 保留为所有 Body entity 的统一查询标记。`BodyTag<TScope>` 表示这个 body entity 属于某个 scope。`BodyMember` 不泛型化，因为它挂在具体 body entity 上，scope 已由 body entity 标识。

Alternatives considered:

- 在 `BodyMember` 中存 scope id：需要 runtime id / registry，不符合当前“不动态注册”的约束。
- 用 enum / bitmask 表达 scope：会把业务语义塞进共享字段，且不能利用 ECS 类型查询。
- 为每个 scope 手写完全独立组件：短期简单，但会复制 lifecycle 规则，后续维护成本高。

### Decision: entity source 与 edge propagation 分责

采用：

```text
BodySourceTag<TScope> = entity 有资格参与 TScope Body
edge tag = Graph 上的传播事实
```

第一版映射：

```text
RigidBodyScopeTag -> HardEdgeTag
HealthBodyScopeTag -> HealthEdgeTag
```

如果 edge 连到缺少 `BodySourceTag<TScope>` 的 endpoint，该 scope 的传播在该 endpoint 截断，不自动拉入无 source 的 entity。

理由：

- 没有 edge 的单体 Body 仍需要 entity 侧 source。
- edge 不应偷偷定义成员资格。
- Graph 仍只提供权威边事实，不决定 Body scope。

### Decision: 核心算法泛型复用，系统入口 concrete 化

采用泛型 helper / policy 复用核心算法，但 Unity ECS 系统入口为 concrete scope 系统。

示例形态：

```text
RigidBodySourceDirtySystem
RigidBodyGraphDirtySystem
RigidBodyDirtyFromDestroySystem
RigidBodyLifecycleSystem

HealthBodySourceDirtySystem
HealthBodyGraphDirtySystem
HealthBodyDirtyFromDestroySystem
HealthBodyLifecycleSystem
```

这些 concrete systems 调用泛型核心算法，例如 `RelationBodyLifecycle<TRigidScope, THardEdge>` 一类 helper。

理由：

- Unity 不会自动发现 open generic system。
- AOT / IL2CPP 下 concrete system 更稳。
- 测试可以直接验证每个 scope 的调度和隔离。

### Decision: dirty 按 scope 隔离

采用：

```text
BodyDirtyTag<RigidBodyScopeTag>
BodyDirtyTag<HealthBodyScopeTag>
```

某个 source 或 edge 变化只标记受影响 scope。一个 scope reconcile 不应改变另一个 scope 的 Body entity、BodyMember 或 lifecycle events。

理由：

- 避免无关 scope 的 identity 抖动。
- 避免无关 scope 产生 changed / destroyed / created event。
- 让测试能证明“跨 body 基本互不影响，除非影响了对应 scope 的输入”。

### Decision: events 使用现有 transient event 系统并携带 scope 类型

不新增事件系统。Body lifecycle events 继续通过 `TransientEventWriter` 创建。

推荐组件形态：

```text
BodyCreatedEvent<TScope>
BodyChangedEvent<TScope>
BodyMergedEvent<TScope>
BodySplitEvent<TScope>
BodyDestroyedEvent<TScope>
```

理由：

- 与现有 event infrastructure 一致。
- 通过组件类型即可区分 scope，不需要 runtime ScopeId。
- Behavior / Presentation 后续可按 scope 精确订阅。

### Decision: Health scope 第一版不实现 Health commit

`HealthBodyScopeTag` 第一版只用于证明泛型 Body scope 可以并行存在，并验证 `HealthEdgeTag` 可以作为 health scope 的传播边。

本 change 不实现：

```text
Health value
Damage request / result
Shared health commit
Health authority fact write
```

理由：

- 当前 change 的目标是 Body 事实模型重构，不是 Health 业务系统。
- Health scope 作为第二个 concrete scope 足够证明同一 entity 可以跨 scope 多归属。
- 避免在 Body lifecycle 重构里混入新的 Commit / Resolver / Health 事实写入路径。

### Decision: `SingleEntityBodyTag` 完全删除

`SingleEntityBodyTag` 不保留为调试标签，也不作为非核心标签继续存在。

单体 Body 由成员数量判断：

```text
BodyMember.Length == 1
```

理由：

- Body 的核心语义由 `BodyTag<TScope>` 表达。
- 单体 / 多成员是当前 membership 结果，不是需要长期维护的独立权威事实。
- 保留调试标签会增加同步负担，并可能重新形成非泛型分类路径。

### Decision: 旧非泛型 Body lifecycle 直接删除重做

本 change 是 breaking refactor。实现时直接移除旧 `BodySourceTag`、`BodyDirtyTag`、`SingleEntityBodyTag`、`HardBodyTag` 语义和旧 `RelationBody*System` 入口，重建为 scoped 系统。

理由：

- 当前旧 Body 尚未被 Behavior VM / Motion Resolve 正式消费。
- 长期保留新旧两套 Body 会形成分裂路径。
- 用户已确认不需要兼容迁移。

## Risks / Trade-offs

- 风险：泛型组件提高理解成本。
  - 缓解：只支持编译期 concrete scope；第一版只实现 Rigid / Health 两个 scope，并用 Path 文档画清 source、edge、dirty、event 分责。
- 风险：event 泛型化会增加事件类型数量。
  - 缓解：scope 数量预计很少，不引入 runtime registry。
- 风险：删除旧非泛型 Body 会破坏现有 Body tests。
  - 缓解：同步重写 EditMode 测试，以 scoped contract 为准。
- 风险：active OpenSpec change 尚未 archive。
  - 缓解：实现前先 archive 或确认 `add-relation-body-lifecycle` 与 `refactor-relation-graph-boundary` 已作为 baseline。

## Migration Plan

1. 先确认 `add-relation-body-lifecycle` 和 `refactor-relation-graph-boundary` 已归档或被明确视为当前 baseline。
2. 添加泛型 scope 组件和第一批 scope 类型。
3. 删除旧非泛型 Body lifecycle 入口，避免并行路径。
4. 抽出泛型核心算法，并实现 Rigid / Health concrete systems。
5. 重写 EditMode 测试覆盖 scoped behavior。
6. 更新 Path 文档和手动验证步骤。

## Resolved Questions

- `HealthBodyScopeTag` 第一版只用于证明泛型并行视图和 `HealthEdgeTag` 传播，不实现真实 health 业务语义、Health commit 或生命值权威事实写入。
- `SingleEntityBodyTag` 完全删除，不以非核心调试标签形式保留；单体 Body 通过 `BodyMember.Length == 1` 判断。
