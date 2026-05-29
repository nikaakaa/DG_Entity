# Behavior 概念表

## 总体边界

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Layer | 表达行为执行、请求、解析、仲裁、后果求解、提交和结果回链的服务层语义。 | 不直接取代 Domain 权威事实，不新增并行事件总线，不绕过 tick、生命周期或既有分层。 |
| Behavior Runtime | 保存一次行为执行的进度、等待状态、调用栈、结果恢复和打断状态。 | 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`PendingDestroy`、权威 tag 或 effect。 |
| Behavior Program | 用纯数据 step / transition 表达 GA-like 技能或行为流程。 | 不做通用 AI 行为树、selector、decorator、blackboard 或脚本解释器。 |
| Behavior Request | 行为层对世界提出的一次意图请求，是 Runtime、AI、玩家输入、测试和未来网络输入的统一入口。 | 不代表请求已成功，不直接写事实，不直接唤醒 runtime。 |
| Behavior Result | 世界规则对 request 的最终回答，用于恢复 runtime 或驱动程序分支。 | 不承载权威事实本身，不替代 Trace，不由 resolver、claim 或 commit 之外的分裂出口随意产生。 |
| Behavior VM Tick | 授权行为运行时、请求声明、策略、解析、claim、结果生命周期等行为服务阶段推进。 | 不授权 Commit 写权威事实。 |
| Commit Tick | 授权已批准计划提交为权威事实。 | 不推进行为 VM 控制流，不做解析、claim 或后果求解。 |

## Runtime 与 Program

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| `BehaviorRuntime` | 表示一个行为实例当前属于 Running、Waiting、Finished、Failed 或 Interrupted 等状态。 | 不表达 Owner 的全部状态，不作为世界事实容器。 |
| `BehaviorRuntimeId` | 为 runtime 提供确定性身份。 | 不依赖 Unity entity index、随机数或 GUID。 |
| `BehaviorDefinition` | 表示可执行行为定义。当前语义是一组可配置 step。 | 不强制等同于行为树节点。 |
| `BehaviorDefinitionRef` | 让 runtime 指向要执行的 definition。 | 不复制 definition 内容。 |
| `BehaviorStep` | 表达一个行为程序步骤，例如等待、发 request、跳转、结束或失败。 | 不直接修改世界事实。 |
| `BehaviorStepAdvanceMode` | 表达 step 推进方式，例如同 tick 继续、下 tick 继续、等待 tick、等待 request、结束或失败。 | 不决定世界规则是否成功。 |
| `BehaviorStackFrame` | 保存 runtime 的恢复现场和当前 step 位置。 | 不存放在 Owner、目标、格子或其他世界实体上。 |
| `BehaviorRequestSequence` | 为 runtime 本地 request 生成确定性序列。 | 不使用 query 顺序或 entity index 生成长期身份。 |
| `BehaviorProgramRuntimeSettings` | 限制每 tick 行为推进预算，防止配置错误造成无限推进。 | 不决定单个世界后果如何求解。 |
| `BehaviorStartRequest` | 请求创建一个新的 behavior runtime。 | 不表示行为已经完成或已经影响世界。 |
| `BehaviorControlRequest` | 对已有 runtime 施加控制，例如 interrupt。 | 不直接取消外部世界请求，不销毁 Owner。 |
| `BehaviorControlKind` | 描述 runtime 控制请求类型。 | 不表达具体世界规则结果。 |
| `BehaviorWaitTick` | 让 runtime 等待到指定 simulation tick。 | 不用 frame countdown 表达长期等待。 |
| `BehaviorWaitRequest` | 让 runtime 等待某个 `BehaviorRequestId` 的结果。 | 不接受不匹配 request id 的 result。 |

## Result 分支控制

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| `BehaviorLastResult` | 在 runtime 上记录最近一次匹配到的 result，用于后续 branch step。 | 不作为权威世界事实，不长期保存完整 Trace。 |
| `BehaviorResultTransition` | 在 definition 上配置 result kind / reason 到 next step 的跳转。 | 不把控制流塞进 resolver、claim、后果求解或 commit。 |
| `BehaviorBranchFallbackMode` | 定义 branch 没有匹配 transition 时的默认处理。 | 不推导世界是否应当成功。 |
| `BranchOnLastResult` | 根据 runtime 最近 result 选择下一步。 | 不读取世界事实重新求解请求。 |
| `Jump` | 无条件切到指定 step。 | 不绕过预算限制。 |
| `Finish` | 让 runtime 正常完成。 | 不代表 request 自动成功。 |
| `Fail` | 让 runtime 进入失败状态。 | 不写失败原因对应的权威事实。 |
| `ReasonId` | result 分支的数字化原因匹配键，`0` 表示 any reason。 | 不依赖运行时字符串匹配。 |

