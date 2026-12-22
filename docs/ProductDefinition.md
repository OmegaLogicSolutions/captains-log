# Assignment 004 — Functional Requirements and Product Definition

## 1. Assignment Objective

Establish the initial functional requirements, product scope, and development roadmap for Captain's Log.

The following product decisions have been established through discussion with the project owner and manual experimentation with Elite Dangerous.

Review these decisions against the existing project documentation, including:

- AGENTS.md
- docs/EngineeringStandards.md
- docs/JournalDiscovery.md
- docs/OpenQuestions.md

Assignment 004 covered requirements and documentation. Assignment 006 subsequently authorized M0 implementation under the revised scope.

## 2. Product Vision

Captain's Log reconstructs a Commander's Elite Dangerous career as a readable historical narrative supported by statistics, significant accomplishments, and expandable activity details.

The application should answer questions such as:

- What has the Commander accomplished throughout their career?
- When did they achieve particular ranks?
- Which installations did they help construct?
- Which factions did they fight for and against?
- Where have they travelled?
- What did they discover?
- What did they accomplish on a particular day?

The narrative is the primary product. Statistics and detailed records support the narrative rather than replace it.

Captain's Log is initially a historical reporting application, not a real-time gameplay assistant.

The M0 diagnostic utility runs in a C#/.NET console. Self-contained HTML remains the intended chronicle format. A dedicated desktop interface, web server, and frontend framework are not required.

## 3. Development Roadmap

### M0 — Journal Reader and Diagnostic Utility

Establish reusable journal ingestion and a console utility for verifying and inspecting historical journal events.

### M1 — Basic Chronicle

Generate a career overview, chronological daily narratives, significant milestones, categorized activity summaries, cumulative statistics, and meaningful supporting details.

### M2 — Campaigns and Operations

Identify and describe related historical activities spanning multiple gameplay sessions or calendar days.

Campaign reconstruction is the next major functional milestone after basic chronicle reporting.

### Future Enhancements

Potential future enhancements include:

- Individual fleet service histories.
- Personal records.
- Communications history.
- Additional historical analysis.
- Interesting Signals.
- Exploration assistance.
- Real-time gameplay notifications.

These enhancements are not authorized for initial implementation.

## 4. M0 — Journal Reader and Diagnostic Utility

Assignment 006 supersedes the earlier inventory scope. M0 discovers, orders, and streams eligible journals, preserves event payloads and provenance, and reports ingestion diagnostics, counts, timestamp bounds, and bounded event examples. See [M0 requirements](Requirements.md).

## 5. M1 — Basic Chronicle

### Career Overview

Provide a condensed overview of the Commander's career, including:

- Significant accomplishments.
- Explicit game-reported milestones.
- Rank advancement.
- Cumulative statistics.
- Meaningful personal records where available.

Distinguish game-reported lifetime statistics from statistics derived from the available journals.

Do not assume that available journals represent the complete history of a Commander's career.

### Daily Historical Entries

Organize meaningful gameplay activities into chronological daily entries.

Use the computer's local timezone for the gameplay starting date. Assignment 007 keeps an execution together across midnight and continues the date after restarts within one hour. Preserve original UTC timestamps internally.

Journal file boundaries must not determine narrative boundaries.

Support:

- Multiple journal files within one calendar day.
- Multiple gameplay sessions within one calendar day.
- Individual journals spanning multiple calendar days.
- Interrupted gameplay sessions.
- Extended periods without meaningful gameplay.

Do not generate empty daily entries for dates without meaningful activity.

Each daily entry should provide:

1. A condensed overview of the day's activities.
2. An expandable chronological narrative.
3. Expandable categorized activity summaries.
4. Meaningful supporting details and notable accomplishments.

### Narrative Style

The narrative should resemble a readable account of the Commander's activities rather than a formatted telemetry log.

For example:

"CMDR Wacko delivered construction materials to a developing starport aboard Blackstone Ark. After completing his deliveries, he transferred to Khopesh and travelled to another system to fight alongside Operation Ida. Following his combat operations, the Commander departed aboard Reliant to resume his exploration activities."

This example illustrates narrative style only. It does not establish actual historical facts.

Narrative generation should:

