# Unity Signals

Lightweight fine-grained reactivity for Unity in pure C#, inspired by modern Signal-based systems.

Signals model state as explicit reactive values. Instead of manually wiring callback chains between gameplay code, UI, and async operations, you store state in `Signal<T>`, derive values with `ComputedSignal<T>`, and attach `Effect`/`AsyncEffect` where side effects should happen. Dependencies are tracked automatically, so updates flow from source state to derived state without manual subscription plumbing.

In Unity this is especially useful for gameplay HUDs (health/stamina/score labels), behavior flags derived from multiple systems (movement + combat + cooldown state), and async reactions that should cancel/restart when player input changes. The result is less glue code and a clearer data flow between MonoBehaviours.

## Features

- `Signal<T>`: writable reactive state.
- `ComputedSignal<T>`: derived reactive state with automatic dependency tracking.
- `Effect`: synchronous side-effect that re-runs when tracked dependencies change.
- `AsyncEffect`: UniTask-powered asynchronous effect with cancellation/concurrency control.
- `ObservableCollectionSignal<TCollection, TItem>`: bridges Cysharp ObservableCollections into Signals.
- `Signals.Batch(...)`: batch multiple writes and flush reactive work once.
- `Signals.Untracked(...)`: read signals without collecting dependencies.
- Custom equality comparers for state and computed signals.

## Namespace

The package namespace is:

`UnitySignals`

Example namespace:

`UnitySignals.Examples`

## Installation Notes

