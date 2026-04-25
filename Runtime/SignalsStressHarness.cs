using System;
using Unity.Profiling;
using UnityEngine;

namespace UnitySignals.Examples {
    public class SignalsStressHarness : MonoBehaviour {
        #region Fields

        [Header("Workload")]
        [SerializeField, Min(4)] int signalCount = 128;
        [SerializeField, Min(1)] int writesPerFrame = 256;
        [SerializeField] bool useBatch = true;
        [SerializeField] long gcAllocPerFrame;

        Signal<int>[] signals;
        ComputedSignal<int> total;
        Effect sinkEffect;

        ProfilerRecorder gcAllocatedInFrameRecorder;

        int frameCounter;
        int writeCursor;
        int sinkValue;
        System.Action cachedWriteAction;

        #endregion

        protected void Awake() {
            cachedWriteAction = WriteSignals;
            signals = new Signal<int>[signalCount];
            for (int i = 0; i < signalCount; i++) {
                signals[i] = Signals.State(0);
            }

            total = Signals.Computed(() => {
                var sum = 0;
                for (int i = 0; i < signals.Length; i++) {
                    sum += signals[i].Value;
                }
                return sum;
            });

            sinkEffect = Signals.CreateEffect(() => {
                sinkValue = total.Value;
            });
        }

        protected void OnEnable() {
            gcAllocatedInFrameRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        protected void Update() {
            if (useBatch) {
                Signals.Batch(cachedWriteAction);
            } else {
                WriteSignals();
            }

            frameCounter++;
            gcAllocPerFrame = gcAllocatedInFrameRecorder.Valid ? gcAllocatedInFrameRecorder.LastValue : -1;

            // Debug.Log(
            //     $"[SignalsStressHarness] frame={frameCounter} total={sinkValue} writes/frame={writesPerFrame} " +
            //     $"batch={useBatch} gcAllocFrame={gcAllocPerFrame}B");
        }

        protected void OnDisable() {
            gcAllocatedInFrameRecorder.Dispose();
        }

        protected void OnDestroy() {
            sinkEffect?.Dispose();
            total?.Dispose();
        }

        void WriteSignals() {
            var count = signals.Length;
            for (int i = 0; i < writesPerFrame; i++) {
                var index = writeCursor;
                writeCursor++;
                if (writeCursor >= count) {
                    writeCursor = 0;
                }

                signals[index].Value++;
            }
        }
    }
}
