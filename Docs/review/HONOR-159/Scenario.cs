        private const string Package = "com.veilward.spiritdefense.honor159";
        private const int Sanctuary = 8, Observatory = 6;
        private BattleSceneController _battle;
        private readonly Sample[] _rows = new Sample[2048];
        private ProfilerRecorder _gc;
        private int _count, _begin, _end;
        private long _origin;
        private bool _warmup, _measuring, _captureTiming, _automated;
        private int _castTick, _castHits, _reactions;
        private long _castLoss;
        private string _directory;
        private WaveCheckpointStore _store;
        private int _mission;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            if (UnityEngine.Application.identifier != Package) return;
            var root = new GameObject("Honor #159 capture");
            DontDestroyOnLoad(root);
            root.AddComponent<AndroidBattleProbe>();
        }

        private IEnumerator Start()
        {
            var mode = "";
            var seconds = 0;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
            {
                mode = intent.Call<string>("getStringExtra", "honor159");
                seconds = intent.Call<int>("getIntExtra", "honor159_seconds", 0);
            }
            if (string.IsNullOrEmpty(mode)) yield break;
            while (SceneManager.GetActiveScene().name != "MainMenu") yield return null;
            yield return null;
            var menu = FindFirstObjectByType<MainMenuController>();
            if (menu == null) throw new InvalidOperationException("MainMenu did not initialize.");
            var root = UnityEngine.Application.persistentDataPath;
            _store = new WaveCheckpointStore(root);
            var sanctuary = FindConfig(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId);
            var observatory = FindConfig(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId);
            if (mode == "sanctuary" || mode == "observatory")
            {
                var config = mode == "sanctuary" ? sanctuary : observatory;
                SaveFixture(_store, config, Fixture(config, mode == "sanctuary" ? Sanctuary : Observatory));
                menu.RefreshCheckpointStatus();
                if (!menu.ContinueButton.interactable) throw new InvalidOperationException("Continue rejected fixture.");
                Debug.Log("HONOR159_SEEDED " + mode);
                yield break;
            }
            if (mode != "capture" || (seconds != 0 && (seconds < 1200 || seconds > 1770)))
                throw new InvalidOperationException("Invalid Honor capture mode or duration.");

            // Замеры используют свой слот, чтобы ручной Continue пережил автоматический прогон.
            _store = new WaveCheckpointStore(Path.Combine(root, "honor159-auto-save"));
            _directory = Path.Combine(root, "honor159-data");
            Directory.CreateDirectory(_directory);
            File.Delete(Path.Combine(_directory, "and3.done"));
            var s = Fixture(sanctuary, Sanctuary);
            var o = Fixture(observatory, Observatory);
            _automated = _captureTiming = true;
            UnityEngine.Application.targetFrameRate = 60;
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Debug.Log(FormattableString.Invariant($"HONOR159_CONFIG {Screen.width}x{Screen.height} refresh={Screen.currentResolution.refreshRateRatio.value:F3} target={UnityEngine.Application.targetFrameRate} vsync={QualitySettings.vSyncCount} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} pipeline={pipeline.name} scale={pipeline.renderScale:F2} msaa={pipeline.msaaSampleCount} shadowDistance={pipeline.shadowDistance:F1} hdr={pipeline.supportsHDR} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceVersion} gc={_gc.Valid} timing={FrameTimingManager.IsFeatureEnabled()}"));
            Debug.Log("HONOR159_CONFIGS " + s.scenarioContentId + " " + o.scenarioContentId);

            yield return Series(s, "cold", false);
            yield return Series(o, "cold", false);
            if (seconds > 0)
            {
                Debug.Log("HONOR159_WARM_START");
                var started = Time.realtimeSinceStartupAsDouble;
                var repeats = 0;
                while (Time.realtimeSinceStartupAsDouble - started < seconds)
                    yield return Run(o, 2, null, ++repeats);
                Debug.Log(FormattableString.Invariant($"HONOR159_WARM_END runtime={Time.realtimeSinceStartupAsDouble - started:F2} repeats={repeats}"));
                yield return Series(o, "hot", true);
                yield return Series(s, "hot", true);
            }
            File.WriteAllText(Path.Combine(_directory, "and3.done"), "complete");
            Debug.Log("AND3_DONE");
        }

        private IEnumerator Series(WaveCheckpointEnvelope fixture, string label, bool reverse)
        {
            var first = reverse ? 2 : 1;
            yield return Run(fixture, first, label, 1);
            yield return Run(fixture, 3 - first, label, 1);
            yield return Run(fixture, 3 - first, label, 2);
            yield return Run(fixture, first, label, 2);
        }

        private IEnumerator Run(WaveCheckpointEnvelope fixture, int speed, string label, int repeat)
        {
            var wave = fixture.state.waveIndex + 1;
            if (_battle == null || _mission != wave)
            {
                BattleSessionContext.SetContinue(_store, fixture);
                yield return SceneManager.LoadSceneAsync("Battle");
                yield return null;
                _battle = FindFirstObjectByType<BattleSceneController>();
                if (_battle == null || _battle.Simulation == null)
                    throw new InvalidOperationException("Battle did not initialize.");
                _mission = wave;
            }
            else _battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(fixture);
            if (speed != _battle.BattleSpeed && !_battle.TryToggleBattleSpeed())
                throw new InvalidOperationException("Battle speed rejected.");

            _begin = wave == Sanctuary ? 330 : 150;
            _end = _begin + 180;
            _castTick = wave == Sanctuary ? 400 : 228;
            _origin = _battle.Simulation.State.Tick;
            _count = _maxEnemies = _ticks = _bossTicks = _attacks = _castHits = _reactions = 0;
            _castLoss = 0;
            _hash = 17;
            _warmup = label == null;
            var stem = $"{label ?? "warm"}-w{wave}-x{speed}-r{repeat}";
            Debug.Log("AND3_RUN " + stem);
            if (_battle.StartWave() != WaveTransitionResult.Started)
                throw new InvalidOperationException("Fixture did not enter combat.");
            _measuring = true;
            while (_battle.Simulation.State.Tick - _origin < _end)
            {
                if (_battle.IsPaused || _battle.Simulation.State.Phase != BattlePhase.Combat)
                    throw new InvalidOperationException("Battle interrupted.");
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            _measuring = false;
            if (_ticks != _end - _begin || _bossTicks != _ticks || _castHits < 1 || _castLoss < 1 || _maxEnemies < 5)
                throw new InvalidOperationException($"Unexpected combat load: ticks={_ticks} bossTicks={_bossTicks} peak={_maxEnemies} castHits={_castHits} loss={_castLoss}");
            var summary = $"ticks={_ticks} bossTicks={_bossTicks} peakEnemies={_maxEnemies} attacks={_attacks} hash={_hash:X16} frames={_count} castHits={_castHits} castLoss={_castLoss} reactions={_reactions}";
            if (!_warmup)
            {
                if (_count == 0) throw new InvalidOperationException("No valid frames.");
                WriteWindow(_directory, stem, summary, _rows, 0, _count);
            }
            Debug.Log("AND3_SAMPLE " + stem + " " + summary);
        }

        private static BattleScenarioConfig FindConfig(string id)
        {
            foreach (var config in Resources.FindObjectsOfTypeAll<BattleScenarioConfig>())
                if (config.NewGameContentId == id) return config;
            throw new InvalidOperationException("Scenario config missing: " + id);
        }

        private static WaveCheckpointEnvelope Fixture(BattleScenarioConfig config, int wave)
        {
            var content = config.NewGameContentId;
            var simulation = config.CreateSessionSimulation(content);
            var state = simulation.ExportCheckpoint();
            var sanctuary = wave == Sanctuary;
            state.waveIndex = wave - 1;
            state.tick = 3000;
            state.kills = sanctuary ? 56 : 48;
            state.nextEnemyId = state.kills + 1;
            state.gold = 185;
            state.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1", startResonanceId = "flame", pendingChoiceId = "none",
                choicesEarned = sanctuary ? 2 : 1, choicesSpent = sanctuary ? 2 : 1,
                unlockedElementIds = sanctuary ? new[] { "flame", "tide", "stone" } : new[] { "flame", "tide" },
                spentChoices = sanctuary
                    ? new[] { Choice("after-wave-3", "tide"), Choice("after-wave-6", "stone") }
                    : new[] { Choice("after-wave-3", "tide") }
            };
            state.towers = sanctuary
                ? new[] { Tower(simulation, 1, "flame", 3, 1), Tower(simulation, 2, "tide", 4, 1),
                    Tower(simulation, 3, "steam", 4, 3), Tower(simulation, 4, "stone", 5, 1) }
                : new[] { Tower(simulation, 1, "flame", -5, -1), Tower(simulation, 2, "tide", -4, -3),
                    Tower(simulation, 3, "steam", -1, 0), Tower(simulation, 4, "flame", 1, 0) };
            state.nextTowerId = 5;
            if (!simulation.TryValidateCheckpoint(state, out var error))
                throw new InvalidOperationException($"{content} fixture rejected: {error}");
            return new WaveCheckpointEnvelope { schemaVersion = WaveCheckpointStore.CurrentSchemaVersion, scenarioContentId = content, state = state };
        }

        private static SpentElementChoiceCheckpoint Choice(string id, string element) =>
            new SpentElementChoiceCheckpoint { choiceId = id, elementId = element };

        private static void SaveFixture(WaveCheckpointStore store, BattleScenarioConfig config, WaveCheckpointEnvelope envelope)
        {
            var simulation = config.CreateSimulationForCheckpoint(envelope);
            // Слот ручного QA может уже принадлежать другой миссии. Новый primary заменяет только этот слот.
            if (!store.TrySave(envelope, simulation.TryValidateCheckpoint, out var error))
                throw new IOException(error);
        }

        internal static void CastOnTick(BattleSimulation simulation)
        {
            var probe = _instance;
            if (probe == null || !probe._measuring || simulation.State.Tick - probe._origin != probe._castTick) return;
            var state = simulation.State;
            if (state.Enemies.Count == 0) throw new InvalidOperationException("Rift Seal has no target.");
            var position = simulation.Path.GetPosition(state.Enemies[0].DistanceAlongPath);
            var result = simulation.CastAbility(new CastAbilityCommand(new AbilityDefinitionId("rift-seal"),
                position, state.WaveIndex, state.Tick, simulation.AbilityState.NextCastSequence));
            if (!result.Succeeded) throw new InvalidOperationException($"Rift Seal rejected: {result.FailureReason}");
            probe._castHits = result.HitCount;
            probe._castLoss = result.TotalAppliedHpLoss;
        }
