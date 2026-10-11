using System;
using System.Collections;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Контроллер анимаций сказочного персонажа.
    /// Управляет переходами между состояниями: Idle, Greeting, Talking, Dancing, Disappear.
    /// Требует наличия компонента Animator на том же GameObject.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Данные персонажа")]
        [Tooltip("ScriptableObject с конфигурацией персонажа")]
        [SerializeField] private CharacterData characterData;

        [Header("Настройки анимации")]
        [Tooltip("Задержка перед началом анимации приветствия после появления (сек)")]
        [SerializeField] private float greetingDelay = 0.3f;

        [Tooltip("Задержка перед переходом в Idle после завершения приветствия (сек)")]
        [SerializeField] private float idleTransitionDelay = 0.5f;

        [Header("Масштаб появления")]
        [Tooltip("Анимировать масштаб при появлении (pop-in эффект)")]
        [SerializeField] private bool animateScaleOnAppear = true;

        [Tooltip("Длительность анимации масштаба (сек)")]
        [SerializeField] private float scaleDuration = 0.5f;

        // ─────────────────────────────────────────────────────────────
        //  События
        // ─────────────────────────────────────────────────────────────

        /// <summary>Вызывается при завершении анимации приветствия.</summary>
        public event Action OnGreetingComplete;

        /// <summary>Вызывается при завершении анимации исчезновения.</summary>
        public event Action OnDisappearComplete;

        /// <summary>Вызывается при смене анимации.</summary>
        public event Action<CharacterAnimationType> OnAnimationChanged;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        private Animator _animator;
        private CharacterAnimationType _currentAnimation = CharacterAnimationType.Idle;
        private Coroutine _animationCoroutine;
        private Vector3 _targetScale;

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            _animator = GetComponent<Animator>();

            // Запоминаем целевой масштаб из настроек CharacterData или текущего transform
            if (characterData != null)
            {
                _targetScale = Vector3.one * characterData.characterScale;
            }
            else
            {
                _targetScale = transform.localScale;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Устанавливает данные персонажа во время выполнения.
        /// </summary>
        public void Initialize(CharacterData data)
        {
            characterData = data;
            if (data != null)
            {
                _targetScale = Vector3.one * data.characterScale;
            }
        }

        /// <summary>
        /// Запускает полную последовательность появления:
        /// pop-in → Greeting → переход в Idle.
        /// </summary>
        public void PlayAppearSequence()
        {
            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(AppearSequenceCoroutine());
        }

        /// <summary>
        /// Запускает анимацию исчезновения и затем деактивирует объект.
        /// </summary>
        public void PlayDisappearSequence()
        {
            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(DisappearSequenceCoroutine());
        }

        /// <summary>
        /// Проигрывает анимацию «Talking» (рассказывает историю).
        /// </summary>
        public void PlayTalking()
        {
            SetAnimation(CharacterAnimationType.Talking);
        }

        /// <summary>
        /// Проигрывает анимацию «Dancing» (праздничный танец).
        /// </summary>
        public void PlayDancing()
        {
            SetAnimation(CharacterAnimationType.Dancing);
        }

        /// <summary>
        /// Возвращает персонажа в анимацию ожидания (Idle).
        /// </summary>
        public void PlayIdle()
        {
            SetAnimation(CharacterAnimationType.Idle);
        }

        /// <summary>
        /// Воспроизводит анимацию заданного типа.
        /// </summary>
        public void PlayAnimation(CharacterAnimationType type)
        {
            SetAnimation(type);
        }

        /// <summary>
        /// Текущий тип анимации.
        /// </summary>
        public CharacterAnimationType CurrentAnimation => _currentAnimation;

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Устанавливает параметр аниматора для воспроизведения нужной анимации.
        /// </summary>
        private void SetAnimation(CharacterAnimationType type)
        {
            if (_animator == null) return;

            // Ищем конфигурацию анимации в CharacterData
            if (characterData != null)
            {
                AnimationClipData animData = characterData.GetAnimation(type);

                if (animData != null && !string.IsNullOrEmpty(animData.animatorParameterName))
                {
                    if (animData.isTrigger)
                    {
                        _animator.SetTrigger(animData.animatorParameterName);
                    }
                    else
                    {
                        // Сбрасываем все bool-параметры перед установкой нового
                        ResetAllBoolParameters();
                        _animator.SetBool(animData.animatorParameterName, true);
                    }
                }
                else
                {
                    // Если анимация не задана — используем имя типа как параметр
                    TrySetParameterByName(type.ToString());
                }
            }
            else
            {
                // Нет CharacterData — попробуем использовать имя типа напрямую
                TrySetParameterByName(type.ToString());
            }

            _currentAnimation = type;
            OnAnimationChanged?.Invoke(type);

            Debug.Log($"[CharacterAnimator] Смена анимации: {type}");
        }

        /// <summary>
        /// Пытается установить триггер аниматора по имени.
        /// Не выбрасывает исключение, если параметр не найден.
        /// </summary>
        private void TrySetParameterByName(string parameterName)
        {
            if (_animator == null) return;

            // Проверяем наличие параметра
            foreach (var param in _animator.parameters)
            {
                if (param.name == parameterName)
                {
                    if (param.type == AnimatorControllerParameterType.Trigger)
                        _animator.SetTrigger(parameterName);
                    else if (param.type == AnimatorControllerParameterType.Bool)
                        _animator.SetBool(parameterName, true);
                    return;
                }
            }

            Debug.LogWarning($"[CharacterAnimator] Параметр аниматора '{parameterName}' не найден.");
        }

        /// <summary>
        /// Сбрасывает все bool-параметры аниматора (для корректного переключения состояний).
        /// </summary>
        private void ResetAllBoolParameters()
        {
            if (_animator == null) return;

            foreach (var param in _animator.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Bool)
                {
                    _animator.SetBool(param.name, false);
                }
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Последовательность появления персонажа:
        /// 1. Pop-in масштабирование.
        /// 2. Воспроизведение приветственной анимации.
        /// 3. Переход в Idle.
        /// </summary>
        private IEnumerator AppearSequenceCoroutine()
        {
            // Шаг 1: Pop-in анимация масштаба
            if (animateScaleOnAppear)
            {
                transform.localScale = Vector3.zero;
                float elapsed = 0f;

                while (elapsed < scaleDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / scaleDuration;

                    // Эффект «пружины» — слегка перескакивает за целевой масштаб
                    float scale = Mathf.Sin(t * Mathf.PI * 0.5f);
                    if (t > 0.7f)
                    {
                        // Небольшое «перелетание» для живости
                        scale = 1f + Mathf.Sin((t - 0.7f) / 0.3f * Mathf.PI) * 0.1f;
                    }

                    transform.localScale = _targetScale * scale;
                    yield return null;
                }

                transform.localScale = _targetScale;
            }

            // Шаг 2: Задержка перед приветствием
            yield return new WaitForSeconds(greetingDelay);

            // Шаг 3: Приветственная анимация
            AnimationClipData greetingAnim = characterData?.GetAnimation(CharacterAnimationType.Greeting);
            float greetingDuration = greetingAnim?.duration ?? 2f;

            SetAnimation(CharacterAnimationType.Greeting);
            yield return new WaitForSeconds(greetingDuration);

            OnGreetingComplete?.Invoke();

            // Шаг 4: Переход в Idle
            yield return new WaitForSeconds(idleTransitionDelay);
            SetAnimation(CharacterAnimationType.Idle);

            _animationCoroutine = null;
        }

        /// <summary>
        /// Последовательность исчезновения:
        /// 1. Воспроизведение анимации Disappear.
        /// 2. Уменьшение масштаба до нуля.
        /// 3. Деактивация GameObject.
        /// </summary>
        private IEnumerator DisappearSequenceCoroutine()
        {
            AnimationClipData disappearAnim = characterData?.GetAnimation(CharacterAnimationType.Disappear);
            float disappearDuration = disappearAnim?.duration ?? 0.5f;

            SetAnimation(CharacterAnimationType.Disappear);

            // Параллельно уменьшаем масштаб
            float elapsed = 0f;
            Vector3 startScale = transform.localScale;

            while (elapsed < disappearDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / disappearDuration;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            transform.localScale = Vector3.zero;

            OnDisappearComplete?.Invoke();
            _animationCoroutine = null;
        }
    }
}
