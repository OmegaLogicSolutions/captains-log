# Captain's Log — Engineering Standards

## 1. Engineering Philosophy

- Favor readability, maintainability, correctness, and simplicity over cleverness.
- Apply SOLID, DRY, separation of concerns, and other established engineering principles pragmatically.
- Avoid both overengineering and underengineering.
- Do not implement speculative functionality for hypothetical future requirements.
- Establish appropriate abstractions for understood domain concepts and reasonably anticipated requirements.
- Code should be understandable without relying on IDE tooling or AI assistance.
- Design for testability from the outset.

## 2. Architecture

- Use C# and .NET 10 LTS.
- Enable nullable reference types.
- Maintain clear separation between data acquisition, interpretation, business logic, aggregation, and presentation.
- Organize functionality through cohesive namespaces and folders. Separate projects may be introduced where justified by meaningful architectural boundaries or other practical benefits.
- Introduce interfaces where they establish meaningful contracts or where alternative implementations can reasonably be anticipated.
- Constructor injection and Microsoft's dependency injection framework are acceptable.
- Avoid unnecessary global mutable state and hidden dependencies.
- Establish abstractions where justified by known requirements rather than waiting for duplication to become a problem.
- Select design patterns based on their suitability to the problem. Explain significant architectural choices and their tradeoffs.
- No specific architectural pattern is mandated.

## 3. Code Organization

- Classes and methods must have cohesive, identifiable responsibilities.
- Avoid monolithic classes and methods.
- Extract independently meaningful operations into appropriately named methods or components, even when they currently have only one caller.
- Centralize reusable business logic rather than duplicating its implementation.
- Separate information acquisition from processing where practical.
- Prefer gathering the required information in an appropriate caller and explicitly passing it to the operation responsible for processing it.
- Parameter objects should represent cohesive concepts rather than arbitrary collections of unrelated values.
- Excessive method length, class size, parameter counts, or complexity warrant review, but arbitrary numerical limits are not imposed.
- Regions are permitted for organizing lengthy, cohesive boilerplate. They must not substitute for appropriate separation of responsibilities.

## 4. C# Coding Conventions

- Use PascalCase for types, methods, properties, and constants.
- Use camelCase for local variables and parameters.
- Use _camelCase for private fields.
- Prefix interface names with I.
- Use meaningful, descriptive names.
- Prefer explicit type declarations over var.
- Use var when an explicit type is unavailable, such as with anonymous types, or when an explicit declaration would materially impair readability.
- Target-typed object construction is acceptable.
- Use file-scoped namespaces.
- Use Allman-style braces.
- Always include braces for control structures.
- Declare accessibility explicitly where applicable.
- Use LINQ where it improves readability and maintainability.
- Use asynchronous operations where justified by the nature of the work.
- Avoid unexplained magic numbers and domain-specific string literals.
- Resolve compiler and analyzer warnings rather than suppressing them without justification.
- Establish automated formatting and code-style enforcement where practical.

## 5. Comments and Documentation

- Prefer self-explanatory code.
- Comments should explain intent, rationale, constraints, and non-obvious behavior.
- Avoid comments that merely restate the code.
- Document significant domain-specific behavior, particularly when accommodating journal format peculiarities or historical data interpretation.
- Explain why a particular approach was selected when that rationale would not otherwise be apparent.
- Document public contracts and non-obvious expectations where appropriate.
- Maintain architectural and behavioral documentation alongside the implementation.

## 6. Exception Handling and Unexpected Data

- Handle exceptions at boundaries where meaningful recovery or reporting is possible.
- Do not silently swallow exceptions.
- Distinguish application failures, invalid input, unexpected data, and historical anomalies.
- Do not automatically classify unfamiliar but syntactically valid data as erroneous.
- Preserve unexpected information where practical so that it can be investigated.
- Continue processing after localized failures when doing so does not compromise the reliability of the resulting data.
- Report meaningful diagnostic information for failures and unexpected conditions.
- Do not infer the cause of a historical anomaly without supporting evidence.
- Distinguish technical diagnostics intended for developers from historical information intended for users.
- Use findings from unexpected data to inform subsequent improvements to interpretation and handling.

## 7. Historical Accuracy and Data Integrity

- Treat source journal files and associated game data as read-only.
- Never fabricate missing historical information.
- Distinguish observed facts from inferred conclusions.
- Represent uncertainty explicitly where relevant.
- Preserve meaningful distinctions between missing, null, zero, false, and empty values.
- Do not assume that identical journal records are duplicates.
- Distinguish individual actions from snapshots, cumulative counters, and multiple records describing the same gameplay action.
- Preserve sufficient event ordering and source information to support accurate interpretation.
- Derived historical assertions and statistics should be traceable to their supporting data.
- Handle unknown journal event types gracefully.
- Do not assume the available journals represent an uninterrupted or complete career history.

## 8. Testing

- Include automated tests for meaningful application behavior.
- Test business rules, data interpretation, aggregation, and relevant edge cases.
- Prefer behavioral assertions over tests coupled unnecessarily to implementation details.
- Include regression tests for corrected defects where practical.
- Use deterministic test data that does not depend on external services, local time, or execution order.
- Use synthetic fixtures or sanitized journal excerpts.
- Select testing and mocking frameworks based on project needs, subject to review.
- Avoid unnecessary mocking and test infrastructure complexity.
- Build the application and execute relevant tests before declaring implementation work complete.
- Do not weaken, remove, or modify tests solely to accommodate incorrect implementation behavior.

## 9. Dependencies

- Prefer the capabilities provided by .NET and its standard libraries.
- Minimize external dependencies.
- Introduce additional packages only where they provide meaningful, justified benefits.
- Consider maintenance, security, licensing, and complexity when proposing dependencies.
- Obtain approval before introducing new third-party dependencies.

## 10. Source Control

These standards apply once source control has been established.

- Review changes before reporting work as complete.
- Keep changes focused on their intended purpose.
- Do not include personal game data, credentials, or unnecessary generated artifacts in source control.
- Do not perform destructive source control operations without authorization.
- Do not commit or push changes without authorization.

### Closed alpha publication

Build the Windows x64 distribution with `scripts/Publish.ps1` and review the archive contents against the explicit file list. Keep the distributable under `dist/` and staging under `output/validation/`. Check the extracted executable outside the checkout using Demo journals or synthetic data and isolated preferences. Compare the resulting state and reports with the CLI. Record the actual test environment, backup and failure checks, browser coverage and any clean-machine checks still outstanding. Keep Windows Forms and shell integration in the desktop host.

## 11. Definition of Done

Implementation work is considered ready for review when:

- The assigned requirements have been addressed.
- Applicable engineering standards have been followed.
- Relevant automated tests have been implemented and executed.
- The application builds successfully.
- Relevant documentation has been updated.
- Changes have been reviewed for correctness, maintainability, and unintended effects.
- Assumptions, deviations, unresolved issues, and known limitations have been disclosed.

Any unmet completion criteria must be explicitly reported.
