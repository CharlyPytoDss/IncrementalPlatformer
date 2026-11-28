namespace Game.Loop
{
    /// <summary>Résultat d'un tour terminé par le joueur, avec le détail du score gagné.</summary>
    public class LapResult
    {
        public float Time;
        /// <summary>Faux si le joueur est mort pendant le tour : le tour rapporte du score mais ne peut pas être un record.</summary>
        public bool Clean;
        public LapRecording Recording;
        public int CoinsCollected;
        /// <summary>Numéro de la boucle (0 = niveau 1, 1 = niveau 2...).</summary>
        public int Loop;

        // --- Rempli par la progression ---
        public double ScoreGained;
        public bool NewRecord;
        /// <summary>Bonus en pourcentage appliqués au score du tour (0.1 = +10 %).</summary>
        public double PerfectBonus, StreakBonus, CoinBonus;
        /// <summary>Score ajouté par la prime de record (inclus dans ScoreGained).</summary>
        public double RecordBonusScore;
        public int Streak;

        public LapResult(float time, bool clean, LapRecording recording, int coinsCollected = 0, int loop = 0)
        {
            Loop = loop;
            Time = time;
            Clean = clean;
            Recording = recording;
            CoinsCollected = coinsCollected;
        }
    }
}