- Describe activities in chronological order.
- Recognize transitions between different activities.
- Recognize vessel changes where relevant.
- Combine routine activities into readable descriptions.
- Avoid excessive repetition.
- Support variation in sentence structure, subject references, and transitional phrases.
- Remain grounded in interpreted historical facts.

Narrative generation must be separated from journal ingestion, historical interpretation, and statistical aggregation.

The project owner should be able to modify narrative vocabulary, sentence construction, and variation rules without modifying journal processing or underlying business logic.

Generative AI services are not required.

### Categorized Supporting Details

Supporting details may be aggregated by category independently of their chronological placement in the narrative.

Potential categories include:

- Travel.
- Exploration.
- Exobiology.
- Commerce.
- Construction.
- Colonization.
- Combat.
- Powerplay.
- Fleet activities.
- Engineering.
- Career milestones.

Detailed requirements for individual categories will be established in subsequent assignments.

Do not indiscriminately reproduce every underlying journal event.

### Travel History

Travel reporting is a notable exception to the general preference for aggregation.

The chronicle must retain the complete ordered system travel route for the reported period.

Support:

- Origin and destination systems.
- Every intermediate system visited.
- Repeat visits.
- Individual jump distances where available.
- Total distance travelled.
- Relevant timestamps.
- Active vessel and travel method where established.

Distinguish total system visits from unique systems visited.

A summary may describe travel from System A to System F, but the supporting details must allow the reader to identify Systems B, C, D, and E, including repeated visits.

### Significant Accomplishments

Explicit game-reported milestones, including rank promotions, must receive individual historical representation.

Routine activities should generally be aggregated.

Notable individual accomplishments should be represented separately where supported by evidence.

Potential examples include:

- First discoveries.
- First mappings.
- First footfalls.
- Significant biological discoveries.
- Ship acquisitions.
- Rank promotions.
- Other explicit achievements.

The availability and interpretation of supporting journal evidence must be established before implementing specific accomplishment rules.

Do not assume that every desirable accomplishment is directly identifiable from journal data.

### Estimated and Confirmed Results

Distinguish between:

- Performing an activity.
- Completing an activity.
- Estimated value.
- Realized earnings.
- Confirmed accomplishments.
- Recognition or credit subsequently awarded by the game.

For example, discovering biological activity, completing biological sampling, estimating its value, and selling the resulting data are distinct events.

Estimates are acceptable where supported by available information and must be identified as estimates.

Do not fabricate unavailable values or accomplishments.

### Extended Periods of Inactivity

Recognize substantial gaps between meaningful recorded gameplay activities.

Such gaps may be represented by brief, humorous narrative entries.

For example:

"CMDR Wacko took a seven-month sabbatical from Pilots' Federation duties."

Narrative variation may include references to:

- Sabbaticals.
- Vacations.
- Reassignments.
- Diversions.
- Other lighthearted explanations.

The duration of the absence must be derived from available historical timestamps.

Humorous embellishment is permitted, but the actual cause of the absence must not be represented as an established historical fact.

Background journal activity, such as NPC chatter or music changes, should not independently establish meaningful Commander activity.

Specific inactivity thresholds and narrative variation rules remain to be established during narrative development.

## 6. M2 — Campaigns and Operations

Extend the basic chronicle to identify and describe related activities spanning multiple sessions or calendar days.

Potential campaign types include:

- Military campaigns.
- Station construction projects.
- System colonization.
- Community goals.
- Exploration expeditions.
- Powerplay operations.
- Sustained commercial activities.

Some campaigns may be identifiable through explicit journal identifiers. Others may require contextual interpretation and correlation across multiple records.

Campaign reporting should eventually establish meaningful information such as:

- Participating Commander.
- Relevant factions.
- Locations.
- Participating vessels.
- Activities and contributions.
- Observed duration.
- Significant accomplishments.
- Outcomes where supported by evidence.

Do not fabricate campaign attribution, boundaries, participation, or outcomes.

Campaign reconstruction must remain distinguishable from directly observed game-reported information.

[Assignment 012](Assignment012.md) defines explicit Commander-initiated colonisation and Community Goal recognition. Additional types await separate approval.

