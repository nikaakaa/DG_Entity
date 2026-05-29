# runtime-folder-layout Specification

## Purpose
TBD - created by archiving change refactor-runtime-folder-by-layer. Update Purpose after archive.
## Requirements
### Requirement: Runtime Folder Top-Level Boundaries

杩愯鏃朵唬鐮佺洰褰?SHALL 鍏堟寜瑁呰浇 / 缂栬瘧杈圭晫鍒掑垎锛屽啀鎸夐」鐩鍩熷眰鍒掑垎锛岃€屼笉鏄厛鎸?DOTS 瀹炵幇褰㈡€佸垝鍒嗐€?
#### Scenario: AOT runtime exposes layer directories first

- **GIVEN** 寮€鍙戣€呮祻瑙?`Client/DG_ECS_Client/Assets/Game/Runtime/AOT`
- **WHEN** 浠栦滑鏌ョ湅 AOT 杩愯鏃朵唬鐮佺殑椤跺眰鐩綍
- **THEN** 浠栦滑鑳界洿鎺ョ湅鍒?`Infrastructure`銆乣Domain`銆乣Service`銆乣Presentation` 鍥涘眰鐩綍
- **AND** 涓嶉渶瑕佸厛杩涘叆 `ECS/Component` 鎴?`ECS/System` 鎵嶈兘鍒ゆ柇妯″潡鎵€灞為鍩熷眰

#### Scenario: DOTS implementation shape is nested inside modules

- **GIVEN** 涓€涓?AOT 杩愯鏃舵ā鍧楅渶瑕佸悓鏃跺寘鍚?ECS component 鍜?ECS system
- **WHEN** 璇ユā鍧楀湪鐩綍涓〃杈句唬鐮佺粨鏋?- **THEN** `Components` 鍜?`Systems` 鐩綍浣嶄簬璇ラ鍩熸ā鍧楀唴閮?- **AND** `Component`銆乣System`銆乣Authoring`銆乣Baker` 涓嶄綔涓?AOT 杩愯鏃朵唬鐮佺殑绗竴灞備笟鍔″垎绫?

### Requirement: AOT Folder Refactor Preserves Runtime Semantics

AOT 鐩綍閲嶆瀯 SHALL preserve existing runtime behavior, assembly identity, ECS system ordering, and authority boundaries.

#### Scenario: Code move does not change ECS behavior

- **GIVEN** AOT ECS 鏂囦欢琚Щ鍔ㄥ埌鏂扮殑鍥涘眰鐩綍缁撴瀯
- **WHEN** Unity 缂栬瘧骞惰繍琛?EditMode 娴嬭瘯
- **THEN** 鐜版湁 ECS component shape銆乻ystem group銆乽pdate ordering 鍜?namespace 璇箟淇濇寔涓嶅彉
- **AND** 娴嬭瘯缁撴灉涓庣洰褰曡縼绉诲墠涓€鑷?
#### Scenario: Assembly identity remains stable

- **GIVEN** `DG_ECS_Client.ECS` 绋嬪簭闆嗗唴鐨勬枃浠惰杩佺Щ
- **WHEN** Unity 瑙ｆ瀽 asmdef 鍜屾祴璇曠▼搴忛泦寮曠敤
- **THEN** `DG_ECS_Client.ECS` 绋嬪簭闆?name 淇濇寔涓嶅彉
- **AND** EditMode 娴嬭瘯绋嬪簭闆嗕粛鑳藉紩鐢ㄨ繍琛屾椂浠ｇ爜

#### Scenario: Refactor does not create split authority path

- **GIVEN** 鐩綍閲嶆瀯瀹屾垚
- **WHEN** 妫€鏌?Tick銆丒ntityLifecycle銆丅ehavior Resolver銆丄rbitration銆丆ommit 鍜?Presentation 鐨勮皟鐢ㄨ竟鐣?- **THEN** 娌℃湁鏂板 EventBus銆佽姹傚叆鍙ｃ€丷esolver銆丆ommit銆丳resentation proxy 鎴?Domain 鏉冨▉浜嬪疄鍐欏叆璺緞
- **AND** Presentation 浠嶇劧鍙浜嬪疄鍜?cue锛屼笉鍐?Domain 鏉冨▉浜嬪疄

