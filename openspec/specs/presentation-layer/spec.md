# presentation-layer Specification

## Purpose
瀹氫箟 ECS 琛ㄧ幇灞傜殑杈撳叆濂戠害銆乸refab catalog 鍜?materialization 杈圭晫锛屼繚璇佽〃鐜板眰鍙秷璐?presentation view / cue 涓庣儤鐒?prefab锛屼笉鍙嶅悜瑙ｉ噴鎴栧啓鍏?Domain 鏉冨▉浜嬪疄銆?
## Requirements
### Requirement: Presentation Input Contract
琛ㄧ幇杈撳叆 SHALL 閫氳繃 presentation view / cue 缁勪欢琛ㄨ揪锛涚涓€鐗堝厑璁?EditMode 娴嬭瘯鎴栬皟璇?bootstrap 鎵嬪姩鍒涘缓杩欎簺杈撳叆锛屽悗缁?Service / Behavior SHALL 澶嶇敤鍚屼竴缁勮緭鍏ョ粍浠躲€?
#### Scenario: Manual node presentation view is accepted
- **GIVEN** 娴嬭瘯鎵嬪姩鍒涘缓浜?`BehaviorPresentationNodeView`
- **AND** 瀛樺湪宸茬儤鐒欑殑 node presentation prefab
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺鏍规嵁璇?view 鍒涘缓鎴栨洿鏂?node presentation entity
- **AND** 绯荤粺涓嶈姹傜湡瀹?Behavior emission 绯荤粺瀛樺湪

#### Scenario: Presentation does not read domain structure
- **GIVEN** 涓栫晫涓瓨鍦?Tree銆丷elation Graph 鎴?Body 缁勪欢
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** Presentation 鍙鍙?presentation view / cue 鍜?prefab catalog
- **AND** Presentation 涓嶇洿鎺ラ亶鍘?Tree銆丷elation Graph 鎴?Body 鏉ョ敓鎴愯〃鐜拌涔?

### Requirement: ECS Presentation Materialization
Presentation 灞?SHALL 閫氳繃 ECS-to-ECS materialization 缁存姢琛ㄧ幇瀹炰綋锛屽苟 SHALL NOT 浣跨敤 GameObject proxy 琛ㄧず娓告垙瀹炰綋銆?
#### Scenario: Node presentation is materialized from view
- **GIVEN** 瀛樺湪 node presentation view
- **AND** 瀛樺湪宸茬儤鐒欑殑 node presentation prefab
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺鍒涘缓鎴栨洿鏂颁竴涓?presentation entity
- **AND** 璇?presentation entity 璁板綍瀹冪殑 source domain entity
- **AND** 璇?presentation entity 鐨勮〃鐜扮姸鎬佹潵鑷?presentation view

#### Scenario: Relation presentation is materialized from view
- **GIVEN** 瀛樺湪 relation presentation view
- **AND** 瀛樺湪宸茬儤鐒欑殑 relation presentation prefab
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺鍒涘缓鎴栨洿鏂颁竴涓?relation presentation entity
- **AND** 璇?presentation entity 鐨勮〃鐜扮姸鎬佹潵鑷?relation presentation view

#### Scenario: Presentation does not write domain facts
- **GIVEN** Presentation materialization 绯荤粺鏇存柊 node銆乺elation 鎴?scoped body debug presentation entity
- **WHEN** 鏇存柊瀹屾垚
- **THEN** `GridPosition`銆乀ree銆乣GraphEdge`銆乣BodyMember`銆丅ody 鍜?destroy request 绛?domain facts 涓嶄細琚?Presentation 灞傚啓鍏?

### Requirement: Presentation Prefab Catalog
琛ㄧ幇灞?SHALL 閫氳繃 Baker 鐑樼剻琛ㄧ幇 prefab catalog锛岃繍琛屾椂 SHALL 鍙疄渚嬪寲 ECS presentation prefab銆?
#### Scenario: Catalog provides node and relation prefabs
- **GIVEN** Authoring 涓厤缃簡 node presentation prefab 鍜?relation presentation prefab
- **WHEN** Baker 杩愯
- **THEN** 绯荤粺鐢熸垚 `PresentationPrefabCatalog`
- **AND** catalog 淇濆瓨 node 鍜?relation 鐨?ECS prefab entity 寮曠敤

