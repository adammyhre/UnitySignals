using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace UnitySignals {
    public sealed class Signal<T> : ISignal<T>, ITrackableSource {
        readonly List<Action<T>> listeners = new List<Action<T>>();
        readonly HashSet<IReactiveDependent> dependents = new HashSet<IReactiveDependent>();
        readonly IEqualityComparer<T> comparer;
        T value;

        public Signal() : this(default(T), EqualityComparer<T>.Default) { }
        public Signal(T initialValue) : this(initialValue, EqualityComparer<T>.Default) { }

        public Signal(T initialValue, IEqualityComparer<T> comparer) {
            value = initialValue;
            this.comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public T Value {
            get {
                SignalTrackingContext.RegisterRead(this);
                return value;
            }
            set {
                if (comparer.Equals(this.value, value)) {
                    return;
                }

                this.value = value;
                NotifyDependents();
                NotifyListeners();
            }
        }

        public IDisposable Subscribe(Action<T> listener, bool invokeImmediately = true) {
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            listeners.Add(listener);
            if (invokeImmediately) {
                listener(value);
            }

            return new DisposableAction(() => listeners.Remove(listener));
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

        void ITrackableSource.AddDependent(IReactiveDependent dependent) {
            if (dependent == null) {
                return;
            }

            dependents.Add(dependent);
        }

        void ITrackableSource.RemoveDependent(IReactiveDependent dependent) {
            if (dependent == null) {
                return;
            }

            dependents.Remove(dependent);
        }
    }
}
