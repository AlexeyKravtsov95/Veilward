# VEILWARD — Ink & Lanterns Music Demo Sources (`AUDIO.REWORK.1a`)

Refs #119 · Refs #49 · Refs #100 · [Спецификация](../../../Docs/AUDIO_REWORK_1A_MUSIC_DEMOS.md) · [Материалы для прослушивания](../../../Docs/review/AUDIO.REWORK.1a/README.md)

## Происхождение и лицензия (Provenance)

- **Автор и владелец:** проект VEILWARD (`AlexeyKravtsov95/Veilward`), создано 01.12.2026 в рамках задачи `#119` (`AUDIO.REWORK.1a`).
- **Способ производства:** 100% оригинальные композиции и детерминированный синтез физического моделирования акустических инструментов на чистом C++17 (`synth_engine.cpp`, только стандартная библиотека C++).
- **Сторонние материалы:** **отсутствуют**. Не используются сторонние сэмплы, SoundFont, проприетарный macOS `gs_instruments.dls`, чужие MIDI/записи или AI-генераторы музыки. Нет ограничений на коммерческое использование и дальнейшее распространение в составе VEILWARD.
- **Отличие от PR #99:** полностью новая партитура, две независимые композиции (разные тональности, размеры, темпы, мелодии и аранжировки) и новый движок физического моделирования; код и партитуры PR #99 (`ArtSource/Audio/render_audio1.py`) не переносились и не переиспользовались.

## Состав редактируемых исходников

