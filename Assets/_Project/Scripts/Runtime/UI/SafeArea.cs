using UnityEngine;
// UnityEngine.Device.Screen : la version que le Device Simulator simule (encoche, taille d'écran du téléphone).
using Screen = UnityEngine.Device.Screen;

namespace Game.UI
{
    /// <summary>
    /// Garde les éléments d'interface dans la zone visible de l'écran du téléphone (encoche, coins arrondis,
    /// barre de navigation). À mettre sur un RectTransform étiré sur tout le Canvas : ses enfants restent à l'abri.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        RectTransform _rect;
        Rect _applied;
        Vector2Int _screen;

        void Awake() => _rect = GetComponent<RectTransform>();

        void Update()
        {
            var safe = Screen.safeArea;
            if (safe == _applied && _screen.x == Screen.width && _screen.y == Screen.height) return;
            _applied = safe;
            _screen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            _rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
