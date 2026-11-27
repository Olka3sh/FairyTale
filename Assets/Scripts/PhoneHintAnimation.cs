using UnityEngine;

public class PhoneHintAnimation : MonoBehaviour
{
    [Header("Настройки движения")]
    [Tooltip("Амплитуда сдвига влево-вправо (в пикселях)")]
    [SerializeField] private float moveDistance = 25f;

    [Tooltip("Скорость движения")]
    [SerializeField] private float speed = 2.5f;

    [Tooltip("Лёгкий наклон при движении (0 = без наклона)")]
    [SerializeField] private float subtleTilt = 6f;

    private RectTransform rectTransform;
    private Vector2 startAnchoredPos;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startAnchoredPos = rectTransform.anchoredPosition;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.time * speed);

        // Плавное смещение влево-вправо относительно стартовой позиции
        Vector2 pos = startAnchoredPos;
        pos.x += wave * moveDistance;
        rectTransform.anchoredPosition = pos;

        // Лёгкий естественный наклон в сторону движения
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, -wave * subtleTilt);
    }

    private void OnDisable()
    {
        // Возвращаем иконку строго на исходное место при скрытии плашки
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = startAnchoredPos;
            rectTransform.localRotation = Quaternion.identity;
        }
    }
}