| Файл | Назначение |
| --- | --- |
| `synth_engine.cpp` | Детерминированный C++17 рендерер (48 kHz, 64-bit internal DSP, TPDF dither): волноводные `koto` / `shamisen`, дыхательная бамбуковая флейта `flute`, смычковый `erhu`, камерный ансамбль `strings`, `cello_bass`, воздушный `sho_pad`, мягкий `bell`, модальная ритуальная перкуссия `taiko` / `shime` / `wood`, ранние отражения + 8-канальная FDN-реверберация зала, мастер-шина с SFX-headroom EQ |
| `scores/menu_demo.json` | Редактируемая партитура и настройки микса «Святилище под луной» (E major / C#m9, 3/4, 74 BPM, 10 тактов + 2.2 с хвост, 104 ноты) |
| `scores/combat_demo.json` | Редактируемая партитура и настройки микса «Стражи четырёх печатей» (D minor, 4/4, 132 BPM, 14 тактов + 1.65 с хвост, 298 нот) |
| `midi/MenuDemo.mid` | Стандартный Type-1 MIDI (8 дорожек, 480 TPQ), экспортируется из `scores/menu_demo.json` для открытия/правки в любой DAW |
| `midi/CombatDemo.mid` | Стандартный Type-1 MIDI (9 дорожек, 480 TPQ), экспортируется из `scores/combat_demo.json` для открытия/правки в любой DAW |
| `build_demos.py` | Воспроизводимая сборка MIDI, lossless WAV (48 kHz / 16-bit stereo), компактных AAC M4A (256 kbps) и последовательного preview (`MenuDemo → 2.0 с пауза → CombatDemo`); поддерживает `--out-dir`, `--midi-dir` и `--stems-dir` |
| `verify_demos.py` | Независимая read-only проверка полного декодирования FFmpeg, форматов, клиппинга, тишины, DC offset, краёв, EBU R128 loudness/true-peak, MIDI-заголовков, SHA-256 и побайтовой воспроизводимости WAV/MIDI (с `--check-repro` все временные WAV/M4A/preview/MIDI собираются строго в temp, исходные MIDI только сравниваются; отсутствие `clang++`/`sw_vers` обрабатывается без необработанного падения) |
| `test_verify_demos.py` | Регрессионные unit-тесты (Python stdlib `unittest`): сохранность bytes/mtime изменённого MIDI и явный FAIL при mismatch, read-only сохранность checkout на чистом `--check-repro`, корректная работа без `clang++` и `sw_vers` |

## Инструменты и версии (зафиксированное окружение)

- macOS: `27.0.1` (arm64)
- `clang++`: `Apple clang version 21.0.0 (clang-2100.3.34.2)`
- `python3`: `Python 3.12.13` (только stdlib)
- `ffmpeg` / `ffprobe`: `9.0.2`

## Команды воспроизведения и проверки

```bash
# Собрать оба демо (MIDI + lossless WAV + компактные M4A + последовательный preview)
python3 ArtSource/Audio/InkAndLanterns/build_demos.py

# Дополнительно выгрузить поинструментальные стемы во временную папку (не коммитить в git)
python3 ArtSource/Audio/InkAndLanterns/build_demos.py --stems-dir /tmp/veilward_stems

# Проверить целостность, декодирование, loudness и точную read-only воспроизводимость WAV/MIDI (все артефакты рендера идут строго в temp)
python3 ArtSource/Audio/InkAndLanterns/verify_demos.py --check-repro

# Запустить регрессионные тесты read-only проверки, сохранности изменённого MIDI и переносимости без clang++/sw_vers
python3 ArtSource/Audio/InkAndLanterns/test_verify_demos.py
```

---

## Полные бесшовные циклы (`AUDIO.REWORK.1b` / `#121`)

Refs #121 · Refs #49 · Refs #100 · [Спецификация](../../../Docs/AUDIO_REWORK_1B_MUSIC_LOOPS.md) · [Evidence и видео Unity](../../../Docs/review/AUDIO.REWORK.1b/README.md)

Принятые демо `#119` (`synth_engine.cpp`, `scores/*_demo.json`, `midi/*Demo.mid`, `build_demos.py`, `verify_demos.py`, `test_verify_demos.py`) сохранены без изменений как референс. Полные бесшовные циклы добавлены отдельными файлами на базе того же 100% оригинального C++17 движка физического моделирования с добавлением кругового режима `LOOP_MODE 1` (обёртка хвостов нот, предварительный прогрев 8-канальной FDN-реверберации и мастер-шины без edge fade-in/fade-out):

| Файл | Назначение |
| --- | --- |
| `synth_engine_loop.cpp` | Расширение оригинального C++17 движка с `LOOP_MODE 1` (круговой бесшовный рендер без сторонних сэмплов/библиотек/AI) |
| `scores/menu_loop.json` | Полная партитура «Святилище под луной» (`E major / C#m9`, `3/4`, `74 BPM`, 32 такта = `77.837833 с`, 362 ноты) |
| `scores/combat_loop.json` | Полная партитура «Стражи четырёх печатей» (`D minor`, `4/4`, `132 BPM`, 44 такта = `80.000000 с`, 984 ноты) |
| `midi/MenuLoop.mid` / `midi/CombatLoop.mid` | Редактируемые Type-1 MIDI (480 TPQ) для обоих полных циклов |
| `build_loops.py` | Воспроизводимая сборка WAV masters (`Assets/_Game/Audio/Music/{MenuMusic,BattleMusic}.wav`), MIDI и two-cycle M4A previews |
| `verify_loops.py` | Read-only проверка полного декодирования, форматов, клиппинга, тишины, DC, EBU R128 LUFS, стыков WAV, MIDI, SHA-256 и воспроизводимости строго в temp (`--check-repro`) |
| `test_verify_loops.py` | Регрессионные unit-тесты read-only verifier (4/4 OK) |
| `RecordMusicEvidence.cs` / `record_music_evidence.py` | Автоматизированная запись непрерывного Editor-видео с реальным аудиовыходом Unity (`AudioRenderer`) и естественных 2-seam проверок импортированного `Vorbis Streaming` |

```bash
# Собрать полные циклы (WAV masters + MIDI + two-cycle previews)
python3 ArtSource/Audio/InkAndLanterns/build_loops.py

# Проверить полные циклы и read-only воспроизводимость строго в temp
python3 ArtSource/Audio/InkAndLanterns/verify_loops.py --check-repro

# Запустить регрессионные тесты verifier полных циклов
python3 ArtSource/Audio/InkAndLanterns/test_verify_loops.py -v
```