#### Scenario: Runtime uses baked ECS prefab
- **GIVEN** `PresentationPrefabCatalog` 宸插瓨鍦?- **WHEN** Presentation materialization 绯荤粺闇€瑕佸垱寤烘柊鐨勮〃鐜板疄浣?- **THEN** 绯荤粺瀹炰緥鍖?catalog 涓殑 ECS prefab
- **AND** 绯荤粺涓嶄細璋冪敤 GameObject 瀹炰緥鍖栬矾寰?
#### Scenario: Runtime waits without catalog
- **GIVEN** presentation view 宸插瓨鍦?- **AND** `PresentationPrefabCatalog` 涓嶅瓨鍦?- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺涓嶄細鍒涘缓 GameObject proxy
- **AND** 绯荤粺涓嶄細鍒涘缓鐙珛娓叉煋璺緞

### Requirement: Entities Graphics Instancing Compatibility
琛ㄧ幇 prefab SHALL 浣跨敤 Entities Graphics 鍏煎鐨勫叡浜覆鏌撹祫婧愬舰鐘讹紝浠ヤ究鍚庣画 GPU instancing 鍙互澶嶇敤 Mesh 鍜?Material銆?
#### Scenario: Shared render resources are preserved
- **GIVEN** 澶氫釜 domain entity 浣跨敤鍚屼竴绉?node presentation prefab
- **WHEN** Presentation materialization 绯荤粺鍒涘缓澶氫釜 node presentation entity
- **THEN** 杩欎簺 presentation entity 澶嶇敤 prefab 涓婄儤鐒欑殑鍏变韩 Mesh 鍜?Material 閰嶇疆
- **AND** 鍗曞疄渚嬪樊寮傜敱 transform 鎴?presentation data 琛ㄨ揪

#### Scenario: Runtime does not duplicate materials per entity
- **GIVEN** 澶氫釜 presentation entity 琚垱寤?- **WHEN** 绯荤粺鏇存柊瀹冧滑鐨勮〃鐜扮姸鎬?- **THEN** 绯荤粺涓嶄細涓烘瘡涓疄渚嬭繍琛屾椂澶嶅埗鐙珛 Material

### Requirement: Structural Debug Presentation Views
`BehaviorPresentationRelationView` 鍜?`BehaviorPresentationBodyView<TScope>` SHALL 浣滀负缁撴瀯璋冭瘯琛ㄧ幇杈撳叆瀛樺湪锛涚涓€鐗?SHALL NOT 瑕佹眰 Presentation 鐩存帴璇诲彇 Relation facts 鏉ュ垱寤鸿繖浜?view銆?
#### Scenario: Relation presentation view is manually materialized
- **GIVEN** 娴嬭瘯鎵嬪姩鍒涘缓浜?`BehaviorPresentationRelationView`
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺鏍规嵁璇?view 鍒涘缓鎴栨洿鏂?relation presentation entity
- **AND** Presentation 涓嶇洿鎺ヨ鍙?`GraphEdge`

#### Scenario: Body presentation view is debug-only
- **GIVEN** 娴嬭瘯鎵嬪姩鍒涘缓浜?`BehaviorPresentationBodyView<TScope>`
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** 绯荤粺鎶婅 view 褰撲綔璋冭瘯琛ㄧ幇杈撳叆
- **AND** 璇?view 涓嶆垚涓鸿涓哄叆鍙ｆ垨鏉冨▉浜嬪疄

### Requirement: Presentation Event Cues
Presentation cue SHALL 琛ㄨ揪鐬椂琛ㄧ幇杈撳叆锛涚涓€鐗?SHALL 鏀寔鐢辨祴璇曟垨璋冭瘯 bootstrap 鎵嬪姩鍒涘缓 cue锛岀湡瀹?domain / behavior result bridge SHALL 鍚庣画鎺ュ叆鍚屼竴缁?cue銆?
#### Scenario: Displacement cue is consumed as presentation input
- **GIVEN** 瀛樺湪 `PresentationDisplacementCue`
- **WHEN** Presentation materialization 鎴?cue 娑堣垂绯荤粺鏇存柊
- **THEN** cue 鍙┍鍔ㄨ〃鐜板弽棣?- **AND** cue 涓嶆敼鍙橀暱鏈?node銆乺elation 鎴?scoped body debug 琛ㄧ幇鐘舵€?
#### Scenario: Destroy cue is consumed as presentation input
- **GIVEN** 瀛樺湪 `PresentationDestroyingCue` 鎴?`PresentationDestroyedCue`
- **WHEN** Presentation materialization 鎴?cue 娑堣垂绯荤粺鏇存柊
- **THEN** cue 鍙┍鍔ㄩ攢姣佽〃鐜板弽棣?- **AND** Presentation 涓嶇洿鎺ュ啓 `DestroyRequest` 鎴栭攢姣?Domain entity

