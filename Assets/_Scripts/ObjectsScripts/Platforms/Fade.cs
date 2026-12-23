using Assets._Scripts.ObjectsScripts.Bots;
using Assets._Scripts.ObjectsScripts.Player;
using DG.Tweening;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Platforms
{
    public class Fade : MonoBehaviour
    {
        [Header("Настройки")]
        public float timeBeforeFade = 1.0f;   // Пауза после активации
        public float fadeDuration = 2.0f;     // Время растворения
        public float respawnDelay = 3.0f;     // Через сколько вернётся
        public bool resetOnRespawn = true;    // Сбрасывать активацию после возврата

        private Renderer stepRenderer;
        private Collider stepCollider;
        private Material stepMaterial;
        private Color originalColor;

        private bool isActivated = false; // Защита от повторного запуска
        private Sequence currentSequence;

        private float originalSurface;
        private Color originalBaseColor;
        private int originalSrcBlend, originalDstBlend, originalZWrite, originalRenderQueue;

        void Start()
        {
            stepRenderer = GetComponent<Renderer>();
            stepCollider = GetComponent<Collider>();

            if (stepRenderer != null)
            {
                stepMaterial = stepRenderer.material;
                originalColor = stepMaterial.color;

                originalSurface = stepMaterial.GetFloat("_Surface");
                originalBaseColor = stepMaterial.GetColor("_BaseColor");
                originalSrcBlend = stepMaterial.GetInt("_SrcBlend");
                originalDstBlend = stepMaterial.GetInt("_DstBlend");
                originalZWrite = stepMaterial.GetInt("_ZWrite");
                originalRenderQueue = stepMaterial.renderQueue;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isActivated == false && (other.TryGetComponent<PlayerMB>(out _) || other.TryGetComponent<BotMB>(out _)))
            {
                Debug.Log("STEP STAIR");

                isActivated = true;
                StartFadeSequence();

                // Включаем прозрачность
                stepMaterial.SetFloat("_Surface", 1); // 1 = Transparent
                stepMaterial.SetFloat("_Blend", 0);   // Alpha blending
                stepMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                stepMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                stepMaterial.SetInt("_ZWrite", 0);
                stepMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                stepMaterial.renderQueue = 3000;
            }
        }

        void StartFadeSequence()
        {
            currentSequence?.Kill();

            currentSequence = DOTween.Sequence();

            // 1. Пауза после активации
            currentSequence.AppendInterval(timeBeforeFade);

            // 2. Плавное исчезновение
            currentSequence.Append(stepMaterial.DOFade(0f, fadeDuration));

            // 3. Отключаем коллайдер и рендер — ступенька «пропала»
            currentSequence.OnComplete(() =>
            {
                stepCollider.enabled = false;
                stepRenderer.enabled = false;

                // 4. Возврат через respawnDelay
                DOVirtual.DelayedCall(respawnDelay, RespawnStep);
            });
        }

        void RespawnStep()
        {
            stepMaterial.color = originalColor;
            stepRenderer.enabled = true;
            stepCollider.enabled = true;

            if (resetOnRespawn)
                isActivated = false; // Снова можно активировать

            RestoreMaterialOpaque(stepMaterial);
        }

        private void RestoreMaterialOpaque(Material mat)
        {
            mat.SetFloat("_Surface", originalSurface);
            mat.SetColor("_BaseColor", originalBaseColor);
            mat.SetInt("_SrcBlend", originalSrcBlend);
            mat.SetInt("_DstBlend", originalDstBlend);
            mat.SetInt("_ZWrite", originalZWrite);
            mat.renderQueue = originalRenderQueue;

            // Ключевые слова тоже нужно вернуть в исходное состояние
            if (originalSurface < 0.5f) // если изначально был Opaque
            {
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
        }
    }
}
