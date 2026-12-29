using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    public enum TipoDado { D4 = 4, D6 = 6, D8 = 8, D10 = 10, D12 = 12, D20 = 20 }

    [CreateAssetMenu(menuName = "Piratas/Maná arriesgado", fileName = "Nueva fuente arriesgada")]
    public sealed class CartaManaArriesgado : CartaMana
    {
        [field: SerializeField] public TipoDado Dado { get; private set; } = TipoDado.D6;
        [field: SerializeField, Min(0)] public int ManaMinimo { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int ManaMaximo { get; private set; } = 6;
        [field: SerializeField] public int ModificadorDado { get; private set; }

        private void OnValidate() => ManaMaximo = Mathf.Max(ManaMinimo, ManaMaximo);

        public override int Generar(out int tirada)
        {
            tirada = Random.Range(1, (int)Dado + 1);
            return Mathf.Clamp(tirada + ModificadorDado, ManaMinimo, ManaMaximo);
        }
    }
}