The basic chronicle should retain sufficient relevant historical information to support reasonably anticipated campaign reconstruction. This does not authorize unrestricted retention of raw journal data.

Historical journals may be reprocessed when campaign interpretation requirements are introduced or changed.

## 7. Event Relevance

The application must distinguish between journal events that represent:

- Individually significant milestones.
- Routine aggregated activities.
- Aggregated activities with detailed supporting records.
- Conditionally significant individual occurrences.
- Context required to interpret other events.
- Deferred functionality.
- Irrelevant information.

An event may contribute to multiple historical outputs.

For example, a system jump may contribute to daily travel statistics, the complete ordered travel route, and future fleet service statistics.

### Music

Music events have no inherent historical reporting value.

One observed exception is:

`"event":"Music","MusicTrack":"MainMenu"`

This event provides contextual evidence that the player has returned to the main menu.

Other Music events may be ignored after applicable technical inventory accounting.

Music events are not required to be retained in historical reporting state.

### Signal Discoveries

Historical FSSSignalDiscovered events are not required for the chronicle.

A potential future Interesting Signals module is intended to provide useful information concerning the player's current gameplay environment.

That module does not require Captain's Log to permanently retain historical signal detections.

### Communications

NPC chatter is not intended for chronicle presentation.

Actual player communications may be useful in a future communications history feature, but that feature remains deferred.

M0 counts text-message events as part of ingestion diagnostics and excludes their payloads from console inspection.

Do not implement communications history as part of M0 or M1.

### Explicit Milestones

Explicit game-reported rank promotions are individually significant and must be represented in the chronicle.

Additional explicit milestone types will be identified through subsequent event interpretation requirements.

## 8. Journal Lifecycle — Experimental Findings

The project owner performed manual experiments to establish observed Elite Dangerous journal lifecycle behavior.

Record these findings as owner-observed experimental evidence, not as universal guarantees concerning all game versions or environments.

### Observed Results

- Launching the Elite Dangerous application creates a journal containing a Fileheader event, even without entering gameplay.
- Exiting the application normally produces a Shutdown event.
- Launching the application and exiting normally without entering gameplay can produce a journal containing only Fileheader and Shutdown.
- Entering normal gameplay produces Commander, LoadGame, and GameModeChange events.
- GameModeChange may identify normal gameplay using `"GameMode":"MainGame"`.
- LoadGame contains Commander information and identifies Solo, Private Group, or Open gameplay.
- Returning from gameplay to the main menu produces a Music event with `"MusicTrack":"MainMenu"`.
- Returning to the main menu and subsequently reentering gameplay continues writing to the same journal file.
- Crossing a local calendar-day boundary during gameplay does not automatically create a new journal file.
- Forced process termination does not produce an additional terminal journal event.
- Journal records may continue to be generated during idle gameplay.
- The tested training activity did not generate gameplay journal records.

### Established Interpretation

A journal file does not necessarily correspond to:

- A calendar day.
- A single gameplay instance.
- A single uninterrupted period of meaningful gameplay.

A journal can encompass multiple gameplay instances and calendar days.

Returning to the main menu is not evidence that the current journal is permanently closed.

Background journal activity does not necessarily indicate meaningful Commander activity.

### Outstanding Questions

The following remain unverified and are not implementation blockers:

- File-size-based journal rollover behavior.
- Multipart journal behavior.
- Journal events associated with involuntary network disconnections.
- Other possible journal termination indicators.
- Whether every training environment behaves identically to the tested environment.

The project owner does not intend to deliberately generate excessively large journals to investigate rollover behavior.

Do not introduce complex mechanisms solely to accommodate unobserved hypothetical scenarios.

## 9. Journal Eligibility and Processing Boundaries

Captain's Log is a historical reporting application.

It does not need to process the current active journal or generate reports from ongoing gameplay.

### Supported Environment

The initial application assumes one active Elite Dangerous client writing to a designated journal directory.

Concurrent game clients writing to the same directory are outside the initial supported scope.

### Processing Policy

Process journals in filename timestamp and numerical part order. Older journals are eligible regardless of their terminal event. The newest is eligible only if its final non-empty record is `Shutdown`. Otherwise defer it until a subsequent run. Check eligibility from the tail and accommodate LF, CRLF, trailing whitespace, and a missing final newline. Eligible empty and boilerplate-only journals are valid inputs.

