using System;
using System.Collections;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Упрощённый контроллер анимаций сказочного персонажа (под 2–3 клипа и триггер ChangeAnim).
    /// Сохраняет совместимость с ARCharacterController и GameManager.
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

        [Header("Параметр Animator")]
        [Tooltip("Имя триггера в Animator Controller для переключения анимаций")]
        [SerializeField] private string changeAnimTrigger = "ChangeAnim";

        [Header("Настройки анимации")]
        [Tooltip("Задержка перед началом действия после появления (сек)")]
        [SerializeField] private float greetingDelay = 0.3f;

        [Tooltip("Задержка перед возвратом в Idle (сек)")]
        [SerializeField] private float idleTransitionDelay = 0.5f;

        [Header("Масштаб появления")]
        [Tooltip("Анимировать масштаб при появлении (pop-in эффект)")]
        [SerializeField] private bool animateScaleOnAppear = true;

        [Tooltip("Длительность анимации масштаба (сек)")]
        [SerializeField] private float scaleDuration = 0.5f;

        // ─────────────────────────────────────────────────────────────
        //  События
        // ─────────────────────────────────────────────────────────────

        public event Action OnGreetingComplete;
        public event Action OnDisappearComplete;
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

        public void Initialize(CharacterData data)
        {
            characterData = data;
            if (data != null)
            {
                _targetScale = Vector3.one * data.characterScale;
            }
        }

        /// <summary>
        /// Запускает последовательность появления:
        /// pop-in → триггер ChangeAnim → возврат в Idle.
        /// </summary>
        public void PlayAppearSequence()
        {
            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(AppearSequenceCoroutine());
        }

        /// <summary>
        /// Запускает уменьшение масштаба при потере маркера.
        /// </summary>
        public void PlayDisappearSequence()
        {
            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(DisappearSequenceCoroutine());
        }

        /// <summary>
        /// Переключает анимацию на следующую по кругу (через триггер ChangeAnim).
        /// </summary>
        public void TriggerNextAnimation()
        {
            TriggerChangeAnim(CharacterAnimationType.Talking);
        }

        public void PlayTalking()
        {
            TriggerChangeAnim(CharacterAnimationType.Talking);
        }

        public void PlayDancing()
        {
            TriggerChangeAnim(CharacterAnimationType.Dancing);
        }

        public void PlayIdle()
        {
            _currentAnimation = CharacterAnimationType.Idle;
            OnAnimationChanged?.Invoke(CharacterAnimationType.Idle);
        }

        public void PlayAnimation(CharacterAnimationType type)
        {
            if (type == CharacterAnimationType.Idle)
            {
                PlayIdle();
            }
            else
            {
                TriggerChangeAnim(type);
            }
        }

        public CharacterAnimationType CurrentAnimation => _currentAnimation;

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        private void TriggerChangeAnim(CharacterAnimationType targetType)
        {
            if (_animator == null) return;

            if (HasTrigger(changeAnimTrigger))
            {
                _animator.SetTrigger(changeAnimTrigger);
            }
            else
            {
                Debug.LogWarning($"[CharacterAnimator] Триггер '{changeAnimTrigger}' не найден в Animator Controller.");
            }

            _currentAnimation = targetType;
            OnAnimationChanged?.Invoke(targetType);
        }

        private bool HasTrigger(string triggerName)
        {
            if (string.IsNullOrEmpty(triggerName) || _animator == null) return false;

            foreach (var param in _animator.parameters)
            {
                if (param.name == triggerName && param.type == AnimatorControllerParameterType.Trigger)
                {
                    return true;
                }
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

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

                    float scale = Mathf.Sin(t * Mathf.PI * 0.5f);
                    if (t > 0.7f)
                    {
                        scale = 1f + Mathf.Sin((t - 0.7f) / 0.3f * Mathf.PI) * 0.1f;
                    }

                    transform.localScale = _targetScale * scale;
                    yield return null;
                }

                transform.localScale = _targetScale;
            }

            // Шаг 2: Пауза и запуск действия через триггер ChangeAnim
            yield return new WaitForSeconds(greetingDelay);

            AnimationClipData greetingAnim = characterData?.GetAnimation(CharacterAnimationType.Greeting);
            float greetingDuration = greetingAnim?.duration ?? 2f;

            TriggerChangeAnim(CharacterAnimationType.Greeting);
            yield return new WaitForSeconds(greetingDuration);

            OnGreetingComplete?.Invoke();

            // Шаг 3: Возврат в спокойное состояние (если цикл в Animator замкнут, стрелка сама вернёт в Idle)
            yield return new WaitForSeconds(idleTransitionDelay);
            PlayIdle();

            _animationCoroutine = null;
        }

        private IEnumerator DisappearSequenceCoroutine()
        {
            AnimationClipData disappearAnim = characterData?.GetAnimation(CharacterAnimationType.Disappear);
            float disappearDuration = disappearAnim?.duration ?? 0.5f;

            _currentAnimation = CharacterAnimationType.Disappear;
            OnAnimationChanged?.Invoke(CharacterAnimationType.Disappear);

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