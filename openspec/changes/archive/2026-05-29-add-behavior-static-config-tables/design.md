## Context

当前行为静态配置契约已经明确：

```text
静态配置只描述稳定契约
运行时数据承载本次执行值
新增行为不能改主管线
所有行为必须经过已批准聚合点
业务扩展点使用 id，不继续扩大中心 enum
```

现有最小落地点是 `BehaviorMovePushStaticCatalog`。它现在手写了两类 request declaration：

```text
Move -> ModuleId 100, GridDisplacementInput, TargetScopedRigidBodyResolver, NonePolicy, NoneClaimResource, ConsequenceFailed, TraceLabel Move
Push -> ModuleId 100, GridDisplacementInput, TargetScopedRigidBodyResolver, NonePolicy, NoneClaimResource, ConsequenceFailed, TraceLabel Push
```

这张 catalog 的职责是给 declaration stage 查静态契约，不执行移动、不读世界、不算方向、不选 winner、不写 `GridPosition`。

## Goals

- 用 Excel 表表达行为静态配置源数据。
- 用 Luban schema 表达结构、引用、list / bean 字段和基础校验。
- 用 `IdRegistry` 显式分配运行时数字 id。
- 用 Python 创建 / 更新初始 Excel 样表。
- 生成与当前手写 Move / Push catalog 等价的静态 catalog。
- 替换手写 catalog 的长期路径，不制造分裂路径。

## Non-Goals

- 不配置运行时方向、目标 entity、当前 blocker、本 tick winner 或本次执行数值。
- 不把 Move / Push 抽象成行为管线模型。
- 不新增私有 EventBus、队列、TickPipeline、Commit 或 ResultLifecycle。
- 不让运行时解析 Excel、Luban 原始表、字符串反射或编辑器对象。
- 不实现完整配置编辑器。
- 不在本 change 里新增 Damage / Tag / Relation 等业务模块。

## 表里会配什么

第一版只配 declaration catalog 需要的静态信息。用人话说，一行 request declaration 表示：

```text
这个请求叫什么
归哪个模块
它需要哪个运行时输入槽
后面用哪个 resolver 契约
需要哪个 policy / claim
缺输入时用哪个 result reason
trace 显示什么名字
```

Move 的一行大概是：

```text
requestId: 移动请求
moduleId: 移动推动模块
requiredInputSlotId: 网格位移输入
resolverContractId: 目标刚体范围解析
policyId: 无
claimResourceId: 无
missingInputReasonId: 后果失败
traceLabel: Move
```

这里不会配置：

```text
向上还是向下
目标是谁
当前格子里有没有挡路物
推不推动得动
最终 winner 是谁
GridPosition 写成什么
```

这些都属于运行时 request、resolver、reducer、plan arbitration、commit 的事情。

## Excel 表设计

### `BehaviorIdRegistry.xlsx`

`IdRegistry` 是所有可扩展 id 的唯一分配表。

建议列：

```text
id: 给人看的字符串 id，可以中文或英文
kind: id 类型，例如 RequestType / Module / InputSlot / ResolverContract / Policy / ClaimResource / ResultReason
numericId: 显式分配的 ulong 兼容数字
owner: 归属模块或 Core
displayName: 给人看的名字
desc: 说明
```

规则：

```text
id 全局唯一
kind + numericId 唯一
业务表只填字符串 id
生成 catalog 时统一解析成 numericId
缺失引用、kind 不匹配、重复数字 id 都失败
```

### `BehaviorRequestDeclaration.xlsx`

`RequestDeclaration` 表描述 request type 到 declaration 契约的映射。

建议列：

```text
requestId: ref IdRegistry(RequestType)
moduleId: ref IdRegistry(Module)
requiredInputSlotId: ref IdRegistry(InputSlot)
resolverContractId: ref IdRegistry(ResolverContract)
policyId: ref IdRegistry(Policy)
claimResourceId: ref IdRegistry(ClaimResource)
missingInputReasonId: ref IdRegistry(ResultReason)
traceLabel: string
enabled: bool
desc: string
```

第一版 Move / Push 只需要这张表生成当前等价 catalog。

### 后续可拆表

这些不是第一版必须全部接入运行时，但 schema 可以先给出最小空表或后续任务：

