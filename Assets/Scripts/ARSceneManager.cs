using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;
using TMPro;
using ARFairyTale;

public class ARSceneManager : MonoBehaviour
{
    [System.Serializable]
    public struct CharacterPrefabEntry
    {
        public string MarkerName;
        [Tooltip("Имя персонажа для подсказки и заголовка карточки (например: Алёша, Буратино, Микки, Рапунцель, Волчок)")]
        public string CharacterDisplayName;
        [TextArea(3, 6)]
        [Tooltip("Краткая сказочная информация о персонаже для детей")]
        public string CharacterDescription;
        public GameObject Prefab;
    }

    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private List<CharacterPrefabEntry> characterPrefabs;

    [Header("Главное меню и инструкция")]
    [SerializeField] private GameObject startMenuPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject gameHUDPanel;

    [Header("Рамка-видоискатель для плаката")]
    [SerializeField] private GameObject scanFrameOverlay;
    [SerializeField] private float framePulseSpeed = 2.5f;
    [SerializeField] private float framePulseAmount = 0.035f;

    [Header("Нижняя подсказка для камеры и кнопки")]
    [SerializeField] private GameObject scanHintPanel;
    [SerializeField] private GameObject switchAnimationButton;
    [SerializeField] private GameObject finishGameButton;
    [SerializeField] private float hintShowDelay = 5f;

    [Header("Обучающие подсказки при первом плакате")]
    [SerializeField] private GameObject actionHintPanel;
    [SerializeField] private TextMeshProUGUI actionHintText;
    [SerializeField] private GameObject infoButtonHintPanel;
    [Tooltip("Опционально: кнопка 'Продолжить' / прозрачный оверлей для закрытия подсказок")]
    [SerializeField] private GameObject dismissHintsOverlayButton;

    [Header("Карточка информации о персонаже")]
    [SerializeField] private GameObject characterInfoButton;
    [SerializeField] private GameObject characterInfoPanel;
    [SerializeField] private TextMeshProUGUI characterInfoTitleText;
    [SerializeField] private TextMeshProUGUI characterInfoBodyText;

    [Header("Коллекция героев (X / 5) и финал")]
    [SerializeField] private TextMeshProUGUI collectionCounterText;
    [SerializeField] private GameObject allFoundPopupPanel;

    private readonly Dictionary<string, GameObject> spawnedCharacters = new Dictionary<string, GameObject>();
    private readonly HashSet<string> discoveredMarkers = new HashSet<string>();

    private string currentActiveMarker = null;
    private float markerLostTime = -999f;
    private bool hasEverFoundMarker = false;
    private bool hasShownOnboardingHints = false;
    private bool areOnboardingHintsVisible = false;
    private float hintsShownTime = -999f;
    private bool isGameStarted = false;
    private bool allCharactersFound = false;

    private void Start()
    {
        ResetToMainMenuState();
    }

    private void ResetToMainMenuState()
    {
        isGameStarted = false;
        allCharactersFound = false;
        hasEverFoundMarker = false;
        hasShownOnboardingHints = false;
        areOnboardingHintsVisible = false;
        hintsShownTime = -999f;
        currentActiveMarker = null;
        markerLostTime = -999f;

        discoveredMarkers.Clear();
        HideAllExcept(string.Empty);

        if (startMenuPanel != null) startMenuPanel.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(false);
        if (allFoundPopupPanel != null) allFoundPopupPanel.SetActive(false);
        if (characterInfoPanel != null) characterInfoPanel.SetActive(false);

        if (scanFrameOverlay != null)
        {
            scanFrameOverlay.SetActive(true);
            scanFrameOverlay.transform.localScale = Vector3.one;
        }

        if (scanHintPanel != null) scanHintPanel.SetActive(true);
        if (switchAnimationButton != null) switchAnimationButton.SetActive(false);
        if (characterInfoButton != null) characterInfoButton.SetActive(false);
        if (finishGameButton != null) finishGameButton.SetActive(false);

        HideOnboardingHintsObjects();
        UpdateCollectionUI();
    }

