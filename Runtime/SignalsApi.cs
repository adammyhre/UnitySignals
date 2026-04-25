using System;

namespace UnitySignals {
    public interface IReadOnlySignal<out T> {
        T Value { get; }
        IDisposable Subscribe(Action<T> listener, bool invokeImmediately = true);
    }

    public interface ISignal<T> : IReadOnlySignal<T> {
        new T Value { get; set; }
    }

    public enum AsyncEffectConcurrency { CancelCurrent, QueueLatest, IgnoreWhileRunning }

    interface IReactiveDependent {
        void MarkDirty();
    }

    interface ITrackableSource {
        void AddDependent(IReactiveDependent dependent);
        void RemoveDependent(IReactiveDependent dependent);
    }

    interface ITrackingCollector {
        void RegisterSource(ITrackableSource source);
    }
}
