# behavior-consequence-plan Specification

## Purpose
TBD - created by archiving change add-behavior-consequence-plan-v0. Update Purpose after archive.
## Requirements
### Requirement: Behavior Consequence Plan Boundary
Behavior Rule / Consequence Resolve SHALL be a Service / Behavior stage between resolver / optional claim and plan arbitration that turns valid behavior requests into non-authoritative consequence plans, downstream approved requests, or terminal outcomes.

#### Scenario: Valid resolved request may enter consequence planning
- **GIVEN** a `BehaviorRequest` is ready, not terminal, and has `BehaviorResolveResult(Succeeded)`
- **WHEN** a rule supports that request type
- **THEN** the rule may create a consequence plan even when no explicit claim was required
- **AND** requests that explicitly required claim resources may still require `BehaviorAcceptedClaimIntent`

#### Scenario: Consequence planning does not write authority facts
- **GIVEN** a valid request enters consequence resolve
- **WHEN** consequence resolve systems produce a plan
- **THEN** the systems do not write `GridPosition`
- **AND** the systems do not write `TreeChild`
- **AND** the systems do not write `GraphEdge`
- **AND** the systems do not write `BodyMember`
- **AND** the systems do not write `PendingDestroy`

#### Scenario: Consequence planning may mark terminal failure
- **GIVEN** a valid request cannot be resolved into a valid plan
- **WHEN** consequence resolve systems update
- **THEN** the original request may receive `BehaviorRequestTerminal`
- **AND** final `BehaviorResult` creation remains the responsibility of request-result lifecycle

#### Scenario: Consequence planning does not choose plan winners
- **GIVEN** a rule creates a proposed consequence plan
- **WHEN** other plans conflict with it
- **THEN** winner selection is deferred to Plan Arbitration
- **AND** the rule does not accept or reject plans by comparing unrelated requests

### Requirement: Behavior Consequence Plan Data
Behavior Consequence Plan SHALL express request-owned plan identity, plan status, priority, tick, one or more non-authoritative effects, and optional source request associations for plans produced by reduction inputs.

#### Scenario: One plan can contain multiple displacement effects
- **GIVEN** an accepted request resolves to movement of multiple body members
- **WHEN** a consequence plan is created
- **THEN** one plan may contain multiple grid displacement effects
- **AND** each effect records its target entity, from cell, and to cell

#### Scenario: Plan status is separate from authority state
- **GIVEN** a consequence plan has status proposed, accepted, rejected, or applied
- **WHEN** plan data is inspected
- **THEN** that status does not replace `GridPosition`
- **AND** that status does not replace `BehaviorRequestTerminal`

#### Scenario: Reduction plan records source requests
- **GIVEN** a consequence plan is produced from reduced movement sources
- **WHEN** the plan is created
- **THEN** the plan context records the source request ids and entities associated with that plan
- **AND** those source associations do not become authority facts or cross-tick world state

### Requirement: Behavior Plan Aggregation
Behavior Consequence Plan SHALL provide one unified final plan context for consequence rules to append effects, conflict keys, constraint results, and diagnostics. Typed reducers may reduce same-domain inputs before those final plans are appended, but they SHALL NOT create independent submission or commit paths.

#### Scenario: Rules append to unified plan context
- **GIVEN** a consequence rule resolves an accepted request
- **WHEN** it produces consequences
- **THEN** it appends effects and conflict keys to the unified plan context
- **AND** it does not create an independent behavior-specific plan submission path

#### Scenario: One request has one proposed plan in v0
- **GIVEN** one accepted request is processed during consequence resolve v0
- **WHEN** plans are proposed for that request
- **THEN** the request has at most one proposed consequence plan
- **AND** that plan may contain multiple effects

#### Scenario: Plan context is not a cross-tick authority source
- **GIVEN** a consequence plan was created for a request in tick T
- **WHEN** later systems inspect authority facts
- **THEN** the plan does not replace Domain facts
- **AND** the plan does not become a cross-tick source of authority

#### Scenario: Typed reducer precedes final plan context
- **GIVEN** movement contributions are reduced by Movement Contribution Reducer
- **WHEN** the resulting movement can move
- **THEN** Movement Plan Build appends standard grid displacement effects and conflict keys to the unified final plan context
- **AND** the reducer does not submit a plan directly to Commit

### Requirement: Behavior Plan Conflict Keys
Behavior Consequence Plan SHALL express plan arbitration inputs as conflict keys derived from plan effects rather than from behavior type references.