    private void Update()
    {
        if (!isGameStarted) return;

        // Закрываем обучающие подсказки по любому тапу по экрану (с защитой 0.25с от случайного касания)
        if (areOnboardingHintsVisible && (Time.time - hintsShownTime) > 0.25f)
        {
            if (IsScreenTappedThisFrame())
            {
                DismissOnboardingHints();
            }
        }

        if (currentActiveMarker != null)
        {
            if (scanFrameOverlay != null && scanFrameOverlay.activeSelf)
                scanFrameOverlay.SetActive(false);

            if (scanHintPanel != null && scanHintPanel.activeSelf)
                scanHintPanel.SetActive(false);

            if (switchAnimationButton != null && !switchAnimationButton.activeSelf)
                switchAnimationButton.SetActive(true);

            if (characterInfoButton != null && !characterInfoButton.activeSelf)
                characterInfoButton.SetActive(true);
        }
        else
        {
            if (scanFrameOverlay != null)
            {
                if (!scanFrameOverlay.activeSelf)
                    scanFrameOverlay.SetActive(true);

                // Плавная пульсация рамки-видоискателя
                float scale = 1f + Mathf.Sin(Time.time * framePulseSpeed) * framePulseAmount;
                scanFrameOverlay.transform.localScale = new Vector3(scale, scale, 1f);
            }

            if (switchAnimationButton != null && switchAnimationButton.activeSelf)
                switchAnimationButton.SetActive(false);

            if (characterInfoButton != null && characterInfoButton.activeSelf)
                characterInfoButton.SetActive(false);

            if (characterInfoPanel != null && characterInfoPanel.activeSelf)
                characterInfoPanel.SetActive(false);

            if (hasEverFoundMarker && scanHintPanel != null)
            {
                bool shouldShow = (Time.time - markerLostTime) >= hintShowDelay;
                if (scanHintPanel.activeSelf != shouldShow)
                    scanHintPanel.SetActive(shouldShow);
            }
        }
    }

