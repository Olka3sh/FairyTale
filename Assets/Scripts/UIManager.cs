using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARFairyTale
{
    /// <summary>
    /// Singleton-менеджер пользовательского интерфейса.
    /// Управляет отображением:
    /// - Панели подсказки (навести камеру на постер)
    /// - Панели информации о персонаже
    /// - Звёзд прогресса
    /// - Анимации наград при первом обнаружении
    ///
    /// Требует Canvas в иерархии сцены.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Singleton
        // ─────────────────────────────────────────────────────────────

        private static UIManager _instance;

        /// <summary>
        /// Глобальная точка доступа к UIManager.
        /// </summary>
        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<UIManager>();
                return _instance;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Панель подсказки сканирования
        // ─────────────────────────────────────────────────────────────

        [Header("Панель подсказки сканирования")]
        [Tooltip("Панель с инструкцией для пользователя")]
        [SerializeField] private GameObject scanHintPanel;

        [Tooltip("Иконка анимации сканирования")]
        [SerializeField] private Image scanAnimationIcon;

        [Tooltip("Текст подсказки")]
        [SerializeField] private TextMeshProUGUI scanHintText;

        [Tooltip("Текст подсказки по умолчанию")]
        [SerializeField] private string defaultScanHintText = "Наведи камеру\nна постер сказки!";

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Панель информации о персонаже
        // ─────────────────────────────────────────────────────────────

        [Header("Панель информации о персонаже")]
        [Tooltip("Панель с именем и историей персонажа")]
        [SerializeField] private GameObject characterInfoPanel;

        [Tooltip("Иконка персонажа")]
        [SerializeField] private Image characterIcon;

        [Tooltip("Имя персонажа")]
        [SerializeField] private TextMeshProUGUI characterNameText;

        [Tooltip("История / описание персонажа")]
        [SerializeField] private TextMeshProUGUI characterStoryText;

        [Tooltip("Кнопка «Рассказать историю»")]
        [SerializeField] private Button tellStoryButton;

        [Tooltip("Ссылка на контроллер текущего персонажа для кнопки истории")]
        private ARCharacterController _currentCharacterController;

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Звёзды прогресса
        // ─────────────────────────────────────────────────────────────

        [Header("Звёзды прогресса")]
        [Tooltip("Список изображений звёзд в UI")]
        [SerializeField] private Image[] progressStars;

        [Tooltip("Спрайт активной (заработанной) звезды")]
        [SerializeField] private Sprite starActiveSprite;

        [Tooltip("Спрайт неактивной звезды")]
        [SerializeField] private Sprite starInactiveSprite;

        [Tooltip("Цвет активной звезды")]
        [SerializeField] private Color starActiveColor = new Color(1f, 0.85f, 0.1f);

        [Tooltip("Цвет неактивной звезды")]
        [SerializeField] private Color starInactiveColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Панель награды (первое обнаружение)
        // ─────────────────────────────────────────────────────────────

        [Header("Панель награды при первом обнаружении")]
        [Tooltip("Панель «Новый персонаж!»")]
        [SerializeField] private GameObject discoveryRewardPanel;

        [Tooltip("Заголовок поздравления")]
        [SerializeField] private TextMeshProUGUI discoveryTitleText;

        [Tooltip("Описание награды")]
        [SerializeField] private TextMeshProUGUI discoveryMessageText;

        [Tooltip("Длительность отображения панели награды (сек)")]
        [SerializeField] private float rewardPanelDuration = 3f;

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Общий прогресс
        // ─────────────────────────────────────────────────────────────

        [Header("Общий прогресс")]
        [Tooltip("Текст «Найдено X из Y персонажей»")]
        [SerializeField] private TextMeshProUGUI progressCountText;

        [Tooltip("Всего персонажей в игре")]
        [SerializeField] private int totalCharactersCount = 5;

        // ─────────────────────────────────────────────────────────────
        //  Инспектор — Анимация
        // ─────────────────────────────────────────────────────────────

        [Header("Настройки анимации UI")]
        [Tooltip("Длительность появления/скрытия панелей (сек)")]
        [SerializeField] private float panelFadeDuration = 0.3f;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        private Coroutine _scanPulseCoroutine;
        private Coroutine _rewardPanelCoroutine;

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            InitializeUI();
        }

        private void Start()
        {
            // Подписываемся на событие изменения прогресса
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnProgressChanged += UpdateProgressUI;
            }

            // Инициализируем кнопку истории
            if (tellStoryButton != null)
            {
                tellStoryButton.onClick.AddListener(OnTellStoryButtonClicked);
            }

            // Обновляем отображение прогресса
            RefreshProgressDisplay();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnProgressChanged -= UpdateProgressUI;
            }

            if (tellStoryButton != null)
            {
                tellStoryButton.onClick.RemoveListener(OnTellStoryButtonClicked);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Панель подсказки
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Показывает панель подсказки для сканирования.
        /// </summary>
        public void ShowScanHint(string customText = null)
        {
            if (scanHintPanel == null) return;

            if (scanHintText != null)
                scanHintText.text = customText ?? defaultScanHintText;

            scanHintPanel.SetActive(true);

            // Запускаем анимацию пульсации иконки
            if (_scanPulseCoroutine != null)
                StopCoroutine(_scanPulseCoroutine);
            if (scanAnimationIcon != null)
                _scanPulseCoroutine = StartCoroutine(PulseScanIconCoroutine());
        }

        /// <summary>
        /// Скрывает панель подсказки сканирования.
        /// </summary>
        public void HideScanHint()
        {
            if (scanHintPanel == null) return;
            scanHintPanel.SetActive(false);

            if (_scanPulseCoroutine != null)
            {
                StopCoroutine(_scanPulseCoroutine);
                _scanPulseCoroutine = null;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Панель персонажа
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Показывает панель с информацией об обнаруженном персонаже.
        /// </summary>
        /// <param name="data">Данные персонажа.</param>
        /// <param name="isFirstDiscovery">Первое обнаружение — показать анимацию награды.</param>
        public void ShowCharacterInfo(CharacterData data, bool isFirstDiscovery)
        {
            if (data == null) return;

            // Скрываем подсказку
            HideScanHint();

            // Заполняем данные
            if (characterNameText != null)
                characterNameText.text = data.characterName;

            if (characterStoryText != null)
                characterStoryText.text = data.characterStory;

            if (characterIcon != null && data.characterIcon != null)
                characterIcon.sprite = data.characterIcon;

            // Показываем панель
            if (characterInfoPanel != null)
                characterInfoPanel.SetActive(true);

            // Показываем анимацию звёзд при первом обнаружении
            if (isFirstDiscovery)
            {
                ShowDiscoveryReward(data);
            }
        }

        /// <summary>
        /// Скрывает панель информации о персонаже.
        /// </summary>
        public void HideCharacterInfo()
        {
            if (characterInfoPanel != null)
                characterInfoPanel.SetActive(false);

            _currentCharacterController = null;

            // Возвращаем подсказку сканирования
            ShowScanHint();
        }

        /// <summary>
        /// Устанавливает ссылку на контроллер персонажа (для кнопки «Рассказать историю»).
        /// </summary>
        public void SetCurrentCharacterController(ARCharacterController controller)
        {
            _currentCharacterController = controller;
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Прогресс
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Обновляет отображение звёзд прогресса.
        /// </summary>
        /// <param name="discoveredCount">Количество обнаруженных персонажей.</param>
        public void UpdateProgressUI(int discoveredCount)
        {
            // Обновляем счётчик текста
            if (progressCountText != null)
            {
                progressCountText.text = $"Найдено: {discoveredCount} / {totalCharactersCount}";
            }

            // Обновляем звёзды
            if (progressStars != null)
            {
                for (int i = 0; i < progressStars.Length; i++)
                {
                    if (progressStars[i] == null) continue;

                    bool isActive = i < discoveredCount;

                    // Меняем спрайт
                    if (starActiveSprite != null && starInactiveSprite != null)
                    {
                        progressStars[i].sprite = isActive ? starActiveSprite : starInactiveSprite;
                    }

                    // Меняем цвет
                    progressStars[i].color = isActive ? starActiveColor : starInactiveColor;
                }
            }

            // Анимируем новую звезду
            if (discoveredCount > 0 && discoveredCount <= (progressStars?.Length ?? 0))
            {
                StartCoroutine(AnimateStarCoroutine(discoveredCount - 1));
                AudioManager.Instance?.PlayStarEarnedSound();
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Инициализирует начальное состояние UI.
        /// </summary>
        private void InitializeUI()
        {
            // Скрываем все панели
            if (characterInfoPanel != null) characterInfoPanel.SetActive(false);
            if (discoveryRewardPanel != null) discoveryRewardPanel.SetActive(false);

            // Показываем подсказку
            if (scanHintPanel != null)
            {
                if (scanHintText != null) scanHintText.text = defaultScanHintText;
                scanHintPanel.SetActive(true);
            }

            // Деактивируем все звёзды
            if (progressStars != null)
            {
                foreach (var star in progressStars)
                {
                    if (star != null)
                        star.color = starInactiveColor;
                }
            }
        }

        /// <summary>
        /// Обновляет прогресс из GameManager при инициализации.
        /// </summary>
        private void RefreshProgressDisplay()
        {
            if (GameManager.Instance != null)
            {
                UpdateProgressUI(GameManager.Instance.DiscoveredCount);
            }
        }

        /// <summary>
        /// Показывает панель награды при первом обнаружении персонажа.
        /// </summary>
        private void ShowDiscoveryReward(CharacterData data)
        {
            if (discoveryRewardPanel == null) return;

            if (discoveryTitleText != null)
                discoveryTitleText.text = $"🌟 {data.characterName} 🌟";

            if (discoveryMessageText != null)
                discoveryMessageText.text = data.discoveryMessage;

            // Останавливаем предыдущую корутину, если была
            if (_rewardPanelCoroutine != null)
                StopCoroutine(_rewardPanelCoroutine);

            _rewardPanelCoroutine = StartCoroutine(ShowRewardPanelCoroutine());
        }

        /// <summary>
        /// Обработчик нажатия кнопки «Рассказать историю».
        /// </summary>
        private void OnTellStoryButtonClicked()
        {
            AudioManager.Instance?.PlayButtonClickSound();
            _currentCharacterController?.TellStory();
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Анимация пульсации иконки сканирования.
        /// </summary>
        private IEnumerator PulseScanIconCoroutine()
        {
            if (scanAnimationIcon == null) yield break;

            float time = 0f;
            Vector3 originalScale = scanAnimationIcon.transform.localScale;

            while (true)
            {
                time += Time.deltaTime * 2f;
                float scale = 1f + Mathf.Sin(time) * 0.1f;
                scanAnimationIcon.transform.localScale = originalScale * scale;
                yield return null;
            }
        }

        /// <summary>
        /// Показывает панель награды на rewardPanelDuration секунд, затем скрывает.
        /// </summary>
        private IEnumerator ShowRewardPanelCoroutine()
        {
            discoveryRewardPanel.SetActive(true);

            // Простая анимация появления через CanvasGroup
            CanvasGroup cg = discoveryRewardPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 0f;
                float elapsed = 0f;
                while (elapsed < panelFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    cg.alpha = Mathf.Lerp(0f, 1f, elapsed / panelFadeDuration);
                    yield return null;
                }
                cg.alpha = 1f;
            }

            yield return new WaitForSeconds(rewardPanelDuration);

            // Анимация скрытия
            if (cg != null)
            {
                float elapsed = 0f;
                while (elapsed < panelFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    cg.alpha = Mathf.Lerp(1f, 0f, elapsed / panelFadeDuration);
                    yield return null;
                }
                cg.alpha = 0f;
            }

            discoveryRewardPanel.SetActive(false);
            _rewardPanelCoroutine = null;
        }

        /// <summary>
        /// Анимация «прыжка» звезды при получении награды.
        /// </summary>
        private IEnumerator AnimateStarCoroutine(int starIndex)
        {
            if (progressStars == null || starIndex >= progressStars.Length) yield break;

            Image star = progressStars[starIndex];
            if (star == null) yield break;

            Vector3 originalScale = star.transform.localScale;
            float elapsed = 0f;
            float duration = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                // Эффект «bounce»
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.5f;
                star.transform.localScale = originalScale * scale;
                yield return null;
            }

            star.transform.localScale = originalScale;
        }
    }
}
