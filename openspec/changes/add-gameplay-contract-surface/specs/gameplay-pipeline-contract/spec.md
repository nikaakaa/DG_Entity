## ADDED Requirements

### Requirement: Gameplay Contract Surface Stage Placement

Gameplay Pipeline Contract SHALL place Gameplay Contract Surface as a thin public semantic surface over existing Request, State View, Adapter / Bridge, and Rule Module inputs. It SHALL NOT introduce a new gameplay pipeline stage or authority owner.

#### Scenario: Contract surface maps to existing stages
- **WHEN** Gameplay Contract Surface is documented against the pipeline contract
- **THEN** GE command helpers map to Request creation
- **AND** tag and modifier semantic queries map to State View reads
- **AND** Movement / Rope capability queries map to Rule Module approved inputs
- **AND** Relation semantic adapters map to Adapter / Bridge
- **AND** no new pipeline stage is introduced

#### Scenario: Contract surface cannot write authority facts
- **WHEN** contract surface code is used by gameplay modules
- **THEN** it does not write `GridPosition`
- **AND** it does not write `GraphEdge`
- **AND** it does not write `BodyMember`
- **AND** it does not write `BodySourceTag<TScope>`
- **AND** it does not write `ActiveGameplayEffect`
- **AND** it does not write Presentation authority state

#### Scenario: Future gameplay features choose an approved entry
- **WHEN** a future gameplay feature needs tags, modifiers, relation intent, movement capability, effect application, damage, cooldown, cost, or cue behavior
- **THEN** it first maps the feature to an approved contract surface entry and existing pipeline stage
- **AND** Attribute, Damage, Heal, Cost, Cooldown, and GameplayCue authority still require separate approved capabilities before implementation
