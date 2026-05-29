# 行为管线静态配置目标

## 目标

建立一套面向所有行为的静态配置契约，让新增行为优先通过配置和模块扩展接入现有行为管线，而不是修改主管线。

这套目标解决的是：

```text
静态配置描述行为契约
运行时数据承载本次执行的具体值
行为管线只消费稳定 catalog 和 ECS 契约
具体行为实例只存在于模块、策略和运行时输入里
所有多输入合并、资源冲突和最终事实冲突都落在已批准聚合点
```

一句话定义：

```text
行为配置负责说明“这类请求需要什么、送到哪条处理线、可能返回什么”，不负责计算本次执行值，也不负责绕过聚合点写事实。
```

## 核心原则

### 静态配置和运行时数据分离

静态配置只能描述稳定契约，例如：

```text
RequestTypeId
InputSlotId
ResolverContractId
ScopeId
TargetBindingId
PolicyId
ClaimResourceId
ModuleId
ResultClassId
ResultReasonId
PlanKindId
EffectKindId
ConflictKeyId
CommitBoundaryId
```

静态配置不能保存本次执行的具体值，例如：

```text
方向值
伤害数值
目标 entity
当前格子
当前 blocker
本 tick winner
运行时上下文里的临时查询结果
```

运行时输入值由玩家输入、AI、技能上下文、调试入口、网络输入或其他已批准 request source 写入。Declaration 只能校验、翻译和补齐契约，不能主动猜测运行时值。

### 管线抽象和行为实例分离

行为管线层只认识稳定 id 和阶段契约，不认识具体业务名。

管线层可以读：

```text
RequestTypeId
InputSlotId
ResolverContractId
ScopeId
PolicyId
ClaimResourceId
ModuleId
ResultClassId
ResultReasonId
ConflictKeyId
```

管线层不应该直接认识：

```text
Move
Push
Damage
Rope
某个具体方向
某个具体技能
某个具体 tag 名称
某个具体格子
```

Move / Push / Damage / Tag / Relation 等只可以作为模块或验收样例，不能反向污染行为管线抽象。

### 枚举只用于稳定流程

只有确定长期不会频繁扩展的管线控制流适合 enum，例如：

```text
Step 执行方式
Branch 匹配方式
Runtime 状态
```

业务扩展点必须使用稳定 id，例如：

```text
RequestTypeId
InputSlotId
InputTypeId
ResolverContractId
ScopeId
TargetBindingId
ModuleId
ResultClassId
ResultReasonId
PlanKindId
EffectKindId
ConflictKeyId
CommitBoundaryId
```

Result 不能把具体情况做成 enum。最多保留极少数内置 `ResultClassId` 作为粗分流，例如成功、被阻挡、被拒绝、失败；具体原因必须是 `ResultReasonId`。

## 静态配置内容

### 行为程序配置

行为程序配置描述一个行为如何发请求、等待结果和按结果跳转。

它可以配置：

```text
BehaviorId
Step 列表
发起哪个 RequestTypeId
等待哪个 request result
按 ResultClassId / ResultReasonId 跳转到哪个 step
失败、结束、等待 tick 等控制流
```

它不配置：

```text
运行时方向
运行时目标 entity
运行时伤害数值
resolver 如何读世界
模块如何求解
plan winner
authority fact 写入
```

### Request Declaration 配置

Request Declaration 配置描述某个 request type 进入行为管线时需要哪些契约。

它可以配置：

```text
这个 RequestType 需要哪些运行时输入槽
这些输入槽的语义类型
使用哪个 resolver contract
使用哪个 scope 或 target binding
需要哪些 gate / policy
需要哪些显式 claim resource
归属哪个 module family
允许返回哪些 ResultClassId / ResultReasonId
```

它不配置：

```text
输入槽的本次执行值
模块内部 reducer 算法
solver 具体判定细节
final plan winner
Commit 如何写权威事实
```

Declaration 的职责是把 request 翻译成后续管线能消费的标准 ECS 契约。它可以写声明组件、typed input marker、resolver contract、policy marker 或 claim requirement，但不能创建 contribution、plan、result、downstream request 或权威事实。

### 模块静态声明

模块拥有自己的静态配置声明，构建或烘焙阶段把这些声明汇总成统一 catalog。

模块声明可以说明：

