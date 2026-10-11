using System;
using UnityEngine;

namespace ARFairyTale
{
    /// <summary>
    /// Перечисление типов анимаций персонажа.
    /// </summary>
    public enum CharacterAnimationType
    {
        Idle,       // Спокойное состояние
        Greeting,   // Приветствие (воспроизводится при обнаружении маркера)
        Talking,    // Разговор / рассказывает историю
        Dancing,    // Танец / праздничная анимация
        Disappear   // Исчезновение (при потере маркера)
    }

    /// <summary>
    /// Данные об отдельной анимации персонажа.
    /// </summary>
    [Serializable]
    public class AnimationClipData
    {
        [Tooltip("Тип анимации")]
        public CharacterAnimationType animationType;

        [Tooltip("Название триггера или булевого параметра в аниматоре")]
        public string animatorParameterName;

        [Tooltip("Тип параметра аниматора: true = триггер, false = bool")]
        public bool isTrigger = true;

        [Tooltip("Длительность анимации в секундах (для автоматической смены состояния)")]
        public float duration = 2f;
    }

    /// <summary>
    /// ScriptableObject для хранения конфигурации сказочного персонажа.
    /// Создайте экземпляр через Assets → Create → ARFairyTale → CharacterData.
    /// </summary>
    [CreateAssetMenu(
        fileName  = "NewCharacterData",
        menuName  = "ARFairyTale/CharacterData",
        order     = 1)]
    public class CharacterData : ScriptableObject
    {
        // ─────────────────────────────────────────────────────────────
        //  Основная информация
        // ─────────────────────────────────────────────────────────────

        [Header("Основная информация")]
        [Tooltip("Уникальный идентификатор персонажа (используется для сохранения прогресса)")]
        public string characterId;

        [Tooltip("Имя персонажа, отображаемое в интерфейсе")]
        public string characterName;

        [Tooltip("Краткое описание / история персонажа для детей")]
        [TextArea(3, 8)]
        public string characterStory;

        [Tooltip("Иконка персонажа для UI-панели")]
        public Sprite characterIcon;

        [Tooltip("Название изображения-маркера Vuforia (должно совпадать с именем в Image Target Database)")]
        public string vuforiaTargetName;

        // ─────────────────────────────────────────────────────────────
        //  Аудио
        // ─────────────────────────────────────────────────────────────

        [Header("Аудио")]
        [Tooltip("Приветственная реплика персонажа (воспроизводится при появлении)")]
        public AudioClip greetingVoiceLine;

        [Tooltip("Фраза, рассказывающая историю")]
        public AudioClip storyVoiceLine;

        [Tooltip("Звук при исчезновении персонажа")]
        public AudioClip disappearSound;

        [Tooltip("Фоновая музыкальная тема персонажа (опционально)")]
        public AudioClip backgroundTheme;

        // ─────────────────────────────────────────────────────────────
        //  Анимации
        // ─────────────────────────────────────────────────────────────

        [Header("Анимации")]
        [Tooltip("Список анимаций персонажа и соответствующих параметров аниматора")]
        public AnimationClipData[] animations;

        // ─────────────────────────────────────────────────────────────
        //  Визуальные эффекты
        // ─────────────────────────────────────────────────────────────

        [Header("Визуальные эффекты")]
        [Tooltip("Цвет частиц магического эффекта при появлении")]
        public Color sparkleColor = Color.yellow;

        [Tooltip("Масштаб персонажа относительно маркера")]
        public float characterScale = 1f;

        [Tooltip("Смещение персонажа по оси Y относительно маркера (в метрах)")]
        public float yOffset = 0f;

        // ─────────────────────────────────────────────────────────────
        //  Награды
        // ─────────────────────────────────────────────────────────────

        [Header("Награды")]
        [Tooltip("Количество звёзд, выдаваемых при первом обнаружении")]
        [Range(1, 5)]
        public int starsReward = 3;

        [Tooltip("Текст поздравления при первом обнаружении")]
        [TextArea(1, 3)]
        public string discoveryMessage = "Отлично! Ты нашёл нового персонажа!";

        // ─────────────────────────────────────────────────────────────
        //  Вспомогательные методы
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Возвращает данные анимации по её типу.
        /// Возвращает null, если анимация данного типа не задана.
        /// </summary>
        public AnimationClipData GetAnimation(CharacterAnimationType type)
        {
            if (animations == null) return null;

            foreach (var anim in animations)
            {
                if (anim.animationType == type)
                    return anim;
            }
            return null;
        }

        /// <summary>
        /// Возвращает true, если у персонажа есть анимация заданного типа.
        /// </summary>
        public bool HasAnimation(CharacterAnimationType type)
        {
            return GetAnimation(type) != null;
        }
    }
}
