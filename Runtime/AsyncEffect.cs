using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Pool;

namespace UnitySignals {
    public sealed class AsyncEffect : IReactiveDependent, ITrackingCollector, IDisposable {
        readonly Func<CancellationToken, UniTask> effectAction;
        readonly HashSet<ITrackableSource> dependencies = new HashSet<ITrackableSource>();
        readonly AsyncEffectConcurrency concurrency;
        readonly CancellationTokenSource disposeCancellation = new CancellationTokenSource();
        readonly CancellationTokenSource lifetimeCancellation;
        readonly CancellationToken effectiveLifetimeToken;
        CancellationTokenSource currentRunCancellation;
        bool isDisposed;
        bool isRunning;
        bool runQueued;

        public AsyncEffect(
            Func<CancellationToken, UniTask> effectAction,
            bool runOnCreate = true,
            AsyncEffectConcurrency concurrency = AsyncEffectConcurrency.CancelCurrent,
            CancellationToken cancellationToken = default) {
            this.effectAction = effectAction ?? throw new ArgumentNullException(nameof(effectAction));
            this.concurrency = concurrency;

            if (cancellationToken.CanBeCanceled) {
                lifetimeCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, disposeCancellation.Token);
                effectiveLifetimeToken = lifetimeCancellation.Token;
            } else {
                effectiveLifetimeToken = disposeCancellation.Token;
            }

            if (runOnCreate) {
                QueueRun();
            }
        }

        void IReactiveDependent.MarkDirty() {
            if (isDisposed) {
                return;
            }

            QueueRun();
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
            disposeCancellation.Cancel();
            currentRunCancellation?.Cancel();
            DetachDependencies();
            currentRunCancellation?.Dispose();
            lifetimeCancellation?.Dispose();
            disposeCancellation.Dispose();
        }

        void QueueRun() {
            if (isRunning) {
                switch (concurrency) {
                    case AsyncEffectConcurrency.IgnoreWhileRunning:
                        return;
                    case AsyncEffectConcurrency.QueueLatest:
                        runQueued = true;
                        return;
                    case AsyncEffectConcurrency.CancelCurrent:
                        runQueued = true;
                        currentRunCancellation?.Cancel();
                        return;
                }
            }

            RunLoopAsync().Forget();
        }

        async UniTaskVoid RunLoopAsync() {
            do {
                runQueued = false;
                isRunning = true;
                var cancellationToken = BeginRun();
                DetachDependencies();

                try {
                    using (SignalTrackingContext.Push(this)) {
                        await effectAction(cancellationToken);
                    }
                } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                } finally {
                    EndRun();
                    isRunning = false;
                }
            } while (!isDisposed && runQueued);
        }

        CancellationToken BeginRun() {
            if (concurrency != AsyncEffectConcurrency.CancelCurrent) {
                return effectiveLifetimeToken;
            }

            currentRunCancellation = CancellationTokenSource.CreateLinkedTokenSource(effectiveLifetimeToken);
            return currentRunCancellation.Token;
        }

        void EndRun() {
            if (concurrency != AsyncEffectConcurrency.CancelCurrent || currentRunCancellation == null) {
                return;
            }

            currentRunCancellation.Dispose();
            currentRunCancellation = null;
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
