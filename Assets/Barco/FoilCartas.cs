using BG_Games.Card_Game_Core.Cards.Info;
using UnityEngine;
using UnityEngine.UI;

namespace Barco
{
    public static class FoilCartas
    {
        private static readonly Material[] materiales = new Material[4];
        private static readonly Color[] tintas =
        {
            Color.clear, new(.12f,.64f,1,.38f), new(.75f,.23f,1,.56f), new(1,.58f,.06f,.76f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Limpiar()
        {
            for (int i = 1; i < materiales.Length; i++)
            {
                if (materiales[i]) Object.Destroy(materiales[i]);
                materiales[i] = null;
            }
        }

        private static Material Obtener(CardRarity rareza)
        {
            int n = (int)rareza;
            if (!materiales[n])
            {
                var mat = new Material(Resources.Load<Shader>("BarcoFoil"));
                mat.hideFlags = HideFlags.HideAndDontSave;
                mat.SetColor("_Tinta", tintas[n]);
                materiales[n] = mat;
            }
            return materiales[n];
        }

        public static RawImage Configurar(RawImage brillo, Image marco, CardRarity rareza)
        {
            if (!marco || rareza == CardRarity.Common)
            {
                if (brillo) brillo.enabled = false;
                return brillo;
            }
            if (!brillo)
            {
                var go = new GameObject("Foil", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
                go.layer = marco.gameObject.layer;
                go.GetComponent<LayoutElement>().ignoreLayout = true;
                brillo = go.GetComponent<RawImage>();
                brillo.raycastTarget = false;
                var r = brillo.rectTransform;
                r.SetParent(marco.rectTransform, false);
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            brillo.enabled = true;
            brillo.material = Obtener(rareza);
            return brillo;
        }

        public static void DibujarEnCofre(Rect carta, CardRarity rareza)
        {
            Vector2 origen = GUI.matrix.MultiplyPoint3x4(carta.min);
            Vector2 fin = GUI.matrix.MultiplyPoint3x4(carta.max);
            var matriz = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Graphics.DrawTexture(Rect.MinMaxRect(origen.x, origen.y, fin.x, fin.y),
                Texture2D.whiteTexture, Obtener(rareza));
            GUI.matrix = matriz;
        }

        public static Vector2 Sacudida(float segundos, float fuerza)
        {
            float t = Mathf.Clamp01(segundos / .32f);
            return new Vector2(Mathf.Sin(102*t), Mathf.Sin(81*t)) * (fuerza * (1-t) * (1-t));
        }
    }
}
