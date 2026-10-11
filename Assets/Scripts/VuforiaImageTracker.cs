using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARFairyTale
{
    /// <summary>
    /// Обработчик событий отслеживания изображения AR Foundation.
    /// Вешается непосредственно на префаб отслеживаемого изображения 
    /// (который указывается в поле Tracked Image Prefab у ARTrackedImageManager)
    /// либо на сам объект ARTrackedImage в сцене.
    /// </summary>
    [RequireComponent(typeof(ARTrackedImage))]
    public class ARFoundationImageTracker : MonoBehaviour
    {
        // ─────────────────────────────────────────────────────────────
        //  Инспектор
        // ─────────────────────────────────────────────────────────────

        [Header("Привязки")]
        [Tooltip("Контроллер персонажа, которым управляет этот трекер")]
        [SerializeField] private ARCharacterController characterController;

        [Header("Настройки расширенного отслеживания")]
        [Tooltip("Считать ли Limited отслеживание валидным (аналог Extended Tracking)")]
        [SerializeField] private bool useExtendedTracking = false;

        [Tooltip("Задержка (в секундах) перед скрытием персонажа после потери маркера")]
        [SerializeField] private float lostTargetDelay = 1.5f;

        [Header("Отладка")]
        [Tooltip("Выводить подробные логи в консоль")]
        [SerializeField] private bool verboseLogging = true;

        // ─────────────────────────────────────────────────────────────
        //  Приватные поля
        // ─────────────────────────────────────────────────────────────

        private ARTrackedImage _trackedImage;
        private ARTrackedImageManager _imageManager;
        private Coroutine _lostDelayCoroutine;

        /// <summary>
        /// Текущее состояние отслеживания маркера.
        /// </summary>
        public bool IsTracking { get; private set; } = false;

        /// <summary>
        /// Имя распознанного маркера из ReferenceImageLibrary.
        /// </summary>
        public string TargetName => _trackedImage != null && _trackedImage.referenceImage != null
            ? _trackedImage.referenceImage.name
            : "Unknown";

        // ─────────────────────────────────────────────────────────────
        //  MonoBehaviour
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            _trackedImage = GetComponent<ARTrackedImage>();

            // Автопоиск контроллера, если не задан в инспекторе
            if (characterController == null)
            {
                characterController = GetComponentInChildren<ARCharacterController>();

                if (characterController == null)
                {
                    Debug.LogWarning("[ARFoundationImageTracker] ARCharacterController не найден. " +
                                     "Назначьте его в инспекторе или убедитесь, что он является дочерним объектом.");
                }
            }
        }

        private void OnEnable()
        {
            _imageManager = FindAnyObjectByType<ARTrackedImageManager>();

            if (_imageManager != null)
            {
                _imageManager.trackedImagesChanged += OnTrackedImagesChanged;
                LogVerbose($"Подписка на события ARTrackedImageManager для маркера: {TargetName}");
            }
            else
            {
                Debug.LogError("[ARFoundationImageTracker] ARTrackedImageManager не найден на сцене!");
            }
        }

        private void OnDisable()
        {
            if (_imageManager != null)
            {
                _imageManager.trackedImagesChanged -= OnTrackedImagesChanged;
                LogVerbose("Отписка от событий ARTrackedImageManager.");
            }

            if (_lostDelayCoroutine != null)
            {
                StopCoroutine(_lostDelayCoroutine);
                _lostDelayCoroutine = null;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Обработчики событий AR Foundation
        // ─────────────────────────────────────────────────────────────

        private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
        {
            // Проверяем, есть ли текущее изображение среди добавленных или обновленных
            foreach (var updatedImage in eventArgs.updated)
            {
                if (updatedImage == _trackedImage)
                {
                    UpdateTrackingStatus(_trackedImage.trackingState);
                    return;
                }
            }

            foreach (var addedImage in eventArgs.added)
            {
                if (addedImage == _trackedImage)
                {
                    UpdateTrackingStatus(_trackedImage.trackingState);
                    return;
                }
            }

            // Если AR Foundation удалил маркер из подсистемы
            foreach (var removedImage in eventArgs.removed)
            {
                if (removedImage == _trackedImage)
                {
                    HandleTargetLost();
                    return;
                }
            }
        }

        private void UpdateTrackingStatus(TrackingState state)
        {
            LogVerbose($"Статус маркера '{TargetName}': {state}");

            switch (state)
            {
                case TrackingState.Tracking:
                    HandleTargetFound();
                    break;

                case TrackingState.Limited:
                    if (useExtendedTracking)
                    {
                        LogVerbose("Ограниченное отслеживание (Limited) — персонаж остаётся видимым.");
                        // Не прячем, если включен аналог Extended Tracking
                    }
                    else
                    {
                        HandleTargetLost();
                    }
                    break;

                case TrackingState.None:
                default:
                    HandleTargetLost();
                    break;
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Обработка состояний
        // ─────────────────────────────────────────────────────────────

        private void HandleTargetFound()
        {
            if (_lostDelayCoroutine != null)
            {
                StopCoroutine(_lostDelayCoroutine);
                _lostDelayCoroutine = null;
            }

            if (IsTracking) return;

            IsTracking = true;
            LogVerbose($"Маркер найден: {TargetName}");

            GameManager.Instance?.OnMarkerFound(TargetName);
            characterController?.OnTargetFound();
        }

        private void HandleTargetLost()
        {
            if (!IsTracking) return;

            if (_lostDelayCoroutine != null)
                StopCoroutine(_lostDelayCoroutine);

            _lostDelayCoroutine = StartCoroutine(LostTargetDelayCoroutine());
        }

        private IEnumerator LostTargetDelayCoroutine()
        {
            LogVerbose($"Маркер потерян, ожидание {lostTargetDelay}с перед скрытием...");

            yield return new WaitForSeconds(lostTargetDelay);

            IsTracking = false;
            LogVerbose("Скрытие персонажа после задержки.");

            GameManager.Instance?.OnMarkerLost(TargetName);
            characterController?.OnTargetLost();

            _lostDelayCoroutine = null;
        }

        private void LogVerbose(string message)
        {
            if (verboseLogging)
                Debug.Log($"[ARFoundationImageTracker] {message}");
        }
    }
}