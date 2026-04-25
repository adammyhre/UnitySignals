## [0.1.0] - 2026-04-25
### First Release
- Adds core reactive primitives: `Signal<T>`, `ComputedSignal<T>`, `Effect`, and `AsyncEffect`
- Adds dependency tracking with `Signals.Untracked(...)` and batched invalidation with `Signals.Batch(...)`
- Adds `AsyncEffect` concurrency modes and optional lifecycle cancellation token support
- Adds ObservableCollections integration via `ObservableCollectionSignal` and `ToSignal()` extensions
- Adds `SignalsStressHarness` for stress and profiling workflows
