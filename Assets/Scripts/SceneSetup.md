# Настройка сцены Unity — AR Fairy Tale

> Полное пошаговое руководство по настройке сцены в Unity 2022.3 LTS с Vuforia Engine 10.x

---

## Требования

- **Unity** 2022.3 LTS
- **Vuforia Engine** 10.x (установить через Package Manager)
- **TextMeshPro** (включён в Unity по умолчанию)
- **Android Build Support** или **iOS Build Support**
- Лицензионный ключ Vuforia (бесплатный на developer.vuforia.com)

---

## Шаг 1. Создание нового Unity проекта

1. Откройте Unity Hub → **New Project**
2. Выберите шаблон **3D (URP)** или **3D**
3. Название: `ARFairyTale`
4. Нажмите **Create Project**

---

## Шаг 2. Установка Vuforia Engine

1. `Edit` → `Project Settings` → `Package Manager`
2. Добавьте Scoped Registry:
   - **Name:** `Vuforia`
   - **URL:** `https://packages.developer.vuforia.com/packages`
   - **Scope(s):** `com.ptc.vuforia`
3. `Window` → `Package Manager` → вкладка **My Registries**
4. Найдите **Vuforia Engine** → **Install**

---

## Шаг 3. Настройка Vuforia

1. `Edit` → `Project Settings` → **Vuforia Configuration**
2. Вставьте ваш **App License Key** (получить на developer.vuforia.com)
3. Включите: `Camera Device Mode = DEFAULT`
4. `Max Simultaneous Tracked Images` = **1** (или больше, если несколько постеров)

---

## Шаг 4. Создание Image Target Database

1. Войдите на **developer.vuforia.com**
2. `Develop` → `Target Manager` → **Add Database** → Тип: Device
3. Добавьте изображения постеров:
   - `kolobok_poster` — постер Колобка
   - `ryaba_poster` — постер Курочки Рябы
   - `repka_poster` — постер Репки
   - `babayaga_poster` — постер Бабы Яги
   - `zharptitsa_poster` — постер Жар-птицы
4. Каждому присвойте оценку качества ≥ 4 звёзд
5. `Download Database (All)` → выберите **Unity Editor**
6. Перетащите скачанный `.unitypackage` в проект Unity

---

## Шаг 5. Настройка основной сцены

### 5.1 Удаление стандартной камеры

1. В **Hierarchy** удалите `Main Camera`

### 5.2 Добавление AR Camera

1. `GameObject` → `Vuforia Engine` → **AR Camera**
2. Выберите `AR Camera` в Hierarchy
3. В компоненте **Vuforia Behaviour** убедитесь, что лицензионный ключ подставлен

### 5.3 Создание менеджеров

Создайте пустые GameObject'ы в корне сцены:

```
[Scene Root]
├── AR Camera          (Vuforia AR Camera)
├── GameManager        (компонент GameManager.cs)
├── AudioManager       (компонент AudioManager.cs)
├── UICanvas           (Canvas + UIManager.cs)
└── Image Targets/
    ├── Kolobok_Target
    ├── Ryaba_Target
    ├── Repka_Target
    ├── BabaYaga_Target
    └── ZharPtica_Target
```

---

## Шаг 6. Настройка GameManager

1. Создайте пустой GameObject → Переименуйте в `GameManager`
2. Добавьте компонент **GameManager** (`Add Component` → `ARFairyTale` → `GameManager`)
3. В инспекторе:
   - `Total Characters` = **5**
   - `All Characters` — перетащите все 5 CharacterData из `Assets/Data/`
   - `Reset Progress On Start` = **false** (оставьте true только для тестирования)

---

## Шаг 7. Настройка AudioManager

1. Создайте GameObject → `AudioManager`
2. Добавьте компонент **AudioManager**
3. Добавьте два дочерних компонента `AudioSource`:
   - `MusicSource` — `Loop = true`, `Play On Awake = false`
   - `SFXSource` — `Loop = false`, `Play On Awake = false`
