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
HardRelationTag 连通形成的组合刚体
未来 Tree subtree 形成的可移动结构
未来 Contact / Circuit / Rope 等业务形成的作用单位
```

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

Body 不是 Tree ownership，也不是 RelationEdge 权威事实。它可以由 Tree / Graph / Contact 等事实派生和维护，但行为、传力和位移系统面向 Body 作为执行单位。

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

单个 pushable 实体也应有 Body：

```text
SingleEntityBody
-> BodyMember(A)
```

Hard relation 形成的组合 Body：

```text
HardBody
-> BodyMember(A)
-> BodyMember(B)
-> BodyMember(C)
```

传力、push、位移看到的是 Body，而不是分叉处理 entity / group。

## HardRelationTag 的目标语义

当前 `HardRelationTag` 是 rigid RelationGroup cache 的输入。目标语义中，它是 Body 合并规则的图边 tag：

```text
RelationEdge(A, B) + HardRelationTag
-> A 和 B 所在 Body 需要合并或保持在同一 HardBody 中
```

Hard relation 不改变 Tree parent，不表达 ownership。它只参与 Body 作用单位和图传播规则。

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
新增 Body entity 组件和 BodyMember buffer
单个可作用实体能拥有 SingleEntityBody
HardRelationTag 能形成 HardBody
Body 合并和拆分有明确事件或结果
行为请求不再依赖 Subject 概念
Grid 位移可以作用于 BodyMember 集合
传力和 push 可以把单体 Body 与组合 Body 当作同类单位
Body 不改变 Tree ownership
Body 不绕过 RelationEdge 权威事实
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
