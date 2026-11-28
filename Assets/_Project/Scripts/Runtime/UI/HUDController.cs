using System.Text;
using Game.Core;
using Game.Incremental;
using Game.Loop;
using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Affichage du score, du chrono, du record, des clones et de l'état (série, boucliers, pièces),
    /// plus les messages de fin de tour et de revenu hors ligne.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text perLapText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] TMP_Text clonesText;
        [Tooltip("Série, boucliers, pièces. S'il est vide, il est créé automatiquement sous le record.")]
        [SerializeField] TMP_Text statusText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] float messageDuration = 2.5f;

        float _messageTimer;
        GameManager _gm;
        LapManager _lap;
        PlayerRespawn _respawn;
        readonly StringBuilder _sb = new();

        void Start()
        {
            _gm = GameManager.Instance;
            _respawn = FindAnyObjectByType<PlayerRespawn>();
            if (_gm != null) _gm.LapCompleted += OnLapCompleted;
            _lap = LapManager.Instance;
            if (_lap != null) _lap.LapCancelled += OnLapCancelled;
            if (messageText != null) messageText.text = "";
            EnsureStatusText();

            if (_gm != null && _gm.OfflineIncomeOnStart > 0)
                ShowMessage($"Pendant ton absence, tes clones ont gagné\n<color=#FFD54A>+{NumberFormat.Format(_gm.OfflineIncomeOnStart)}</color>", 4f);
        }

        void OnDestroy()
        {
            if (_gm != null) _gm.LapCompleted -= OnLapCompleted;
            if (_lap != null) _lap.LapCancelled -= OnLapCancelled;
        }

        void OnLapCancelled() =>
            ShowMessage("<color=#FF8080>Tour annulé</color>\n<size=65%>retour sur la ligne de départ sans passer par l'arrivée</size>");

        void EnsureStatusText()
        {
            if (statusText != null || bestText == null) return;
            statusText = Instantiate(bestText, bestText.transform.parent);
            statusText.name = "Status";
            var rt = statusText.rectTransform;
            rt.anchoredPosition = bestText.rectTransform.anchoredPosition + new Vector2(0f, -50f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, 140f);
            statusText.fontSize = bestText.fontSize * 0.85f;
        }

        void OnLapCompleted(LapResult r)
        {
            _sb.Clear();
            if (r.NewRecord) _sb.Append("<color=#FFD54A>NOUVEAU RECORD !</color>\n");
            _sb.Append($"Tour terminé : {NumberFormat.FormatTime(r.Time)}   +{NumberFormat.Format(r.ScoreGained)}");

            _sb.Append("\n<size=65%>");
            if (r.PerfectBonus > 0) _sb.Append($"Parfait +{r.PerfectBonus:P0}   ");
            if (r.StreakBonus > 0) _sb.Append($"Série ×{r.Streak} +{r.StreakBonus:P0}   ");
            if (r.CoinBonus > 0) _sb.Append($"Pièces ×{r.CoinsCollected} +{r.CoinBonus:P0}   ");
            if (r.RecordBonusScore > 0) _sb.Append($"Prime de record +{NumberFormat.Format(r.RecordBonusScore)}");
            if (!r.Clean) _sb.Append("(mort pendant le tour : pas de record)");
            _sb.Append("</size>");

            ShowMessage(_sb.ToString());
        }

        public void ShowMessage(string text, float duration = -1f)
        {
            if (messageText == null) return;
            messageText.text = text;
            _messageTimer = duration > 0f ? duration : messageDuration;
        }

        void Update()
        {
            if (_gm == null) return;
            var p = _gm.Progression;
            var lap = LapManager.Instance;

            if (scoreText != null) scoreText.text = NumberFormat.Format(p.Score);
            if (perLapText != null)
            {
                string mult = p.ScoreMultiplier > 1.0001 ? $"  <size=75%>(×{p.ScoreMultiplier:0.##})</size>" : "";
                perLapText.text = $"+{NumberFormat.Format(p.ScorePerLap)} / tour{mult}";
            }

            if (timerText != null)
            {
                bool running = lap != null && lap.IsRunning;
                string t = running ? NumberFormat.FormatTime(lap.CurrentTime) : NumberFormat.FormatTime(-1f);
                timerText.text = running && !lap.IsClean ? $"<color=#FF8080>{t}</color>" : t;
            }

            if (bestText != null) bestText.text = $"Record : {NumberFormat.FormatTime(p.BestLapTime)}";

            if (clonesText != null) clonesText.text = ClonesLine(p);
            if (statusText != null) statusText.text = StatusLines(p);

            if (_messageTimer > 0f)
            {
                _messageTimer -= Time.deltaTime;
                if (_messageTimer <= 0f && messageText != null) messageText.text = "";
            }
        }

        static string ClonesLine(Progression p)
        {
            int total = p.CloneCount + (p.HasChampionClone ? 1 : 0);
            if (total == 0) return "";
            string champion = p.HasChampionClone ? " + <color=#FFD54A>champion</color>" : "";
            if (p.ActiveCloneCount == 0 && !p.ChampionActive)
                return $"Clones : {p.CloneCount}{champion}  <size=75%>(fais un tour sans mourir pour les activer)</size>";
            string speed = p.CloneSpeedFactor > 1.0001f ? $"  vitesse ×{p.CloneSpeedFactor:0.##}" : "";
            return $"Clones : {p.CloneCount}{champion}  ×{p.CloneMultiplier:0.##}{speed}   +{NumberFormat.Format(p.CloneScorePerSecond)}/s";
        }

        string StatusLines(Progression p)
        {
            _sb.Clear();
            if (p.StreakCap > 0)
                _sb.Append($"Série : {p.Streak}  (+{p.CurrentStreakBonus:P0} / max {p.StreakCap:P0})\n");
            if (_respawn != null && _respawn.shieldsPerLap > 0)
                _sb.Append($"Boucliers : {_respawn.ShieldsLeft}/{_respawn.shieldsPerLap}\n");
            var coins = CoinManager.Instance;
            if (coins != null && coins.ActiveCount > 0)
                _sb.Append($"Pièces : {coins.CollectedThisLap}/{coins.ActiveCount}\n");
            if (p.PriceDiscount > 0)
                _sb.Append($"Prix −{p.PriceDiscount:P0}\n");
            return _sb.ToString();
        }
    }
}