4. Назначьте их в инспекторе AudioManager
5. Назначьте аудиоклипы:
   - `Default Background Music` — фоновая музыка приложения
   - `Discovery Sound`, `Star Earned Sound`, `Button Click Sound`, `Character Appear Sound`

---

## Шаг 8. Настройка Image Target (для каждого персонажа)

### 8.1 Добавление Image Target

1. `GameObject` → `Vuforia Engine` → **Image Target**
2. В компоненте `Image Target Behaviour`:
   - `Type` = **From Database**
   - `Database` = ваша база данных
   - `Image Target` = нужный маркер (например, `kolobok_poster`)

### 8.2 Добавление компонентов трекера

1. Выберите GameObject Image Target
2. `Add Component` → **VuforiaImageTracker**

### 8.3 Иерархия Image Target

```
[Kolobok_Target]               ← ObserverBehaviour + VuforiaImageTracker
└── [ARCharacter_Kolobok]      ← ARCharacterController.cs
    ├── [KolobokModel]         ← 3D-модель + Animator + CharacterAnimator.cs
    └── [Effects]              ← ParticleEffectsManager.cs
          ├── SparkleEffect    ← ParticleSystem (искры появления)
          ├── OrbitStars       ← ParticleSystem (орбитальные звёздочки)
          ├── DiscoveryFlash   ← ParticleSystem (вспышка первого обнаружения)
          ├── DisappearEffect  ← ParticleSystem (эффект исчезновения)
          └── AmbientMagic     ← ParticleSystem (постоянный ореол)
```

### 8.4 Настройка ARCharacterController

1. Выберите `ARCharacter_Kolobok`
2. `Add Component` → **ARCharacterController**
3. В инспекторе:
   - `Character Data` → перетащите `KolobokData` (ScriptableObject)
   - `Character Animator` → перетащите `KolobokModel`
   - `Particle Effects Manager` → перетащите `Effects`
   - `Character Model Root` → перетащите `KolobokModel`
   - `Auto Story Delay` = **5** секунд

### 8.5 Связка VuforiaImageTracker и ARCharacterController

1. Выберите `Kolobok_Target`
2. В компоненте **VuforiaImageTracker**:
   - `Character Controller` → перетащите `ARCharacter_Kolobok`
   - `Lost Target Delay` = **1.5** секунды

---

## Шаг 9. Создание CharacterData (ScriptableObject)

1. ПКМ в `Assets/Data/` → `Create` → `ARFairyTale` → **CharacterData**
2. Заполните для каждого персонажа:

| Поле | Пример (Колобок) |
|------|-----------------|
| `Character Id` | `kolobok` |
| `Character Name` | `Колобок` |
| `Character Story` | Текст из characters.json |
| `Vuforia Target Name` | `kolobok_poster` |
| `Greeting Voice Line` | AudioClip приветствия |
| `Story Voice Line` | AudioClip истории |
| `Sparkle Color` | Жёлто-золотой |
| `Character Scale` | `1.0` |
| `Stars Reward` | `3` |

---

## Шаг 10. Настройка Animator Controller для каждого персонажа

1. `Assets/Animations/` → ПКМ → **Create** → `Animator Controller`
2. Откройте Animator Controller
3. Создайте состояния:
   - **Entry** → **Idle** (стандартное)
   - **Idle** → **Greeting** (Trigger: `Greeting`)
   - **Greeting** → **Idle** (по времени, Has Exit Time = true)
   - **Idle** → **Talking** (Trigger: `Talking`)
   - **Talking** → **Idle** (Has Exit Time = true)
   - **Idle** → **Dancing** (Trigger: `Dancing`)
   - **Dancing** → **Idle** (Has Exit Time = true)
   - **Any State** → **Disappear** (Trigger: `Disappear`)
4. Назначьте контроллер на Animator компонент 3D-модели
5. Укажите параметры в CharacterData → `Animations` → имена триггеров

---

## Шаг 11. Настройка Canvas (UI)

1. Создайте **Canvas** → Render Mode: `Screen Space - Overlay`
2. Добавьте компонент **UIManager**
3. Создайте дочерние панели:

### ScanHintPanel
```
ScanHintPanel (Image, полупрозрачный фон)
├── ScanIcon (Image — анимированная иконка)
└── ScanText (TextMeshProUGUI — "Наведи камеру на постер сказки!")
```

### CharacterInfoPanel
```
CharacterInfoPanel
├── CharacterIcon (Image — иконка персонажа)
├── CharacterName (TextMeshProUGUI)
├── CharacterStory (TextMeshProUGUI)
└── TellStoryButton (Button + TextMeshProUGUI)
```

### ProgressPanel
```
ProgressPanel
├── ProgressCountText (TextMeshProUGUI — "Найдено: 0/5")
└── StarsContainer
    ├── Star_01 (Image)
    ├── Star_02 (Image)
    ├── Star_03 (Image)
    ├── Star_04 (Image)
    └── Star_05 (Image)
```

### DiscoveryRewardPanel
```
DiscoveryRewardPanel (CanvasGroup — для fade анимации)
├── TitleText (TextMeshProUGUI — "🌟 Колобок 🌟")
└── MessageText (TextMeshProUGUI — "Ты нашёл нового персонажа!")
```

4. Назначьте все элементы в инспектор UIManager

---

## Шаг 12. Настройка систем частиц

### SparkleAppearEffect
- `Duration`: 2.0, `Looping`: false
- `Start Lifetime`: 1–2 сек
- `Start Speed`: 2–5
- `Start Color`: цвет персонажа
- `Shape`: Sphere, Radius: 0.3
- `Emission`: Burst 50 частиц в момент t=0

### OrbitStarsEffect
- `Duration`: 5.0, `Looping`: true
- `Start Lifetime`: 3–5 сек
- `Start Speed`: 1
- `Shape`: Circle, Radius: 0.5
- `Velocity over Lifetime`: Orbital (вокруг оси Y)

### AmbientMagicEffect
- `Duration`: ∞, `Looping`: true
- `Emission Rate`: 5–10 частиц/сек
- `Start Lifetime`: 2–4 сек
- `Start Size`: 0.02–0.05
- `Start Color`: цвет персонажа (50% прозрачность)

---

## Шаг 13. Настройка Build Settings

### Для Android

1. `File` → `Build Settings` → выберите **Android**
2. `Switch Platform`
3. `Player Settings`:
   - `Company Name`, `Product Name`
   - `Minimum API Level`: Android 7.0 (API 24)
   - `Target API Level`: Automatic
   - `Scripting Backend`: IL2CPP
   - `Target Architectures`: ARM64 ✓, ARMv7 ✓
4. Разрешения (Manifest): CAMERA — добавляется Vuforia автоматически

### Для iOS

1. `File` → `Build Settings` → выберите **iOS**
2. `Player Settings`:
   - `Camera Usage Description`: "Для распознавания сказочных постеров"
   - `Target minimum iOS Version`: 12.0
3. После билда откройте Xcode → подпишите → запустите

---

## Шаг 14. Финальная проверка

**Чеклист перед сборкой:**

- [ ] Vuforia License Key вставлен
- [ ] Image Target Database загружена и назначена
- [ ] У каждого Image Target назначен VuforiaImageTracker
- [ ] У каждого ARCharacterController назначен CharacterData
- [ ] GameManager содержит все 5 CharacterData в массиве `All Characters`
- [ ] AudioManager содержит AudioSource компоненты
- [ ] UIManager содержит все UI-элементы
- [ ] Canvas присутствует в сцене
- [ ] Сцена добавлена в Build Settings (File → Build Settings → Add Open Scenes)

---

## Часто встречающиеся ошибки

| Ошибка | Решение |
|--------|---------|
| `ObserverBehaviour не найден` | Убедитесь, что Image Target создан через `GameObject → Vuforia Engine → Image Target` |
| Персонаж не появляется | Проверьте, что `Character Model Root` активен в иерархии |
| Нет звука | Назначьте AudioSource в AudioManager и проверьте AudioClip в CharacterData |
| Камера чёрный экран на Android | Включите разрешение CAMERA в Android Manifest |
| `VuforiaBehaviour instance not found` | AR Camera должна быть добавлена через меню Vuforia, не обычная камера |