```text
模块支持哪些 RequestTypeId
模块需要哪些 InputSlotId
模块挂到哪些 approved stage
模块会产出哪些 typed contribution / outcome / effect
模块会使用哪些 result reason
模块需要哪些 plan kind / conflict key / commit boundary
```

运行时主管线只消费生成后的统一 catalog，不通过中心 switch 认识每个具体模块。

新增行为的目标流程是：

```text
新增或修改静态配置
必要时新增模块策略或 typed module
重新生成 catalog
不修改行为主管线
```

## 聚合点

配置驱动不能绕过聚合点。所有多输入合并、资源冲突和最终事实冲突必须落在已批准边界。

当前聚合点按职责分为：

```text
Claim Arbitration
-> 只处理显式独占执行资源冲突

Module Reducer / Solver
-> 处理同一业务模块内的同类输入聚合

Plan Arbitration / Final Object Effect Arbitration
-> 处理跨对象、跨模块、同一对象多行为作用的最终 plan / effect 冲突与共存

Commit
-> 唯一写入对应权威事实
```

同一对象可能在同一 tick 收到多种行为作用，例如移动、旋转、销毁、伤害、tag、属性、关系变化。每个模块可以先在自己的 domain 内聚合输入，但跨模块、跨 effect kind、同一对象或同一 authority fact 的最终冲突，必须进入 Plan Arbitration 或已批准的最终对象效果仲裁边界。

示例边界：

```text
多个 movement 输入如何合并 -> Movement reducer / solver
多个 damage contribution 如何叠加 -> Damage reducer / solver
多个 tag operation 如何互斥或合并 -> Tag typed reducer 或 approved tag authority boundary
move + destroy 同时作用同一对象 -> Final Object Effect Arbitration / Plan Arbitration
damage + immune tag 同时作用同一对象 -> Final Object Effect Arbitration / Plan Arbitration
多个 final plan 写同一事实 -> Plan Arbitration
最终事实写入 -> Commit 或 approved authority boundary
```

Claim 不是默认运动聚合点，Plan Arbitration 不是模块内部输入聚合点，Commit 不是求解策略层。

## 允许链路

```text
静态行为配置
-> BehaviorDefinition / BehaviorStep / Result transition runtime data
-> Runtime 发 BehaviorRequest envelope
-> 静态 declaration catalog 补标准契约
-> Resolver / Gate / Claim / Module
-> Module reducer / solver
-> typed final plan + conflict key
-> Plan Arbitration / Final Object Effect Arbitration
-> Commit
-> Result Lifecycle
-> Runtime 按 result id 继续
```

## 禁止链路

```text
配置直接写权威事实
配置直接创建 final plan
配置直接创建 BehaviorResult
配置绕过 declaration / resolver / reducer / Plan Arbitration / Commit
Declaration 计算运行时方向、目标或数值
Declaration 变成模块策略层
模块建立私有 TickPipeline / EventBus / Commit / ResultLifecycle
中心管线通过业务 enum 或 switch 认识所有具体行为
把具体行为样例当成管线抽象
```

## 第一阶段 DoD

```text
明确静态配置只描述契约，不携带运行时值
明确运行时输入由 request source 写入
明确 declaration 只校验、翻译和声明契约
明确模块拥有自己的静态声明，构建 / 烘焙汇总成统一 catalog
明确管线只消费稳定 id，不认识具体行为实例
明确业务扩展点使用 id，不继续扩大中心 enum
明确 Result 具体原因使用 ResultReasonId
明确同一对象多行为作用的最终冲突必须落在 Plan Arbitration / Final Object Effect Arbitration
明确新增行为不能绕过 Claim / Module Reducer / Plan Arbitration / Commit 聚合点
明确新增模块只能接入 approved stage，不新增私有管线
```

## 后续 OpenSpec 方向

后续实现应拆成非常小的 change：

```text
1. 定义 behavior static config id 与 catalog 数据结构
2. 定义 request declaration catalog 的最小字段
3. 定义模块静态声明到统一 catalog 的生成 / 烘焙边界
4. 用一个测试模块证明 catalog 能生成现有 declaration 契约
5. 用 EditMode 测试证明 Runtime 不知道具体模块，Declaration 不写事实，配置不绕过聚合点
```

任何把运行时参数值、业务求解、plan winner 或 commit 写事实塞进配置的实现，都不满足本 Goal。
