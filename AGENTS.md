# Project working rules

- The owner manages the repository and commits. Do not run git init, commit, push, or change Git identity unless explicitly asked. Read-only git diff/status is useful for review.
- Unity 6000.3.28f1 is the game's framework/engine. Keep scene GUIDs and asset references stable.
- Write object-oriented C# that a beginner can explain: meaningful names, one responsibility per class, small methods, ordinary if/foreach where practical. Prefer composition. Introduce an interface only for a real boundary.
- Use English identifiers and Russian explanations of non-obvious decisions. Follow .editorconfig. Do not add abstractions just to demonstrate OOP.
- Preserve existing game behavior unless the owner asks to change it. Do not regenerate art assets for a code-only task.
- Test behavior and failure cases. Use Unity Test Framework EditMode and PlayMode assemblies. Keep test saves isolated from actual player saves.
- Run python3 Tools/quality.py test for relevant gameplay changes. It also measures all MotherHouse.Runtime code and verifies the Microsoft Unity analyzer. Use UNITY_EDITOR to select the installation.
- Never claim full coverage based only on passing tests. Read the measured line coverage and report gaps honestly. Do not exclude inconvenient gameplay classes to increase the percentage.
- Generate API documentation with python3 Tools/quality.py docs. Explain architectural changes in Documentation/Architecture.md and new language features in Documentation/CodeGuide.md.
- Profile expensive paths before guessing at optimizations. Keep named ProfilerMarker samples; use the opt-in EpisodeProfiler capture rather than permanent diagnostic loops.