#### Scenario: Displacement effect declares write conflict
- **GIVEN** a grid displacement effect targets entity E
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to writing `GridPosition` of E

#### Scenario: Displacement effect declares occupancy conflict
- **GIVEN** a grid displacement effect moves a blocking target into cell C
- **WHEN** the effect is added to a plan
- **THEN** the plan declares a conflict key equivalent to occupying grid cell C

#### Scenario: Arbitration does not compare behavior types
- **GIVEN** two plans have conflicting conflict keys
- **WHEN** plan arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort, request id, and plan id
- **AND** it does not branch on move, push, rebound, rope, rotate, or other behavior type names

### Requirement: Plan Arbitration
Behavior Plan Arbitration SHALL choose deterministic winners and losers among proposed plans without writing authoritative world facts. When rejecting a plan with source request associations, it SHALL propagate rejection terminal semantics to all associated non-terminal source requests through the existing request-result lifecycle path.

Behavior Plan Arbitration SHALL separate ECS data collection, pure arbitration decision, and ECS side-effect application. The decision stage SHALL consume plan input snapshots and conflict key snapshots without direct `EntityManager` or DynamicBuffer access, and SHALL output accepted / rejected decisions that the apply stage uses to update ECS state, terminal markers, source propagation, and Trace.

#### Scenario: Non-conflicting plans are accepted together
- **GIVEN** two proposed plans affect different target entities and different target cells
- **WHEN** plan arbitration runs
- **THEN** both plans may be accepted

#### Scenario: Conflicting displacement plans choose deterministic winner
- **GIVEN** two plans attempt conflicting grid displacement effects in the same tick
- **WHEN** plan arbitration runs
- **THEN** exactly one plan is accepted by priority, stable sort, and request id ordering
- **AND** the loser request receives `BehaviorRequestTerminal`
- **AND** associated source requests for the loser plan receive equivalent rejected terminal semantics unless they are already terminal

#### Scenario: Same request multi-plan is rejected in v0
- **GIVEN** one request has more than one proposed consequence plan
- **WHEN** plan arbitration v0 runs
- **THEN** the request is deterministically rejected or failed
- **AND** no plan is selected by ECS query order

#### Scenario: Plan loser does not create result directly
- **GIVEN** plan arbitration rejects a plan
- **WHEN** the loser request is marked terminal
- **THEN** plan arbitration does not create `BehaviorResult`
- **AND** request-result lifecycle remains responsible for final result entity creation

#### Scenario: Arbitration decision is independent from ECS apply side effects
- **GIVEN** collect stage has produced plan input snapshots and conflict key snapshots for current-tick proposed plans
- **WHEN** the arbitration decision stage chooses accepted and rejected plans
- **THEN** the decision stage does not access `EntityManager`
- **AND** it does not read DynamicBuffer data directly
- **AND** it does not write plan status, terminal components, source request terminal, Trace, `GridPosition`, Tree, Graph, Body, Destroy, GE, Presentation, or BehaviorRuntime state
- **AND** the apply stage performs ECS writes according to the decisions

### Requirement: Accepted Plan Commit
Behavior Commit SHALL write authoritative `GridPosition` facts only from accepted grid displacement plan effects and SHALL commit multi-effect plans atomically.

#### Scenario: Accepted displacement plan writes grid positions
- **GIVEN** a plan has been accepted by plan arbitration
- **AND** every displacement effect target is available
- **AND** every displacement effect target current cell matches its from cell
- **WHEN** commit runs during a Commit-authorized tick
- **THEN** each target `GridPosition` is set to its to cell
- **AND** the request receives `BehaviorRequestTerminal` with succeeded result kind

#### Scenario: Commit failure writes no partial facts
- **GIVEN** an accepted plan has multiple displacement effects
- **AND** at least one effect target is unavailable or no longer at its from cell
- **WHEN** commit runs during a Commit-authorized tick
- **THEN** none of that plan's target `GridPosition` facts are changed
- **AND** the request receives `BehaviorRequestTerminal` with failed result kind

#### Scenario: Commit does not recover runtime directly
- **GIVEN** commit succeeds or fails a plan
- **WHEN** commit marks the request terminal
- **THEN** commit does not write `BehaviorRuntime` state
- **AND** commit does not create `BehaviorResult`