#### Scenario: Cue does not become authority
- **GIVEN** 琛ㄧ幇 cue 宸插垱寤?- **WHEN** 鍚庣画 Presentation 绯荤粺鏇存柊
- **THEN** 闀挎湡琛ㄧ幇鐘舵€佷粛鐒剁敱 presentation view 鍐冲畾

### Requirement: Future Behavior Emission Boundary
鍚庣画 Service / Behavior 鍙戝皠绯荤粺 SHALL 澶嶇敤鏈?change 瀹氫箟鐨?presentation view / cue锛涜鍚庣画绯荤粺 SHALL NOT 瑕佹眰 Presentation 璇诲彇 Tree銆丷elation Graph 鎴?Body銆?
#### Scenario: Future behavior emission reuses the contract
- **GIVEN** 鍚庣画 Service / Behavior 宸茬粡鍩轰簬 Relation public facts 鐢熸垚 presentation view
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** Presentation 鎸夊悓涓€缁?view / cue materialize
- **AND** Presentation 涓嶉渶瑕佺煡閬撹繖浜?view 鏉ヨ嚜娴嬭瘯銆佽皟璇?bootstrap 鎴栫湡瀹?Behavior emission

### Requirement: UGUI Boundary
琛ㄧ幇灞?SHALL 涓嶅疄鐜?UGUI锛沀GUI 鍚庣画 SHALL 浣滀负鐙珛 UI 灞傝鍙?ECS 鐘舵€佹垨 UI 涓撶敤浜嬩欢銆?
#### Scenario: Entity presentation does not depend on UGUI
- **GIVEN** 娌℃湁浠讳綍 UGUI 绯荤粺瀛樺湪
- **WHEN** Presentation materialization 绯荤粺鏇存柊
- **THEN** ECS 瀹炰綋琛ㄧ幇浠嶅彲閫氳繃 presentation entity 缁存姢

### Requirement: Behavior Node Presentation Emission
Service / Behavior SHALL 鎻愪緵 node presentation emission 绯荤粺锛屾妸宸叉壒鍑嗙殑 public facts 杞崲鎴?`BehaviorPresentationNodeView`锛屼笖涓嶈姹?Presentation 璇诲彇 Domain 鎴?Behavior 鍐呴儴鐘舵€併€?
#### Scenario: Eligible grid entity emits node view
- **GIVEN** 涓€涓?entity 鎷ユ湁 `GridPosition`銆乣GridPresenceTag` 鍜?`StableEntityId`
- **AND** `EntityLifecycle.CanUse` 瀵硅 entity 杩斿洖 true
- **WHEN** node presentation emission 绯荤粺鍦ㄦ巿鏉?tick 涓洿鏂?- **THEN** source entity 鎷ユ湁 `BehaviorPresentationNodeView`
- **AND** 璇?view 璁板綍 source entity銆乬rid position銆乻table id 鍜屽綋鍓?tick

#### Scenario: Node view updates from changed grid position
- **GIVEN** 涓€涓鍚堟潯浠剁殑 source entity 宸茬粡鎷ユ湁 `BehaviorPresentationNodeView`
- **AND** 瀹冪殑 `GridPosition` 宸查€氳繃鎺堟潈浜嬪疄鍐欏叆鑰呮敼鍙?- **WHEN** node presentation emission 绯荤粺鍦ㄦ巿鏉?tick 涓洿鏂?- **THEN** 宸叉湁 view 鏍规嵁褰撳墠 `GridPosition` 鏇存柊
- **AND** emission 绯荤粺涓嶅垱寤?presentation entity

#### Scenario: Ineligible source does not emit node view
- **GIVEN** 涓€涓?entity 缂哄皯 `GridPresenceTag` 鎴?`StableEntityId`
- **WHEN** node presentation emission 绯荤粺鏇存柊
- **THEN** 璇?entity 涓嶄細鑾峰緱 `BehaviorPresentationNodeView`

#### Scenario: Pending destroy source does not keep node view
- **GIVEN** 涓€涓?entity 鎷ユ湁 `BehaviorPresentationNodeView`
- **AND** `EntityLifecycle.CanUse` 鍒ゅ畾璇?entity 宸蹭笉鍙敤
- **WHEN** node presentation emission 绯荤粺鍦ㄦ巿鏉?tick 涓洿鏂?- **THEN** source entity 涓嶅啀鎷ユ湁 `BehaviorPresentationNodeView`

### Requirement: Behavior Node Emission Tick Boundary
Behavior node presentation emission SHALL 鍦ㄦ棦鏈?tick pipeline 鍐呰繍琛岋紝浣嶇疆鏅氫簬 Domain / Commit facts 鍙敤涔嬪悗锛屾棭浜?Presentation materialization 娑堣垂 view 涔嬪墠銆?
#### Scenario: Emission waits without authorized tick
- **GIVEN** 涓€涓鍚堟潯浠剁殑 grid entity 瀛樺湪
- **AND** 褰撳墠 `TickPipelineEvent.Flags` 涓嶅寘鍚?`ActiveGameplay`銆乣Commit` 鎴?`Cleanup`
- **WHEN** node presentation emission 绯荤粺鏇存柊
- **THEN** 涓嶅垱寤烘垨鏇存柊 `BehaviorPresentationNodeView`

