## ADDED Requirements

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
