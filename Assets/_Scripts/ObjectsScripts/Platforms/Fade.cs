using Assets._Scripts.ObjectsScripts.Bots;
using Assets._Scripts.ObjectsScripts.Player;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;


namespace Assets._Scripts.ObjectsScripts.Platforms
{
    public class Fade : MonoBehaviour
    {
        [Header("Настройки")]
        public float timeBeforeFade = 1.0f;
        public float fadeDuration = 2.0f;
        public float respawnDelay = 3.0f;
        public bool resetOnRespawn = true;

        // Shared only by steps using the same URP Lit source. Never modify the source asset.
        private sealed class FadeMaterial
        {
            public readonly Material Transparent;
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
            public int Users;

            public FadeMaterial(Material source)
            {
                // A serialized Lit material keeps its transparent shader variant in WebGL.
                Transparent = new Material(Resources.Load<Material>("FadingStep"))
                {
                    name = source.name + " (Fade)",
                    mainTexture = source.mainTexture,
                    mainTextureScale = source.mainTextureScale,
                    mainTextureOffset = source.mainTextureOffset,
                    color = source.color
                };
                Transparent.SetFloat("_Smoothness", source.GetFloat("_Smoothness"));
                Transparent.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            }
        }

        private static readonly Dictionary<Material, FadeMaterial> Materials = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Renderer _renderer;
        private Collider _surface;
        private Material _original;
        private FadeMaterial _fade;
        private Color _color;
        private bool _activated;
        private Tween _timer;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _surface = GetComponent<Collider>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_activated || !isActiveAndEnabled ||
                (!other.TryGetComponent<PlayerMB>(out _) && !other.TryGetComponent<BotMB>(out _)))
                return;

            _activated = true;
            _timer = DOVirtual.DelayedCall(timeBeforeFade, BeginFade, false);
        }

        private void BeginFade()
        {
            if (_fade == null)
            {
                _original = _renderer.sharedMaterial;
                if (!Materials.TryGetValue(_original, out _fade))
                {
                    _fade = new FadeMaterial(_original);
                    Materials.Add(_original, _fade);
                }
                _fade.Users++;
            }

            _color = _original.GetColor(BaseColor);
            _renderer.sharedMaterial = _fade.Transparent;
            _timer = DOVirtual.Float(_color.a, 0f, fadeDuration, SetAlpha)
                .SetEase(Ease.OutQuad).OnComplete(Hide);
        }

        private void SetAlpha(float alpha)
        {
            _color.a = alpha;
            // Unity copies the block. Only slot zero fades on multi-material platforms.
            _fade.Block.SetColor(BaseColor, _color);
            _renderer.SetPropertyBlock(_fade.Block, 0);
        }

        private void Hide()
        {
            _surface.enabled = false;
            _renderer.enabled = false;
            _renderer.SetPropertyBlock(null, 0);
            _renderer.sharedMaterial = _original;
            _timer = DOVirtual.DelayedCall(respawnDelay, RespawnStep, false);
        }

        private void RespawnStep()
        {
            _timer = null;
            _renderer.enabled = true;
            _surface.enabled = true;
            if (resetOnRespawn) _activated = false;
        }

        private void OnDestroy()
        {
            _timer?.Kill();
            if (_fade == null) return;
            if (_renderer && _renderer.sharedMaterial == _fade.Transparent)
            {
                _renderer.SetPropertyBlock(null, 0);
                _renderer.sharedMaterial = _original;
            }
            if (--_fade.Users == 0)
            {
                Materials.Remove(_original);
                Destroy(_fade.Transparent);
            }
        }
    }
}