## ADDED Requirements

### Requirement: Incident Index Rebuild Compute Uses Burst Job

Relation Graph incident index rebuild SHALL separate ECS collection, Burst job incident record computation, and ECS buffer publication. The job SHALL compute endpoint incident records from sampled graph edge availability and SHALL NOT read or write Graph authority facts directly.

#### Scenario: Job computes endpoint incident records
- **GIVEN** collect stage has sampled available graph edges and endpoint availability
- **WHEN** the incident rebuild Burst job runs
- **THEN** it outputs one incident record for each valid edge endpoint
- **AND** it excludes edges or endpoints sampled as unavailable

#### Scenario: Graph system publishes job output
- **GIVEN** the incident rebuild job has completed
- **WHEN** the Graph incident index system applies the output
- **THEN** it clears stale incident buffers and writes `GraphIncidentEdge` records to endpoint buffers
- **AND** it clears `GraphIncidentIndexDirtyTag` through the existing dirty lifecycle

#### Scenario: Job does not mutate graph authority
- **WHEN** incident rebuild computation runs in a job
- **THEN** it does not create, destroy, retag, or modify `GraphEdge`
- **AND** Graph lifecycle and Relation Protocol remain the only approved graph fact write paths
