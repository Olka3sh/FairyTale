using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Singleton-менеджер аудио.
    /// Управляет фоновой музыкой и звуковыми эффектами.
    /// Размещается на отдельном GameObject «AudioManager» в корне сцены.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Singleton
        // ─────────────────────────────────────────────────────────────

        private static AudioManager _instance;

        /// <summary>
        /// Глобальная точка доступа к синглтону AudioManager.
        /// </summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<AudioManager>();

                    if (_instance == null)
                    {
                        Debug.LogError("[AudioManager] Экземпляр AudioManager не найден в сцене!");
                    }
                }
                return _instance;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Настройки музыки")]
        [Tooltip("Источник аудио для фоновой музыки")]
        [SerializeField] private AudioSource musicSource;

        [Tooltip("Основная фоновая музыка приложения")]
        [SerializeField] private AudioClip defaultBackgroundMusic;

        [Tooltip("Громкость фоновой музыки (0–1)")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

        [Tooltip("Время плавного перехода между треками (в секундах)")]
        [SerializeField] private float musicFadeDuration = 1.5f;

        [Header("Настройки звуковых эффектов")]
        [Tooltip("Источник аудио для звуковых эффектов")]
        [SerializeField] private AudioSource sfxSource;

        [Tooltip("Громкость звуковых эффектов (0–1)")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        [Header("Звуки интерфейса")]
        [Tooltip("Звук при обнаружении нового персонажа")]
        [SerializeField] private AudioClip discoverySound;

        [Tooltip("Звук получения звезды")]
        [SerializeField] private AudioClip starEarnedSound;

        [Tooltip("Звук нажатия кнопки")]
        [SerializeField] private AudioClip buttonClickSound;

        [Tooltip("Звук появления персонажа")]
        [SerializeField] private AudioClip characterAppearSound;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        /// <summary>Текущий активный корутин плавного перехода музыки.</summary>
        private Coroutine _fadeCoroutine;

        /// <summary>Источники аудио для голосовых реплик (несколько для параллельного воспроизведения).</summary>
        private List<AudioSource> _voiceSources = new List<AudioSource>();

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            // Реализация паттерна Singleton с сохранением между сценами
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            ValidateComponents();
        }

        private void Start()
        {
            // Воспроизведение фоновой музыки при старте
            if (defaultBackgroundMusic != null)
            {
                PlayBackgroundMusic(defaultBackgroundMusic);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Музыка
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Воспроизводит фоновую музыку с плавным переходом.
        /// Если уже играет тот же трек — ничего не делает.
        /// </summary>
        /// <param name="clip">Аудиоклип для воспроизведения.</param>
        /// <param name="loop">Зациклить воспроизведение.</param>
        public void PlayBackgroundMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null || clip == null) return;

            // Если уже играет этот же трек — не перезапускаем
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            // Останавливаем предыдущий fade, если был
            if (_fadeCoroutine != null)
                StopCoroutine(_fadeCoroutine);

            _fadeCoroutine = StartCoroutine(FadeMusicCoroutine(clip, loop));
        }

        /// <summary>
        /// Плавно останавливает фоновую музыку.
        /// </summary>
        public void StopBackgroundMusic()
        {
            if (_fadeCoroutine != null)
                StopCoroutine(_fadeCoroutine);

            _fadeCoroutine = StartCoroutine(FadeOutCoroutine());
        }

        /// <summary>
        /// Мгновенно меняет громкость музыки.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null)
                musicSource.volume = musicVolume;
        }

        /// <summary>
        /// Восстанавливает фоновую музыку по умолчанию.
        /// </summary>
        public void PlayDefaultMusic()
        {
            if (defaultBackgroundMusic != null)
                PlayBackgroundMusic(defaultBackgroundMusic);
        }

        // ─────────────────────────────────────────────────────────────
        //  Публичные методы — Звуковые эффекты
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Воспроизводит звуковой эффект один раз.
        /// </summary>
        /// <param name="clip">Аудиоклип.</param>
        /// <param name="volumeMultiplier">Множитель громкости (0–1).</param>
        public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, sfxVolume * volumeMultiplier);
        }

        /// <summary>
        /// Воспроизводит голосовую реплику персонажа.
        /// Использует отдельный AudioSource, чтобы не перекрывать фоновые звуки.
        /// </summary>
        /// <param name="clip">Аудиоклип голосовой реплики.</param>
        /// <param name="onFinished">Callback при завершении воспроизведения.</param>
        public void PlayVoiceLine(AudioClip clip, Action onFinished = null)
        {
            if (clip == null) return;

            // Получаем свободный AudioSource или создаём новый
            AudioSource voiceSource = GetAvailableVoiceSource();
            voiceSource.clip = clip;
            voiceSource.volume = sfxVolume;
            voiceSource.Play();

            if (onFinished != null)
                StartCoroutine(WaitForVoiceToFinish(voiceSource, clip.length, onFinished));
        }

        /// <summary>Воспроизводит звук обнаружения персонажа.</summary>
        public void PlayDiscoverySound() => PlaySFX(discoverySound);

        /// <summary>Воспроизводит звук получения звезды.</summary>
        public void PlayStarEarnedSound() => PlaySFX(starEarnedSound);

        /// <summary>Воспроизводит звук нажатия кнопки.</summary>
        public void PlayButtonClickSound() => PlaySFX(buttonClickSound);

        /// <summary>Воспроизводит звук появления персонажа.</summary>
        public void PlayCharacterAppearSound() => PlaySFX(characterAppearSound);

        /// <summary>
        /// Устанавливает громкость звуковых эффектов.
        /// </summary>
        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
        }

        // ─────────────────────────────────────────────────────────────
        //  Приватные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Проверяет наличие необходимых компонентов.
        /// При отсутствии — создаёт их автоматически.
        /// </summary>
        private void ValidateComponents()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.volume = musicVolume;
                musicSource.playOnAwake = false;
                Debug.LogWarning("[AudioManager] musicSource не назначен — создан автоматически.");
            }

            if (sfxSource == null)
            {
                // Создаём дочерний объект для SFX
                GameObject sfxGO = new GameObject("SFX_Source");
                sfxGO.transform.SetParent(transform);
                sfxSource = sfxGO.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                Debug.LogWarning("[AudioManager] sfxSource не назначен — создан автоматически.");
            }
        }

        /// <summary>
        /// Возвращает свободный AudioSource для голосовых реплик.
        /// Если все заняты — создаёт новый.
        /// </summary>
        private AudioSource GetAvailableVoiceSource()
        {
            foreach (var src in _voiceSources)
            {
                if (!src.isPlaying) return src;
            }

            // Создаём новый источник
            GameObject go = new GameObject($"VoiceSource_{_voiceSources.Count}");
            go.transform.SetParent(transform);
            AudioSource newSource = go.AddComponent<AudioSource>();
            newSource.playOnAwake = false;
            _voiceSources.Add(newSource);

            return newSource;
        }

        // ─────────────────────────────────────────────────────────────
        //  Корутины
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Плавно заменяет фоновую музыку: сначала уменьшает громкость,
        /// затем меняет клип и плавно поднимает обратно.
        /// </summary>
        private IEnumerator FadeMusicCoroutine(AudioClip newClip, bool loop)
        {
            float halfDuration = musicFadeDuration * 0.5f;

            // Fade out текущего трека
            if (musicSource.isPlaying)
            {
                float startVolume = musicSource.volume;
                float elapsed = 0f;

                while (elapsed < halfDuration)
                {
                    elapsed += Time.deltaTime;
                    musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / halfDuration);
                    yield return null;
                }

                musicSource.Stop();
            }

            // Меняем трек
            musicSource.clip = newClip;
            musicSource.loop = loop;
            musicSource.volume = 0f;
            musicSource.Play();

            // Fade in нового трека
            float elapsed2 = 0f;
            while (elapsed2 < halfDuration)
            {
                elapsed2 += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(0f, musicVolume, elapsed2 / halfDuration);
                yield return null;
            }

            musicSource.volume = musicVolume;
            _fadeCoroutine = null;
        }

        /// <summary>
        /// Плавно уменьшает громкость и останавливает музыку.
        /// </summary>
        private IEnumerator FadeOutCoroutine()
        {
            float startVolume = musicSource.volume;
            float elapsed = 0f;

            while (elapsed < musicFadeDuration)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / musicFadeDuration);
                yield return null;
            }

            musicSource.Stop();
            musicSource.volume = musicVolume;
            _fadeCoroutine = null;
        }

        /// <summary>
        /// Ждёт завершения голосовой реплики и вызывает callback.
        /// </summary>
        private IEnumerator WaitForVoiceToFinish(AudioSource source, float duration, Action onFinished)
        {
            yield return new WaitForSeconds(duration);

            // Дополнительная проверка — иногда длительность может не совпадать точно
            while (source.isPlaying)
            {
                yield return null;
            }

            onFinished?.Invoke();
        }
    }
}
