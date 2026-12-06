# Исходники игровых эффектов

Оригинальный синтез для VEILWARD из PR #99 (Codex, 25.11.2026, seed 490607). Для #49 выбраны 27 PCM16 WAV, включая по две вариации атаки для каждого из шести семейств. Редактируемые огибающие и тембры сохранены в `render_sfx.py`. После проверки на устройстве тембр каста и акцент попадания Rift Seal пересинтезированы и добавлен `HeartDamage` (Codex, 06.12.2026, тот же движок и seed). Внешних записей, сэмплов и мелодических цитат нет. Эффекты предназначены для поставки на условиях проекта VEILWARD. [Исходная ревизия #99](https://github.com/AlexeyKravtsov95/Veilward/tree/05496639c283167b2b621bdf6c1b7bab2ad608d9/ArtSource/Audio)

`python3 ArtSource/Audio/Gameplay/render_sfx.py --out TestResults/audio49/repro` рендерит источник в отдельный каталог. WAV импортируются в Unity как mono ADPCM 32 кГц, Decompress On Load, preloaded, с отключённой нормализацией. `BattleSceneBuilder.ReimportMusicCatalog()` связывает клипы и существующую группу `Master/SFX`. Музыкальные мастера, импорт и партитуры описаны отдельно. [Музыка #121](../InkAndLanterns/README.md)

`RecordGameplayAudio.cs` снимает Game View и мастер-шину Unity через `AudioRenderer`. `prepare_review.py` кодирует результат и анализирует уровни, включая полное декодирование AAC для измерения true peak. Сценарий и команды описаны в [материале для ревью](../../../Docs/review/AUDIO.49/README.md).