## Request 与 Result 生命周期

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| `BehaviorRequestId` | 关联 request、result 和等待中的 runtime。 | 不由 Unity entity id、随机数或 GUID 决定。 |
| `BehaviorRequestTypeId` | 标识 request 类型，供策略、解析、claim 和后续规则选择语义。 | 不单独定义完整后果。 |
| `BehaviorRequest` | 保存一次行为请求的基本 envelope：request id、runtime、owner、actor、target、类型、优先级和创建 tick 等。 | 不表示已解析、已仲裁或已提交。 |
| `BehaviorRequestDeclaration` | 表达 request 的声明信息，供后续策略和解析阶段补齐语义。 | 不成为新的行为入口。 |
| `BehaviorRequestTerminal` | 标记 request 已经得到终局结果，等待统一生成 result。 | 不直接恢复 runtime，不直接写世界事实。 |
| `BehaviorResultReasonId` | 记录 request / result 的具体终局原因，例如 resolver failed、claim failed、arbitration failed、commit failed。 | 不替代详细 Trace，不再扩展中心 enum。 |
| `BehaviorResultClassId` | 表达 result 的粗分类，例如 succeeded、failed、blocked 或 rejected。 | 不表达所有具体业务原因。 |
| `BehaviorResult` | request-result lifecycle 统一产生的结果实体。 | 不应由各阶段随意绕过 lifecycle 创建。 |
| `BehaviorResultConsumed` | 标记 result 已被匹配 runtime 消费。 | 不改变 request 原始事实。 |
| `BehaviorResultClosed` | 标记 result 已关闭，避免长期堆积。 | 不代表 runtime 一定成功。 |
| `BehaviorResultCloseReason` | 说明 result 被关闭的原因。 | 不替代业务失败原因。 |
| `BehaviorRequestLifecycleConflict` | 记录 request lifecycle 中发现的冲突终局。 | 不作为权威 gameplay fact。 |

## Tag Policy

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Tag Policy | 行为服务层的策略视图，用来阻止 request、触发 interrupt 或记录行为承诺的 tag 语义。 | 不写权威 GameplayTag，不实现完整 effect 系统。 |
| `BehaviorTagId` | 表达行为策略中使用的 tag id。 | 不要求每个 tag 都成为一个 ECS 组件类型。 |
| `BehaviorTagPolicy` | 表示一组 tag 策略的来源和上下文。 | 不决定 commit 写什么事实。 |
| `BehaviorTagPolicySourceKind` | 区分策略来源类别。 | 不表达 tag 的权威存储位置。 |
| `BehaviorGrantedTag` | 声明行为策略上会授予的 tag。 | 当前不直接写权威 tag。 |
| `BehaviorBlockedByTag` | 声明命中 observed tag 时阻止 request 继续。 | 不由自身生成世界 blocker。 |
| `BehaviorInterruptByTag` | 声明命中 observed tag 时产生 runtime interrupt 控制。 | 不直接改 runtime 之外的世界事实。 |
| `BehaviorRemovedTag` | 声明行为结束边界要移除的策略记录。 | 当前不直接移除权威 tag。 |
| `BehaviorTagPolicyObservedTag` | 提供第一版测试和策略判断用 observed tag 视图。 | 不作为完整 GameplayTag 存储。 |

