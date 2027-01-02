using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    public interface ICartaPirata { int GoldPrice { get; } }

    // Reutiliza la presentación y el arrastre de Spell2D y SpellUI.
    public abstract class CartaBase : SpellCardInfo, ICartaPirata
    {
        [SerializeField] private string nombre;
        [SerializeField, TextArea(2, 5)] private string descripcion;
        [SerializeField] private bool tieneAnimacion;
        [SerializeField] private Animator referenciaAnimacion;
        public override string NombreVisible => string.IsNullOrWhiteSpace(nombre) ? name : nombre;
        public override string DescripcionVisible
        {
            get
            {
                var texto = descripcion ?? string.Empty;
                return this switch
                {
                    CartaAtaque a => texto.Replace("{daño}", a.DanoAtaque.ToString()),
                    CartaManaNormal m => texto.Replace("{mana}", m.ManaGenerado.ToString()),
                    CartaManaArriesgado r => texto.Replace("{dado}", r.Dado.ToString())
                        .Replace("{min}", r.ManaMinimo.ToString()).Replace("{max}", r.ManaMaximo.ToString())
                        .Replace("{bonus}", r.ModificadorDado.ToString("+0;-0;0")),
                    _ => texto
                };
            }
        }
        public int CosteMana => Cost;
        public Sprite Arte => Image;
        public bool TieneAnimacion => tieneAnimacion;
        public Animator ReferenciaAnimacion => referenciaAnimacion;

        public void MostrarEfecto(Vector3 posicion)
        {
            if (!tieneAnimacion || !referenciaAnimacion) return;
            var efecto = Instantiate(referenciaAnimacion, posicion, Quaternion.identity);
            Destroy(efecto.gameObject, 3f);
        }
    }
}
