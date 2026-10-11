using System.Collections;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Главный контроллер AR-персонажа.
    /// Координирует: появление/исчезновение модели, анимации, звуки и визуальные эффекты.
    /// Размещается на дочернем GameObject внутри Image Target.
    ///
    /// Иерархия в сцене:
    ///   [Image Target]
    ///     └── [ARCharacter]          ← этот компонент
    ///           ├── [3D Model]       ← CharacterAnimator
    ///           └── [Effects]        ← ParticleEffectsManager
    /// </summary>
    public class ARCharacterController : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Данные персонажа")]
        [Tooltip("ScriptableObject с настройками этого персонажа")]
        [SerializeField] private CharacterData characterData;

        [Header("Компоненты")]
        [Tooltip("Контроллер анимаций персонажа")]
        [SerializeField] private CharacterAnimator characterAnimator;

        [Tooltip("Менеджер частиц (эффекты искр и магии)")]
        [SerializeField] private ParticleEffectsManager particleEffectsManager;

        [Tooltip("Корневой объект 3D-модели персонажа")]
        [SerializeField] private GameObject characterModelRoot;

        [Header("Смещение персонажа")]
        [Tooltip("Переопределить Y-смещение из CharacterData")]
        [SerializeField] private bool overrideYOffset = false;

        [Tooltip("Y-смещение персонажа над маркером (м)")]
        [SerializeField] private float yOffset = 0f;

        [Header("Поведение")]
        [Tooltip("Длительность Idle перед автоматическим проигрыванием истории (сек). 0 = отключено")]
        [SerializeField] private float autoStoryDelay = 5f;

        [Tooltip("Автоматически танцевать при повторном обнаружении (не первый раз)")]
        [SerializeField] private bool danceOnRepeatDiscovery = true;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        private bool _isVisible = false;
        private bool _isFirstDiscovery = true;
        private Coroutine _autoStoryCoroutine;

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            ValidateAndAutoAssign();
            ApplyCharacterData();

            // Персонаж изначально скрыт
            SetCharacterVisible(false);
        }

        private void OnDestroy()
        {
            // Отписываемся от событий аниматора
            if (characterAnimator != null)
            {
                characterAnimator.OnGreetingComplete -= HandleGreetingComplete;
                characterAnimator.OnDisappearComplete -= HandleDisappearComplete;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы (вызываются из VuforiaImageTracker)
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Вызывается при обнаружении маркера Vuforia.
        /// Запускает последовательность появления персонажа.
        /// </summary>
        public void OnTargetFound()
        {
            if (_isVisible) return;

            Debug.Log($"[ARCharacterController] Маркер найден! Персонаж: {characterData?.characterName}");

            _isVisible = true;

            // Определяем — первое ли это обнаружение данного персонажа
            bool firstTime = _isFirstDiscovery;

            // Показываем модель
            SetCharacterVisible(true);

            // Запускаем эффекты частиц
            particleEffectsManager?.PlayAppearEffects(firstTime);

            // Воспроизводим звук появления
            AudioManager.Instance?.PlayCharacterAppearSound();

            // Запускаем анимацию появления
            characterAnimator?.PlayAppearSequence();

            // Подписываемся на завершение приветствия
            if (characterAnimator != null)
                characterAnimator.OnGreetingComplete += HandleGreetingComplete;

            // Воспроизводим приветственный голосовой ролик
            if (characterData?.greetingVoiceLine != null)
            {
                // Небольшая задержка, чтобы звук не опережал анимацию
                StartCoroutine(DelayedVoiceLine(characterData.greetingVoiceLine, 0.5f));
            }

            // Уведомляем UI
            UIManager.Instance?.ShowCharacterInfo(characterData, firstTime);

            if (firstTime)
            {
                _isFirstDiscovery = false;
                HandleFirstDiscovery();
            }
            else if (danceOnRepeatDiscovery)
            {
                // При повторном обнаружении — сначала приветствие, потом танец
                StartCoroutine(DanceAfterGreetingCoroutine());
            }
        }

        /// <summary>
        /// Вызывается при потере маркера Vuforia.
        /// Запускает последовательность исчезновения персонажа.
        /// </summary>
        public void OnTargetLost()
        {
            if (!_isVisible) return;

            Debug.Log($"[ARCharacterController] Маркер потерян. Персонаж: {characterData?.characterName}");

            // Останавливаем автоматический рассказ
            if (_autoStoryCoroutine != null)
            {
                StopCoroutine(_autoStoryCoroutine);
                _autoStoryCoroutine = null;
            }

            // Отписываемся от события аниматора
            if (characterAnimator != null)
                characterAnimator.OnGreetingComplete -= HandleGreetingComplete;

            // Воспроизводим звук исчезновения
            if (characterData?.disappearSound != null)
                AudioManager.Instance?.PlaySFX(characterData.disappearSound);

            // Запускаем анимацию исчезновения
            if (characterAnimator != null)
            {
                characterAnimator.OnDisappearComplete += HandleDisappearComplete;
                characterAnimator.PlayDisappearSequence();
            }
            else
            {
                // Если аниматора нет — просто скрываем
                SetCharacterVisible(false);
            }

            // Останавливаем эффекты
            particleEffectsManager?.PlayDisappearEffects();

            // Скрываем UI панель персонажа
            UIManager.Instance?.HideCharacterInfo();
        }

        /// <summary>
        /// Заставляет персонажа рассказать историю (анимация + голос).
        /// </summary>
        public void TellStory()
        {
            if (!_isVisible) return;

            characterAnimator?.PlayTalking();

            if (characterData?.storyVoiceLine != null)
            {
                AudioManager.Instance?.PlayVoiceLine(
                    characterData.storyVoiceLine,
                    onFinished: () => characterAnimator?.PlayIdle()
                );
            }
        }

        /// <summary>
        /// Данные персонажа этого контроллера.
        /// </summary>
        public CharacterData CharacterData => characterData;

        // ─────────────────────────────────────────────────────────────
        //  Обработчики событий
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Вызывается по завершении анимации приветствия.
        /// </summary>
        private void HandleGreetingComplete()
        {
            characterAnimator.OnGreetingComplete -= HandleGreetingComplete;

            Debug.Log("[ARCharacterController] Приветствие завершено, переход в Idle.");

            // Запускаем автоматический рассказ через задержку
            if (autoStoryDelay > 0f && _isVisible)
            {
                _autoStoryCoroutine = StartCoroutine(AutoStoryCoroutine());
            }
        }

        /// <summary>
        /// Вызывается по завершении анимации исчезновения.
        /// </summary>
        private void HandleDisappearComplete()
        {
            if (characterAnimator != null)
                characterAnimator.OnDisappearComplete -= HandleDisappearComplete;

            _isVisible = false;
            SetCharacterVisible(false);
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Обрабатывает первое обнаружение персонажа.
        /// Уведомляет GameManager и AudioManager.
        /// </summary>
        private void HandleFirstDiscovery()
        {
            Debug.Log($"[ARCharacterController] Первое обнаружение персонажа: {characterData?.characterName}!");

            // Сохраняем прогресс
            GameManager.Instance?.RegisterCharacterDiscovered(characterData?.characterId);

            // Звук обнаружения
            AudioManager.Instance?.PlayDiscoverySound();

            // Тема персонажа
            if (characterData?.backgroundTheme != null)
                AudioManager.Instance?.PlayBackgroundMusic(characterData.backgroundTheme);

            // Вспышка частиц
            particleEffectsManager?.PlayStarBurst();
        }

        /// <summary>
        /// Устанавливает видимость модели персонажа.
        /// </summary>
        private void SetCharacterVisible(bool visible)
        {
            if (characterModelRoot != null)
                characterModelRoot.SetActive(visible);
        }

        /// <summary>
        /// Применяет настройки из CharacterData (смещение, масштаб).
        /// </summary>
        private void ApplyCharacterData()
        {
            if (characterData == null) return;

            // Применяем Y-смещение
            float yOff = overrideYOffset ? yOffset : characterData.yOffset;
            Vector3 pos = transform.localPosition;
            pos.y = yOff;
            transform.localPosition = pos;

            // Передаём данные дочерним компонентам
            characterAnimator?.Initialize(characterData);
            particleEffectsManager?.Initialize(characterData);
        }

        /// <summary>
        /// Проверяет наличие компонентов и пытается найти их автоматически.
        /// </summary>
        private void ValidateAndAutoAssign()
        {
            if (characterAnimator == null)
                characterAnimator = GetComponentInChildren<CharacterAnimator>();

            if (particleEffectsManager == null)
                particleEffectsManager = GetComponentInChildren<ParticleEffectsManager>();

            if (characterModelRoot == null && characterAnimator != null)
                characterModelRoot = characterAnimator.gameObject;

            if (characterData == null)
                Debug.LogError("[ARCharacterController] CharacterData не назначен! Назначьте в инспекторе.");
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Ждёт autoStoryDelay секунд, затем автоматически воспроизводит историю.
        /// </summary>
        private IEnumerator AutoStoryCoroutine()
        {
            yield return new WaitForSeconds(autoStoryDelay);

            if (_isVisible)
            {
                Debug.Log("[ARCharacterController] Автоматический запуск рассказа истории.");
                TellStory();
            }

            _autoStoryCoroutine = null;
        }

        /// <summary>
        /// Ждёт завершения анимации приветствия, затем запускает танец.
        /// </summary>
        private IEnumerator DanceAfterGreetingCoroutine()
        {
            // Ждём немного дольше анимации приветствия
            AnimationClipData greetingAnim = characterData?.GetAnimation(CharacterAnimationType.Greeting);
            float wait = (greetingAnim?.duration ?? 2f) + 1f;

            yield return new WaitForSeconds(wait);

            if (_isVisible)
            {
                characterAnimator?.PlayDancing();

                // После танца — вернуться в Idle
                AnimationClipData danceAnim = characterData?.GetAnimation(CharacterAnimationType.Dancing);
                float danceDuration = danceAnim?.duration ?? 3f;
                yield return new WaitForSeconds(danceDuration);

                if (_isVisible)
                    characterAnimator?.PlayIdle();
            }
        }

        /// <summary>
        /// Воспроизводит голосовую реплику с задержкой.
        /// </summary>
        private IEnumerator DelayedVoiceLine(AudioClip clip, float delay)
        {
            yield return new WaitForSeconds(delay);
            AudioManager.Instance?.PlayVoiceLine(clip);
        }
    }
}
