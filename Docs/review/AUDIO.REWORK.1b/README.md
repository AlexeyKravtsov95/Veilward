# AUDIO.REWORK.1b — Полные бесшовные музыкальные циклы и интеграция меню/боя

Refs #121 · Refs #49 · Refs #100 · **Статус передачи:** `Review` (музыкальная часть `#49`; без self-merge, без закрытия `#49`/`#100`, не full `AUDIO.1 PASS`)

[Спецификация](../../AUDIO_REWORK_1B_MUSIC_LOOPS.md) · [Исходники и provenance](../../../ArtSource/Audio/InkAndLanterns/README.md) · [Метрики циклов](reports/loop-metrics.json) · [Аудит захвата Unity](reports/unity-capture-audit.json) · [Manifest](manifest.json)

## Медиаматериалы и доказательства

### 1. Полные бесшовные циклы и two-cycle preview

| Материал | WAV master (48 kHz / 16-bit stereo) | Two-cycle preview (AAC 224 kbps) | Длина цикла | Точные стыки (2 и 3 цикла) | EBU R128 LUFS / True Peak | Стык WAV PCM16 |
| --- | --- | --- | --- | --- | --- | --- |
| **Menu — «Святилище под луной»** (`E major / C#m9`, `3/4`, `74 BPM`, 32 такта) | [MenuMusic.wav](../../../Assets/_Game/Audio/Music/MenuMusic.wav) | [MenuLoop_2Cycles.m4a](audio/MenuLoop_2Cycles.m4a) | `77.837833 с` (`3 736 216` кадров) | `01:17.838`, `02:35.676` | `-15.8 LUFS` / `-2.9 dBTP` | max jump `96` (`-50.66 dBFS`) |
| **Combat — «Стражи четырёх печатей»** (`D minor`, `4/4`, `132 BPM`, 44 такта) | [BattleMusic.wav](../../../Assets/_Game/Audio/Music/BattleMusic.wav) | [CombatLoop_2Cycles.m4a](audio/CombatLoop_2Cycles.m4a) | `80.000000 с` (`3 840 000` кадров) | `01:20.000`, `02:40.000` | `-16.2 LUFS` / `-2.8 dBTP` | max jump `129` (`-48.10 dBFS`) |

Согласование воспринимаемой громкости между композициями: `Δ = 0.4 LU` (`-15.8` vs `-16.2 LUFS`, в пределах `≤ 1.5 LU`), `0` clipped samples, DC offset `< 5e-6`, внутренняя тишина `0.0 с`, без fade-in/fade-out на границах.

### 2. Непрерывное Editor-видео с реальным аудиовыходом Unity и реальные Vorbis-стыки

- **Непрерывное Editor-видео со слышимым выходом Unity:** [editor-music-flow.mp4](editor-music-flow.mp4) (`1024×576`, `24 fps`, `H.264` + `AAC 48 kHz stereo`, `37.408 с`, `2.10 МБ`).
- **Реальные захваты стыков импортированного `Vorbis Streaming` из Unity `AudioRenderer` (естественное воспроизведение без seek, `Seam 1` без паузы + `Seam 2` с `Pause/Resume` возле границы):**
  - [UnityCapture_MenuSeam.m4a](audio/UnityCapture_MenuSeam.m4a) (`Seam 1`: `3 724 288 → 2 408`, `Seam 2`: `3 733 608 → 1 488` из `3 736 216`, окно паузы `-240.0 dBFS`, peak `-6.45 dBFS`, RMS `-23.72 dBFS`).
  - [UnityCapture_BattleSeam.m4a](audio/UnityCapture_BattleSeam.m4a) (`Seam 1`: `3 836 928 → 1 280`, `Seam 2`: `3 822 592 → 0` из `3 840 000`, peak `-5.00 dBFS`, RMS `-19.24 dBFS`).
