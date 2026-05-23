# Body 架构目标

## 目标

Body 是世界里的可作用单位。

它解决：

```text
单个可 pushable 实体和组合刚体在行为、传力、push、位移中走同一种语义
行为层不需要区分单体 entity 和组合 group
结构形成后，世界里存在可被作用的 Body entity
Body 有完整生命周期，而不是一次请求里的临时解析结果
Subject 不再作为独立领域概念存在
```

## 核心结论

```text
Entity = 原子事实对象
Tree = ownership / 保存边界 / 删除边界
Graph = 连接事实 / 传播路径
Body = 行为、传力、push、位移看到的作用单位
```

Body 可以代表：

```text
单个 pushable entity
HardEdgeTag 连通形成的组合刚体
未来 Tree subtree 形成的可移动结构
未来 Contact / Circuit / Rope 等业务形成的作用单位
```

## 泛型 Body Scope

目标语义中，Body 不是全局唯一的一套成员视图，而是按行为作用语义分 scope 的作用单位：

```text
Body<TScope>
```

`TScope` 表示行为层会消费的最小作用单位语义，例如：

```text
RigidBodyScopeTag
HealthBodyScopeTag
```

同一个 entity 可以同时属于不同 scope 的 Body：

```text
A 属于 Body<RigidBodyScopeTag>
A 属于 Body<HealthBodyScopeTag>
```

同一个 entity 在同一个 scope 下只能属于一个 Body：

```text
A 不能同时属于两个 Body<RigidBodyScopeTag>
```

`TScope` 类型应落在 Domain 公共 Body scope 契约中。Behavior 可以消费这些 scope 类型并声明请求目标，但 Body lifecycle 不反向依赖 Service / Behavior 程序集。

## 生命周期

Body 是 ECS entity，具有完整生命周期：

```text
创建 Body
写入 BodyMember buffer
更新 Body 成员
合并 Body
拆分 Body
销毁 Body
产生 Body lifecycle result / event
```

Body 不是 Tree ownership，也不是 GraphEdge 权威事实。它可以由 Tree / Graph / Contact 等事实派生和维护，但行为、传力和位移系统面向 Body 作为执行单位。

因此：

```text
Tree 负责谁属于谁、保存边界、删除边界
Graph 负责谁连接谁、沿哪些边传播
Body 负责当前什么东西作为一个整体被作用
```

## 成员规则

Body 下的成员是实体：

```text
Body entity
-> BodyMember(Entity)
```

`BodyMember` 不需要按 scope 泛型化。scope 由 Body entity 上的 `BodyTag<TScope>` 表达，成员 buffer 只记录 entity。

单个 pushable 实体也应有单体 Body：

```text
Body<RigidBodyScopeTag>
-> BodyMember(A)
```

Rigid relation 形成的组合 Body：

```text
Body<RigidBodyScopeTag>
-> BodyMember(A)
-> BodyMember(B)
-> BodyMember(C)
```

传力、push、位移看到的是 Body，而不是分叉处理 entity / group。

## Source 与 Edge 规则

entity 侧 source tag 定义成员资格：

```text
BodySourceTag<TScope>
```

edge 侧业务 tag 定义传播规则：

```text
HardEdgeTag / HealthEdgeTag / RopeEdgeTag
```

Body lifecycle 读取 source 与 edge 事实，materialize 对应 scope 的 Body：

```text
BodySourceTag<RigidBodyScopeTag> + GraphEdge(A, B) + HardEdgeTag
-> A 和 B 在 RigidBodyScopeTag 下连通
-> Body<RigidBodyScopeTag>
```

如果后续要把 `HardEdgeTag` 改成更准确的 `RigidEdgeTag`，需要通过独立 OpenSpec 处理命名迁移。

如果 edge 连接到没有 `BodySourceTag<TScope>` 的 entity，该 scope 的传播在这里截断，不会自动把无 source 的 entity 拉进 Body。

edge tag 不等于 `TScope`。`TScope` 是行为作用单位语义，edge tag 是 Graph 上的关系事实。某个 `TScope` 可以选择读取一类或多类 edge tag，但这个映射必须由具体 Body scope lifecycle / policy 明确声明。

## 行为边界

行为请求可以以 entity、tree node、body 或 edge 为入口，但 push / force / move 等需要作用到世界的行为最终应解析到 Body。

```text
Behavior Request
-> Actor / Caster
-> Target
-> Intent
-> Propagation / Boundary / Params
-> Resolve Target to Body or Bodies
-> Solver / Commit 写事实
```

Body 不替代 Actor。非物理行为主体可以仍然是普通 entity / tree node / behavior runtime owner。

## 真正复杂点

Body 方向接受以下复杂度：

```text
Hard relation 新增时 Body 合并
Hard relation 移除时 Body 拆分
Body 合并 / 拆分后的状态迁移
等待中的行为结果如何回链到新 Body
表现层如何跟随 Body identity
局部部件行为如何通过 Tree / member / edge 查回细节
```

这些复杂度不再用 Subject 或临时 group cache 掩盖，而应由 Body lifecycle 和 resolver 逐步承担。

## DoD

```text
新增 Body<TScope> entity 组件和 BodyMember buffer
单个可作用实体能按 TScope 拥有单体 Body
Rigid / Health 等 scope 能按各自 source 与 edge 规则形成 Body
同一 entity 在同一 TScope 下最多属于一个 Body
同一 entity 可在不同 TScope 下属于不同 Body
Body 合并和拆分有明确 scope 可识别的事件或结果
Unity Entities closed generic component 有显式注册，避免运行期 TypeManager 无法识别
行为请求不再依赖 Subject 概念
Grid 位移可以作用于 BodyMember 集合
传力和 push 可以把单体 Body 与组合 Body 当作同类单位
Body 不改变 Tree ownership
Body 不绕过 GraphEdge 权威事实
Unity TestFramework 覆盖核心生命周期规则
用户完成手动端到端验证
```

## 暂不处理

```text
完整连续物理
完整 rope 求解
完整电路功率求解
复杂 Body 状态迁移策略
网络同步和回滚
Burst / Job 性能优化
```
