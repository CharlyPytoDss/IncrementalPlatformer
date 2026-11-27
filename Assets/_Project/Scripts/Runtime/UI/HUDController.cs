using Game.Core;
using Game.Loop;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Affichage du score, du chrono, du record et des clones + messages de fin de tour.</summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text perLapText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] TMP_Text clonesText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] float messageDuration = 2.5f;

        float _messageTimer;
        GameManager _gm;

        void Start()
        {
            _gm = GameManager.Instance;
            if (_gm != null) _gm.LapCompleted += OnLapCompleted;
            if (messageText != null) messageText.text = "";
        }

        void OnDestroy()
        {
            if (_gm != null) _gm.LapCompleted -= OnLapCompleted;
        }

        void OnLapCompleted(LapResult r)
        {
            string msg = $"Tour terminé : {NumberFormat.FormatTime(r.Time)}   +{NumberFormat.Format(r.ScoreGained)}";
            if (r.NewRecord) msg = $"<color=#FFD54A>NOUVEAU RECORD !</color>\n{msg}";
            else if (!r.Clean) msg += "\n<size=70%>(mort pendant le tour : pas de record)</size>";
            ShowMessage(msg);
        }

        public void ShowMessage(string text)
        {
            if (messageText == null) return;
            messageText.text = text;
            _messageTimer = messageDuration;
        }

        void Update()
        {
            if (_gm == null) return;
            var p = _gm.Progression;
            var lap = LapManager.Instance;

            if (scoreText != null) scoreText.text = NumberFormat.Format(p.Score);
            if (perLapText != null) perLapText.text = $"+{NumberFormat.Format(p.ScorePerLap)} / tour";

            if (timerText != null)
            {
                bool running = lap != null && lap.IsRunning;
                string t = running ? NumberFormat.FormatTime(lap.CurrentTime) : NumberFormat.FormatTime(-1f);
                timerText.text = running && !lap.IsClean ? $"<color=#FF8080>{t}</color>" : t;
            }

            if (bestText != null) bestText.text = $"Record : {NumberFormat.FormatTime(p.BestLapTime)}";

            if (clonesText != null)
            {
                if (p.CloneCount == 0)
                    clonesText.text = "";
                else if (p.ActiveCloneCount == 0)
                    clonesText.text = $"Clones : {p.CloneCount}  <size=75%>(fais un tour sans mourir pour les activer)</size>";
                else
                    clonesText.text =
                        $"Clones : {p.CloneCount}  ×{p.CloneMultiplier:0.##}   +{NumberFormat.Format(p.CloneScorePerSecond)}/s";
            }

            if (_messageTimer > 0f)
            {
                _messageTimer -= Time.deltaTime;
                if (_messageTimer <= 0f && messageText != null) messageText.text = "";
            }
        }
    }
}
