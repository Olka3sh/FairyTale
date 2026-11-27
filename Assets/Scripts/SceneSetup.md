# 🧙 AR Сказочный Мир — Настройка сцены (AR Foundation)

> **Стек:** Unity 6.3 LTS + AR Foundation + ARCore/ARKit  
> Без Vuforia, без регистрации на сторонних сайтах.

---

## Предварительные требования

- Unity 6.3 LTS (6000.3.9f1) с модулем **Android Build Support**
- Пакеты (уже установлены через Package Manager):
  - `com.unity.xr.arfoundation`
  - `com.unity.xr.arcore`
  - `com.unity.xr.management`
  - `com.unity.ugui` (UI + TextMeshPro)

---

## Шаг 1: Включить XR Plug-in Management

1. **Edit → Project Settings → XR Plug-in Management**
2. Вкладка **Android** → поставить галочку **ARCore**
3. Вкладка **iOS** → поставить галочку **ARKit** (если нужен iOS)

---

## Шаг 2: Создать новую сцену

1. **File → New Scene** → выбрать шаблон **Basic (Built-in)**
2. Удалить стандартную `Main Camera` из иерархии
3. Сохранить сцену: **File → Save As** → `Assets/Scenes/ARScene.unity`

---

## Шаг 3: Создать AR-иерархию

### 3.1 ARSession
- **GameObject → XR → AR Session**
- Это управляет жизненным циклом AR-сессии

### 3.2 XROrigin (с AR Camera)
- **GameObject → XR → XR Origin (Mobile AR)**
- Появится объект `XR Origin` с дочерней `Main Camera`
- Камера уже содержит нужные компоненты: `ARCameraManager`, `ARCameraBackground`

### 3.3 ARTrackedImageManager
- Выбрать объект **XR Origin** в иерархии
- В Inspector → **Add Component → AR Tracked Image Manager**

---

## Шаг 4: Создать Reference Image Library (база маркеров)

1. В Project View: **правый клик → Create → XR → Reference Image Library**
2. Назвать: `FairyTaleImageLibrary`
3. Нажать **Add Image** 5 раз, добавить изображения каждого персонажа:

| Имя (точное!) | Изображение | Physical Size (м) |
|--------------|-------------|-------------------|
| `kolobok_poster` | [картинка Колобка] | 0.21 × 0.21 |
| `ryaba_poster` | [картинка Курочки Рябы] | 0.21 × 0.21 |
| `repka_poster` | [картинка Репки] | 0.21 × 0.21 |
| `babayaga_poster` | [картинка Бабы Яги] | 0.21 × 0.21 |
| `zharptitsa_poster` | [картинка Жар-птицы] | 0.21 × 0.21 |

4. Включить **Keep Texture at Runtime** для каждого изображения

5. В **ARTrackedImageManager** → поле **Serialized Library** → перетащить `FairyTaleImageLibrary`

---

## Шаг 5: Добавить ARSceneManager

- Выбрать объект **XR Origin**
- **Add Component → ARSceneManager** (наш скрипт)
- В поле `Character Prefabs` добавить 5 записей (Шаг 7 ниже)

---

## Шаг 6: Создать CharacterData ScriptableObjects

Для каждого из 5 персонажей:
1. **правый клик → Create → ARFairyTale → Character Data**
2. Назвать: `KolobokData`, `RyabaData`, `RepkaData`, `BabaYagaData`, `ZharData`
3. Заполнить поля в Inspector:
   - `Character Id`: `kolobok` (уникальный ID)
   - `Character Name`: `Колобок`
   - `Y Offset`: значение из characters.json

---

## Шаг 7: Создать префабы персонажей

Для каждого персонажа (например, Колобок):

1. **GameObject → Create Empty** → назвать `KolobokCharacter`
2. Добавить компоненты:
   - **ARCharacterController** → в поле `Character Data` перетащить `KolobokData`
   - **CharacterAnimator**
   - **ParticleEffectsManager**
   - **AudioSource** (для звуков)
3. Создать дочерний объект `Model`:
   - Для теста: **GameObject → 3D Object → Sphere** (временная модель)
   - Добавить компонент **Animator**
