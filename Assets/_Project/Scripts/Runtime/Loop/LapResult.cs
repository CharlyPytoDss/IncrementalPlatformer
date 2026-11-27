namespace Game.Loop
{
    /// <summary>Résultat d'un tour terminé par le joueur.</summary>
    public class LapResult
    {
        public float Time;
        /// <summary>Faux si le joueur est mort pendant le tour : le tour rapporte du score mais ne peut pas être un record.</summary>
        public bool Clean;
        public LapRecording Recording;

        // Rempli par la progression
        public double ScoreGained;
        public bool NewRecord;

        public LapResult(float time, bool clean, LapRecording recording)
        {
            Time = time;
            Clean = clean;
            Recording = recording;
        }
    }
}