- **Реальный захват исправленных аудиопереходов и аудит `AudioMixer.GetFloat()` (Review Fix PR #122):**
  - [UnityCapture_Transitions.m4a](audio/UnityCapture_Transitions.m4a) (`11.925 с`, peak `-5.70 dBFS`, RMS `-22.79 dBFS`, `0` non-finite, `clipped = false`, пауза во время crossfade `-240.0 dBFS`).
  - **Холодный старт без UI (`AudioMixer.GetFloat()`):** сохранённые `Master = 0.85` / `Music = 0.35` (отличные от default `0.70`) → фактические `MasterVolume = -1.412 dB` (ожид. `-1.412 dB`), `MusicVolume = -9.119 dB` (ожид. `-9.119 dB`), `mixerSynchronized = true`.
  - **Music-only Mute (`AudioMixer.GetFloat()`):** при включении Mute `MusicVolume = -80.0 dB` и `AudioSource.mute = true` на обоих музыкальных источниках; `MasterVolume` остаётся `-1.412 dB` и `SfxVolume` остаётся `-1.938 dB` (независимость будущего SFX routing).
  - **Прерванный crossfade:** `Menu → Battle → Menu` и `Battle → Menu → Battle` переиспользуют уже играющий источник без сброса `timeSamples` с нулевым скачком gain в момент разворота (`0.00000`), `Pause/Resume` замораживает и продолжает оба источника (`-240.0 dBFS` в паузе), `owners = 1`, `sources = 2`.
  - **Плавный выход из `Defeat` и `Victory` в `MainMenu`:** `_duckGain` не сбрасывается мгновенно (`Defeat`: `0.4629 → 0.5309`, `Victory`: `0.3200 → 0.3278` после переноса), уходящая `BattleMusic` не даёт скачка вверх (`maxOutgoing <= preExit`), `MenuMusic` монотонно выходит на целевую громкость.
- **Скриншоты GameView (Quality `Mobile`, эффективный URP `Mobile_RPAsset`):**
  - [MainMenu с кнопкой Music](screenshots/01-mainmenu.png)
  - [Модальная карточка Music в MainMenu](screenshots/02-mainmenu-music-modal.png)
  - [Активный бой Wave 1 под боевую музыку](screenshots/03-battle-combat.png)
  - [Pause Dialog со встроенными настройками Music](screenshots/04-battle-pause-music.png)

### Таймкоды `editor-music-flow.mp4` и измеренные окна реального PCM

| Интервал | Событие | Сцена / трек | Измеренный аудиовыход Unity (`AudioRenderer`) |
| --- | --- | --- | --- |
| `00:00.0 – 00:03.2` | Старт `MainMenu` (`vol 78%`) | `MainMenu` / `MenuMusic` | peak `-6.67 dBFS`, RMS `-23.45 dBFS` |
| `00:03.2 – 00:05.2` | Открытие `Music` modal, снижение громкости до `42%` | `MainMenu` / `MenuMusic` | peak `-14.73 dBFS`, RMS `-29.15 dBFS` |
| `00:05.2 – 00:06.6` | `Mute` в `MainMenu` | `MainMenu` / `MenuMusic` | peak **`-240.0 dBFS`**, RMS **`-240.0 dBFS`** (цифровая тишина) |
| `00:06.6 – 00:08.5` | `Unmute` (`42%` сохранён) → `80%` → `Close` | `MainMenu` / `MenuMusic` | peak `-15.03 dBFS`, RMS `-26.11 dBFS` (на `42%`) |
| `00:09.0 – 00:26.9` | `New Game` (crossfade → `BattleMusic`), выбор `FLAME`, постройка 2 башен, бой `Wave 1` → `WaveComplete` → `Next Wave` без перезапуска музыки | `Battle` / `BattleMusic` | peak `-5.00 dBFS`, RMS `-19.49 dBFS` |
| `00:26.9 – 00:29.9` | `Pause` → полная остановка музыки, ползунок `55%`, `Mute`/`Unmute` | `Battle` / `BattleMusic` | peak **`-240.0 dBFS`**, RMS **`-240.0 dBFS`** (цифровая тишина) |
| `00:29.9 – 00:32.3` | `Resume` с сохранённой позиции на новом уровне `55%` | `Battle` / `BattleMusic` | peak `-9.48 dBFS`, RMS `-23.06 dBFS` |
| `00:32.3 – 00:37.4` | `Pause → Main Menu` (crossfade → `MenuMusic`) → `Continue` (`Wave 2`, crossfade → `BattleMusic`) | `MainMenu ↔ Battle` | `max_owners = 1`, `max_sources = 2`, `0 console errors` |

**Метод и ограничения захвата:** `UnityEngine.AudioRenderer.Render` снимает фактический мастер-выход Unity DSP (`48000 Hz`, `stereo`, DSP buffer `1024 × 4`) синхронно с `CaptureCommands.EncodeScreenToPng` при `Time.captureFramerate = 24`. Master WAV поверх видео не накладывался — слышен исключительно реальный runtime-выход Unity через `Veilward.mixer` и `Vorbis Streaming`. Это внутренний цифровой захват Unity до аудиоустройства macOS; разрешение видеотаймкодов ограничено одним кадром (`41.7 мс`), аудио имеет DSP-буфер `1024` сэмпла (`21.3 мс`). Длительность видео `37.375 с`, аудио `37.408 с` (`Δ = 33 мс` из-за гранулярности AAC-фреймов).

## Прослушивание (разделение технических проверок, прослушивания автором и прослушивания владельцем)

- **Прослушивание автором (через встроенный мультимодальный аудиовход):**
  1. Прослушаны полностью оба цикла (`MenuMusic` 77.84 с, `BattleMusic` 80.00 с), по **3 полных последовательных цикла** каждого трека (`Menu` 3м53с, `Combat` 4м00с), выделенные стыки, аудиодорожка реального Unity-видео `editor-music-flow.mp4` и реальные захваты `AudioRenderer` `UnityCapture_MenuSeam` / `UnityCapture_BattleSeam`.
  2. **Замечания по форме и стыкам:** в `MenuMusic` секции `A1 → A2 → B (соло эрху) → A3` развивают принятую тему без ощущения короткого повтора, открытый каданс такта 32 (`B6sus4`) переходит в такт 1 (`Emaj9`) без слышимого шва; в `BattleMusic` секции `Pulse → A1 → B1 (синобуэ) → Bridge C (разрежение и перекличка под SFX) → A2 → Climax/A7 turnaround` поддерживают собранный тактический пульс и возвращаются в такт 1 (`Dm`) без щелчка и провала. В реальном видео Unity отчётливо слышны снижение громкости, тишина на `Mute`/`Pause`, плавные crossfade между `MainMenu` и `Battle` и чистое возобновление на `Resume`.
- **Прослушивание владельцем и независимое review:** ожидаются в рамках PR review (этот отчёт не подменяет слуховую приёмку владельца).

## VERIFIED

| Проверка | Команда | Результат |
| --- | --- | --- |
| Static checks (`.meta`, GUID, Unity version, packages, asmdef) | `./Scripts/run-static-checks.sh` | **38/38 OK**, Static Unity checks **PASS** |
| EditMode suite (полный прогон без фильтра, включая `AR1B-01`, `AR1B-05` на 4 профилях safe area, roundtrip `BattleSceneBuilder`) | `./Scripts/run-edit-mode-tests.sh` | **1349/1349 PASS** (0 failed, 0 skipped, 0 inconclusive) |
| PlayMode suite (полный прогон без фильтра, включая `AR1B-01` холодный старт `AudioMixer.GetFloat()`, `AR1B-02` реальный Vorbis loop/seam, `AR1B-03` маршрутизация + прерванный crossfade + Pause/Resume, `AR1B-04` Pause/2x/`Defeat` & `Victory` smooth duck exit, `AR1B-05` Music-only Mute & UI, `AR1B-06` deterministic FLAME replay) | `./Scripts/run-play-mode-tests.sh` | **130/130 PASS** (0 failed, 0 skipped, 0 inconclusive) |
| Read-only verifier полных циклов + воспроизводимость в temp | `python3 ArtSource/Audio/InkAndLanterns/verify_loops.py --check-repro --write-reports` | **PASS** (full decode WAV/M4A, LUFS/true-peak, seams, `wav_exact_matches: true`, `midi_exact_matches: true`, `read_only_temp_repro: true`) |
| Unit-тесты verifier (сохранность изменённого MIDI, read-only checkout, отсутствие `clang++`/`sw_vers`) | `python3 ArtSource/Audio/InkAndLanterns/test_verify_loops.py -v` | **4/4 OK** |
| Сохранность референсных демо `#119` | `python3 ArtSource/Audio/InkAndLanterns/verify_demos.py` | **PASS** (файлы `#119` не изменены) |
| Непрерывное Editor-видео с реальным аудиовыходом Unity и естественные 2-seam Vorbis захваты | `python3 ArtSource/Audio/InkAndLanterns/record_music_evidence.py` | **PASS**, `0 console errors`, Quality `Mobile` / `Mobile_RPAsset`, `max_owners = 1`, `max_sources = 2`, `seam1 = true`, `seam2 = true` для обоих треков |
| Чистота диффа | `git diff --check` | **PASS** |

## NOT VERIFIED / BLOCKED / DEFERRED

- **Общий game mix (музыка + SFX):** в актуальном `main` библиотека SFX и боевые звуковые события ещё не интегрированы (следующий отдельный остаток `#49`), поэтому проверка совместного звучания музыки с SFX и полный voice-priority audit **не выполнялись**; данный PR закрывает только музыкальный пакет `#121`, а не весь `#49` / `AUDIO.1`.
- **Физический iPhone / iPad:** нативные iOS audio sessions (прерывания звонками/уведомлениями, hardware mute switch, переключение наушников), реальная память/thermal/батарея и физический touch — **Deferred to prerelease QA `#53/#54/#55`**.
- **Кросс-компиляторная байтовая идентичность WAV:** воспроизводимость байтов WAV подтверждена на зафиксированном macOS toolchain (`Apple clang 21.0.0`, `ffmpeg 9.0.2`, `Python 3.12.13`, `macOS 27.0.1 arm64`); на сторонних компиляторах/ОС байтовая идентичность не заявляется.
- **Прослушивание владельцем и независимое review PR:** ожидаются; self-merge, release и автоматическое закрытие `#49`/`#100` не выполняются.
- **Четыре локальных carry-in файла** (`Assets/Settings/Mobile_RPAsset.asset`, `GrayboxSelection.mat`, `GrayboxTower.mat`, `GrayboxTowerPreview.mat`) сохранены нетронутыми и не включены в коммит PR.
