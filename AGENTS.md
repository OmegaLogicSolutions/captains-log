# Captain's Log — Agent Instructions

## Project Context

Captain's Log is an application intended to reconstruct a player's Elite Dangerous career from locally stored game journal files.

Its eventual objectives include career histories, accomplishments, milestones, detailed activity records, and cumulative statistics.

Development is conducted through individually assigned and reviewed tasks. Human developers retain authority over requirements, architecture, and significant technical decisions.

## Required Project Context

Consult relevant project documentation before beginning an assignment.

- `docs/EngineeringStandards.md`
- `docs/JournalDiscovery.md`
- `docs/OpenQuestions.md`

Consult additional requirements, architecture, and decision records as they become available.

Distinguish approved decisions from recommendations and unresolved questions.

## Assignment Execution

- Remain within the scope of the assigned task.
- Follow the approved requirements and engineering standards.
- Do not implement functionality that has not been requested.
- Do not proceed from discovery or planning into implementation without authorization.
- Identify material ambiguities, conflicting requirements, and missing information.
- Do not silently make significant product or architectural decisions.
- Exercise independent technical judgment within approved constraints.
- Recommend improvements when appropriate, but do not treat recommendations as authorization.
- Avoid unrelated refactoring and incidental changes.
- Do not overwrite unrelated existing work.

## Technical Decisions

When proposing significant technical or architectural decisions, explain:

- The problem being addressed.
- The recommended approach.
- Reasonable alternatives considered.
- Relevant advantages and disadvantages.
- Additional complexity or dependencies introduced.
- Assumptions and limitations.
- How the approach satisfies known requirements.

Obtain approval before deviating from approved architecture or introducing new third-party dependencies.

## Game Data and Privacy

- Treat all original game data as read-only.
- During development and testing, use the designated Elite Dangerous Demo dataset unless explicitly authorized otherwise.
- Do not access the original Elite Dangerous directory without authorization.
- Do not modify, rename, move, or delete source game data.
- Do not include unsanitized personal journal files, private identifiers, actual player communications, credentials, or unnecessary personal information in project documentation, test fixtures, or source control. These restrictions do not prohibit authorized local application processing, storage, or presentation of gameplay data.
- Do not transmit journal data to external services without authorization.

## Verification

- Verify the deliverables against the assigned requirements using checks appropriate to the assignment.
- For implementation work, build the application and execute relevant automated tests where applicable.
- For discovery, documentation, requirements, architectural design, and review assignments, verify the respective deliverables without undertaking unrelated implementation activity.
- Investigate failures rather than bypassing them.
- Do not change expected test behavior solely to make an implementation pass.
- Review modified files and diffs where available.
- Never claim that an operation, build, or test succeeded if it was not executed or its result could not be verified.

## Development Output

- Generate current product owner acceptance reports in `output/latest/`, preserving `careers/<career>/chronicle.html` beneath it.
- Use `output/validation/` for temporary development checks, staged incremental comparisons and rebuild comparisons. Keep generated artifacts private and ignored by Git.
- Preserve unrelated historical output and user reports. This convention does not change the application's output-directory argument.
- In every assignment completion report, include the exact path to the latest generated chronicle for each available Commander career.

## Source Control

When source control is available:

- Inspect repository status and relevant changes before modifying files.
- Preserve existing unrelated changes.
- Do not commit, push, reset, discard changes, or perform destructive operations without authorization.
- Do not initialize or configure source control unless requested.

## Completion Reporting

At the conclusion of each assignment, report:

- Work completed.
- Files created or modified.
- Verification performed and its results.
- Significant technical decisions.
- Assumptions made.
- Deviations from requirements or standards.
- Blockers and known limitations.
- Unresolved questions.
- Recommendations for subsequent work, where appropriate.

Distinguish completed work from proposed future work.

Do not proceed to the next assignment without authorization.
