using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    public enum TipoObjetivo { HeroeRival, UnidadEnemiga, CualquierEnemigo }

    [CreateAssetMenu(menuName = "Piratas/Ataque", fileName = "Nuevo ataque")]
    public sealed class CartaAtaque : CartaBase
    {
        [field: SerializeField, Min(0)] public int DanoAtaque { get; private set; } = 3;
        [field: SerializeField] public TipoObjetivo Objetivo { get; private set; }
    }
}
