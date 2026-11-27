namespace Game.Player
{
    /// <summary>Objet qui réagit quand le joueur le frappe par en dessous (ex. boîtes de la boutique).</summary>
    public interface IHeadBumpable
    {
        void OnHeadBump(PlayerController player);
    }
}
