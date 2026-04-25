using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnitySignals;
using UnityEngine;

namespace UnitySignals.Examples {
    public class SignalsExample : MonoBehaviour {
        #region Fields

        [Header("Player Stats")]
        [SerializeField, Min(1f)] float maxHealth = 100f;
        [SerializeField] float startingHealth = 60f;

        Signal<float> health;
        ComputedSignal<float> normalizedHealth;
        ComputedSignal<string> healthLabel;
        Effect healthEffect;
        AsyncEffect heartbeatEffect;
        IDisposable labelSubscription;

        #endregion

        protected void Awake() {
            health = Signals.State(startingHealth);
            normalizedHealth = Signals.Computed(() => Mathf.Clamp01(health.Value / maxHealth));
            healthLabel = Signals.Computed(() => $"HP: {Mathf.RoundToInt(health.Value)} / {Mathf.RoundToInt(maxHealth)}");
            healthEffect = Signals.CreateEffect(UpdateScaleFromHealth);
            heartbeatEffect = Signals.CreateAsyncEffect(PulseDebugAsync, concurrency: AsyncEffectConcurrency.CancelCurrent);
            labelSubscription = healthLabel.Subscribe(label => Debug.Log($"[SignalsExample] {label}"));
        }

        protected void Update() {
            var delta = Input.GetKey(KeyCode.Space) ? Time.deltaTime * 25f : -Time.deltaTime * 15f;
            var nextHealth = Mathf.Clamp(health.Value + delta, 0f, maxHealth);
            health.Value = nextHealth;
        }

        protected void OnDestroy() {
            labelSubscription?.Dispose();
            healthEffect?.Dispose();
            heartbeatEffect?.Dispose();
            normalizedHealth?.Dispose();
            healthLabel?.Dispose();
        }

        void UpdateScaleFromHealth() {
            var scale = Mathf.Lerp(0.25f, 1f, normalizedHealth.Value);
            transform.localScale = Vector3.one * scale;
        }

        async UniTask PulseDebugAsync(CancellationToken cancellationToken) {
            var thresholdCrossed = normalizedHealth.Value < 0.2f;
            if (!thresholdCrossed) {
                return;
            }

            await UniTask.Delay(TimeSpan.FromMilliseconds(250), cancellationToken: cancellationToken);
            Debug.Log("[SignalsExample] Critical HP pulse.");
        }
    }
}
