using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace UnitySignals {
    public sealed class ComputedSignal<T> : IReadOnlySignal<T>, ITrackableSource, IReactiveDependent, ITrackingCollector, IDisposable {
        readonly Func<T> compute;
        readonly IEqualityComparer<T> comparer;
        readonly List<Action<T>> listeners = new List<Action<T>>();
        readonly HashSet<IReactiveDependent> dependents = new HashSet<IReactiveDependent>();
        readonly HashSet<ITrackableSource> dependencies = new HashSet<ITrackableSource>();
        T value;
        bool hasValue;
        bool isDirty = true;
        bool isComputing;
        bool isDisposed;

        public ComputedSignal(Func<T> compute) : this(compute, EqualityComparer<T>.Default) { }

        public ComputedSignal(Func<T> compute, IEqualityComparer<T> comparer) {
            this.compute = compute ?? throw new ArgumentNullException(nameof(compute));
            this.comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public T Value {
            get {
                ThrowIfDisposed();
                SignalTrackingContext.RegisterRead(this);
                EnsureValue();
                return value;
            }
        }

        public IDisposable Subscribe(Action<T> listener, bool invokeImmediately = true) {
            ThrowIfDisposed();
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            listeners.Add(listener);
            if (invokeImmediately) {
                listener(Value);
            }

            return new DisposableAction(() => listeners.Remove(listener));
        }

        public void Dispose() {
            if (isDisposed) {
                return;
            }

            isDisposed = true;
            listeners.Clear();
            dependents.Clear();
            DetachDependencies();
        }

        void ITrackableSource.AddDependent(IReactiveDependent dependent) {
            if (dependent == null || isDisposed) {
                return;
            }

            dependents.Add(dependent);
        }

        void ITrackableSource.RemoveDependent(IReactiveDependent dependent) {
            if (dependent == null || isDisposed) {
                return;
            }

            dependents.Remove(dependent);
        }

        void ITrackingCollector.RegisterSource(ITrackableSource source) {
            if (source == null || isDisposed) {
                return;
            }

            if (dependencies.Add(source)) {
                source.AddDependent(this);
            }
        }

        void IReactiveDependent.MarkDirty() {
            if (isDisposed || isDirty) {
                return;
            }

            isDirty = true;

            if (listeners.Count > 0 || dependents.Count > 0) {
                EnsureValue();
            }
        }

        void EnsureValue() {
            if (!isDirty) {
                return;
            }

            Recompute();
        }

        void Recompute() {
            if (isComputing) {
                throw new InvalidOperationException("Circular dependency detected while evaluating a computed signal.");
            }

            isComputing = true;
            DetachDependencies();

            try {
                T nextValue;
                using (SignalTrackingContext.Push(this)) {
                    nextValue = compute();
                }

                var changed = !hasValue || !comparer.Equals(value, nextValue);
                value = nextValue;
                hasValue = true;
                isDirty = false;

                if (!changed) {
                    return;
                }

                NotifyListeners();
                NotifyDependents();
            } finally {
                isComputing = false;
            }
        }

        void NotifyListeners() {
            if (listeners.Count == 0) {
                return;
            }

            var snapshot = ListPool<Action<T>>.Get();
            try {
                snapshot.AddRange(listeners);
                for (int i = 0; i < snapshot.Count; i++) {
                    snapshot[i].Invoke(value);
                }
            } finally {
                ListPool<Action<T>>.Release(snapshot);
            }
        }

        void NotifyDependents() {
            if (dependents.Count == 0) {
                return;
            }

            var snapshot = ListPool<IReactiveDependent>.Get();
            try {
                foreach (var dependent in dependents) {
                    snapshot.Add(dependent);
                }

                for (int i = 0; i < snapshot.Count; i++) {
                    SignalBatchContext.MarkDirty(snapshot[i]);
                }
            } finally {
                ListPool<IReactiveDependent>.Release(snapshot);
            }
        }

        void DetachDependencies() {
            if (dependencies.Count == 0) {
                return;
            }

            var snapshot = ListPool<ITrackableSource>.Get();
            try {
                foreach (var dependency in dependencies) {
                    snapshot.Add(dependency);
                }
                dependencies.Clear();

                for (int i = 0; i < snapshot.Count; i++) {
                    snapshot[i].RemoveDependent(this);
                }
            } finally {
                ListPool<ITrackableSource>.Release(snapshot);
            }
        }

        void ThrowIfDisposed() {
            if (!isDisposed) {
                return;
            }

            throw new ObjectDisposedException(nameof(ComputedSignal<T>));
        }
    }
}
