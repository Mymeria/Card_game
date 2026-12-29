using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    [CreateAssetMenu(menuName = "Piratas/Maná normal", fileName = "Nueva fuente")]
    public sealed class CartaManaNormal : CartaMana
    {
        [field: SerializeField, Min(0)] public int ManaGenerado { get; private set; } = 2;

        public override int Generar(out int tirada)
        {
            tirada = 0;
            return ManaGenerado;
        }
    }
}
