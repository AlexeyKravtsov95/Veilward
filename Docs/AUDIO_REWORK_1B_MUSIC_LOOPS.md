# AUDIO.REWORK.1b — Полные бесшовные музыкальные циклы и интеграция меню/боя

Refs #121 · Refs #49 · Refs #100 · База: принятые демо `#119` (`AUDIO.REWORK.1a`)

## 1. Scope и границы пакета

Этот пакет развивает принятые владельцем музыкальные демо (`MenuDemo` и `CombatDemo` из `#119`) в **полные бесшовные runtime-циклы** и интегрирует **музыкальный слой** в production-сцены `MainMenu.unity` и `Battle.unity`:

- **Входит в scope:**
  1. Две самостоятельные полные композиции в стиле «Чернила и фонари» (60–120 с) с осмысленным развитием и бесшовным круговым циклом (`MenuMusic.wav`, `BattleMusic.wav`), редактируемыми JSON-партитурами, Type-1 MIDI, воспроизводимым C++17 синтезом (`LOOP_MODE 1`) и read-only verifier + unit tests.
  2. Единственный persistent music owner (`VeilwardMusicPlayer`) с не более чем `2` `AudioSource` для плавного crossfade между `MainMenu` и `Battle`, привязанный к `AudioMixer` (`Master/Music`) и `VeilwardMusicCatalog`.
  3. Явная политика переходов сцен, волн, `Pause`/background/focus loss, `Resume`, `2x` (`Time.timeScale`), `Victory`/`Defeat` result и `New Game`/`Continue`/`Retry`.
  4. Минимальные рабочие настройки музыки (**Music volume + Mute**, без заглушки SFX slider) в `MainMenu` и `Pause Dialog` в стиле B, сохраняемые в отдельных локальных настройках (`PlayerPrefs`, вне `WaveCheckpointEnvelope`).
  5. `AudioListener` в `Battle.unity` (единый на сцену) и воспроизводимая сборка `BattleSceneBuilder` + `BattleAssetValidator`.
  6. Полные EditMode/PlayMode тесты, проверки бесшовного цикла в реальном Unity через несколько границ, непрерывное Editor-видео с реальным аудиовыходом Unity (`AudioRenderer`), проверка safe area на 4 профилях экрана и read-only audit.

- **Вне scope (не изменяется и не закрывается этим PR):**
  - Библиотека SFX, события выстрелов/реакций/Печати/Стража, voice-priority audit и итоговый music+SFX mix (следующий отдельный остаток `#49`).
  - Domain simulation, баланс, конфиги волн/башен/способностей, `WaveCheckpointEnvelope` (schema 4), 6 семейств башен (57 спрайтов), Shade/Страж, карта, камера, пакеты и версия Unity.
  - Полная EN/RU локализация (`#50`), физический iPhone / native iOS audio session / thermal / memory QA (Deferred to prerelease QA `#53/#54/#55`).
  - Автоматическое закрытие `#49`, `#100`, `#44`, `#46`, G2, QA или release; self-merge не выполняется.

## 2. Музыкальная форма и бесшовные циклы

Принятые демо `#119` (`menu_demo.json`, `combat_demo.json`, `MenuDemo.mid`, `CombatDemo.mid`, `Docs/review/AUDIO.REWORK.1a/`) сохраняются без изменений как референс. Полные циклы создаются как отдельные файлы (`menu_loop.json`, `combat_loop.json`, `MenuLoop.mid`, `CombatLoop.mid`).

