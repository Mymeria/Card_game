using BG_Games.Card_Game_Core.Cards.Info;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Barco
{
    public sealed class VistaCarta : MonoBehaviour
    {
        [Header("Marcos PNG transparentes · 300 x 456")]
        public Sprite comun, rara, epica, legendaria, reverso;
        [Header("Capas de la plantilla")]
        public Image frente, dorso, marco, insignia;
        public RawImage ilustracion, frontCard;
        public GameObject adornos, rosa, nueva;
        public TMP_Text titulo, descripcion, coste, tipo, rareza, ataque, vida;
        private RawImage foil;

        public static string Plantilla(CardInfo carta) =>
            carta is CartaCriatura ? "CriaturaModular" : "CartaModular";

        public static VistaCarta Crear(RectTransform padre, CardInfo carta, bool esNueva = false)
        {
            var vista = Instantiate(Resources.Load<VistaCarta>(Plantilla(carta)), padre, false);
            var rect = (RectTransform)vista.transform;
            var escala = padre.rect.size / rect.sizeDelta;
            rect.localScale = new Vector3(escala.x,escala.y,1);
            vista.Asignar(carta,esNueva);
            return vista;
        }

        public void Asignar(CardInfo carta, bool esNueva = false)
        {
            var (nombre, color, sprite) = carta.Rarity switch
            {
                CardRarity.Rare => ("RARA", new Color32(87,200,249,255), rara),
                CardRarity.Epic => ("ÉPICA", new Color32(206,141,255,255), epica),
                CardRarity.Legendary => ("LEGENDARIA", new Color32(255,192,56,255), legendaria),
                _ => ("COMÚN", new Color32(221,199,150,255), comun)
            };
            rareza.text = nombre;
            rareza.color = insignia.color = color;
            frente.color = sprite ? new Color32(10,30,37,255) : color;
            adornos.SetActive(!sprite && !frontCard);
            if (frontCard) frontCard.enabled = !sprite;
            marco.sprite = sprite;
            marco.enabled = sprite;
            dorso.sprite = reverso;
            dorso.color = reverso ? Color.white : new Color32(220,174,85,255);
            rosa.SetActive(!reverso);
            nueva.SetActive(esNueva);
            ilustracion.enabled = carta.Image;
            if (carta.Image)
            {
                // Recorte centrado en UV, independiente del giro y de la escala del Canvas 3D.
                var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(carta.Image);
                var tam = ilustracion.rectTransform.rect.size;
                float factor = tam.x * carta.Image.rect.height / (tam.y * carta.Image.rect.width);
                float w = (uv.z-uv.x)*Mathf.Min(1,factor);
                float h = (uv.w-uv.y)*Mathf.Min(1,1/factor);
                ilustracion.texture = carta.Image.texture;
                ilustracion.uvRect = new Rect((uv.x+uv.z-w)/2,(uv.y+uv.w-h)/2,w,h);
            }
            coste.text = carta.Cost.ToString();
            tipo.text = carta switch
            {
                CartaAtaque => "ATAQUE",
                CartaManaNormal => "MANÁ",
                CartaManaArriesgado => "MANÁ ARRIESGADO",
                CartaCriatura => "CRIATURA",
                UnitCardInfo => "UNIDAD",
                HeroCardInfo => "HÉROE",
                _ => "HECHIZO"
            };
            ataque.transform.parent.gameObject.SetActive(carta is UnitCardInfo);
            vida.transform.parent.gameObject.SetActive(carta is UnitCardInfo || carta is HeroCardInfo);
            if (carta is UnitCardInfo u) { ataque.text = $"ATQ {u.DP}"; vida.text = $"VIDA {u.HP}"; }
            if (carta is HeroCardInfo heroe) vida.text = $"VIDA {heroe.HP}";
            ActualizarTexto(carta);
            if (Application.isPlaying) foil = FoilCartas.Configurar(foil, frente, carta.Rarity);
            Mostrar(true);
        }

        public void ActualizarTexto(CardInfo carta)
        {
            titulo.text = carta.NombreVisible;
            descripcion.text = carta.DescripcionVisible;
        }

        public void Mostrar(bool anverso)
        {
            frente.gameObject.SetActive(anverso);
            dorso.gameObject.SetActive(!anverso);
        }
    }
}
