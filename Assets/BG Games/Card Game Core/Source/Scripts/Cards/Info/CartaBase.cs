using UnityEngine;

namespace BG_Games.Card_Game_Core.Cards.Info
{
    // Reutiliza la presentación y el arrastre de Spell2D y SpellUI.
    public abstract class CartaBase : SpellCardInfo
    {
        [SerializeField] private string nombre;
        [SerializeField, TextArea(2, 5)] private string descripcion;
        [SerializeField] private bool tieneAnimacion;
        [SerializeField] private Animator referenciaAnimacion;
        public override string NombreVisible => string.IsNullOrWhiteSpace(nombre) ? name : nombre;
        public override string DescripcionVisible => descripcion;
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
