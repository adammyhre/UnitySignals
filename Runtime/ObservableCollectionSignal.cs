using System;
using System.Collections.Generic;
using ObservableCollections;
using UnityEngine.Pool;

namespace UnitySignals {
    public sealed class ObservableCollectionSignal<TCollection, TItem> : IReadOnlySignal<TCollection>, ITrackableSource, IDisposable
        where TCollection : class, IObservableCollection<TItem> {
        readonly TCollection collection;
        readonly List<Action<TCollection>> listeners = new List<Action<TCollection>>();
        readonly HashSet<IReactiveDependent> dependents = new HashSet<IReactiveDependent>();
        bool isDisposed;

        public ObservableCollectionSignal(TCollection collection) {
            this.collection = collection ?? throw new ArgumentNullException(nameof(collection));
            collection.CollectionChanged += OnCollectionChanged;
        }

        public TCollection Value {
            get {
                ThrowIfDisposed();
                SignalTrackingContext.RegisterRead(this);
                return collection;
            }
        }

        public IDisposable Subscribe(Action<TCollection> listener, bool invokeImmediately = true) {
            ThrowIfDisposed();
            if (listener == null) {
                throw new ArgumentNullException(nameof(listener));
            }

            listeners.Add(listener);
            if (invokeImmediately) {
                listener(collection);
            }

            return new DisposableAction(() => listeners.Remove(listener));
        }

        public void Dispose() {
            if (isDisposed) {
                return;
            }

            isDisposed = true;
            collection.CollectionChanged -= OnCollectionChanged;
            listeners.Clear();
            dependents.Clear();
        }

        void OnCollectionChanged(in NotifyCollectionChangedEventArgs<TItem> _) {
            if (isDisposed) {
                return;
            }

            NotifyDependents();
            NotifyListeners();
        }

        void NotifyListeners() {
            if (listeners.Count == 0) {
                return;
            }

            var snapshot = ListPool<Action<TCollection>>.Get();
            try {
                snapshot.AddRange(listeners);
                for (int i = 0; i < snapshot.Count; i++) {
                    snapshot[i].Invoke(collection);
                }
            } finally {
                ListPool<Action<TCollection>>.Release(snapshot);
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

        void ThrowIfDisposed() {
            if (!isDisposed) {
                return;
            }

            throw new ObjectDisposedException(nameof(ObservableCollectionSignal<TCollection, TItem>));
        }
    }
}
