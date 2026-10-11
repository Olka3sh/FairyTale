using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Singleton-менеджер игры.
    /// Отвечает за:
    /// - Хранение и сохранение прогресса (какие персонажи открыты)
    /// - Отслеживание текущего состояния приложения
    /// - Координацию между трекером, UI и AudioManager
    ///
    /// Персистентен между сценами (DontDestroyOnLoad).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Singleton
        // ─────────────────────────────────────────────────────────────

        private static GameManager _instance;

        /// <summary>
        /// Глобальная точка доступа к GameManager.
        /// </summary>
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<GameManager>();
                return _instance;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Константы
        // ─────────────────────────────────────────────────────────────

        // Ключи для PlayerPrefs
        private const string PREF_DISCOVERED_COUNT   = "DiscoveredCount";
        private const string PREF_DISCOVERED_PREFIX  = "Discovered_";
        private const string PREF_TOTAL_STARS        = "TotalStars";
        private const string PREF_LAST_SESSION_DATE  = "LastSessionDate";

        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Настройки игры")]
        [Tooltip("Общее количество персонажей в игре")]
        [SerializeField] private int totalCharacters = 5;

        [Tooltip("Список всех CharacterData для регистрации и проверки")]
        [SerializeField] private CharacterData[] allCharacters;

        [Header("Отладка")]
        [Tooltip("Сбросить прогресс при запуске (для тестирования)")]
        [SerializeField] private bool resetProgressOnStart = false;

        [Tooltip("Выводить подробные логи")]
        [SerializeField] private bool verboseLogging = false;

        // ─────────────────────────────────────────────────────────────
        //  События
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Вызывается при изменении числа обнаруженных персонажей.
        /// Параметр — текущее количество обнаруженных.
        /// </summary>
        public event Action<int> OnProgressChanged;

        /// <summary>
        /// Вызывается при обнаружении нового (ранее не найденного) персонажа.
        /// Параметр — CharacterData персонажа.
        /// </summary>
        public event Action<CharacterData> OnNewCharacterDiscovered;

        /// <summary>
        /// Вызывается при завершении игры (все персонажи найдены).
        /// </summary>
        public event Action OnAllCharactersDiscovered;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        /// <summary>Множество ID обнаруженных персонажей.</summary>
        private HashSet<string> _discoveredCharacterIds = new HashSet<string>();

        /// <summary>Накопленное количество звёзд.</summary>
        private int _totalStars = 0;

        /// <summary>ID маркера, который отслеживается в данный момент.</summary>
        private string _currentTrackedMarker = null;

        // ─────────────────────────────────────────────────────────────
        //  Свойства
        // ─────────────────────────────────────────────────────────────

        /// <summary>Количество обнаруженных персонажей.</summary>
        public int DiscoveredCount => _discoveredCharacterIds.Count;

        /// <summary>Общее количество персонажей.</summary>
        public int TotalCharacters => totalCharacters;

        /// <summary>Накопленные звёзды.</summary>
        public int TotalStars => _totalStars;

        /// <summary>Завершена ли игра (все персонажи найдены).</summary>
        public bool IsGameComplete => DiscoveredCount >= totalCharacters;

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            // Singleton с сохранением между сценами
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Отладочный сброс прогресса
            if (resetProgressOnStart)
            {
                ClearAllProgress();
                Debug.LogWarning("[GameManager] Прогресс сброшен (debugResetOnStart = true).");
            }
            else
            {
                LoadProgress();
            }
        }

        private void Start()
        {
            // Сохраняем дату последней сессии
            PlayerPrefs.SetString(PREF_LAST_SESSION_DATE, DateTime.Now.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();

            LogVerbose($"GameManager запущен. Обнаружено: {DiscoveredCount}/{totalCharacters}, Звёзд: {_totalStars}");
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Прогресс
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Регистрирует обнаружение персонажа по его ID.
        /// Если персонаж уже был найден — ничего не происходит.
        /// </summary>
        /// <param name="characterId">Уникальный ID персонажа из CharacterData.</param>
        public void RegisterCharacterDiscovered(string characterId)
        {
            if (string.IsNullOrEmpty(characterId))
            {
                Debug.LogWarning("[GameManager] RegisterCharacterDiscovered: characterId пустой.");
                return;
            }

            if (_discoveredCharacterIds.Contains(characterId))
            {
                LogVerbose($"Персонаж '{characterId}' уже был обнаружен ранее.");
                return;
            }

            // Регистрируем открытие
            _discoveredCharacterIds.Add(characterId);

            // Находим данные персонажа
            CharacterData data = FindCharacterDataById(characterId);
            int starsEarned = data?.starsReward ?? 1;

            // Начисляем звёзды
            AddStars(starsEarned);

            Debug.Log($"[GameManager] Новый персонаж обнаружен: '{characterId}'. " +
                      $"Получено звёзд: {starsEarned}. Итого: {DiscoveredCount}/{totalCharacters}");

            // Сохраняем прогресс
            SaveProgress();

            // Уведомляем подписчиков
            OnProgressChanged?.Invoke(DiscoveredCount);

            if (data != null)
                OnNewCharacterDiscovered?.Invoke(data);

            // Проверяем завершение игры
            if (IsGameComplete)
            {
                HandleGameComplete();
            }
        }

        /// <summary>
        /// Возвращает true, если персонаж с данным ID уже был обнаружен.
        /// </summary>
        public bool IsCharacterDiscovered(string characterId)
        {
            return _discoveredCharacterIds.Contains(characterId);
        }

        /// <summary>
        /// Добавляет звёзды к общему счёту.
        /// </summary>
        public void AddStars(int count)
        {
            _totalStars += count;
            PlayerPrefs.SetInt(PREF_TOTAL_STARS, _totalStars);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Полностью сбрасывает прогресс (все открытия и звёзды).
        /// </summary>
        public void ClearAllProgress()
        {
            // Удаляем записи обнаружений
            foreach (var id in _discoveredCharacterIds)
            {
                PlayerPrefs.DeleteKey(PREF_DISCOVERED_PREFIX + id);
            }

            _discoveredCharacterIds.Clear();
            _totalStars = 0;

            PlayerPrefs.DeleteKey(PREF_DISCOVERED_COUNT);
            PlayerPrefs.DeleteKey(PREF_TOTAL_STARS);
            PlayerPrefs.Save();

            OnProgressChanged?.Invoke(0);
            Debug.Log("[GameManager] Прогресс полностью сброшен.");
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Отслеживание маркеров
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Вызывается из VuforiaImageTracker при обнаружении маркера.
        /// </summary>
        /// <param name="targetName">Имя маркера (TargetName в Vuforia).</param>
        public void OnMarkerFound(string targetName)
        {
            _currentTrackedMarker = targetName;
            LogVerbose($"Маркер найден: {targetName}");

            // Если персонажу соответствует фоновая тема — переключаем музыку
            CharacterData data = FindCharacterDataByTargetName(targetName);
            if (data?.backgroundTheme != null)
            {
                AudioManager.Instance?.PlayBackgroundMusic(data.backgroundTheme);
            }
        }

        /// <summary>
        /// Вызывается из VuforiaImageTracker при потере маркера.
        /// </summary>
        /// <param name="targetName">Имя потерянного маркера.</param>
        public void OnMarkerLost(string targetName)
        {
            if (_currentTrackedMarker == targetName)
                _currentTrackedMarker = null;

            LogVerbose($"Маркер потерян: {targetName}");

            // Возвращаем основную фоновую музыку
            AudioManager.Instance?.PlayDefaultMusic();
        }

        /// <summary>
        /// Возвращает CharacterData для переданного имени маркера Vuforia.
        /// </summary>
        public CharacterData GetCharacterByTargetName(string targetName)
        {
            return FindCharacterDataByTargetName(targetName);
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы — Сохранение / загрузка
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Загружает прогресс из PlayerPrefs.
        /// </summary>
        private void LoadProgress()
        {
            _discoveredCharacterIds.Clear();

            // Загружаем звёзды
            _totalStars = PlayerPrefs.GetInt(PREF_TOTAL_STARS, 0);

            // Загружаем ID обнаруженных персонажей
            if (allCharacters != null)
            {
                foreach (var character in allCharacters)
                {
                    if (character == null) continue;

                    string key = PREF_DISCOVERED_PREFIX + character.characterId;
                    if (PlayerPrefs.GetInt(key, 0) == 1)
                    {
                        _discoveredCharacterIds.Add(character.characterId);
                    }
                }
            }

            LogVerbose($"Прогресс загружен: {DiscoveredCount} персонажей, {_totalStars} звёзд.");
        }

        /// <summary>
        /// Сохраняет прогресс в PlayerPrefs.
        /// </summary>
        private void SaveProgress()
        {
            // Сохраняем каждый открытый персонаж
            foreach (var id in _discoveredCharacterIds)
            {
                PlayerPrefs.SetInt(PREF_DISCOVERED_PREFIX + id, 1);
            }

            PlayerPrefs.SetInt(PREF_DISCOVERED_COUNT, DiscoveredCount);
            PlayerPrefs.SetInt(PREF_TOTAL_STARS, _totalStars);
            PlayerPrefs.Save();

            LogVerbose($"Прогресс сохранён: {DiscoveredCount}/{totalCharacters}");
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы — Поиск данных
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Ищет CharacterData по ID персонажа.
        /// </summary>
        private CharacterData FindCharacterDataById(string characterId)
        {
            if (allCharacters == null) return null;

            foreach (var ch in allCharacters)
            {
                if (ch != null && ch.characterId == characterId)
                    return ch;
            }
            return null;
        }

        /// <summary>
        /// Ищет CharacterData по имени маркера Vuforia.
        /// </summary>
        private CharacterData FindCharacterDataByTargetName(string targetName)
        {
            if (allCharacters == null) return null;

            foreach (var ch in allCharacters)
            {
                if (ch != null && ch.vuforiaTargetName == targetName)
                    return ch;
            }
            return null;
        }

        /// <summary>
        /// Обрабатывает завершение игры (все персонажи найдены).
        /// </summary>
        private void HandleGameComplete()
        {
            Debug.Log("[GameManager] 🎉 Все персонажи найдены! Игра завершена!");
            OnAllCharactersDiscovered?.Invoke();
        }

        /// <summary>
        /// Выводит лог только при включённом verboseLogging.
        /// </summary>
        private void LogVerbose(string message)
        {
            if (verboseLogging)
                Debug.Log($"[GameManager] {message}");
        }

        // ─────────────────────────────────────────────────────────────
        //  Отладочные методы (Editor only)
        // ─────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        /// <summary>
        /// Выводит текущий прогресс в консоль (только в редакторе).
        /// </summary>
        [ContextMenu("Debug: Показать текущий прогресс")]
        private void DebugShowProgress()
        {
            Debug.Log($"=== Прогресс ARFairyTale ===\n" +
                      $"Обнаружено: {DiscoveredCount}/{totalCharacters}\n" +
                      $"Звёзд: {_totalStars}\n" +
                      $"IDs: {string.Join(", ", _discoveredCharacterIds)}\n" +
                      $"Текущий маркер: {_currentTrackedMarker ?? "нет"}");
        }

        [ContextMenu("Debug: Сбросить прогресс")]
        private void DebugClearProgress()
        {
            ClearAllProgress();
        }
#endif
    }
}