### Requirement: Rigid Body Grid Displacement Validation Rule
Behavior Consequence Plan v0 SHALL include a narrow rigid body grid displacement output path only to validate the general plan layer. Movement-capable Move / Push requests SHALL produce Movement contributions first; Movement Core solve SHALL produce abstract movement outcomes; only `CanMove` outcomes SHALL become final grid displacement plans. The output path SHALL require explicit typed direction input and SHALL NOT derive movement direction from the request envelope or any legacy untyped integer payload. The output path SHALL NOT require default `MotionSlot` or `CurrentGridCell` claim winners.

#### Scenario: Rigid body displacement creates one effect per member
- **GIVEN** Movement Core has produced a `CanMove` outcome for a `Body<RigidBodyScopeTag>`
- **AND** all resolved members have `GridPosition`
- **AND** the reduction has a supported non-zero cardinal direction
- **WHEN** Movement plan build runs
- **THEN** it creates one consequence plan
- **AND** it creates one grid displacement effect for each resolved member

#### Scenario: Missing typed direction fails planning
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **AND** the request has no `BehaviorGridDisplacementInput` or approved typed movement input
- **WHEN** movement contribution production runs
- **THEN** no movement contribution or consequence plan is created
- **AND** the request receives `BehaviorRequestTerminal` with detail `MissingDirection` or equivalent explicit detail

#### Scenario: Request envelope cannot provide direction
- **GIVEN** a current-tick request resolved a `Body<RigidBodyScopeTag>`
- **WHEN** movement contribution production needs a direction
- **THEN** it reads only approved typed movement input components
- **AND** it does not read `BehaviorRequest.Payload`, `BehaviorStep.Payload`, `Param0`, or any equivalent legacy integer request field

#### Scenario: Default motion claim is not required
- **GIVEN** a current-tick Move or Push request has resolved rigid body output
- **AND** the request has no `BehaviorAcceptedClaimIntent` for `MotionSlot`
- **WHEN** movement contribution production and Movement Contribution Reducer run
- **THEN** absence of that default motion claim does not by itself prevent movement contribution or reduction generation

#### Scenario: Own old cells do not block rigid displacement
- **GIVEN** a Movement reduction target cell is currently occupied by another member of the same resolved body
- **WHEN** Movement Core solve checks blockers
- **THEN** that old cell occupancy does not block the plan

#### Scenario: External blocker blocks rigid displacement
- **GIVEN** a Movement reduction target cell contains an available external non-pushable blocker
- **WHEN** Movement Core solve checks blockers
- **THEN** no displacement plan is accepted for commit
- **AND** affected source requests receive `BehaviorRequestTerminal` with blocked result kind

#### Scenario: Validation rule does not include advanced movement
- **WHEN** Movement Contribution Reducer v0 is implemented
- **THEN** it does not implement AtomicPushChain
- **AND** it does not implement rebound
- **AND** it does not implement rope constraints
- **AND** it does not implement rotate
- **AND** it does not implement GameplayEffect, Attribute, Tag, or ActiveEffect systems

### Requirement: Future Complex Rules Use Plan Context
Future push, rebound, rope, rotate, damage, tag, attribute, GE, and relation rules SHALL extend the unified plan context or approved downstream request flow rather than creating separate submission or commit paths. Ready-tick cross-tick propagation SHALL create standard downstream behavior requests instead of storing future-tick authority inside the current plan.

#### Scenario: Future movement interactions aggregate through plan context
- **WHEN** future push, rebound, rope, or rotate rules produce consequences for the current request
- **THEN** they append effects, conflict keys, constraint results, or diagnostics to the unified plan context
- **AND** they do not directly submit independent plans to commit

#### Scenario: Future GE interactions require approved effect boundary
- **WHEN** future GE or effect rules need to grant tags, modify attributes, or apply duration effects
- **THEN** they use an approved Effect / GE boundary introduced by a separate OpenSpec change
- **AND** they do not write authoritative tag, attribute, or effect facts from the current module-boundary refactor

#### Scenario: Future rule recursion is bounded
- **WHEN** future rules need same-request recursive interactions such as atomic push chains or rope pulls
- **THEN** they SHALL use explicit resolve budget, maximum depth, visited state, and deterministic rule order
- **AND** they SHALL NOT form direct rule-to-rule call chains that bypass plan aggregation

