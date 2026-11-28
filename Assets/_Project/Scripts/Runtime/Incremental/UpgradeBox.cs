using Game.Core;
using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Boîte de la boutique, frappée par en dessous pour acheter un upgrade.
    /// Affiche le nom, le niveau, le prochain palier et le prix ; rebondit si l'achat réussit, tremble sinon.
    /// </summary>
    public class UpgradeBox : MonoBehaviour, IHeadBumpable
    {
        [SerializeField] UpgradeDefinition upgrade;
        [Tooltip("Partie visuelle animée (le collider reste fixe sur la racine).")]
        [SerializeField] Transform visual;
        [SerializeField] Renderer boxRenderer;
        [SerializeField] TMP_Text label;

        [SerializeField] Color affordableColor = new(1f, 0.78f, 0.15f);
        [SerializeField] Color tooExpensiveColor = new(0.55f, 0.5f, 0.4f);
        [SerializeField] Color maxedColor = new(0.3f, 0.3f, 0.32f);

        [SerializeField] float bumpHeight = 0.25f;
        [SerializeField] float animDuration = 0.25f;

        MaterialPropertyBlock _mpb;
        Vector3 _visualRest;
        float _animTime = -1f;
        bool _animSuccess;

        public UpgradeDefinition Upgrade
        {
            get => upgrade;
            set => upgrade = value;
        }

        void Awake()
        {
            if (visual != null) _visualRest = visual.localPosition;
            if (label != null && !label.enableAutoSizing)
            {
                // Le texte rétrécit tout seul s'il est trop long pour la boîte (gros nombres).
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = label.fontSize * 0.4f;
                label.enableAutoSizing = true;
            }
        }

        public void OnHeadBump(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || upgrade == null) return;
            _animSuccess = gm.TryBuy(upgrade);
            _animTime = 0f;
        }

        void Update()
        {
            Refresh();
            Animate();
        }

        void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || upgrade == null) return;
            var p = gm.Progression;

            int level = p.GetLevel(upgrade);
            bool maxed = p.IsMaxed(upgrade);
            bool canBuy = p.CanBuy(upgrade);

            if (label != null)
            {
                string lvl = upgrade.maxLevel > 0 ? $"{level}/{upgrade.maxLevel}" : level.ToString();
                string price = maxed ? "MAX" : NumberFormat.Format(p.GetCost(upgrade));
                int next = maxed ? -1 : upgrade.NextMilestoneLevel(level);
                string milestone = next > 0
                    ? $"  <color=#7A4A00>×{upgrade.milestoneMultiplier:0.##} au niv. {next}</color>"
                    : "";
                label.text = $"<size=120%><b>{MainText(p, maxed)}</b></size>\n<size=60%>Niv. {lvl}{milestone}</size>\n{price}";
            }

            if (boxRenderer != null)
            {
                _mpb ??= new MaterialPropertyBlock();
                boxRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", maxed ? maxedColor : canBuy ? affordableColor : tooExpensiveColor);
                boxRenderer.SetPropertyBlock(_mpb);
            }
        }

        /// <summary>Le gain du prochain niveau (texte "Gain Text" de l'upgrade), ou le nom s'il est vide.</summary>
        string MainText(Progression p, bool maxed)
        {
            if (maxed || string.IsNullOrEmpty(upgrade.gainText)) return upgrade.displayName;
            double gain = p.NextLevelGain(upgrade);
            try
            {
                return string.Format(upgrade.gainText, NumberFormat.Format(gain), $"{gain * 100:0.#} %");
            }
            catch (System.FormatException)
            {
                return upgrade.gainText; // accolades mal écrites : on affiche le texte tel quel
            }
        }

        void Animate()
        {
            if (visual == null || _animTime < 0f) return;
            _animTime += Time.deltaTime;
            float t = Mathf.Clamp01(_animTime / animDuration);
            float wave = Mathf.Sin(t * Mathf.PI);

            visual.localPosition = _animSuccess
                ? _visualRest + Vector3.up * (wave * bumpHeight)
                : _visualRest + Vector3.right * (Mathf.Sin(t * Mathf.PI * 6f) * 0.08f * (1f - t));

            if (t >= 1f)
            {
                visual.localPosition = _visualRest;
                _animTime = -1f;
            }
        }
    }
}
