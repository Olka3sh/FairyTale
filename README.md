# AR Fairy Tale — AR Сказка 🪄

> **AR-приложение для детей** — Сказочные персонажи оживают на постерах!  
> Unity 2022.3 LTS + Vuforia Engine 10.x

---

## 📖 Описание

**AR Сказка** — дополненная реальность (AR) приложение для детей, где любимые сказочные персонажи оживают прямо на постерах при наведении камеры смартфона. 

**Персонажи:**
| Персонаж | Английское название | Сложность |
|----------|-------------------|-----------|
| 🟡 Колобок | Kolobok | ⭐⭐⭐ |
| 🐓 Курочка Ряба | Ryaba Hen | ⭐⭐⭐ |
| 🌿 Репка | The Turnip | ⭐⭐⭐ |
| 🧙 Баба Яга | Baba Yaga | ⭐⭐⭐⭐ |
| 🔥 Жар-птица | Firebird | ⭐⭐⭐⭐⭐ |

---

## 🎮 Как работает приложение

```
1. Открывается камера
2. Пользователь наводит на постер со сказочным персонажем
3. Vuforia распознаёт Image Target
4. 3D-персонаж появляется с эффектом искр ✨
5. Персонаж играет приветственную анимацию
6. Озвучивается приветственная реплика
7. UI показывает имя и историю персонажа
8. При первом обнаружении: звёзды-награды и сохранение прогресса
9. При потере маркера: персонаж исчезает с анимацией
```

---

## 🗂️ Структура проекта

```
ARFairyTale/
├── Assets/
│   ├── Scripts/
│   │   ├── ARCharacterController.cs    # Главный контроллер персонажа
│   │   ├── VuforiaImageTracker.cs      # Обработка событий Vuforia
│   │   ├── CharacterAnimator.cs        # Управление анимациями
│   │   ├── UIManager.cs                # Управление интерфейсом
│   │   ├── CharacterData.cs            # ScriptableObject данных персонажа
│   │   ├── ParticleEffectsManager.cs   # Эффекты частиц
│   │   ├── AudioManager.cs             # Управление аудио
│   │   ├── GameManager.cs              # Прогресс и состояние игры
│   │   └── SceneSetup.md               # Инструкция по настройке сцены
│   ├── Data/                           # ScriptableObject для каждого персонажа
│   │   ├── KolobokData.asset
│   │   ├── RyabaHenData.asset
│   │   ├── RepkaData.asset
│   │   ├── BabaYagaData.asset
│   │   └── ZharPticaData.asset
│   ├── Prefabs/                        # 3D-модели персонажей
│   ├── Animations/                     # Animator Controllers
│   ├── Audio/
│   │   ├── Music/                      # Фоновые треки
│   │   ├── SFX/                        # Звуковые эффекты
│   │   └── Voice/                      # Голосовые реплики
│   ├── UI/                             # UI спрайты и шрифты
│   ├── Particles/                      # Prefab'ы систем частиц
│   └── StreamingAssets/
│       └── characters.json             # JSON-конфигурация персонажей
├── Packages/
│   └── manifest.json
└── README.md
```

---

## 🛠️ Требования

| Компонент | Версия |
|-----------|--------|
| Unity | 2022.3 LTS |
| Vuforia Engine | 10.x |
| TextMeshPro | Включён в Unity |
| Android API | ≥ 24 (Android 7.0) |
| iOS | ≥ 12.0 |
| Scripting Backend | IL2CPP |

---

## ⚙️ Установка и настройка

### 1. Клонирование / открытие проекта

```bash
# Откройте Unity Hub
# File → Open Project → Выберите папку ARFairyTale
```

### 2. Установка Vuforia Engine

1. `Edit` → `Project Settings` → `Package Manager`
2. Добавьте Scoped Registry:
   ```
   Name: Vuforia
   URL: https://packages.developer.vuforia.com/packages
   Scope: com.ptc.vuforia
   ```
3. `Window` → `Package Manager` → **My Registries** → установите **Vuforia Engine**

### 3. Получение лицензионного ключа Vuforia

1. Перейдите на **developer.vuforia.com**
2. Создайте аккаунт (бесплатно)
3. `Develop` → `License Manager` → **Get Development Key**
4. Скопируйте ключ
5. В Unity: `Edit` → `Project Settings` → `Vuforia Configuration` → вставьте ключ

### 4. Создание и загрузка Image Target Database

1. На **developer.vuforia.com** → `Develop` → `Target Manager`
2. **Add Database** → Name: `FairyTaleDB` → Type: **Device**
3. Добавьте изображения постеров с именами:
   - `kolobok_poster`
   - `ryaba_poster`
   - `repka_poster`
   - `babayaga_poster`
   - `zharptitsa_poster`
4. Убедитесь, что рейтинг качества каждого маркера ≥ 4 звёзды
5. `Download Database` → формат **Unity Editor**
6. Перетащите `.unitypackage` в папку Assets

