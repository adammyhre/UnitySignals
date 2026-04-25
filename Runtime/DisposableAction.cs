using System;

namespace UnitySignals {
    sealed class DisposableAction : IDisposable {
        Action action;

        public DisposableAction(Action action) {
            this.action = action;
        }

        public void Dispose() {
            action?.Invoke();
            action = null;
        }
    }
}