### Requirement: HotUpdate Boundary Is Reserved Without Authority Bypass

HotUpdate SHALL be represented as a separate future loading boundary, but it MUST NOT bypass AOT authority pipelines or introduce unapproved ECS execution paths.

#### Scenario: HotUpdate provides data rather than authoritative writes

- **GIVEN** 鏈潵 HotUpdate 鎻愪緵琛屼负閰嶇疆銆佽鍒欒〃銆乂M 鎸囦护鏁版嵁鎴栬〃鐜伴厤缃?- **WHEN** 杩欎簺鏁版嵁褰卞搷杩愯鏃惰涓?- **THEN** 鏈€缁堟潈濞佷簨瀹炲啓鍏ヤ粛閫氳繃 AOT 涓凡鎵瑰噯鐨?Request銆丷esolver銆丄rbitration銆丆ommit 鍜?Domain Fact 閾捐矾瀹屾垚
- **AND** HotUpdate 涓嶇洿鎺ュ啓 Domain 鏉冨▉浜嬪疄

#### Scenario: HotUpdate ECS path requires separate approval

- **GIVEN** 鏈変汉甯屾湜鍦?HotUpdate 涓嬫柊澧?ECS system銆佷簨瀹炵粍浠躲€佸疄浣撻攢姣佸叆鍙ｆ垨 Presentation proxy
- **WHEN** 璇ヨ兘鍔涗細鏀瑰彉鎵ц璺緞鎴栨潈濞佷簨瀹炴潵婧?- **THEN** 蹇呴』鍏堝垱寤哄苟鎵瑰噯鍗曠嫭鐨?OpenSpec change
- **AND** 涓嶈兘鎶婅鑳藉姏娣峰叆鐩綍閲嶆瀯瀹炴柦

### Requirement: Path Documentation Tracks Folder Layout

Path and Goal documentation SHALL reflect the approved folder layout and preserve bidirectional dependency links after implementation.

#### Scenario: Path documents point to migrated files

- **GIVEN** AOT 鏂囦欢瀹屾垚鐩綍杩佺Щ
- **WHEN** 寮€鍙戣€呴槄璇荤浉鍏?Path 鏂囨。
- **THEN** 鏂囨。涓殑褰撳墠浠ｇ爜璺緞鎸囧悜鏂扮殑 `Runtime/AOT/{Infrastructure,Domain,Service,Presentation}` 缁撴瀯
- **AND** 涓嶅啀鎶?`Runtime/AOT/ECS/{Component,System,Authoring,Baker}` 浣滀负褰撳墠瀹炵幇璺緞

#### Scenario: Dependency links remain bidirectional

- **GIVEN** 鐩綍杩佺Щ淇敼浜嗕竴涓垨澶氫釜 Path 鏂囨。
- **WHEN** 杩愯 Path dependency checker
- **THEN** 姣忎釜 `渚濊禆浜嗚皝` 鍜?`琚皝渚濊禆` 閾炬帴閮戒繚鎸佸弻鍚戜竴鑷?- **AND** 涓嶅瓨鍦ㄧ己澶辨枃浠躲€佺浉瀵硅矾寰勬垨鍗曞悜閾炬帴閿欒

### Requirement: Behavior Pipeline Modules Folder Layout
Behavior Service runtime code SHALL distinguish stable pipeline code from concrete behavior modules in folder layout. Stable behavior stage contracts and systems SHALL live under `Service/Behavior/Pipeline`, while concrete behavior-family adapters SHALL live under `Service/Behavior/Modules`. Concrete module adapters may use local subfolders such as `Request`, `Consequence`, `Presentation`, or `Debug` to describe the shared stage they plug into, but those subfolders SHALL NOT become private pipelines.