#### Scenario: Ready-tick push does not store downstream displacement in current plan
- **GIVEN** move or push consequence resolve chooses ready-tick push propagation
- **WHEN** it creates a downstream push request
- **THEN** the current request's plan does not include downstream push displacement effects
- **AND** downstream movement is resolved by the downstream request when it reaches its ready tick

#### Scenario: Current request plan remains current tick only
- **GIVEN** a consequence plan is created during tick T
- **WHEN** commit evaluates that plan
- **THEN** it commits only accepted effects that belong to the current request and tick
- **AND** it does not commit future downstream request effects from the same plan

### Requirement: Typed Reducers Before Final Plan Arbitration
Behavior Consequence Plan SHALL allow typed reducers, such as Movement Contribution Reducer, to merge same-type inputs before final consequence plans are submitted to Plan Arbitration.

#### Scenario: Movement inputs are merged before plan conflict keys
- **GIVEN** multiple movement contributions affect the same movement subject in the same tick
- **WHEN** Movement Contribution Reducer resolves them into a reduction
- **THEN** final grid displacement conflict keys are generated only from the reduction result
- **AND** Plan Arbitration does not need to inspect raw movement contributions

#### Scenario: Non-movement aggregation requires separate approval
- **WHEN** Attribute, Tag, ActiveGameplayEffect, Damage, Relation, or Destroy aggregation is needed
- **THEN** it SHALL be introduced by a separate approved OpenSpec change
- **AND** the Movement Contribution Reducer change does not create a generic reducer framework for those domains

### Requirement: Consequence Module Input Contract
Behavior Consequence modules SHALL read only approved current-tick inputs when producing non-authoritative consequences.

Approved inputs SHALL include `BehaviorRequest`, request stage filters, `BehaviorResolveResult(Succeeded)`, approved resolver output components, optional `BehaviorAcceptedClaimIntent` for request types that declared explicit claim resources, current `SimulationTick`, approved Domain facts, and approved derived read views. Concrete modules SHALL NOT depend on upstream concrete system instances or hidden queues.

#### Scenario: Module reads standard request and resolver output
- **GIVEN** a behavior request is ready for Consequence Resolve
- **AND** resolver output required by a concrete module is available
- **WHEN** the module runs
- **THEN** it reads the request and resolver output through ECS components or buffers
- **AND** it does not call the concrete resolver system that produced them

#### Scenario: Module may require explicit claim only when declared
- **GIVEN** a request type declares explicit claim resources
- **WHEN** its Consequence module processes the request
- **THEN** it may require `BehaviorAcceptedClaimIntent`
- **AND** request types without explicit claim resources are not rejected solely for missing accepted claim intent

#### Scenario: Future derived views are read-only inputs
- **GIVEN** a future module reads approved derived views such as GE tag or modifier views
- **WHEN** it produces a consequence
- **THEN** those views are treated as read-only inputs
- **AND** the module does not mutate the source authority behind those views

### Requirement: Consequence Module Output Contract
Behavior Consequence modules SHALL emit only approved non-authoritative outputs and terminal outcomes.

Approved outputs SHALL include typed reducer inputs, typed reducer outcomes, `BehaviorConsequencePlan`, typed plan effects, `BehaviorPlanConflictKey`, `BehaviorConsequencePlanSource`, approved downstream `BehaviorRequest`, `BehaviorRequestTerminal`, and request-owned diagnostic Trace. Final `BehaviorResult` creation SHALL remain owned by request-result lifecycle.

#### Scenario: Module emits plan through shared plan contract
- **GIVEN** a concrete module resolves a valid request into a current-tick consequence
- **WHEN** the consequence can become a proposed plan
- **THEN** the module writes `BehaviorConsequencePlan`
- **AND** it writes typed plan effects and conflict keys required by Plan Arbitration
- **AND** it does not submit a private plan directly to Commit

#### Scenario: Module emits terminal through lifecycle path
- **GIVEN** a concrete module cannot produce a valid consequence
- **WHEN** it rejects, blocks, or fails the request
- **THEN** it writes `BehaviorRequestTerminal`
- **AND** it does not create `BehaviorResult`
- **AND** request-result lifecycle remains responsible for final result emission

#### Scenario: Module may emit downstream request
- **GIVEN** a concrete module needs cross-tick propagation
- **WHEN** it schedules downstream work
- **THEN** it creates an approved downstream `BehaviorRequest`
- **AND** the downstream request must pass through the standard request, resolver, consequence, plan, commit, and result lifecycle stages
- **AND** the current plan does not store downstream authoritative effects