- Requires Unity and C# support for generics/lambdas.
- `AsyncEffect` requires [UniTask](https://github.com/Cysharp/UniTask).
- Collection integration requires [ObservableCollections](https://github.com/Cysharp/ObservableCollections).
- In MonoBehaviours, prefer passing `destroyCancellationToken` to `CreateAsyncEffect`.

If distributed as a UPM package, use this package name:

`com.gitamend.unitysignals`

## Quick Start (Signal + Computed + Effect)

```csharp
using UnitySignals;

var health = Signals.State(100f);
var isCritical = Signals.Computed(() => health.Value <= 20f);

var effect = Signals.CreateEffect(() =>
{
    if (isCritical.Value) {
        UnityEngine.Debug.Log("Critical health!");
    }
});

health.Value = 15f;
```

## Computed Example

```csharp
using UnitySignals;

var firstName = Signals.State("Ada");
var lastName = Signals.State("Lovelace");
var fullName = Signals.Computed(() => $"{firstName.Value} {lastName.Value}");

UnityEngine.Debug.Log(fullName.Value); // Ada Lovelace
lastName.Value = "Byron";
UnityEngine.Debug.Log(fullName.Value); // Ada Byron
```

## Batch Updates Example

Use `Batch` when updating several source signals together to reduce cascaded recomputations and effect churn.

```csharp
using UnitySignals;

var x = Signals.State(0);
var y = Signals.State(0);
var sum = Signals.Computed(() => x.Value + y.Value);

Signals.Batch(() =>
{
    x.Value = 10;
    y.Value = 20;
});

UnityEngine.Debug.Log(sum.Value); // 30
```

## Untracked Example

Use `Untracked` when you need a signal value inside a computed/effect without subscribing to it.

```csharp
using UnitySignals;

var playerHp = Signals.State(80);
var debugMode = Signals.State(false);

var hpLabel = Signals.Computed(() =>
{
    var hp = playerHp.Value;
    var debug = Signals.Untracked(() => debugMode.Value);
    return debug ? $"HP(debug): {hp}" : $"HP: {hp}";
});
```

## Async Effects (UniTask)

`AsyncEffect` is designed for reactive async workflows such as throttled requests, delayed side-effects, or cancellable transitions.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnitySignals;

var query = Signals.State("player");

var asyncEffect = Signals.CreateAsyncEffect(
    async cancellationToken =>
    {
        var q = query.Value;
        await UniTask.Delay(200, cancellationToken: cancellationToken);
        UnityEngine.Debug.Log($"Search for: {q}");
    },
    concurrency: AsyncEffectConcurrency.CancelCurrent
);
```

MonoBehaviour lifecycle example:

```csharp
using Cysharp.Threading.Tasks;
using UnitySignals;

AsyncEffect searchEffect;

void Awake() {
    searchEffect = Signals.CreateAsyncEffect(
        async token => {
            await UniTask.Delay(250, cancellationToken: token);
            // Async operation
        },
        cancellationToken: destroyCancellationToken
    );
}

void OnDestroy() {
    searchEffect.Dispose();
}
```

Passing `destroyCancellationToken` improves lifecycle safety and reduces cancellation-source allocations for non-`CancelCurrent` async modes.

## ObservableCollections Integration

Bridge a Cysharp collection into Signals and derive reactive values from collection changes.

```csharp
using ObservableCollections;
using UnitySignals;

var inventory = new ObservableList<string>();
using var inventorySignal = Signals.ObserveCollection(inventory);

var itemCount = Signals.Computed(() => inventorySignal.Value.Count);
var hasPotion = Signals.Computed(() => inventorySignal.Value.Contains("Potion"));

using var effect = Signals.CreateEffect(() => {
    UnityEngine.Debug.Log($"Items={itemCount.Value}, HasPotion={hasPotion.Value}");
});

inventory.Add("Potion");
inventory.Add("Sword");
```

Extension method variant:

```csharp
using ObservableCollections;
using UnitySignals;

var quests = new ObservableList<string>();
using var questsSignal = quests.ToSignal();
```

Notes:

- `ObservableCollectionSignal` triggers when the underlying collection emits `CollectionChanged`.
- Dispose the collection signal when the owner lifecycle ends (for example in `OnDestroy`) to unsubscribe from collection events.
- Use `Signals.Batch(...)` if you are mutating many `Signal<T>` values alongside collection changes.

### `AsyncEffectConcurrency`

- `CancelCurrent`: cancel in-flight run and execute latest input.
- `QueueLatest`: finish current run, then run once more with latest input.
- `IgnoreWhileRunning`: ignore changes while a run is active.

## Architecture (Modular by Design)

- `SignalsApi.cs`: public interfaces + internal reactive contracts.
- `Signals.cs`: factory/static convenience API.
- `Signal.cs`: writable state primitive.
- `ComputedSignal.cs`: derived state primitive.
- `Effect.cs`: synchronous tracked side-effects.
- `AsyncEffect.cs`: asynchronous tracked side-effects (UniTask).
- `ObservableCollectionSignal.cs`: ObservableCollections adapter.
- `ObservableCollectionsSignalExtensions.cs`: extension helpers for collection adapters.
- `SignalTrackingContext.cs`: dependency tracking context.
- `DisposableAction.cs`: small utility for teardown.

Each primitive has one job and explicit lifecycle (`IDisposable` where needed).

## Allocation Notes

- Runtime notification snapshots use pooled lists instead of per-dispatch array allocations.
- `Batch` helps reduce repeated invalidation/recompute churn across burst updates.
- Dispose long-lived effects/computed signals to avoid stale dependency graphs.

## Performance Harness

Use `SignalsStressHarness` to stress update throughput and inspect memory counters via `ProfilerRecorder`.

```csharp
// Add UnitySignals.Examples.SignalsStressHarness to a GameObject.
// Tune:
// - signalCount
// - writesPerFrame
// - useBatch
// Inspect:
// - gcAllocPerFrame
```

## Lifecycle Notes

- Dispose effects (`Effect`, `AsyncEffect`) when owner objects are destroyed.
- Dispose computed signals if they are long-lived and no longer needed.
- Prefer deterministic lifecycle management over weak-reference cleanup patterns.

## Package Roadmap

- Optional scheduler hooks for main-thread and frame-phase control.
- Collection-focused signal primitives.
- Unit test suite and benchmark samples.

## License

MIT. See `LICENSE.md`.

## Changelog

See `CHANGELOG.md`.