    private bool IsScreenTappedThisFrame()
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        return false;
    }

    private void ShowFirstTimeOnboardingHints(string markerName)
    {
        if (hasShownOnboardingHints) return;

        hasShownOnboardingHints = true;
        areOnboardingHintsVisible = true;
        hintsShownTime = Time.time;

        string charName = GetDisplayNameByMarker(markerName);
        if (actionHintText != null)
            actionHintText.text = $"Нажми на кнопку внизу и узнай, что умеет {charName}!";

        if (actionHintPanel != null) actionHintPanel.SetActive(true);
        if (infoButtonHintPanel != null) infoButtonHintPanel.SetActive(true);
        if (dismissHintsOverlayButton != null) dismissHintsOverlayButton.SetActive(true);
    }

    public void DismissOnboardingHints()
    {
        areOnboardingHintsVisible = false;
        HideOnboardingHintsObjects();
    }

    private void HideOnboardingHintsObjects()
    {
        if (actionHintPanel != null && actionHintPanel.activeSelf)
            actionHintPanel.SetActive(false);

        if (infoButtonHintPanel != null && infoButtonHintPanel.activeSelf)
            infoButtonHintPanel.SetActive(false);

        if (dismissHintsOverlayButton != null && dismissHintsOverlayButton.activeSelf)
            dismissHintsOverlayButton.SetActive(false);
    }

    // --- Кнопки меню, инструкции, карточки героя и финала ---

    public void OnPlayButtonClicked()
    {
        isGameStarted = true;
        if (startMenuPanel != null) startMenuPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (allFoundPopupPanel != null) allFoundPopupPanel.SetActive(false);
        if (characterInfoPanel != null) characterInfoPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(true);
    }

    public void OpenHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void CloseHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    public void OpenCharacterInfo()
    {
        if (areOnboardingHintsVisible)
            DismissOnboardingHints();

        if (string.IsNullOrEmpty(currentActiveMarker) || characterInfoPanel == null) return;

        if (characterInfoTitleText != null)
            characterInfoTitleText.text = GetDisplayNameByMarker(currentActiveMarker);

        if (characterInfoBodyText != null)
            characterInfoBodyText.text = GetDescriptionByMarker(currentActiveMarker);

        characterInfoPanel.SetActive(true);
    }

    public void CloseCharacterInfo()
    {
        if (characterInfoPanel != null)
            characterInfoPanel.SetActive(false);
    }

    public void OnFinishGameButtonClicked()
    {
        DismissOnboardingHints();
        if (characterInfoPanel != null) characterInfoPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(false);
        if (allFoundPopupPanel != null) allFoundPopupPanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        ResetToMainMenuState();
    }

    // --- Трекинг плакатов ---

    private void OnEnable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    private void OnDisable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        foreach (var trackedImage in eventArgs.added)
            UpdateCharacter(trackedImage);

        foreach (var trackedImage in eventArgs.updated)
            UpdateCharacter(trackedImage);

        foreach (var trackedImage in eventArgs.removed)
        {
            string markerName = trackedImage.referenceImage.name;
            HideCharacter(markerName);
            if (currentActiveMarker == markerName)
            {
                currentActiveMarker = null;
                markerLostTime = Time.time;
            }
        }
    }

    private void UpdateCharacter(ARTrackedImage trackedImage)
    {
        if (!isGameStarted) return;

        string markerName = trackedImage.referenceImage.name;

        if (!spawnedCharacters.TryGetValue(markerName, out GameObject characterObj))
        {
            GameObject prefab = GetPrefabByName(markerName);
            if (prefab == null) return;

            characterObj = Instantiate(prefab, trackedImage.transform);
            characterObj.transform.localPosition = Vector3.zero;
            characterObj.transform.localRotation = Quaternion.identity;
            spawnedCharacters[markerName] = characterObj;
        }

        if (trackedImage.trackingState == TrackingState.Tracking)
        {
            if (currentActiveMarker != markerName)
            {
                HideAllExcept(markerName);
                if (characterInfoPanel != null) characterInfoPanel.SetActive(false);

                currentActiveMarker = markerName;
                hasEverFoundMarker = true;

                ShowFirstTimeOnboardingHints(markerName);
                RegisterDiscoveredHero(markerName);
            }

            if (!characterObj.activeSelf)
                characterObj.SetActive(true);

            characterObj.transform.SetPositionAndRotation(
                trackedImage.transform.position,
                trackedImage.transform.rotation
            );

            var controller = characterObj.GetComponent<ARCharacterController>();
            if (controller != null)
                controller.OnTargetFound();
        }
        else
        {
            HideCharacter(markerName);
            if (currentActiveMarker == markerName)
            {
                currentActiveMarker = null;
                markerLostTime = Time.time;
            }
        }
    }

    private void RegisterDiscoveredHero(string markerName)
    {
        if (discoveredMarkers.Add(markerName))
        {
            UpdateCollectionUI();

            int total = characterPrefabs != null && characterPrefabs.Count > 0 ? characterPrefabs.Count : 5;
            if (!allCharactersFound && discoveredMarkers.Count >= total)
            {
                allCharactersFound = true;
                if (finishGameButton != null)
                    finishGameButton.SetActive(true);
            }
        }
    }

    private void UpdateCollectionUI()
    {
        if (collectionCounterText == null) return;
        int total = characterPrefabs != null && characterPrefabs.Count > 0 ? characterPrefabs.Count : 5;
        collectionCounterText.text = $"Герои: {discoveredMarkers.Count} / {total}";
    }

    public void SwitchActiveCharacterAnimation()
    {
        if (areOnboardingHintsVisible)
            DismissOnboardingHints();

        if (string.IsNullOrEmpty(currentActiveMarker)) return;

        if (spawnedCharacters.TryGetValue(currentActiveMarker, out GameObject activeObj) && activeObj != null)
        {
            var switcher = activeObj.GetComponent<CharacterAnimationSwitcher>();
            if (switcher != null)
                switcher.SwitchToNextAnimation();
        }
    }

    private void HideCharacter(string markerName)
    {
        if (spawnedCharacters.TryGetValue(markerName, out GameObject obj) && obj != null)
        {
            var controller = obj.GetComponent<ARCharacterController>();
            if (controller != null)
                controller.OnTargetLost();

            obj.SetActive(false);
        }
    }

    private void HideAllExcept(string activeMarkerName)
    {
        foreach (var kvp in spawnedCharacters)
        {
            if (kvp.Key != activeMarkerName)
                HideCharacter(kvp.Key);
        }
    }

    private GameObject GetPrefabByName(string markerName)
    {
        foreach (var entry in characterPrefabs)
        {
            if (entry.MarkerName == markerName)
                return entry.Prefab;
        }
        return null;
    }

    private string GetDisplayNameByMarker(string markerName)
    {
        foreach (var entry in characterPrefabs)
        {
            if (entry.MarkerName == markerName && !string.IsNullOrWhiteSpace(entry.CharacterDisplayName))
                return entry.CharacterDisplayName;
        }
        return markerName;
    }

    private string GetDescriptionByMarker(string markerName)
    {
        foreach (var entry in characterPrefabs)
        {
            if (entry.MarkerName == markerName && !string.IsNullOrWhiteSpace(entry.CharacterDescription))
                return entry.CharacterDescription;
        }
        return "Сказочный герой ждёт твоих команд!";
    }
}