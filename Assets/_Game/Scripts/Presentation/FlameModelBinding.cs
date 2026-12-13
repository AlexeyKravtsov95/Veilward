using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Только модель. Tower root, collider и gameplay position остаются прежними.
    public sealed class FlameModelBinding : MonoBehaviour
    {
        [SerializeField] private Transform[] levels;
        [SerializeField] private Renderer[] fallbackRenderers;
        [SerializeField] private Transform[] tideLevels;
        [SerializeField] private Transform[] galeLevels;
        [SerializeField] private Transform[] stoneLevels;
        [SerializeField] private Transform[] steamLevels;
        [SerializeField] private Transform[] stormLevels;
        private Transform _model;
        private int _level;
        private TowerDefinitionId _definitionId;
        private InkFlameView[] _inkLevels;
        private InkTideView[] _inkTideLevels;
        private InkGaleView[] _inkGaleLevels;
        private InkStoneView[] _inkStoneLevels;
        private InkSteamView[] _inkSteamLevels;
        private InkStormView[] _inkStormLevels;
        private Camera _inkCamera;
        private InkFlameView _ink;
        private InkTideView _inkTide;
        private InkGaleView _inkGale;
        private InkStoneView _inkStone;
        private InkSteamView _inkSteam;
        private InkStormView _inkStorm;
        private InkHybridView[] _wildfire, _magma;
        private InkHybridView _hybrid;
        private float? _groundY;

        public Transform Model => _model;
        public int Level => _level;
        public Transform ShotSource => _hybrid != null ? _hybrid.Muzzle : _ink != null ? _ink.Muzzle : _inkTide != null ? _inkTide.Muzzle : _inkGale != null ? _inkGale.Muzzle : _inkStone != null ? _inkStone.Muzzle : _inkSteam != null ? _inkSteam.Muzzle : _inkStorm != null ? _inkStorm.Muzzle : _model != null ? _model.Find("ShotSource") : null;

        internal void ConfigureInk(InkFlameView[] inkLevels, Camera camera) => ConfigureInk(inkLevels, null, null, null, null, null, camera);

        internal void ConfigureInk(InkFlameView[] inkLevels, InkTideView[] inkTideLevels, Camera camera) =>
            ConfigureInk(inkLevels, inkTideLevels, null, null, null, null, camera);

        internal void ConfigureInk(InkFlameView[] inkLevels, InkTideView[] inkTideLevels, InkGaleView[] inkGaleLevels, Camera camera) =>
            ConfigureInk(inkLevels, inkTideLevels, inkGaleLevels, null, null, null, camera);

        internal void ConfigureInk(InkFlameView[] inkLevels, InkTideView[] inkTideLevels, InkGaleView[] inkGaleLevels, InkStoneView[] inkStoneLevels, Camera camera) =>
            ConfigureInk(inkLevels, inkTideLevels, inkGaleLevels, inkStoneLevels, null, null, camera);

        internal void ConfigureInk(InkFlameView[] inkLevels, InkTideView[] inkTideLevels, InkGaleView[] inkGaleLevels, InkStoneView[] inkStoneLevels, InkSteamView[] inkSteamLevels, Camera camera) =>
            ConfigureInk(inkLevels, inkTideLevels, inkGaleLevels, inkStoneLevels, inkSteamLevels, null, camera);

        internal void ConfigureInk(InkFlameView[] inkLevels, InkTideView[] inkTideLevels, InkGaleView[] inkGaleLevels, InkStoneView[] inkStoneLevels, InkSteamView[] inkSteamLevels, InkStormView[] inkStormLevels, Camera camera,
            InkHybridView[] wildfire = null, InkHybridView[] magma = null)
        {
            _inkLevels = inkLevels;
            _inkTideLevels = inkTideLevels;
            _inkGaleLevels = inkGaleLevels;
            _inkStoneLevels = inkStoneLevels;
            _inkSteamLevels = inkSteamLevels;
            _inkStormLevels = inkStormLevels;
            _inkCamera = camera;
            _wildfire = wildfire;
            _magma = magma;
        }

        internal void GroundArtworkAt(float worldY) => _groundY = worldY;

        internal void AdvanceInk(float activeDelta)
        {
            if (_ink != null) _ink.Advance(activeDelta);
            if (_inkTide != null) _inkTide.Advance(activeDelta);
            if (_inkGale != null) _inkGale.Advance(activeDelta);
            if (_inkStone != null) _inkStone.Advance(activeDelta);
            if (_inkSteam != null) _inkSteam.Advance(activeDelta);
            if (_inkStorm != null) _inkStorm.Advance(activeDelta);
            if (_hybrid != null) _hybrid.Advance(activeDelta);
        }

        internal void ReactToShot(Vector3 target)
        {
            if (_ink != null)
            {
                _ink.Aim(target);
                _ink.Recoil();
            }
            if (_inkTide != null)
            {
                _inkTide.Aim(target);
                _inkTide.Recoil();
            }
            if (_inkGale != null)
            {
                _inkGale.Aim(target);
                _inkGale.Recoil();
            }
            if (_inkStone != null)
            {
                _inkStone.Aim(target);
                _inkStone.Recoil();
            }
            if (_inkSteam != null)
            {
                _inkSteam.Aim(target);
                _inkSteam.Recoil();
            }
            if (_inkStorm != null)
            {
                _inkStorm.Aim(target);
                _inkStorm.Recoil();
            }
            if (_hybrid != null) _hybrid.Shoot(target);
        }

        public bool Apply(TowerDefinitionId definitionId, int level)
        {
            var family = definitionId.Value == "flame" ? levels : definitionId.Value == "tide" ? tideLevels : definitionId.Value == "gale" ? galeLevels : definitionId.Value == "stone" ? stoneLevels : definitionId.Value == "steam" ? steamLevels : definitionId.Value == "storm" ? stormLevels : null;
            var inkLevel = definitionId.Value == "flame" && _inkCamera != null &&
                _inkLevels != null && level >= 1 && level <= _inkLevels.Length ? _inkLevels[level - 1] : null;
            var inkTideLevel = definitionId.Value == "tide" && _inkCamera != null &&
                _inkTideLevels != null && level >= 1 && level <= _inkTideLevels.Length ? _inkTideLevels[level - 1] : null;
            var inkGaleLevel = definitionId.Value == "gale" && _inkCamera != null &&
                _inkGaleLevels != null && level >= 1 && level <= _inkGaleLevels.Length ? _inkGaleLevels[level - 1] : null;
            var inkStoneLevel = definitionId.Value == "stone" && _inkCamera != null &&
                _inkStoneLevels != null && level >= 1 && level <= _inkStoneLevels.Length ? _inkStoneLevels[level - 1] : null;
            var inkSteamLevel = definitionId.Value == "steam" && _inkCamera != null &&
                _inkSteamLevels != null && level >= 1 && level <= _inkSteamLevels.Length ? _inkSteamLevels[level - 1] : null;
            var inkStormLevel = definitionId.Value == "storm" && _inkCamera != null &&
                _inkStormLevels != null && level >= 1 && level <= _inkStormLevels.Length ? _inkStormLevels[level - 1] : null;
            var stages = definitionId.Value == "wildfire" ? _wildfire : definitionId.Value == "magma" ? _magma : null;
            var hybrid = stages != null && _inkCamera != null && level > 0 && level <= stages.Length ? stages[level - 1] : null;
            var supported = hybrid != null || inkLevel != null || inkTideLevel != null || inkGaleLevel != null || inkStoneLevel != null || inkSteamLevel != null || inkStormLevel != null || (family != null && level >= 1 && level <= family.Length && family[level - 1] != null);
            if (!supported)
            {
                ClearModel();
                SetFallback(true);
                return false;
            }
            if (_model != null && _definitionId == definitionId && _level == level) return true;
            ClearModel();
            if (inkLevel != null)
            {
                _ink = Instantiate(inkLevel, transform, false);
                _ink.Face(_inkCamera);
                _model = _ink.transform;
            }
            else if (inkTideLevel != null)
            {
                _inkTide = Instantiate(inkTideLevel, transform, false);
                _inkTide.Face(_inkCamera);
                _model = _inkTide.transform;
            }
            else if (inkGaleLevel != null)
            {
                _inkGale = Instantiate(inkGaleLevel, transform, false);
                _inkGale.Face(_inkCamera);
                _model = _inkGale.transform;
            }
            else if (inkStoneLevel != null)
            {
                _inkStone = Instantiate(inkStoneLevel, transform, false);
                _inkStone.Face(_inkCamera);
                _model = _inkStone.transform;
            }
            else if (inkSteamLevel != null)
            {
                _inkSteam = Instantiate(inkSteamLevel, transform, false);
                _inkSteam.Face(_inkCamera);
                _model = _inkSteam.transform;
            }
            else if (inkStormLevel != null)
            {
                _inkStorm = Instantiate(inkStormLevel, transform, false);
                _inkStorm.Face(_inkCamera);
                _model = _inkStorm.transform;
            }
            else if (hybrid != null)
            {
                _hybrid = Instantiate(hybrid, transform, false);
                _hybrid.Face(_inkCamera);
                _model = _hybrid.transform;
            }
            else _model = Instantiate(family[level - 1], transform, false);
            if (_groundY.HasValue)
            {
                var position = _model.position;
                position.y = _groundY.Value;
                _model.position = position;
            }
            _model.name = definitionId.Value.ToUpperInvariant() + " L" + level;
            _definitionId = definitionId;
            _level = level;
            SetFallback(false);
            return true;
        }

        private void SetFallback(bool visible)
        {
            if (fallbackRenderers == null) return;
            foreach (var renderer in fallbackRenderers)
                if (renderer != null) renderer.enabled = visible;
        }

        private void ClearModel()
        {
            if (_model != null)
            {
                // Destroy отложен до конца кадра; старый уровень уже не рисуется.
                _model.gameObject.SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(_model.gameObject);
                else DestroyImmediate(_model.gameObject);
            }
            _model = null;
            _ink = null;
            _inkTide = null;
            _inkGale = null;
            _inkStone = null;
            _inkSteam = null;
            _inkStorm = null;
            _hybrid = null;
            _level = 0;
            _definitionId = default;
        }
    }
}
