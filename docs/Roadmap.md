# Captain's Log roadmap

The [Product Definition](ProductDefinition.md) establishes the milestone order and scope. Captain's Log is initially a historical reporting application. The primary output is a readable career narrative supported by statistics and expandable details. The approved product direction is C#/.NET console operation with self-contained HTML reports. The [Engineering Standards](EngineeringStandards.md) specify .NET 10 LTS. Detailed architecture and implementation require separate authorization.

## M0 — Journal Reader and Diagnostic Utility

Establish a reusable streaming journal reader and console diagnostics for eligibility, record validation, event counts, timestamp bounds, and representative inspection. See [M0 requirements](Requirements.md).

## M1 — Basic Chronicle

Assignment 007 implements M1A (career isolation, incremental persistence, gameplay days and offline reports) and M1B (travel, vessels and route details). See [requirements](Requirements.md). Other M1 domains remain pending separate authorization.

Produce a career overview and chronological gameplay-day entries. Show significant accomplishments, explicit milestones such as rank promotions, cumulative statistics, meaningful personal records where available, and expandable narratives, activity summaries, and supporting details. Preserve UTC timestamps internally. Journal files and gameplay sessions can cross day boundaries, and dates without meaningful activity have no empty daily entries. Extended gaps may receive brief, lighthearted treatment with durations grounded in recorded evidence.

Write readable narratives that reflect transitions and relevant vessel changes while aggregating routine activities. Narrative rules and vocabulary should be adjustable independently of ingestion, interpretation, and aggregation. Preserve the complete ordered system travel route, including repeat visits and available jump details, and distinguish total visits from unique systems. Separate estimated results, realized earnings, and game-confirmed credit. Keep observed-journal statistics distinct from game-reported lifetime totals and respect confirmed career boundaries. Remaining categories and their acceptance criteria await assignment.

Historical reporting distinguishes individual milestones, routine activities, activities with supporting detail, conditionally significant occurrences, contextual records, and deferred or irrelevant information. An event can support several outputs. Main-menu music can supply context. Other music, NPC chatter, and historical signal detections have no required chronicle presentation.

## M2 — Campaigns and Operations

Extend the chronicle to explain related activity across sessions or days. Candidate areas include military campaigns, construction, colonisation, community goals, exploration expeditions, Powerplay, and sustained commerce. Explain participants, factions, locations, vessels, contributions, duration, accomplishments, and outcomes where evidence supports them. Distinguish reconstruction from direct game observations. M1 should retain relevant approved historical information, and original journals can be reprocessed when campaign rules are introduced or change. [Assignment 012](Assignment012.md) covers initial colonisation claims and explicit Community Goals. [Assignment 012A](Assignment012A.md) refines daily grouping and goal lifecycles and adds optional friendly names for the v0.6.1-alpha candidate. Pattern-based recognition, including third-party projects, wars, BGS support and expeditions, awaits Assignment 013.

## Deferred enhancements

Individual fleet service histories, expanded personal records, communications history, additional historical analysis, Interesting Signals, exploration assistance, and real-time notifications remain deferred. M1's career overview can include meaningful available records within its approved scope. Historical signal detections need no permanent retention for a possible future current-environment module. Communications history is outside M0 and M1.
