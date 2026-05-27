# Gameplay Pipeline Contract 目标

## 目标

Gameplay Pipeline Contract 是跨 Gameplay / Behavior / Relation / Presentation 的阶段语义。它不新增运行时管线，而是给后续玩法概念接入提供统一判断：

```text
Input / Runtime
-> Request
-> Gate
-> Resolve
-> Rule Producer / Rule Module
-> Plan
-> Arbitration
-> Commit
-> Result
-> State Update
-> Presentation Read
```

任何后续 tag、effect、attribute、cost、cooldown、execution、cue 或 relation bridge 都必须先说明自己落在哪个阶段，以及读取、请求、写入的边界。

## 分层位置

```text
Service/Gameplay
```

Contract 是 Service/Gameplay 下的长期顶层语义文档。它约束 `Service/Gameplay/Effect`、`Service/Behavior`、`Domain/Relation/Protocol` 和 `Presentation` 的连接方式，但不替代这些模块自己的 Goal / Path。

## 阶段职责

```text
Input / Runtime：玩家、AI、debug、VM 或后续 action runtime 的执行进度。
Request：跨 tick 可管理的意图，例如 BehaviorRequest、GameplayEffectApplyRequest、Relation Protocol command。
Gate：根据 lifecycle、ready tick、tag、resource、cooldown、cost 等状态决定 request 能否继续。
Resolve：把 subject / target / scope 解析为当前世界可读候选。
Rule Producer / Rule Module：把合法 request 和 resolved input 转成 contribution、plan 输入、terminal 或下游 request。
Plan：当前 tick 待提交的非权威结果和冲突键。
Arbitration：稳定选择 claim 或 plan winner。
Commit：唯一写入对应权威事实的阶段。
Result：把 terminal / commit outcome 回链给 runtime / debug。
State Update：状态模块在自身授权 tick 内更新自身权威玩法状态和派生视图。
Presentation Read：只读事实、view、cue，物化显示。
```

## GAS 借鉴落点

GAS 概念可以借鉴语义，不引入中心化 AbilitySystemComponent：

```text
GameplayTag -> Gameplay State view / Gate
GameplayEffect -> Gameplay State lifecycle
ActiveGameplayEffect -> GE lifecycle authority
Modifier -> Gameplay State view / typed adapter input
Attribute -> 未来 Attribute authority / commit
ExecutionCalculation -> Rule Module / Effect Executor
Cost -> Attribute request / Attribute Commit / gate
Cooldown -> GE 或 Gameplay State + Gate
GrantedAbility -> 未来 Action / Ability registry adapter
GameplayCue -> Presentation cue adapter
```

## 禁止边界

```text
Gameplay State 不能自动创建 BehaviorRequest。
Adapter / bridge 不能直接写 ActiveGameplayEffect、GridPosition、GraphEdge、TreeChild 或 BodyMember。
Request / Gate / Resolver / Rule Producer / Plan / Arbitration 不能偷偷写权威事实。
Presentation 不能写 Domain、Behavior、GE、Attribute、Relation 或 Destroy 权威事实。
Movement Reducer 不能被复用成通用 GE / Attribute / Tag aggregator。
新增 Attribute、Damage、Cost、Cooldown、periodic executor 或 GameplayCue bridge 必须单独 OpenSpec。
```

## 验收方向

```text
现有模块能映射到统一阶段。
文档记录 GE、Behavior、Movement、Commit、Relation、Presentation 的合法连接。
Path 双向依赖完整。
EditMode contract tests 覆盖 GE、Behavior pre-commit、Presentation read 不越权。
不新增 EventBus、hidden queue、AbilitySystemComponent、独立 Motion 层、私有 Commit 路径或私有 Presentation 渲染路径。
```
