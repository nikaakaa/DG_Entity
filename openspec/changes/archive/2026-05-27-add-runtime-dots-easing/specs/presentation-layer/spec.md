## ADDED Requirements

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