```text
BehaviorModule.xlsx
BehaviorInputSlot.xlsx
BehaviorResolverContract.xlsx
BehaviorPolicy.xlsx
BehaviorClaimResource.xlsx
BehaviorResultReason.xlsx
BehaviorProgram.xlsx
BehaviorProgramStep.xlsx
BehaviorResultTransition.xlsx
BehaviorEffectKind.xlsx
BehaviorConflictKey.xlsx
```

如果字段开始出现“一堆空列”，就拆成子表、bean、list 或多行容器，而不是继续横向加列。

## Luban 使用方式

本 change 要使用 Luban 的结构能力，不做平铺宽表：

```text
table: 用 map 表承载主表
bean: 把复合字段组织成结构
list / set: 表达多个输入槽、多个允许 result reason、多个 transition
ref: 校验业务表引用的字符串 id 存在
format=lite 或子标题头: 表达复杂 step / transition 数据
validationFailAsError: 引用或结构错误直接失败
```

`IdRegistry` 的 `id` 可以是中文或字符串。运行时代码不直接消费这些字符串，只消费生成后的数字 id。

## 生成 catalog 边界

生成结果必须是当前行为管线能直接消费的静态 catalog 数据，最小目标是等价替代：

```text
BehaviorMovePushStaticCatalog.TryGetRequestDeclaration(...)
```

长期路径只能有一条：

```text
Excel
-> Luban 校验 / 生成
-> 生成数字 id catalog
-> declaration stage 读取 catalog
```

不保留：

```text
一边读手写 MovePushStaticCatalog
一边读生成 catalog
由运行时条件决定用哪条
旧 enum 和新 id 同时给不同消费者选择
```

实现阶段可以短期保留旧常量作为测试 oracle，用来断言生成 catalog 与旧语义一致；验收后运行时路径应只走生成 catalog。

## Python 写表边界

Python 只负责创建 / 更新源 Excel 样表和必要的离线校验，不进入 Unity 运行时。

它应当：

```text
创建 Luban 可读取的 workbook / sheet
写入表头、类型行、注释行和样例数据
写入 IdRegistry 显式数字分配
保持已有人工填写内容可控更新
```

它不应当：

```text
生成 Unity 运行时事实
绕过 Luban schema 校验
在 Unity 运行时被调用
通过 hash 自动分配数字 id
```

## Validation Strategy

OpenSpec 校验：

```text
openspec validate add-behavior-static-config-tables --strict --no-interactive
```

实现阶段自动测试：

```text
Luban / Python 层：
- IdRegistry 重复 id 失败
- kind + numericId 重复失败
- 缺失 ref 失败
- kind 不匹配失败
- Move / Push 样表能生成稳定输出

Unity EditMode：
- 生成 catalog 的 Move declaration 等价于当前手写语义
- 生成 catalog 的 Push declaration 等价于当前手写语义
- 生成 catalog 不携带运行时方向、目标 entity、blocker、winner
- declaration 仍只写 approved declaration components
- request 仍进入现有 resolver / reducer / Plan Arbitration / Commit / Result Lifecycle 路径
```

手动端到端验证由用户在实现后确认：

```text
打开 Excel，确认 Move / Push 表只配静态契约，不配运行时方向
运行 Luban 生成，确认输出 catalog 数字 id 来自 IdRegistry
在 Unity 中触发 Move request，确认行为仍走原行为管线
新增一条 request declaration 样例时，只改表和必要模块，不改主管线
```

## Risks / Trade-offs

- 风险：表结构过早覆盖所有未来行为，导致复杂。
  - Mitigation：第一版只落 request declaration catalog 必须字段，program / effect / conflict 表先定义边界，后续按 change 扩展。
- 风险：生成 catalog 和手写 catalog 并存形成双轨。
  - Mitigation：旧 catalog 只作为迁移测试 oracle，运行时长期只读生成 catalog。
- 风险：策划可读 id 和运行时数字 id 混乱。
  - Mitigation：业务表只写字符串 id，`IdRegistry` 显式分配数字，生成阶段统一解析；运行时只消费数字。
- 风险：Excel 表变成宽表。
  - Mitigation：使用 Luban bean、list、ref、紧凑格式和拆表；多态或复杂 step 后续再提单独 change。
