using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace UnitySignals {
    public sealed class Effect : IReactiveDependent, ITrackingCollector, IDisposable {
        readonly Action effectAction;
        readonly HashSet<ITrackableSource> dependencies = new HashSet<ITrackableSource>();
        bool isDisposed;
        bool isRunning;
        bool runAgain;

        public Effect(Action effectAction, bool runOnCreate = true) {
            this.effectAction = effectAction ?? throw new ArgumentNullException(nameof(effectAction));
            if (runOnCreate) {
                Run();
            }
        }

        void IReactiveDependent.MarkDirty() {
            if (isDisposed) {
                return;
            }

            Run();
        }

        void ITrackingCollector.RegisterSource(ITrackableSource source) {
            if (source == null || isDisposed) {
                return;
            }

            if (dependencies.Add(source)) {
                source.AddDependent(this);
            }
        }

        public void Dispose() {
            if (isDisposed) {
                return;
            }

            isDisposed = true;
            DetachDependencies();
        }

        void Run() {
            if (isDisposed) {
                return;
            }

            if (isRunning) {
                runAgain = true;
                return;
            }

            do {
                runAgain = false;
                isRunning = true;
                DetachDependencies();
                using (SignalTrackingContext.Push(this)) {
                    effectAction.Invoke();
                }
                isRunning = false;
            } while (runAgain && !isDisposed);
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
    }
}
