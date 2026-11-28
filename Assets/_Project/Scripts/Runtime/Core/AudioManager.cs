using Game.Incremental;
using Game.Loop;
using Game.Player;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Joue les sons et la musique définis dans <see cref="GameAudioConfig"/>, en écoutant les événements du jeu.
    /// Créé automatiquement par le GameManager si le GameConfig a des sons : rien à placer dans la scène.
    ///
    /// Ajouter un son à un nouvel événement : ajouter un champ SoundEffect dans GameAudioConfig,
    /// puis appeler AudioManager.Play(...) au bon endroit (ou s'abonner à l'événement dans Start ci-dessous).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int Voices = 10;

        GameAudioConfig _config;
        AudioSource[] _sources;
        AudioSource _music;
        int _next;
        float _lastCloneLapTime = -10f;

        PlayerController _player;
        PlayerRespawn _respawn;
        LapManager _lap;
        CoinManager _coins;
        GameManager _gm;

        public GameAudioConfig Config => _config;

        /// <summary>Crée le gestionnaire de sons (appelé par le GameManager).</summary>
        public static AudioManager Create(GameAudioConfig config, Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioManager");
            go.transform.SetParent(parent, false);
            var am = go.AddComponent<AudioManager>();
            am._config = config;
            return am;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _sources[i] = NewSource(false);
            _music = NewSource(true);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f; // son "2D" : même volume partout
            return s;
        }

        void Start()
        {
            if (_config == null) return;

            if (_config.music != null)
            {
                _music.clip = _config.music;
                ApplyMusicVolume();
                _music.Play();
            }
            GameSettings.Changed += ApplyMusicVolume;

            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null)
            {
                _player.Jumped += OnJumped;
                _player.AirJumped += OnAirJumped;
                _player.WallJumped += OnWallJumped;
                _player.Dashed += OnDashed;
                _player.Landed += OnLanded;
                _respawn = _player.GetComponent<PlayerRespawn>();
            }
            if (_respawn != null)
            {
                _respawn.Died += OnDied;
                _respawn.Respawned += OnRespawned;
                _respawn.ShieldUsed += OnShieldUsed;
            }

            _lap = LapManager.Instance;
            if (_lap != null)
            {
                _lap.LapStarted += OnLapStarted;
                _lap.LapCancelled += OnLapCancelled;
            }

            _coins = CoinManager.Instance;
            if (_coins != null) _coins.CoinCollected += OnCoin;

            _gm = GameManager.Instance;
            if (_gm != null)
            {
                _gm.LapCompleted += OnLapCompleted;
                _gm.UpgradeBought += OnUpgradeBought;
                _gm.UpgradeRefused += OnUpgradeRefused;
                _gm.CloneLapCompleted += OnCloneLap;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameSettings.Changed -= ApplyMusicVolume;
            if (_player != null)
            {
                _player.Jumped -= OnJumped;
                _player.AirJumped -= OnAirJumped;
                _player.WallJumped -= OnWallJumped;
                _player.Dashed -= OnDashed;
                _player.Landed -= OnLanded;
            }
            if (_respawn != null)
            {
                _respawn.Died -= OnDied;
                _respawn.Respawned -= OnRespawned;
                _respawn.ShieldUsed -= OnShieldUsed;
            }
            if (_lap != null)
            {
                _lap.LapStarted -= OnLapStarted;
                _lap.LapCancelled -= OnLapCancelled;
            }
            if (_coins != null) _coins.CoinCollected -= OnCoin;
            if (_gm != null)
            {
                _gm.LapCompleted -= OnLapCompleted;
                _gm.UpgradeBought -= OnUpgradeBought;
                _gm.UpgradeRefused -= OnUpgradeRefused;
                _gm.CloneLapCompleted -= OnCloneLap;
            }
        }

        // ------------------------------------------------------------ Événements

        void OnJumped() => Play(_config.jump);
        void OnAirJumped() => Play(_config.airJump.IsEmpty ? _config.jump : _config.airJump);
        void OnWallJumped() => Play(_config.wallJump.IsEmpty ? _config.jump : _config.wallJump);
        void OnDashed() => Play(_config.dash);
        void OnLanded() => Play(_config.land);
        void OnDied() => Play(_config.death);
        void OnRespawned() => Play(_config.respawn);
        void OnShieldUsed() => Play(_config.shieldUsed);
        void OnLapStarted() => Play(_config.lapStart);
        void OnLapCancelled() => Play(_config.lapCancelled);
        void OnCoin(Coin _) => Play(_config.coin);
        void OnUpgradeBought(UpgradeDefinition _) => Play(_config.upgradeBought);
        void OnUpgradeRefused(UpgradeDefinition _) => Play(_config.upgradeRefused);

        void OnLapCompleted(LapResult r) =>
            Play(r.NewRecord && !_config.newRecord.IsEmpty ? _config.newRecord : _config.lapFinished);

        void OnCloneLap(double _)
        {
            if (Time.time - _lastCloneLapTime < _config.cloneLapMinInterval) return;
            _lastCloneLapTime = Time.time;
            Play(_config.cloneLap);
        }

        // ------------------------------------------------------------ Lecture

        /// <summary>Volume de la musique = réglage de l'asset × volume général × option du joueur.</summary>
        void ApplyMusicVolume()
        {
            if (_music != null && _config != null)
                _music.volume = _config.musicVolume * _config.masterVolume * GameSettings.MusicVolume;
        }

        /// <summary>Joue un son (rien s'il est vide). Utilisable depuis n'importe quel script.</summary>
        public static void Play(SoundEffect sound)
        {
            if (Instance == null || sound == null) return;
            Instance.PlayInternal(sound);
        }

        void PlayInternal(SoundEffect sound)
        {
            var clip = sound.PickClip();
            if (clip == null || _config == null) return;

            var source = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            source.clip = clip;
            source.volume = sound.volume * _config.masterVolume * GameSettings.SfxVolume;
            source.pitch = 1f + Random.Range(-sound.pitchVariation, sound.pitchVariation);
            source.Play();
        }
    }
}