### Accepted Tradeoff

If the game remains running for multiple days, historical reporting for the current journal may be delayed until the game terminates normally or a subsequent journal becomes available.

This limitation is acceptable for the initial historical reporting application.

### Superseded Approaches

Do not introduce the following for initial journal ingestion:

- Previous-calendar-day eligibility fallbacks.
- Persistent byte offsets.
- Partial-file checkpoints.
- Provisional journal processing.
- File watchers.
- Live monitoring.
- Game process monitoring.
- Historical file modification detection.
- Historical file checksums.
- Reconciliation of partially processed activities.

The project owner has intentionally selected complete-file processing to minimize complexity.

## 10. Persistence and Reprocessing

This section applies to future chronicle work. Assignment 006 allows M0 diagnostics to reread eligible journals on every run. Design persistent state when interpreted results need retention.

Original Elite Dangerous journals remain the authoritative historical data source.

Do not create a redundant permanent copy of all raw journal records.

### Processing State

Maintain minimal persistent information sufficient to identify previously successfully processed journals.

Completed historical journals are assumed to be immutable.

Do not check completed journals for subsequent modification during routine execution.

Retain derived historical information required by approved reporting features.

Persistent storage should be deliberately limited to information that provides identifiable application value.

### Execution Behavior

The application must support:

- Initial processing of eligible historical journals.
- Subsequent processing of newly eligible journals.
- Skipping previously completed journals without rereading their contents.
- Report regeneration from persisted derived results where interpretation has not changed.
- Explicit full rebuilding from the original journals.
- Appropriate recovery when persisted state is missing, invalid, or incompatible.

Changes to interpretation rules may require historical rebuilding. This is acceptable.

Manual modification of historical journal files does not require automatic detection. A full rebuild is available when historical data must be reprocessed.

### Correctness

Routine incremental processing of complete journals and complete rebuilding must produce equivalent factual historical results given equivalent:

- Eligible source journal data.
- Interpretation rules.
- Relevant reporting configuration.

Narrative wording variation and report generation timestamps need not be identical.

Processing must not introduce duplicate accomplishments or omit previously processed contributions.

Consider interrupted processing and consistency between persisted historical results and completed-journal tracking during architectural design.

### Resource Usage

Journal processing must accommodate large files and extended gameplay sessions.

Processing must not require loading an entire journal file into memory.

Minimize persistent metadata and unnecessary retained historical data.

### Storage Technology

A database is not desired for the initial application.

Do not introduce one without establishing a compelling need and obtaining approval.

Specific persistence formats, file organization, state representations, and recovery mechanisms remain architectural decisions requiring review.

## 11. Commander and Career Identity

Journal data contains Commander names and FID values.

FID identifies a Frontier account. Commander names identify the playable character for display and historical context.

Neither field should be assumed to uniquely identify an uninterrupted career without supporting evidence.

### Observed Career Resets

The initial discovery identified multiple NewCommander records associated with one observed FID.

The project owner has confirmed that intentional career resets occurred before settling on the current Commander, CHROME FARAOH.

This provides an actual example of career resets within the development dataset.

Assignment 007 treats each unseen NewCommander as a career boundary, coalescing matching initial identification. Incomplete histories begin with the first observed identity.

### Requirements

- Recognize and preserve relevant Commander identity.
- Do not silently combine historical accomplishments belonging to different identified Frontier accounts.
- Recognize potential career boundaries.
- Do not carry ranks, statistics, fleet ownership, or accomplishments across confirmed career resets as though they belonged to one uninterrupted career.
- Retain sufficient relevant identity information to associate historical results with the appropriate career.
- Distinguish confirmed identity relationships from inferred relationships.

Sequential use of the same computer by different Elite Dangerous accounts is a reasonably anticipated scenario.

A dedicated multi-Commander interface, combined reports, concurrent-client support, and comprehensive career management functionality are not required for M1.

Investigate the existing career reset records and recommend an appropriately simple approach to identifying career boundaries.

Do not expose private Frontier account identifiers unnecessarily in generated documentation or reports.

## 12. Error Handling and Historical Anomalies