| Параметр | Menu Loop («Святилище под луной») | Combat Loop («Стражи четырёх печатей») |
| --- | --- | --- |
| **Тональность и лад** | `E major / C#m9` (светлая ночная пентатоника/ионийско-лидийское свечение) | `D minor` (собранный минор с дорийским подъёмом и напряжённой доминантой) |
| **Размер и темп** | `3/4`, `74 BPM` | `4/4`, `132 BPM` |
| **Длина цикла** | **32 такта** = `77.837833 с` (`3 736 216` кадров @ `48 kHz`) | **44 такта** = `80.000000 с` (`3 840 000` кадров @ `48 kHz`) |
| **Музыкальная форма** | **A1** (1–8: кото/шё/виолончель, вход флейты с главной темой) → **A2** (9–16: расцвет с подголоском эрху и камерными струнными) → **B** (17–24: созерцательный мост `Amaj9–B6sus4–G#m7–C#m9–F#m9–B9sus4`, лидирует эрху, отвечает флейта, редкие колокольчики) → **A3 / Return** (25–32: спокойная реприза и открытый каданс `B6sus4`, бесшовно переходящий в `Emaj9` такта 1) | **Pulse Intro / Entry** (1–4: тайко, симэ-дайко/rim ka, синкопированный сямисэн, бас) → **A1** (5–12: боевая тема эрху) → **B1** (13–20: золотая тема флейты синобуэ с разрежением и подъёмом) → **C Bridge** (21–28: тактический контраст `Gm–Dm/F–Eb/C–A7–Bb–Gm–C–A7`, перекличка голосов и пространство под SFX) → **A2** (29–36: возвращение темы эрху с контрапунктом флейты) → **Climax & Turnaround** (37–44: объединённая кульминация и доминантовый возврат `A7` прямо в `Dm` такта 1) |
| **Обоснование длины** | ~78 с дают 4 полноценные 8-тактовые фазы без ощущения короткого повтора, пока игрок читает статус сохранения или настраивает звук | Ровно 80 с (44 такта) перекрывают несколько волн с контрастным средним разделом и не утомляют за 6–12 мин забега; оставлен частотный запас под SFX (`-2.8 dB` в области `3.3 kHz`, `-2.2 dB` шельф выше `5.8 kHz`) |
| **Технология стыка** | Круговой рендер (`LOOP_MODE 1`): хвосты нот оборачиваются по модулю длины цикла; 8-канальная FDN-реверберация и мастер-шина (EQ + glue-компрессор) предварительно прогреваются последними `8.0 с` / `4.0 с` цикла до кадра 0; **без fade-in / fade-out** на границах | Аналогичный круговой рендер (`LOOP_MODE 1`) без fade-in / fade-out на границах; гармонический и ритмический turnaround `A7 → Dm` на границе тактов 44 → 1 |

## 3. Политика воспроизведения, переходов и паузы

- **Единый владелец (`VeilwardMusicPlayer`):** один persistent объект (`DontDestroyOnLoad`) с жёстким лимитом **2 `AudioSource`** (`_primary`, `_secondary`), маршрутизированных в `Veilward.mixer` → `Master/Music`. При загрузке новой сцены её scene-placed `VeilwardMusicPlayer` передаёт запрос активному владельцу и немедленно уничтожается; двойная музыка и zombie-источники невозможны. Параметры `AudioMixer` (`SetFloat`) никогда не применяются в `Awake()`, `OnEnable()` или при scene-transfer в `Awake` входящей сцены — они синхронизируются на безопасном этапе жизненного цикла (`Start()` / `Update()` и явном `SetPreferences()` после `Start()`) с проверкой возвращаемого результата `SetFloat()`.
- **Политика по сценам и событиям:**
  - `MainMenu`: играет `MenuMusic` в режиме `loop = true`.
  - `MainMenu → Battle` (`New Game` / `Continue`): плавный equal-power crossfade (`0.75 с`, unscaled time) на `BattleMusic` (`loop = true`, старт с начала композиции).
  - **Прерванный crossfade (`Menu → Battle → Menu`, `Battle → Menu → Battle`):** повторное переключение трека до завершения активного crossfade сохраняет фактический текущий effective gain обоих источников, не обрывает и не перезапускает уже звучащий целевой источник, а плавно меняет направления фейдов от текущих уровней без скачков громкости, сохраняя лимит `≤ 1` owner и `≤ 2` `AudioSource`. `Pause`/`Resume` во время crossfade замораживают и затем плавно продолжают оба источника с сохранённых позиций и уровней.
  - Внутри `Battle`: переходы `Preparation ↔ Combat ↔ WaveComplete → Next Wave`, выбор/постройка/улучшение/продажа башен, выбор стихии и применение Печати Разрыва **не перезапускают** `BattleMusic`.
  - **Pause / Background / Focus loss:** ручная пауза (`BattlePauseController.Pause()`), `OnApplicationPause(true)` и `OnApplicationFocus(false)` немедленно **замораживают** воспроизведение (`AudioSource.Pause()`) и прогресс активного crossfade/fade без накопления очередей. `Resume()` (только при активном приложении и фокусе) восстанавливает точную позицию цикла и актуальный уровень/mute. Возврат из фона не снимает пользовательскую паузу или mute. В `MainMenu` уход в фон/потеря фокуса ставят музыку на паузу и возобновляют при возврате (с учётом mute).
  - **Ускорение `2x` (`Time.timeScale = 2f`):** `AudioSource.pitch` всегда равен `1.0f`; переходы/приглушения используют `Time.unscaledDeltaTime`. Скорость и высота тона музыки не зависят от `Time.timeScale`.
  - **Result (`Victory` / `Defeat`):** при входе в терминальную фазу `BattleMusic` плавно приглушается за `1.0 с` (unscaled) до коэффициента `0.32` (`≈ -9.9 dB`) и продолжает спокойно звучать фоном без резкого обрыва; возврат в `MainMenu` **не сбрасывает** `_duckGain` мгновенно — уходящая `BattleMusic` сохраняет свой текущий effective gain (`≈ 0.32 → 0.0`) без скачка вверх, а `_duckGain` и входящая `MenuMusic` плавно выходят на целевую громкость `1.0`. Повторный запуск/сброс в нетерминальную фазу также плавно возвращает коэффициент к `1.0`.
  - **Изоляция от Domain:** `VeilwardMusicPlayer` только читает состояние сцен/фазы/паузы и никогда не изменяет `BattleSimulation`, `WaveCheckpointStore`, экономику или тайминги команд.

