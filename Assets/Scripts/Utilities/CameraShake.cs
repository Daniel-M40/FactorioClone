using System.Collections;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Camera shake effect for adding juice to gameplay moments.
    /// Attach to the main camera and call TriggerShake() from other scripts.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [Header("Shake Settings")]
        [SerializeField] private float shakeDuration = 0.3f;
        [SerializeField] private float shakeIntensity = 0.5f;
        [SerializeField] private AnimationCurve shakeCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

        [SerializeField] private Camera camera;
        private Transform cameraTransform;
        private Vector3 originalPosition;
        private Coroutine shakeCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            cameraTransform = camera.transform;
            originalPosition = cameraTransform.localPosition;
        }

        /// <summary>
        /// Triggers a camera shake with default settings
        /// </summary>
        public void TriggerShake()
        {
            TriggerShake(shakeDuration, shakeIntensity);
        }

        /// <summary>
        /// Triggers a camera shake with custom duration and intensity
        /// </summary>
        public void TriggerShake(float duration, float intensity)
        {
            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
            }
            shakeCoroutine = StartCoroutine(Shake(duration, intensity));
        }

        /// <summary>
        /// Predefined shake preset for small events (pickup, place)
        /// </summary>
        public void TriggerSmallShake()
        {
            TriggerShake(0.15f, 0.1f);
        }

        /// <summary>
        /// Predefined shake preset for medium events (cooking complete)
        /// </summary>
        public void TriggerMediumShake()
        {
            TriggerShake(0.3f, 0.3f);
        }

        /// <summary>
        /// Predefined shake preset for large events (wrong order, level complete)
        /// </summary>
        public void TriggerLargeShake()
        {
            TriggerShake(0.5f, 0.7f);
        }

        private IEnumerator Shake(float duration, float intensity)
        {
            float elapsed = 0f;
            Vector3 startPosition = cameraTransform.localPosition;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                float curveValue = shakeCurve.Evaluate(progress);

                // Random offset with decreasing intensity
                float offsetX = Random.Range(-1f, 1f) * intensity * curveValue;
                float offsetY = Random.Range(-1f, 1f) * intensity * curveValue;

                cameraTransform.localPosition = originalPosition + new Vector3(offsetX, offsetY, 0);

                yield return null;
            }

            // Reset to original position
            cameraTransform.localPosition = originalPosition;
            shakeCoroutine = null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
