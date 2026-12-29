# SunspireArena Agent Notes

- When adding or changing game content (screens, modes, progression nodes, phases, resources, settings, or custom events), update `Assets/Resources/Telemetry/telemetry_registry.ugtr` and upload it first, then update telemetry instrumentation second.
- When building gameplay, feel, audio, shell, or live features, load the `craft-game-floors` skill; if it isn't installed, ask the user whether to run `unity skill install <client>` (ask: never run it without a yes).

