using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Loop
{
    /// <summary>
    /// Trajet enregistré d'un tour : positions échantillonnées à intervalle fixe.
    /// Sérialisable (sauvegarde JSON) et rejoué par les clones.
    /// </summary>
    [Serializable]
    public class LapRecording
    {
        public float interval = 0.02f;
        public List<float> x = new();
        public List<float> y = new();
        /// <summary>bit 0 = regarde à gauche, bits 1-3 = PlayerState.</summary>
        public List<byte> flags = new();

        public LapRecording() { }
        public LapRecording(float interval) => this.interval = Mathf.Max(0.001f, interval);

        public int Count => x.Count;
        public float Duration => Count > 1 ? (Count - 1) * interval : 0f;
        public bool IsValid => Count > 1 && x.Count == y.Count && y.Count == flags.Count;

        public void AddSample(Vector2 position, bool facingLeft, byte state)
        {
            x.Add(position.x);
            y.Add(position.y);
            flags.Add((byte)((facingLeft ? 1 : 0) | (state << 1)));
        }

        /// <summary>Position interpolée au temps t (borné à [0, Duration]).</summary>
        public void Evaluate(float t, out Vector2 position, out bool facingLeft, out byte state)
        {
            if (Count == 0)
            {
                position = Vector2.zero;
                facingLeft = false;
                state = 0;
                return;
            }

            float f = Mathf.Clamp(t, 0f, Duration) / interval;
            int i = Mathf.Min(Mathf.FloorToInt(f), Count - 1);
            int j = Mathf.Min(i + 1, Count - 1);
            float k = f - i;

            position = new Vector2(Mathf.Lerp(x[i], x[j], k), Mathf.Lerp(y[i], y[j], k));
            byte fl = flags[k < 0.5f ? i : j];
            facingLeft = (fl & 1) != 0;
            state = (byte)(fl >> 1);
        }
    }
}