4. Перетащить `KolobokCharacter` из Hierarchy в папку `Assets/Prefabs/` → это создаст префаб
5. Удалить `KolobokCharacter` из сцены (он будет создаваться динамически)

---

## Шаг 8: Привязать префабы к ARSceneManager

На объекте **XR Origin** → компонент **ARSceneManager** → массив `Character Prefabs`:

| Marker Name | Prefab |
|-------------|--------|
| `kolobok_poster` | KolobokCharacter |
| `ryaba_poster` | RyabaCharacter |
| `repka_poster` | RepkaCharacter |
| `babayaga_poster` | BabaYagaCharacter |
| `zharptitsa_poster` | ZharCharacter |

---

## Шаг 9: Настроить UI Canvas

1. **GameObject → UI → Canvas**
2. `Canvas Scaler → UI Scale Mode: Scale With Screen Size`
3. Reference Resolution: `1080 × 1920`
4. Создать дочерние панели:

```
Canvas
├── ScanHintPanel          (Image + Text "Найди плакат!")
├── CharacterInfoPanel     (скрыт изначально)
│   ├── CharacterNameText  (TextMeshProUGUI)
│   ├── SubtitleText       (TextMeshProUGUI)
│   └── ButtonsPanel
│       ├── StoryButton
│       ├── DanceButton
│       └── SoundButton
└── RewardPanel            (скрыт изначально)
    ├── StarImage
    └── CongratsText       (TextMeshProUGUI)
```

5. Создать пустой GameObject **UIManager** → добавить компонент **UIManager**
6. Назначить все ссылки на панели

---

## Шаг 10: Добавить Managers

Создать пустые GameObjects:

| GameObject | Компонент |
|-----------|-----------|
| `GameManager` | GameManager.cs |
| `AudioManager` | AudioManager.cs (добавить 3 AudioSource) |

---

## Шаг 11: Итоговая иерархия сцены

```
ARScene
├── ARSession
├── XR Origin
│   ├── Camera Offset
│   │   └── Main Camera (ARCameraManager, ARCameraBackground)
│   └── [компоненты] ARTrackedImageManager, ARSceneManager
├── Canvas (UI)
│   ├── ScanHintPanel
│   ├── CharacterInfoPanel
│   └── RewardPanel
├── GameManager
└── AudioManager
```

---

## Шаг 12: Player Settings для Android

**Edit → Project Settings → Player → Android:**
```
Package Name:    com.arfairytale.skazochnymir
Min API Level:   Android 8.0 (API 26)
Target API:      Android 13 (API 33)
Scripting Backend: IL2CPP
Architecture:    ARM64
```

**Добавить разрешения** (автоматически через ARCore):
- `CAMERA` — добавится сама при включении ARCore

---

## Шаг 13: Сборка APK

1. **File → Build Settings → Android → Switch Platform**
2. Добавить сцену `ARScene` в список (Add Open Scenes)
3. **Build** → выбрать папку → `ARFairyTale.apk`
4. Установить на Android: `adb install ARFairyTale.apk`

---

## 🧪 Тестирование в Unity Editor (без телефона)

> AR Foundation не работает полностью в Editor без специального плагина.

**Вариант 1 (рекомендуется): Режим симуляции**
- **Window → XR → AR Foundation → XR Simulation**
- Позволяет тестировать image tracking прямо в Editor

**Вариант 2: AR Foundation Remote**
- Плагин для стриминга камеры с телефона в Unity Editor
- Asset Store: "AR Foundation Remote"

**Вариант 3 (для базового теста): заглушка**
- Временно добавить на сцену тестовый куб вместо AR Camera
- Проверить логику UI и анимаций без AR

---

## ❓ Частые проблемы

| Проблема | Решение |
|---------|---------|
| Персонаж не появляется | Проверить имена маркеров в ImageLibrary и ARSceneManager |
| Ошибка компиляции XR | Включить ARCore в XR Plug-in Management |
| APK вылетает | ARCore не установлен на телефоне (нужен Android 8.0+) |
| Изображение не распознаётся | Улучшить освещение, держать плакат ровно |
| UI не видно | Проверить что Canvas → Render Mode = Screen Space - Overlay |