## 4. Настройки музыки и хранение

- **Отдельные локальные настройки (`AudioPreferences`):**
  - Хранятся в `PlayerPrefs` под префиксом `Veilward.Audio.v1.` (`Music` default `0.70`, `Mute` default `0`, зарезервированный `Master` default `1.0` для совместимости с `#49`), полностью отдельно от `WaveCheckpointEnvelope`.
  - Санитизация: `NaN` / `±Infinity` → значения по умолчанию; `< 0` / `> 1` → `Mathf.Clamp01`.
  - Перевод в децибелы: `linear <= 0.0001f ? -80f : 20f * Mathf.Log10(linear)` — исключает `log10(0)` и невалидные dB.
  - `Mute` (Music-only) сохраняет выбранную громкость `Music`, выставляет `MusicVolume = -80 dB` и `AudioSource.mute = true` на обоих музыкальных источниках, **не изменяя** `MasterVolume` и `SfxVolume` (независимость будущего SFX routing под `Master/SFX`); `Unmute` возвращает сохранённую громкость в `MusicVolume` и снимает `AudioSource.mute`.
- **UI (стиль B «Чернила и фонари»):**
  - **MainMenu:** кнопка `Music` (`124 × 60`, `TopRight` в `Menu Safe Area`), открывающая модальную карточку `Music Settings Overlay` (`PaperCard` + `Blossom`) с регулятором громкости `Volume` (`0%–100%`), кнопкой `Mute`/`Unmute` и `Close`. Подлежащие кнопки меню блокируются модалкой; `Esc` закрывает панель.
  - **Battle Pause:** встроенная компактная секция `Music` прямо внутри `Pause Dialog` (регулятор громкости + процент + кнопка `Mute`/`Unmute`, без лишней вложенной модалки и без неработающего SFX slider). Сохраняются порядок `Pause Overlay` как последнего дочернего объекта Canvas и 6 safe-area корней HUD.
  - Все интерактивные цели (кнопки и область слайдера) имеют размер `≥ 60` единиц Canvas (`≥ 44` logical pt на всех 4 профилях экрана). В UI отсутствуют пути файлов, dB, счётчики голосов и ID микшера. Строки вынесены в `MusicUiStrings` для последующей локализации `#50`.

## 5. Импорт Unity и бюджет памяти

