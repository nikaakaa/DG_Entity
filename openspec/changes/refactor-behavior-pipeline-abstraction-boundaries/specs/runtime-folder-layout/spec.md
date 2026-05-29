## ADDED Requirements
### Requirement: Behavior Pipeline Folder Ownership
Runtime folder layout SHALL keep Behavior Pipeline folders for stable shared stage contracts and keep concrete behavior family adapters under module-owned folders.

#### Scenario: Pipeline folder contains stable contracts only
- **WHEN** files under `Service/Behavior/Pipeline` are inspected
- **THEN** they may define shared runtime, request, resolver, claim, consequence plan, plan arbitration, commit stage, trace record, and result lifecycle contracts
- **AND** they do not own concrete MovePush, Movement/Grid, Rope, Rotate, Damage, Tag, Relation, or future behavior-family implementation details

#### Scenario: Module folder owns concrete stage adapters
- **WHEN** a concrete behavior family needs request declaration, typed input transfer, reducer input production, typed final effect writing, commit adapter, presentation bridge, or module trace ids
- **THEN** those files live under `Service/Behavior/Modules/<Family>` or another approved module-owned path
- **AND** they attach to shared behavior pipeline system groups rather than defining a private top-level pipeline

#### Scenario: StaticConfig folder owns generated metadata
- **WHEN** generated behavior catalogs or generated id lookup data are inspected
- **THEN** generated files live under `Service/Behavior/StaticConfig`
- **AND** Pipeline folders do not host generated table output