### 5. Настройка сцены

Подробная инструкция по настройке сцены — в файле  
📄 `Assets/Scripts/SceneSetup.md`

---

## 📱 Сборка для Android

```
File → Build Settings → Android → Switch Platform

Player Settings:
  Company Name: <ваша компания>
  Product Name: AR Сказка
  Package Name: com.yourcompany.arfairytale
  Minimum API Level: Android 7.0 (API 24)
  Scripting Backend: IL2CPP
  Target Architectures: ARM64 + ARMv7

Build → Build And Run
```

**Необходимые разрешения** (добавляются Vuforia автоматически):
- `android.permission.CAMERA`

---

## 🍎 Сборка для iOS

```
File → Build Settings → iOS → Switch Platform

Player Settings:
  Camera Usage Description: "Для распознавания сказочных постеров"
  Target minimum iOS Version: 12.0
  Signing Team ID: <ваш Apple Developer Team ID>

Build → выберите папку → откройте .xcodeproj в Xcode
```

В Xcode:
1. Выберите Target → **Signing & Capabilities**
2. Установите Team
3. **Product** → **Run**

---

## 🏛️ Архитектура

```mermaid
graph TD
    Vuforia[Vuforia Engine] -->|OnTargetStatusChanged| VIT[VuforiaImageTracker]
    VIT -->|OnTargetFound / OnTargetLost| ACC[ARCharacterController]
    VIT -->|OnMarkerFound / OnMarkerLost| GM[GameManager]
    ACC -->|PlayAppearSequence| CA[CharacterAnimator]
    ACC -->|PlayAppearEffects| PEM[ParticleEffectsManager]
    ACC -->|PlayVoiceLine| AM[AudioManager]
    ACC -->|ShowCharacterInfo| UI[UIManager]
    GM -->|RegisterDiscovery| GM
    GM -->|OnProgressChanged| UI
    GM -->|SaveProgress| PP[PlayerPrefs]
```

### Описание компонентов

| Компонент | Роль |
|-----------|------|
| `VuforiaImageTracker` | Слушает события Vuforia ObserverBehaviour, управляет задержкой потери маркера |
| `ARCharacterController` | Центральный контроллер: координирует анимации, аудио, эффекты и UI |
| `CharacterAnimator` | Управляет Animator Controller: pop-in, приветствие, talking, dancing, исчезновение |
| `ParticleEffectsManager` | Управляет 5 системами частиц (искры, орбита, вспышка, исчезновение, ореол) |
| `AudioManager` | Singleton: фоновая музыка с fade-переходами, SFX, голосовые реплики |
| `UIManager` | Singleton: подсказка сканирования, панель персонажа, звёзды прогресса |
| `GameManager` | Singleton: прогресс открытий, сохранение в PlayerPrefs, события |
| `CharacterData` | ScriptableObject: вся конфигурация персонажа в одном месте |

---

## 💡 Рекомендации по качеству маркеров

Для хорошего распознавания Vuforia, изображения-маркеры должны:
- Иметь **высокий контраст**
- Содержать **много деталей** (не однотонные)
- Иметь **несимметричную** структуру
- Размер печати: **минимум A4**
- Ламинирование без бликов

---

## 🔧 Отладка и тестирование

### В редакторе Unity

Включите `resetProgressOnStart = true` в GameManager для сброса прогресса между запусками.

Для симуляции маркеров в редакторе используйте **Vuforia Play Mode**:
1. `Edit` → `Project Settings` → `Vuforia Configuration`
2. `Play Mode Type` = **Webcam** (нужна веб-камера)

### Логи

Включите `Verbose Logging` в компонентах:
- `VuforiaImageTracker.verboseLogging = true`
- `GameManager.verboseLogging = true`

### Контекстные меню (ПКМ на компоненте GameManager)

- **"Debug: Показать текущий прогресс"** — выведет прогресс в Console
- **"Debug: Сбросить прогресс"** — очистит PlayerPrefs

---

## 📋 Чеклист перед публикацией

- [ ] Заменить Development Vuforia Key на Production Key
- [ ] Отключить `resetProgressOnStart` в GameManager
- [ ] Отключить `verboseLogging` во всех компонентах
- [ ] Добавить иконку приложения (Player Settings → Icon)
- [ ] Установить версию приложения (Player Settings → Version)
- [ ] Протестировать на реальном устройстве
- [ ] Проверить все 5 маркеров на физических постерах
- [ ] Протестировать сохранение/загрузку прогресса

---

## 📄 Лицензия

Этот проект является учебным примером для разработки AR-приложений с Unity и Vuforia.  
Vuforia Engine требует соблюдения [условий лицензии PTC Vuforia](https://developer.vuforia.com/legal/vuforia-developer-agreement).

---

*Создано с ❤️ для маленьких любителей сказок*
