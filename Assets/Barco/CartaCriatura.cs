using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    [CreateAssetMenu(menuName = "Piratas/Criatura", fileName = "Nueva criatura")]
    public sealed class CartaCriatura : UnitCardInfo, ICartaPirata
    {
        [SerializeField] private string nombre;
        [SerializeField, TextArea(2,5)] private string descripcion;
        public override string NombreVisible => string.IsNullOrWhiteSpace(nombre) ? name : nombre;
        public override string DescripcionVisible => (descripcion ?? string.Empty)
            .Replace("{ataque}", DP.ToString()).Replace("{vida}", HP.ToString())
            .Replace("{coste}", Cost.ToString());
    }
}