- Исходные lossless WAV masters (`48 kHz`, `16-bit stereo`) размещены в `Assets/_Game/Audio/Music/MenuMusic.wav` и `Assets/_Game/Audio/Music/BattleMusic.wav`.
- Настройки `AudioImporter` (применяются воспроизводимо через `BattleAudioBuilder`):
  - `loadType = AudioClipLoadType.Streaming`
  - `compressionFormat = AudioCompressionFormat.Vorbis`
  - `quality = 0.78f`
  - `sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate` (`48000 Hz`)
  - `forceToMono = false` (stereo)
  - `preloadAudioData = false`
  - `m_Normalize = false`
- **Обоснование бюджета:** два 78–80 с стереотрека в несжатом PCM заняли бы ~30 МБ RAM; `Vorbis Streaming` удерживает в памяти только потоковый буфер декодера (~100–256 КБ на активный источник) и ~1.5–2 МБ сжатых данных на трек в сборке при чистой стереокартине.

## 6. Риски и меры защиты

1. **Щелчок или пауза на стыке Vorbis Streaming в Unity:** проверяется двумя уровнями — математически по PCM WAV на 3 циклах и напрямую в Unity PlayMode через `AudioRenderer` на реальных импортированных Vorbis клипах через несколько границ цикла, включая Pause/Resume возле seam.
2. **Нарушение `BattleAssetValidationTests` / `ProductionUiLayoutTests`:** `Pause Overlay` остаётся последним дочерним элементом `HUD`, число `safeRoots` в `Battle` остаётся `6`, все новые кнопки/слайдеры имеют `height ≥ 60` и проверяются на всех 4 экранных профилях.
3. **Утечка `DontDestroyOnLoad` между PlayMode тестами:** единый владелец гарантирует `≤ 1` owner и `≤ 2` sources на любом переходе сцен; тесты дополнительно проверяют чистоту при множественных переходах и выгрузке.
4. **Загрязнение `PlayerPrefs` пользователя в тестах:** тесты сохраняют и восстанавливают ключи `Veilward.Audio.v1.*` в `try/finally`.

## 7. Регрессионные сценарии (`AR1B-01` … `AR1B-07`)

Подробный список добавляется в `Docs/REGRESSION.md`:
- **AR1B-01:** Импорт, `AudioMixer` (`Master/Music`), `VeilwardMusicCatalog`, `AudioListener` (ровно 1 в `MainMenu` и `Battle`), повторяемость `BattleSceneBuilder` и сохранность `.meta`/GUID.
- **AR1B-02:** Полнота и бесшовность циклов (`MenuMusic`, `BattleMusic`): 48 kHz stereo PCM, 60–120 с, отсутствие клиппинга/тишины/DC, согласованный LUFS, стык WAV и стык импортированного Vorbis в Unity через ≥2 границы цикла + Pause/Resume возле seam.
- **AR1B-03:** Маршрутизация по сценам и жизненный цикл: `MainMenu` играет Menu, `Battle` играет Combat, единственный owner и `≤ 2` music `AudioSource`, без дублирования при `MainMenu ↔ Battle`, `New Game`/`Continue`/reload; отсутствие перезапуска музыки при смене волн и строительстве.
- **AR1B-04:** Политика `Pause` / background / focus loss / `Resume`, `Time.timeScale = 2f` (неизменный `pitch = 1f` и реальный темп) и мягкое приглушение на `Victory`/`Defeat` с возвратом в `MainMenu`.
- **AR1B-05:** `AudioPreferences` (defaults, clamp, `NaN`/`Infinity`, `0` без `log10(0)`/invalid dB, сохранение громкости при `Mute`/`Unmute`, независимость от `WaveCheckpointEnvelope`) и UI настройки в `MainMenu` и `Pause` (4 профиля safe area, touch floor ≥ 44 pt, modal raycast guard).
- **AR1B-06:** Неизменность детерминированных gameplay replay traces (`FLAME`/`GALE` natural Victory, schema 4 checkpoints) при активной музыке.
- **AR1B-07:** Read-only verifier исходников и поставки (`verify_loops.py --check-repro`, `test_verify_loops.py`) и непрерывное Editor-видео с реальным аудиовыходом Unity (`AudioRenderer`).
