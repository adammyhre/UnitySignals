using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using ObservableCollections;

namespace UnitySignals {
    public static class Signals {
        public static Signal<T> State<T>(T initialValue) => new Signal<T>(initialValue);
        public static Signal<T> State<T>(T initialValue, IEqualityComparer<T> comparer) => new Signal<T>(initialValue, comparer);

        public static ComputedSignal<T> Computed<T>(Func<T> compute) => new ComputedSignal<T>(compute);
        public static ComputedSignal<T> Computed<T>(Func<T> compute, IEqualityComparer<T> comparer) => new ComputedSignal<T>(compute, comparer);

        public static Effect CreateEffect(Action effectAction, bool runOnCreate = true) => new Effect(effectAction, runOnCreate);

        public static AsyncEffect CreateAsyncEffect(
            Func<CancellationToken, UniTask> effectAction,
            bool runOnCreate = true,
            AsyncEffectConcurrency concurrency = AsyncEffectConcurrency.CancelCurrent,
            CancellationToken cancellationToken = default) => new AsyncEffect(effectAction, runOnCreate, concurrency, cancellationToken);

        public static void Batch(Action action) => SignalBatchContext.Batch(action);
        public static T Batch<T>(Func<T> action) => SignalBatchContext.Batch(action);

        public static void Untracked(Action action) => SignalTrackingContext.Untracked(action);
        public static T Untracked<T>(Func<T> action) => SignalTrackingContext.Untracked(action);

        public static ObservableCollectionSignal<TCollection, TItem> ObserveCollection<TCollection, TItem>(TCollection collection)
            where TCollection : class, IObservableCollection<TItem> => new ObservableCollectionSignal<TCollection, TItem>(collection);

        public static ObservableCollectionSignal<IObservableCollection<TItem>, TItem> ObserveCollection<TItem>(IObservableCollection<TItem> collection)
            => new ObservableCollectionSignal<IObservableCollection<TItem>, TItem>(collection);
    }
}
