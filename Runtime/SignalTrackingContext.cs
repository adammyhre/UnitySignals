using System;
using System.Collections.Generic;
using System.Threading;

namespace UnitySignals {
    readonly struct TrackingScope : IDisposable {
        readonly Stack<ITrackingCollector> collectorStack;

        public TrackingScope(Stack<ITrackingCollector> collectorStack) {
            this.collectorStack = collectorStack;
        }

        public void Dispose() {
            collectorStack?.Pop();
        }
    }

    static class SignalTrackingContext {
        static readonly AsyncLocal<Stack<ITrackingCollector>> collectors = new AsyncLocal<Stack<ITrackingCollector>>();
        static readonly AsyncLocal<int> suppressReads = new AsyncLocal<int>();

        public static TrackingScope Push(ITrackingCollector collector) {
            if (collector == null) {
                throw new ArgumentNullException(nameof(collector));
            }

            var collectorStack = collectors.Value;
            if (collectorStack == null) {
                collectorStack = new Stack<ITrackingCollector>();
                collectors.Value = collectorStack;
            }

            collectorStack.Push(collector);
            return new TrackingScope(collectorStack);
        }

        public static void RegisterRead(ITrackableSource source) {
            if (suppressReads.Value > 0) {
                return;
            }

            var collectorStack = collectors.Value;
            if (source == null || collectorStack == null || collectorStack.Count == 0) {
                return;
            }

            collectorStack.Peek().RegisterSource(source);
        }

        public static void Untracked(Action action) {
            if (action == null) {
                throw new ArgumentNullException(nameof(action));
            }

            suppressReads.Value++;
            try {
                action();
            } finally {
                suppressReads.Value--;
            }
        }

        public static T Untracked<T>(Func<T> action) {
            if (action == null) {
                throw new ArgumentNullException(nameof(action));
            }

            suppressReads.Value++;
            try {
                return action();
            } finally {
                suppressReads.Value--;
            }
        }
    }
}
