using System;
using System.Collections.Generic;

namespace UnitySignals {
    static class SignalBatchContext {
        [ThreadStatic] static int depth;
        [ThreadStatic] static HashSet<IReactiveDependent> pendingDependents;

        public static void Batch(Action action) {
            if (action == null) {
                throw new ArgumentNullException(nameof(action));
            }

            depth++;
            try {
                action();
            } finally {
                depth--;
                if (depth == 0) {
                    Flush();
                }
            }
        }

        public static T Batch<T>(Func<T> action) {
            if (action == null) {
                throw new ArgumentNullException(nameof(action));
            }

            depth++;
            try {
                return action();
            } finally {
                depth--;
                if (depth == 0) {
                    Flush();
                }
            }
        }

        public static void MarkDirty(IReactiveDependent dependent) {
            if (dependent == null) {
                return;
            }

            if (depth == 0) {
                dependent.MarkDirty();
                return;
            }

            pendingDependents ??= new HashSet<IReactiveDependent>();
            pendingDependents.Add(dependent);
        }

        static void Flush() {
            if (pendingDependents == null || pendingDependents.Count == 0) {
                return;
            }

            while (pendingDependents.Count > 0) {
                using var enumerator = pendingDependents.GetEnumerator();
                enumerator.MoveNext();
                var dependent = enumerator.Current;
                pendingDependents.Remove(dependent);
                dependent.MarkDirty();
            }
        }
    }
}