Follow the approved engineering standards.

Distinguish:

- Application failures.
- Invalid input.
- Unexpected but potentially valid data.
- Historical anomalies.
- Insignificant or empty gameplay sessions.

Do not classify unfamiliar data as invalid solely because it differs from prior expectations.

Preserve or report sufficient information to investigate unexpected behavior where appropriate.

Continue processing after localized failures when doing so does not compromise historical correctness.

Empty journals, header-only journals, and sessions without meaningful activity do not inherently represent errors.

A missing Shutdown event in a historical journal does not establish why the session ended.

Technical diagnostics should remain distinguishable from user-facing historical reporting.

The initial discovery reported three journals ending with events other than Shutdown or Fileheader. Identify those terminal event names if this can be accomplished through a focused read-only inspection of the designated demo dataset.

Do not conduct another unnecessary full-corpus discovery scan.

## 13. Acceptance Criteria

Develop identifiable and testable acceptance criteria for approved requirements.

Include coverage for at least:

### Journal Reader and Diagnostics

See the [M0 requirements](Requirements.md) for discovery, streaming, validation, counting, inspection, and demo verification criteria.

### Journal Lifecycle

- Empty eligible journal.
- Header-only eligible journal.
- Launch followed by normal exit without gameplay.
- Normal gameplay followed by Shutdown.
- Historical journal without Shutdown.
- Newest journal without Shutdown.
- Deferred journal becoming eligible when a newer journal appears.
- Valid Shutdown record without a final newline.
- Trailing empty lines.
- Multiple gameplay instances in one journal.
- One journal spanning multiple calendar days.

### Future chronicle persistence

- First execution.
- Repeated execution without new eligible journals.
- Processing newly eligible journals.
- No rereading completed journal contents.
- No duplicate counting.
- Explicit full rebuild.
- Recovery from invalid or missing persisted state.
- Equivalent factual historical results from incremental processing and rebuilding.

### Basic Chronicle

- Multiple activities within one day.
- Chronological narrative transitions.
- Multiple sessions within one day.
- Activities spanning midnight.
- Explicit milestones.
- Aggregation of routine activities.
- Complete ordered system travel routes.
- Repeat system visits.
- Estimated versus confirmed results.
- Meaningful inactivity gaps.
- Commander identity and confirmed career boundaries.

Some acceptance criteria may depend on subsequent event-specific interpretation requirements. Identify these dependencies rather than inventing unsupported expected results.

## 14. Assignment Deliverables

Create or update the following documentation:

- `docs/Requirements.md`
- `docs/Roadmap.md`
- `docs/JournalDiscovery.md`
- `docs/OpenQuestions.md`

Organize approved requirements into identifiable, testable requirements with appropriate acceptance criteria.

Record the project owner's experimental findings in the discovery documentation.

Preserve relevant existing findings and distinguish:

- Observed facts.
- Approved product decisions.
- Interpretations.
- Recommendations.
- Deferred functionality.
- Unresolved questions.

Remove or clearly supersede documentation that conflicts with the finalized journal eligibility and persistence policies.

Review the resulting documentation against the engineering standards and agent instructions.

Identify:

- Material ambiguities.
- Conflicting requirements.
- Missing requirements that affect implementation.
- Data availability limitations.
- Architectural questions requiring review.
- Acceptance criteria that depend on further investigation.
- Any recommendations for simplifying the proposed application.

Do not silently resolve significant product ambiguities or introduce additional approved requirements.

## 15. Assignment Constraints

This assignment authorizes requirements engineering and documentation only.

Do not:

- Initialize a .NET solution.
- Create application implementation code.
- Install dependencies.
- Configure source control.
- Select or implement a persistence technology.
- Establish an application architecture as approved.
- Implement journal processing.
- Implement historical interpretation.
- Implement narrative generation.
- Implement campaign reconstruction.

You may inspect existing project documentation and perform focused read-only investigation of the designated Elite Dangerous Demo dataset where necessary to resolve discovery questions.

Do not access the original Elite Dangerous data directory.

Report the documentation created or modified, verification performed, findings, unresolved questions, assumptions, limitations, and recommendations.

Do not proceed to architectural design or implementation without authorization.