#### Scenario: Emission precedes materialization
- **GIVEN** 涓€涓鍚堟潯浠剁殑 grid entity 瀛樺湪
- **AND** node presentation prefab catalog 瀛樺湪
- **WHEN** 涓€涓?tick 渚濇杩愯 node presentation emission 鍜?Presentation materialization
- **THEN** node presentation emission 鍦?Presentation materialization 璇诲彇涔嬪墠鍐欏叆 `BehaviorPresentationNodeView`
- **AND** Presentation materialization 鍙互鍦ㄥ悓涓€ tick 鍒涘缓鎴栨洿鏂?node presentation entity

### Requirement: Behavior Node Emission Preserves Authority Boundaries
Behavior node presentation emission SHALL 鍙啓 presentation input state锛屽苟 SHALL NOT 鎴愪负 Domain fact writer銆乥ehavior result producer 鎴?rendering path銆?
#### Scenario: Emission does not write authority facts
- **GIVEN** node presentation emission 绯荤粺鏇存柊绗﹀悎鏉′欢鍜屼笉绗﹀悎鏉′欢鐨?entities
- **WHEN** 鏇存柊瀹屾垚
- **THEN** 瀹冩病鏈夊啓鍏?`GridPosition`銆乀ree銆乣GraphEdge`銆乣BodyMember`銆丅ody銆乣DestroyRequest`銆乣PendingDestroy`銆丟ameplayTag authority facts銆乣BehaviorResult` 鎴?`BehaviorRequestTerminal`

#### Scenario: Presentation remains view-only
- **GIVEN** `BehaviorPresentationNodeView` 鐢?Behavior node presentation emission 鍒涘缓
- **WHEN** Presentation materialization 鏇存柊
- **THEN** Presentation 浠嶇劧鍙鍙?presentation view / cue 鍜?prefab catalog
- **AND** Presentation 涓嶉渶瑕佺煡閬?view 鏉ヨ嚜娴嬭瘯銆乨ebug bootstrap 杩樻槸鐪熷疄 Behavior node presentation emission

### Requirement: Runtime DOTS Easing Consumption
Presentation SHALL consume the shared runtime DOTS easing function library for presentation-only animation sampling without depending on DOTween, GameObject animation components, managed curve assets, or runtime ECS world access.

#### Scenario: Easing evaluates as a pure numeric function
- **GIVEN** Presentation or a presentation test provides an easing kind, easing mode, and normalized progress value
- **WHEN** the easing library evaluates the value
- **THEN** it returns a deterministic `float`
- **AND** it does not create, read, or modify ECS entities, components, buffers, `GridPosition`, `LocalTransform`, `SimulationTick`, or `TickPipelineEvent`

#### Scenario: Easing is DOTS friendly
- **WHEN** developers inspect Presentation animation sampling code
- **THEN** the API uses unmanaged enum selectors and static numeric functions
- **AND** it does not require DOTween, `AnimationCurve`, delegates, lambdas, `MonoBehaviour`, or GameObject proxy state

#### Scenario: Progress is clamped for stable sampling
- **GIVEN** progress is less than 0 or greater than 1
- **WHEN** the easing library evaluates the value
- **THEN** progress is clamped to the `[0, 1]` interval before sampling
- **AND** endpoint results remain stable

#### Scenario: Common easing families are available
- **WHEN** presentation animation code requests a supported easing kind and mode
- **THEN** Linear, Quad, Cubic, Quart, Quint, Sine, Expo, Circ, and Back curves can be evaluated
- **AND** In, Out, and InOut modes are available where the curve kind supports them

#### Scenario: Easing does not become authority
- **GIVEN** a future presentation interpolation system uses the easing library
- **WHEN** the visual pose is sampled between two presentation states
- **THEN** easing output affects only presentation-side visual sampling
- **AND** Domain facts and Service decisions remain owned by their approved systems

### Requirement: Presentation Body Animation Input
Presentation SHALL accept explicit body motion cues as presentation-only animation input for body-level translate and rebound playback.

#### Scenario: Translate cue carries explicit members
- **GIVEN** a body movement has produced approved presentation animation input
- **WHEN** the input is inspected
- **THEN** it identifies the motion kind as `Translate`
- **AND** it carries explicit member source entities and from / to grid cells
- **AND** it carries a start tick and end tick or equivalent tick window
- **AND** Presentation does not scan `BodyMember`, `GraphEdge`, or `GridSpatialIndex` to infer missing members

#### Scenario: Rebound cue carries explicit members
- **GIVEN** a body movement is blocked by an obstacle or pushable blocker
- **WHEN** the input is inspected
- **THEN** it identifies the motion kind as `Rebound`
- **AND** it carries explicit member source entities, original grid cells, and cardinal rebound direction
- **AND** its playback duration is derived from configurable rebound duration ticks
- **AND** it does not claim that authoritative movement succeeded

#### Scenario: Body motion cue is not authority
- **GIVEN** a body motion cue exists
- **WHEN** Presentation animation consumes it
- **THEN** the cue does not replace `GridPosition`, `BodyMember`, `GraphEdge`, `TreeChild`, `BehaviorConsequencePlan`, or `BehaviorResult`

### Requirement: Presentation Body Animation Bridge
Service / Behavior SHALL project approved movement outcomes into Presentation body motion cues through a narrow presentation bridge rather than letting Presentation read movement reducer, solve, plan, or commit internals directly.

#### Scenario: Successful commit projects translate cue
- **GIVEN** an accepted grid displacement plan has been committed successfully
- **WHEN** the presentation bridge runs
- **THEN** it may create one `Translate` body motion cue for the affected body or plan group
- **AND** the cue contains the member movement data needed for Presentation playback
- **AND** the bridge does not write `GridPosition` or alter plan status

#### Scenario: Blocked obstacle projects rebound cue
- **GIVEN** movement solve reports `BlockedByObstacle`
- **WHEN** the presentation bridge runs
- **THEN** it may create one `Rebound` body motion cue for the affected body
- **AND** it does not create a displacement plan
- **AND** it does not mark the request successful

#### Scenario: Blocked pushable projects rebound cue
- **GIVEN** movement solve reports `BlockedByPushable`
- **WHEN** the presentation bridge runs
- **THEN** it may create one `Rebound` body motion cue for the source body
- **AND** existing Move / Push handling may still create a ready-tick downstream `PushRequest`
- **AND** the rebound cue does not become downstream push authority

#### Scenario: Presentation stays decoupled from Service internals
- **WHEN** Presentation animation systems are inspected
- **THEN** they read Presentation cue / view components and presentation state only
- **AND** they do not read `BehaviorMovementContribution`, `BehaviorMovementReduction`, `BehaviorMovementSolveOutcome`, `BehaviorConsequencePlan`, `BehaviorGridDisplacementEffect`, or `BehaviorCommitApplied`

### Requirement: Presentation Body Animation Hierarchy
Presentation SHALL animate body-level motion by creating a presentation-only group root and attaching member presentation entities under that root for the duration of playback.

#### Scenario: Translate moves the group root
- **GIVEN** a `Translate` body motion cue with two or more members
- **WHEN** Presentation animation plays the cue
- **THEN** it creates a presentation-only animation root
- **AND** each member presentation entity keeps a local offset relative to that root
- **AND** root motion moves the visible body as one group

#### Scenario: Members remain relatively still during body movement
- **GIVEN** a body animation root is playing translate or rebound motion
- **WHEN** progress is sampled at any point during playback
- **THEN** the relative offset between member presentation entities remains stable except for explicitly configured future rotation or scale feedback

#### Scenario: Animation ownership prevents transform fights
- **GIVEN** a member presentation entity is owned by an active body animation root
- **WHEN** node materialization receives an updated node view for that member
- **THEN** materialization does not overwrite the member's active visual transform
- **AND** after animation ownership is released, materialization can align the member to the latest presentation state

#### Scenario: Body animation does not create GameObject proxy
- **WHEN** body animation root and member ownership are created
- **THEN** they are ECS presentation entities and components
- **AND** no GameObject proxy or DOTween dependency is required

### Requirement: Presentation Body Animation Timing
Presentation body animation SHALL derive playback seconds from configurable tick timing and cue tick windows rather than hard-coded duration constants.

#### Scenario: Translate duration is derived from cue ticks
- **GIVEN** a `Translate` body motion cue has start tick S and end tick E
- **AND** `PresentationBodyAnimationTimingConfig.SecondsPerTick` is configured
- **WHEN** Presentation animation starts playback
- **THEN** duration seconds equals at least one tick window multiplied by `SecondsPerTick`
- **AND** no hard-coded translate duration seconds are used by the sampler

#### Scenario: Translate fallback tick window is configurable
- **GIVEN** a committed movement plan has no more specific presentation tick window
- **AND** `PresentationBodyAnimationTimingConfig.TranslateDurationTicks` is configured
- **WHEN** the presentation bridge creates a `Translate` cue
- **THEN** the cue end tick is derived from the configured translate duration ticks
- **AND** the sampler still derives seconds from cue ticks and `SecondsPerTick`

#### Scenario: Rebound duration is configurable by ticks
- **GIVEN** a `Rebound` body motion cue is created for blocked movement
- **AND** `PresentationBodyAnimationTimingConfig.ReboundDurationTicks` and `SecondsPerTick` are configured
- **WHEN** Presentation animation starts playback
- **THEN** rebound duration seconds is derived from `ReboundDurationTicks * SecondsPerTick`
- **AND** no hard-coded rebound duration seconds are used by the sampler

#### Scenario: Rebound distance is configurable
- **GIVEN** `PresentationBodyAnimationTimingConfig.ReboundDistanceCells` is configured
- **WHEN** rebound root offset is sampled
- **THEN** the configured cell distance controls the maximum visual probe distance
- **AND** the sampler does not embed a fixed rebound distance

### Requirement: Presentation Body Rebound Playback
Presentation SHALL support rebound playback for blocked body motion by moving the animation root forward along the blocked direction and returning it to the original pose.

#### Scenario: Rebound returns to original pose
- **GIVEN** a `Rebound` body motion cue for a blocked movement
- **WHEN** playback completes
- **THEN** the animation root has returned to the original pose
- **AND** member presentation entities are released back to their original authoritative presentation positions
- **AND** `GridPosition` remains unchanged by Presentation

#### Scenario: Rebound uses shared sampler
- **WHEN** body rebound progress is sampled
- **THEN** the same body animation sampler used by translate playback computes the group root offset
- **AND** the sampler does not read ECS world state

### Requirement: Presentation Body Animation Reuse Boundary
The body animation module SHALL be reusable for future rotation by separating group ownership, member local pose, and root pose sampling from concrete Move / Push behavior.

#### Scenario: Rotation can reuse group ownership
- **GIVEN** future approved rotation playback is added
- **WHEN** it needs to animate a connected body
- **THEN** it can reuse the existing animation root and member local-pose ownership model
- **AND** it does not need Presentation to infer body members from Domain facts

#### Scenario: Module is not MovePush-specific
- **WHEN** body animation contracts are inspected
- **THEN** core animation components and sampler live under Presentation animation naming
- **AND** Move / Push-specific bridge code is kept outside the reusable animation core