### Requirement: Consequence Module Authority Boundary
Behavior Consequence modules SHALL NOT write authoritative world facts or bypass shared behavior stages.

They SHALL NOT write `GridPosition`, `TreeChild`, `GraphEdge`, `BodyMember`, `BodySourceTag<TScope>`, `BodyDirtyTag<TScope>`, `PendingDestroy`, `DestroyRequest`, `BehaviorResult`, `BehaviorRuntime` state, transient event entities, Presentation views or cues, `ActiveGameplayEffect`, `OwnedGameplayTag`, or `GameplayModifierAggregate` unless a separate approved capability explicitly assigns that authority.

#### Scenario: Module does not write authority facts
- **GIVEN** a concrete Consequence module processes a ready request
- **WHEN** it emits a consequence, downstream request, or terminal
- **THEN** it does not write Grid, Tree, Graph, Body, Destroy, BehaviorRuntime, BehaviorResult, GE, transient event, or Presentation authority facts

#### Scenario: Commit remains the authority writer for grid displacement
- **GIVEN** a Consequence module emits a grid displacement plan
- **WHEN** the plan later succeeds
- **THEN** `GridPosition` is written only by Commit
- **AND** the module itself does not mutate `GridPosition`

#### Scenario: GE authority remains outside Consequence
- **GIVEN** a future Consequence module needs to apply a Gameplay Effect
- **WHEN** it produces intent for that work
- **THEN** it uses an approved GE boundary introduced by a separate OpenSpec change
- **AND** it does not create or mutate `ActiveGameplayEffect` directly

### Requirement: Consequence Typed Reducer Boundary
Typed reducers inside Consequence Resolve SHALL be domain-specific input reducers, not a generic aggregation framework.

Movement Contribution Reducer SHALL remain a Movement business-family reducer. Attribute, Tag, Damage, Relation, Destroy, or GE aggregation SHALL require separate approved typed reducers or authority boundaries.

#### Scenario: Movement reducer handles movement inputs only
- **WHEN** Movement Contribution Reducer processes current-tick inputs
- **THEN** it reads movement contributions and writes movement reductions or outcomes
- **AND** it does not aggregate GE modifiers, gameplay tags, damage, relation intents, or destroy requests

#### Scenario: New aggregation domain requires explicit approval
- **WHEN** a future module needs Attribute, Tag, Damage, Relation, Destroy, or GE aggregation
- **THEN** it introduces an explicit typed reducer, typed effect, or authority boundary through a separate approved change
- **AND** it does not reuse Movement Contribution Reducer as a generic aggregator

### Requirement: 最终对象效果仲裁边界
行为 final plan arbitration MUST 覆盖作用到同一权威对象、同一权威事实或同一排他 final effect key 的最终效果冲突与共存规则，包括来自不同行为模块的效果。具体模块在产出 final effect 之后，不得私下决定跨模块最终 winner。

#### Scenario: 跨模块 final effect 使用冲突键
- **GIVEN** 两个模块在同一 tick 产出 final effect
- **AND** 这两个 effect 指向同一权威对象、同一权威事实或同一排他 final effect key
- **WHEN** 这些 effect 可能冲突，或需要确定性的共存选择
- **THEN** 它们必须携带显式 plan conflict key，或已批准的等价 final arbitration key
- **AND** 最终接受或拒绝必须在 Commit 前由 Plan Arbitration 或已批准的最终仲裁边界决定

#### Scenario: Module reducer 只处理同域输入
- **GIVEN** 多个输入属于同一个 module domain，例如 movement contribution 或 damage contribution
- **WHEN** 该 domain 有已批准 reducer 或 solver
- **THEN** module reducer 或 solver 可以在 final plan 创建前合并、抵消、夹取、叠加或拒绝这些同域输入
- **AND** 它不得私下决定自己与无关模块 final effect 之间的冲突

#### Scenario: 同一对象多行为效果不隐藏在单个模块里
- **GIVEN** 同一个对象在同一 tick 收到不同 behavior family 的 final effect
- **WHEN** 这些 effect 包括 move、rotate、destroy、damage、tag、attribute、relation 或未来已批准效果
- **THEN** 冲突或共存决策必须通过 final plan conflict key、effect key、authority fact key 或已批准等价键表达
- **AND** 该决策不得依赖具体行为名、module query 顺序或某个模块独占该对象的所有权

