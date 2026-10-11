using System.Collections;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Менеджер эффектов частиц (искры, магия).
    /// Воспроизводит эффекты при появлении и исчезновении персонажей.
    /// Размещается на отдельном GameObject в сцене или на Image Target.
    /// </summary>
    public class ParticleEffectsManager : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Системы частиц")]
        [Tooltip("Главный эффект искр при появлении персонажа")]
        [SerializeField] private ParticleSystem sparkleAppearEffect;

        [Tooltip("Эффект звёздочек, летящих по кругу вокруг персонажа")]
        [SerializeField] private ParticleSystem orbitStarsEffect;

        [Tooltip("Эффект вспышки при первом обнаружении")]
        [SerializeField] private ParticleSystem discoveryFlashEffect;

        [Tooltip("Эффект исчезновения (рассыпание частицами)")]
        [SerializeField] private ParticleSystem disappearEffect;

        [Tooltip("Эффект постоянного магического ореола вокруг персонажа")]
        [SerializeField] private ParticleSystem ambientMagicEffect;

        [Header("Настройки цвета")]
        [Tooltip("Переопределить цвет частиц из CharacterData")]
        [SerializeField] private bool overrideColorFromData = true;

        [Tooltip("Цвет частиц (если overrideColorFromData = false)")]
        [SerializeField] private Color defaultSparkleColor = new Color(1f, 0.9f, 0.2f);

        [Header("Настройки эффектов")]
        [Tooltip("Масштабировать эффекты относительно масштаба персонажа")]
        [SerializeField] private bool scaleWithCharacter = true;

        [Tooltip("Задержка перед запуском орбитального эффекта (сек)")]
        [SerializeField] private float orbitStartDelay = 1.0f;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        private Color _activeColor;
        private bool _isAmbientPlaying = false;
        private Coroutine _effectsCoroutine;

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            _activeColor = defaultSparkleColor;

            // По умолчанию останавливаем все системы частиц
            StopAllEffects();
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Инициализирует эффекты с данными конкретного персонажа.
        /// </summary>
        /// <param name="data">Данные персонажа (CharacterData).</param>
        public void Initialize(CharacterData data)
        {
            if (data == null) return;

            if (overrideColorFromData)
            {
                _activeColor = data.sparkleColor;
                ApplyColorToEffects(_activeColor);
            }

            if (scaleWithCharacter)
            {
                ApplyScaleToEffects(data.characterScale);
            }
        }

        /// <summary>
        /// Запускает полную последовательность эффектов появления:
        /// вспышка → искры → орбитальный эффект → постоянный ореол.
        /// </summary>
        /// <param name="isFirstDiscovery">Первое обнаружение — добавляет вспышку.</param>
        public void PlayAppearEffects(bool isFirstDiscovery = false)
        {
            if (_effectsCoroutine != null)
                StopCoroutine(_effectsCoroutine);

            _effectsCoroutine = StartCoroutine(AppearEffectsCoroutine(isFirstDiscovery));
        }

        /// <summary>
        /// Запускает эффекты исчезновения персонажа.
        /// </summary>
        public void PlayDisappearEffects()
        {
            if (_effectsCoroutine != null)
                StopCoroutine(_effectsCoroutine);

            // Останавливаем постоянные эффекты
            StopAmbientEffects();

            // Воспроизводим эффект исчезновения
            PlayEffect(disappearEffect);

            Debug.Log("[ParticleEffectsManager] Эффекты исчезновения запущены.");
        }

        /// <summary>
        /// Запускает постоянный магический ореол вокруг персонажа.
        /// </summary>
        public void StartAmbientEffects()
        {
            if (!_isAmbientPlaying && ambientMagicEffect != null)
            {
                ambientMagicEffect.Play();
                _isAmbientPlaying = true;
            }
        }

        /// <summary>
        /// Останавливает постоянный магический ореол.
        /// </summary>
        public void StopAmbientEffects()
        {
            if (ambientMagicEffect != null && ambientMagicEffect.isPlaying)
            {
                ambientMagicEffect.Stop();
                _isAmbientPlaying = false;
            }

            if (orbitStarsEffect != null && orbitStarsEffect.isPlaying)
            {
                orbitStarsEffect.Stop();
            }
        }

        /// <summary>
        /// Мгновенно останавливает все системы частиц.
        /// </summary>
        public void StopAllEffects()
        {
            StopEffect(sparkleAppearEffect);
            StopEffect(orbitStarsEffect);
            StopEffect(discoveryFlashEffect);
            StopEffect(disappearEffect);
            StopEffect(ambientMagicEffect);
            _isAmbientPlaying = false;
        }

        /// <summary>
        /// Воспроизводит разовый эффект звезды (при получении награды).
        /// </summary>
        public void PlayStarBurst()
        {
            // Создаём одноразовый эффект вспышки
            if (discoveryFlashEffect != null)
            {
                discoveryFlashEffect.Stop();
                discoveryFlashEffect.Play();
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Применяет цвет ко всем системам частиц.
        /// </summary>
        private void ApplyColorToEffects(Color color)
        {
            ApplyColorToSystem(sparkleAppearEffect, color);
            ApplyColorToSystem(orbitStarsEffect, color);
            ApplyColorToSystem(ambientMagicEffect, color);
        }

        /// <summary>
        /// Применяет цвет к одной системе частиц (стартовый цвет).
        /// </summary>
        private void ApplyColorToSystem(ParticleSystem ps, Color color)
        {
            if (ps == null) return;

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
        }

        /// <summary>
        /// Масштабирует системы частиц пропорционально масштабу персонажа.
        /// </summary>
        private void ApplyScaleToEffects(float scale)
        {
            ApplyScaleToSystem(sparkleAppearEffect, scale);
            ApplyScaleToSystem(orbitStarsEffect, scale);
            ApplyScaleToSystem(ambientMagicEffect, scale);
        }

        /// <summary>
        /// Масштабирует одну систему частиц.
        /// </summary>
        private void ApplyScaleToSystem(ParticleSystem ps, float scale)
        {
            if (ps == null) return;

            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(
                main.startSize.constantMin * scale,
                main.startSize.constantMax * scale
            );
        }

        /// <summary>
        /// Воспроизводит систему частиц.
        /// </summary>
        private void PlayEffect(ParticleSystem ps)
        {
            if (ps == null) return;
            ps.Stop();
            ps.Play();
        }

        /// <summary>
        /// Останавливает систему частиц.
        /// </summary>
        private void StopEffect(ParticleSystem ps)
        {
            if (ps != null && ps.isPlaying)
                ps.Stop();
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Последовательность эффектов при появлении персонажа.
        /// </summary>
        private IEnumerator AppearEffectsCoroutine(bool isFirstDiscovery)
        {
            // Шаг 1: Вспышка при первом обнаружении
            if (isFirstDiscovery)
            {
                PlayEffect(discoveryFlashEffect);
                yield return new WaitForSeconds(0.3f);
            }

            // Шаг 2: Главный искровой эффект
            PlayEffect(sparkleAppearEffect);
            Debug.Log("[ParticleEffectsManager] Эффект искр запущен.");

            // Шаг 3: Запуск орбитального эффекта с задержкой
            yield return new WaitForSeconds(orbitStartDelay);
            PlayEffect(orbitStarsEffect);

            // Шаг 4: Запуск постоянного магического ореола
            StartAmbientEffects();

            _effectsCoroutine = null;
        }
    }
}
