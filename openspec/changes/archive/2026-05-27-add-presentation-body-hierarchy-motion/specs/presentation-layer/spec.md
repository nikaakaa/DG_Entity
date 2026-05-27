## ADDED Requirements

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