#### Scenario: Commit 只写已接受 final effect
- **GIVEN** final arbitration 已经接受和拒绝 plans 或 effects
- **WHEN** Commit 运行
- **THEN** Commit 只为已接受且属于自己已批准 authority boundary 的 final effect 写权威事实
- **AND** 被拒绝或未完成仲裁的 final effect 不得写权威事实

### Requirement: 聚合点职责分类
行为管线聚合 MUST 按职责分类：Claim Arbitration 处理显式执行资源，Module Reducer / Solver 处理同域输入，Plan Arbitration 处理最终对象 / 事实冲突，Commit 处理权威写入。

#### Scenario: Claim 不合并行为效果
- **WHEN** request 声明显式执行资源
- **THEN** Claim Arbitration 可以接受或拒绝这些 resource claim
- **AND** 它不得合并 movement vector、叠加 damage、选择最终对象效果 winner 或写事实

#### Scenario: Module reducer 不拥有最终跨域冲突
- **WHEN** 一个模块聚合自己的 typed input
- **THEN** 它可以产出该 module domain 的 final plan 或 typed final effect
- **AND** 与其他模块 final effect 的跨域冲突必须留给 Plan Arbitration 或已批准的最终仲裁边界

#### Scenario: Plan arbitration 不聚合原始 module input
- **WHEN** final plan 到达 Plan Arbitration
- **THEN** Plan Arbitration 读取 final plan metadata、conflict key、priority、stable sort data、request id、plan id 和已批准 final arbitration key
- **AND** 它不得读取原始 module contribution buffer 来执行模块专属 reducer

### Requirement: Two-Level Consequence Aggregation Boundary
Behavior Consequence processing SHALL preserve two distinct aggregation levels: typed module reducer / solver aggregation for same-domain inputs on the same action subject, and unified final plan aggregation through Plan Arbitration and Commit for cross-object or cross-module authoritative effects.

#### Scenario: Module reducer aggregates same subject inputs first
- **GIVEN** multiple configured or runtime-created inputs affect the same action subject in the same typed module domain
- **WHEN** that module has an approved reducer or solver
- **THEN** those inputs are reduced or solved by the module before final plan effects are submitted
- **AND** Plan Arbitration does not inspect raw module inputs to perform that reduction

#### Scenario: Final effects aggregate through plan arbitration
- **GIVEN** one or more modules produce final typed effects for the current tick
- **WHEN** those effects can write or reserve authoritative facts
- **THEN** they are appended to unified consequence plans with conflict keys
- **AND** Plan Arbitration decides accepted and rejected plans across objects and modules
- **AND** Commit writes authoritative facts only from accepted plans

#### Scenario: Config cannot bypass either aggregation level
- **GIVEN** behavior configuration describes a request or module input
- **WHEN** that input can produce a consequence
- **THEN** it must pass through the approved module reducer / solver when that module requires one
- **AND** any final authoritative effect must pass through Plan Arbitration and Commit
- **AND** configuration does not directly write final facts or private commit output

### Requirement: Configured Consequences Use Typed Plan Outputs
Configured behavior consequences SHALL reach authoritative state only through typed non-authoritative plan outputs, conflict keys, arbitration, and approved Commit systems. Configuration SHALL NOT create a separate plan submission path or direct fact write path.

#### Scenario: Configured movement still produces final grid plan
- **GIVEN** a configured behavior step results in movement-capable request input
- **WHEN** the movement module resolves that input as movable
- **THEN** it produces `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, and `BehaviorPlanConflictKey`
- **AND** Plan Arbitration and Commit remain responsible for final acceptance and `GridPosition` writes

#### Scenario: Future configured effect uses approved typed effect
- **WHEN** future configured behavior produces Damage, Tag, Attribute, Relation, Destroy, or GE-like consequences
- **THEN** those consequences require approved typed plan effects, conflict keys, reducers, or Commit boundaries
- **AND** they do not reuse Movement Contribution Reducer as a generic aggregator
- **AND** they do not write authority facts directly from configuration

#### Scenario: Arbitration ignores configuration order
- **GIVEN** two configured behavior flows produce conflicting final plans
- **WHEN** Plan Arbitration chooses a winner
- **THEN** it uses conflict keys, priority, stable sort data, request id, and plan id
- **AND** it does not choose winners from behavior configuration list order
- **AND** it does not compare concrete behavior names such as Move, Push, Rebound, Rope, Rotate, Damage, or Tag