## Resolver

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Resolver | 把 request 的 actor / target 按声明策略解析成候选 body、member、edge 或其他派生视图。 | 不决定行为成功，不写权威事实，不唤醒 runtime。 |
| Scope | 表示行为解析时选择的作用域、group、cache 或 resolver 视图。 | 不是独立 Domain 层，也不只等于 Body scope。 |
| Edge Filter | 限定 resolver 读取哪些关系边语义。 | 不创建、修改或销毁关系边。 |
| `BehaviorResolveWithTargetScopedBody` | 声明使用 target 所属 scoped body 作为解析策略。 | 不做 incident edge 传播。 |
| `BehaviorResolveWithIncidentEdgeScopedBody` | 声明通过目标相关 edge 查找候选 scoped body。 | 不做通用多跳传播遍历。 |
| `BehaviorResolveScope<TScope>` | 声明 resolver 使用某个 typed scope。 | 不创建该 scope 的权威事实。 |
| `BehaviorResolveEdgeFilter<TEdgeTag>` | 声明 incident edge resolver 只选择某类 edge tag。 | 不修改 edge tag。 |
| `BehaviorResolveRequiresEdgeFilter` | 标记 request 缺少必要 edge filter 声明。 | 不自行选择默认 edge filter。 |
| `BehaviorResolveStrategyDeclarationCount` | 统计 request 声明了多少 resolver strategy。 | 不决定具体 resolver 输出。 |
| `BehaviorResolveScopeDeclarationCount` | 统计 request 声明了多少 scope。 | 不表示 scope 有效。 |
| `BehaviorResolveEdgeFilterDeclarationCount` | 统计 request 声明了多少 edge filter。 | 不表示 edge filter 命中了候选。 |
| `BehaviorResolveStatus` | 表达 resolver 成功、缺目标、缺 scope body、候选为空或声明冲突等状态。 | 不表达最终行为结果。 |
| `BehaviorResolveResult` | 记录 resolver 对 request 的解析状态和候选摘要。 | 不生成 claim winner。 |
| `BehaviorResolvedBody` | resolver 输出的 body 候选。 | 不表示 body 已被锁定或将被移动。 |
| `BehaviorResolvedMember` | resolver 输出的 body member 候选。 | 不表示 member 将被单独处理。 |
| `BehaviorResolvedEdge` | resolver 输出的 relation edge 候选。 | 不表示 edge 会被修改。 |
| `BehaviorScopedBodyLookupResult` | 表达 member 到 scoped body 的查找结果。 | 不创建 body，不修复 body membership。 |

## Claim 与 Arbitration

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Claim | 表示 request / ability 需要占用的显式独占执行资源锁。 | 不等同于父子关系，不直接表示世界变化，不负责 movement 合成或目标格冲突。 |
| Claim Candidate | 把 request 语义、配置和 resolver 输出映射为可仲裁的资源锁候选。 | 不选择 winner，不拒绝 loser，不做后果求解，不从 resolver output 默认生成所有资源锁。 |
| Claim Arbitration | 对同 tick claim candidate 做确定性 winner / loser 裁决。 | 不写 `GridPosition`、关系事实、Body 事实或 tag 权威事实。 |
| `BehaviorClaimResourceKind` | 表达 v0 资源锁种类，例如 ActionSlot、MotionSlot、CurrentGridCell、RotationSlot、TagWrite。 | 不代表最终扩展模型已经完整；MotionSlot 不应作为默认 movement 合成入口。 |
| `BehaviorClaimCandidate` | request 上的一个资源锁候选。 | 不表示该资源已被占用成功。 |
| `BehaviorClaimCandidateGenerated` | 标记 request 已完成 claim candidate 生成。 | 不代表仲裁已通过。 |
| `BehaviorAcceptedClaimIntent` | 标记 request 赢得资源锁尝试权，可以进入后续规则。 | 不是权威事实，不是最终成功，不能被 Commit 直接当作可写事实。 |
| `BehaviorClaimArbitrated` | 标记 request 已完成 claim arbitration。 | 不表示 request 一定成功。 |
| ActionSlot | 表示某个 entity 的行为动作槽位资源。 | 不表达移动或事实写入。 |
| MotionSlot | v0 保留的显式运动独占资源名。 | 不负责计算位移后果，不默认用于 Move / Push，不用于同 tick movement 合成。 |
| GridCell | 表示某个格子的占用或影响资源。 | 不等同于 `GridPosition` 权威写入。 |
| RotationSlot | 表示旋转资源。 | 不表达旋转已发生。 |
| TagWrite | 表示 tag 写入意图可能冲突的资源。 | 不直接写权威 tag。 |

## Consequence Resolve 与 Plan Arbitration

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Consequence Resolve | 求解 request 在当前世界中会产生什么后果，例如 move、push、rebound、rope、blocker 或多格 body 运动。 | 不写权威事实，不作为独立 Motion 层，不决定 GA 程序下一步。 |
| Movement 业务族 | Behavior Consequence 内处理 Move / Push / Conveyor / Wind / Rebound 等空间后果的规则族。 | 不是独立主层，不新增 Service/Motion 管线。 |
| Movement Contribution Reducer | 对同 tick movement contribution 做融合、抵消和 unresolved 判断的 Movement typed reducer。 | 不是 GE / GAS Aggregator，不决定 ability 是否启动，不直接写权威事实。 |
| Aggregator | 预留给后续 GE / Attribute / Tag modifier 聚合概念，例如 Attribute Aggregator。 | 当前未实现，不等同于 Movement Contribution Reducer，不作为泛化 Channel。 |
| Move Consequence | 求解移动是否成功、是否被挡、是否触发 push 或 rebound。 | 不直接改 `GridPosition`。 |
| Push Consequence | 求解主动 push 或 move 撞击产生的推动链。 | 不绕过统一后果求解。 |
| Rebound Consequence | 求解反弹方向、反弹后目标格和深度限制。 | 不允许无限反弹循环。 |
| Blocker | 表示后果求解中阻挡行为的因素。 | 不由 claim arbitration 完整计算。 |
| Own Old Cell | 表示多格或组合体移动时自身旧格的特殊规则。 | 不作为通用可忽略 blocker。 |
| Consequence Plan | 后果求解产生的待仲裁计划。 | 不是权威事实。 |
| Plan Arbitration | 对多个已求解并聚合后的最终计划做并存、互斥、优先级和确定性选择。 | 不按 ECS query 顺序选择 winner，不直接写事实，不负责同类 modifier / movement 输入融合。 |
| Plan Winner | 被计划仲裁批准进入 commit 的计划。 | 不代表已经提交成功。 |
| Plan Loser | 被计划仲裁拒绝或阻塞的计划。 | 不直接改 runtime，仍应通过 result 回链表达结果。 |

