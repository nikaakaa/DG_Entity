## ADDED Requirements

### Requirement: Gameplay Effect Uses Contract Surface

Gameplay Effect SHALL expose its state changes to gameplay modules through approved contract surface commands, derived views, semantic queries, or adapters rather than requiring gameplay modules to depend on GE lifecycle internals.

#### Scenario: GE commands remain requests
- **WHEN** external gameplay code enters GE through the approved contract surface
- **THEN** it creates apply or remove request data
- **AND** GE lifecycle remains the only owner that creates or mutates `ActiveGameplayEffect`
- **AND** GE view rebuild remains the only owner that rebuilds `OwnedGameplayTag` and `GameplayModifierAggregate`

#### Scenario: GE core does not own concrete markers
- **WHEN** GE core lifecycle and provider code is inspected
- **THEN** it handles id-based granted tags and modifier channels
- **AND** concrete marker meanings such as Relation source, Port direction, Movement pushability, TranslationLocked, or Ropeable are owned by their consumer contract catalog
- **AND** GE core does not become a gameplay marker registry

#### Scenario: Gameplay modules use semantic queries
- **WHEN** a gameplay module needs GE-derived tag or modifier state
- **THEN** it reads through an approved semantic query, capability query, or adapter
- **AND** it does not compare concrete GE spec ids
- **AND** it does not scan active effect internals unless that module is an approved GE adapter or query implementation