#### Scenario: Behavior folder exposes Pipeline and Modules
- **WHEN** developers inspect `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
- **THEN** they can identify `Pipeline` as the stable Behavior Service execution path
- **AND** they can identify `Modules` as the location for concrete behavior-family adapters

#### Scenario: Folder refactor preserves runtime semantics
- **WHEN** Behavior files are moved under `Pipeline` and `Modules`
- **THEN** ECS system order, TickPipeline authorization, component shape, assembly identity, and authority boundaries remain unchanged
- **AND** no new request entry, EventBus, Motion queue, Commit path, or ResultLifecycle path is introduced

#### Scenario: Modules do not fork the pipeline
- **WHEN** a concrete behavior module needs request declaration, consequence production, or presentation helper code
- **THEN** it may place adapter systems under its module folder
- **AND** those systems still run in the shared Behavior Pipeline system groups
- **AND** the module does not create private Commit, private ResultLifecycle, or private TickPipeline groups

#### Scenario: Pipeline folder does not host concrete request adapters
- **WHEN** a concrete request family such as MovePush, future Rotate, or future Rope defines request ids and typed inputs
- **THEN** those files live under `Service/Behavior/Modules/<Family>` or an approved concrete module subfolder
- **AND** they do not live under `Service/Behavior/Pipeline/Request/Core`

#### Scenario: Shared resolver helpers remain under Pipeline Resolver
- **WHEN** a helper only writes generic resolver marker / scope / edge filter contract components
- **THEN** it may live under `Service/Behavior/Pipeline/Resolver`
- **AND** it remains business agnostic and non-authoritative

### Requirement: Infrastructure Runtime Math Utilities
Shared runtime math utilities SHALL live under the Infrastructure layer when they are pure deterministic helpers, do not own gameplay facts, and can be reused by multiple higher layers.

#### Scenario: Easing library is placed in Infrastructure Math
- **WHEN** the DOTS easing library is implemented
- **THEN** its runtime code lives under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure/Math`
- **AND** higher layers may call it as a pure helper
- **AND** the helper does not create a new Domain, Service, Presentation, TickPipeline, or GameObject proxy path

#### Scenario: Math utility remains non-authoritative
- **GIVEN** a higher layer calls an Infrastructure math utility
- **WHEN** the helper returns a sampled numeric value
- **THEN** the helper does not read or write ECS world state
- **AND** Commit or concrete rule systems remain the only writers of authority facts

### Requirement: Behavior Module Folder Layout
Behavior Service runtime folders SHALL express approved module responsibilities for GA runtime, request processing, resolver, claim, consequence resolve, plan, commit, and result lifecycle without changing authority paths. Future GE / Effect support SHALL be documented as a reserved seam only and SHALL NOT create an empty runtime module in this change.

#### Scenario: Behavior folders reflect stage responsibilities
- **GIVEN** a developer inspects `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior`
- **WHEN** behavior modules have been migrated
- **THEN** claim candidate and claim arbitration code is found under a Claim module
- **AND** plan data and plan arbitration code is found under a Plan module
- **AND** rule / consequence resolve code is not the owner of plan winner selection

#### Scenario: Folder refactor preserves behavior
- **GIVEN** Behavior Service files are moved between module folders
- **WHEN** Unity compiles and EditMode tests run
- **THEN** ECS component shapes, system ordering, request lifecycle, resolver behavior, claim arbitration, plan arbitration, commit behavior, and result lifecycle remain behaviorally equivalent
- **AND** no new authority path is created

#### Scenario: Effect reservation does not implement GE
- **GIVEN** GE / Effect support is mentioned by this module boundary refactor
- **WHEN** the module boundary refactor is inspected
- **THEN** it contains no runtime facts, modifier application systems, duration ticking systems, empty Effect module folder, or authoritative tag / attribute writes
- **AND** GE implementation remains blocked on a separate OpenSpec change

### Requirement: Gameplay Tag Abstraction Folder Layout

Runtime folder layout SHALL separate shared GameplayTag abstractions, concrete gameplay marker catalogs, legacy compatibility facts, request input data, and debug input data by current consumer boundary rather than by a catch-all Ability folder.