## Commit

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Commit | 把已批准、已求解、未提交、未 terminal 的计划提交为权威事实。 | 不负责想做什么、资源锁仲裁、move / push / rebound / rope / blocker 求解或 GA 分支。 |
| `BehaviorConsequencePlan` | 当前 Plan 模块的通用待提交计划 envelope。 | 不是权威事实，不允许 Commit 凭 accepted intent 自行推导。 |
| `BehaviorGridDisplacementEffect` | 当前 GridPosition commit 使用的具体位移 effect。 | 不代表已经提交成功，不负责 blocker 求解。 |
| `BehaviorCommitApplied` | 记录 request 已成功提交过 grid position 变化。 | 不直接创建 result，不恢复 runtime。 |
| Commit Success | 成功写入权威事实后把 request 标记为 terminal succeeded。 | 不绕过 request-result lifecycle。 |
| Commit Failed | 计划非法、target 不可用、tick 不匹配、缺少 Plan Arbitration 标记、缺少事实或 from cell 不一致时失败。 | 不写部分事实，不覆盖已 terminal request。 |
| `GridPosition` Commit | 第一版唯一已批准的行为事实写入。 | 不提交 Tree、Graph、Body、Destroy、GameplayTag、Effect 或 Presentation view。 |

## Presentation 与 Trace

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Behavior Presentation View | 给表现层读取的行为可视化输入。 | 不是行为入口，不是权威事实。 |
| `BehaviorPresentationNodeView` | 表达行为节点表现输入。 | 不要求真实 behavior emission 系统存在。 |
| `BehaviorPresentationRelationView` | 表达关系结构调试表现输入。 | 不让 Presentation 直接读取 Relation facts 来生成语义。 |
| `BehaviorPresentationBodyView<TScope>` | 表达 scoped body 调试表现输入。 | 不成为 resolver、commit 或权威事实来源。 |
| Trace | 解释行为为什么触发、为什么失败、哪个资源冲突、哪个后果被阻挡。 | 不替代 Commit，不作为权威事实写入入口。 |
| Result Detail | result 或 terminal 上的非权威调试细节。 | 不替代 Domain fact。 |

## 外部事实在行为层中的角色

| 概念 | 职责 | 不负责 |
| --- | --- | --- |
| Subject | request 的入口字段或窄测试命名。 | 不是独立领域层，不能替代 Body。 |
| Target | request 的目标入口字段。 | 不保证目标可用、可达、可提交。 |
| Actor | 发起行为的执行实体。 | 不一定是最终被移动或写事实的实体。 |
| Owner | runtime 归属实体。 | 不存 runtime stack。 |
| Anchor | runtime 或行为上下文的空间锚点。 | 不等同于目标或 body。 |
| Body | 行为、传力、push、位移面对的作用单位。 | 不属于 Behavior Service 权威写入。 |
| Tree | 表达 ownership、保存边界和删除边界。 | 不由行为层直接写。 |
| Relation Graph | 表达传播边、连接事实和 incident index。 | 不由 resolver 或 claim 写。 |
| Grid | 提供格子位置和空间查询事实。 | 不由 VM、resolver 或 claim 写。 |
| GameplayTag | 表达分类、条件或状态标签事实。 | 当前 Behavior Tag Policy 不写其权威存储。 |
| Attribute | 表达数值属性，例如 health、weight 或 force。 | 不应被行为 runtime 直接写。 |
| Effect | 表达持续效果或修改器。 | 不等同于一次性 result。 |
| Event | 表达一次性事件。 | 不替代跨 tick request / result 状态。 |