#### Scenario: Shared gameplay tag abstractions are central
- **WHEN** developers inspect shared gameplay tag runtime code
- **THEN** `GameplayTagId`, owned tag view components, and exact tag query helpers are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Tag`
- **AND** this folder does not define concrete gameplay markers such as `BodySource.Rigid`, `Port.Right`, or `Movement.Pushable`

#### Scenario: Concrete marker catalogs live near consumers
- **WHEN** a concrete gameplay marker is defined
- **THEN** its catalog lives near the adapter or query that consumes it
- **AND** relation markers are not placed in GE core lifecycle folders
- **AND** movement markers are not placed in Relation folders

#### Scenario: Legacy ability component box is removed
- **WHEN** runtime component folder layout is inspected
- **THEN** `Domain/Ability/Components/AbilityComponents.cs` is not used as a mixed container for movement inputs, push compatibility tags, rope placeholders, facing facts, and debug player control source data
- **AND** each retained component is located under its approved consumer boundary

### Requirement: Gameplay Relation Adapter Folder Layout

Runtime folder layout SHALL place concrete gameplay-to-relation adapters under `Service/Gameplay/Relation` while keeping GE core lifecycle under `Service/Gameplay/Effect` and Relation authority under `Domain/Relation`.

#### Scenario: RigidBody relation adapter consumes source and edge markers
- **WHEN** developers inspect AOT runtime gameplay relation adapter files
- **THEN** rigid body source grant and upper-level edge marker consumer files are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody`
- **AND** they are not placed under `Domain/Relation/Body`
- **AND** they are not placed inside GE core lifecycle folders

#### Scenario: Port is not a separate relation layer
- **WHEN** port marker handling is organized
- **THEN** it remains inside the RigidBody relation adapter folder
- **AND** no parallel `Service/Gameplay/Relation/PortBridge` module is introduced
- **AND** port marker handling still submits Relation Protocol graph commands rather than writing Relation authority facts

#### Scenario: HealthBody relation adapter has its own scope folder
- **WHEN** health body source gameplay tags are organized
- **THEN** they are located under `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/HealthBody`
- **AND** they do not share the rigid body port catalog

#### Scenario: Movement semantics stay in Behavior Movement module
- **WHEN** movement gameplay tag and modifier reads are implemented
- **THEN** Movement semantic query files are located under `Service/Behavior/Modules/Movement/Semantics` or an equivalent Movement module subfolder
- **AND** concrete movement marker catalogs are located under that Movement semantics folder
- **AND** they are not placed under GE core lifecycle or Domain Relation folders

### Requirement: Ability Component Boundary Cleanup

Runtime folder layout SHALL place retained components from the legacy Ability component file under the module that owns their current semantics, while future-only concepts require separate approved changes before they become runtime authority.

#### Scenario: Move request input lives with MovePush
- **WHEN** `GridDirection` or `MoveDirection` is used for Move / Push
- **THEN** the data lives under the MovePush request module or an equivalent movement request input boundary
- **AND** it does not live in Behavior Request Core
- **AND** it does not live in a catch-all Domain Ability folder

#### Scenario: Pushable compatibility lives with Movement semantics
- **WHEN** legacy `PushableTag` is retained for migration compatibility
- **THEN** it lives under Movement semantics or an equivalent Movement compatibility boundary
- **AND** the long-term gameplay tag catalog remains `Movement.Pushable`
- **AND** direct movement business code reads pushability through `MovementCapabilityQuery`

#### Scenario: Player control source lives with debug input
- **WHEN** `PlayerControllerBodySource` is retained for Runtime World Editor or Debug PlayerControl
- **THEN** it lives under Presentation debug input or an equivalent debug-only input bridge boundary
- **AND** it is not represented as a Relation Body source
- **AND** it is not represented as formal Ability runtime state

#### Scenario: Future-only concepts do not remain in AbilityComponents
- **WHEN** `PushWeight`, `PushPower`, `RopeableTag`, `Facing`, or `FacingDirection` has no approved current consumer
- **THEN** the concept is removed from the mixed Ability component file or moved only with an approved owner boundary
- **AND** future rope, rotation, facing, or push parameter behavior requires its own OpenSpec change

