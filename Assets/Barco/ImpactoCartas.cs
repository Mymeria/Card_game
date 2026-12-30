using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Barco
{
    // Una sola malla por cámara para todos los impactos, incluso en ataques de área.
    public sealed class ImpactoCartas : Graphic
    {
        private struct Golpe
        {
            public Vector3 centro;
            public float inicio, fuerza;
            public bool heroe, local;
        }

        private readonly List<Golpe> golpes = new();
        private Camera vista;
        private const float Duracion = .46f;

        public static void Mostrar(Vector3 centro, int dano, bool heroe, bool local)
        {
            var cam = Camera.main;
            if (!cam || dano <= 0) return;
            var fx = cam.GetComponentInChildren<ImpactoCartas>(true);
            if (!fx)
            {
                var raiz = new GameObject("Impactos", typeof(RectTransform), typeof(Canvas));
                raiz.transform.SetParent(cam.transform, false);
                var lienzo = raiz.GetComponent<Canvas>();
                lienzo.renderMode = RenderMode.ScreenSpaceCamera;
                lienzo.worldCamera = cam;
                lienzo.planeDistance = Mathf.Max(1f, cam.nearClipPlane + .15f);
                lienzo.sortingLayerName = "Over UI";
                lienzo.sortingOrder = 100;
                var objeto = new GameObject("Chispas", typeof(RectTransform), typeof(CanvasRenderer), typeof(ImpactoCartas));
                raiz.layer = objeto.layer = LayerMask.NameToLayer("UI");
                fx = objeto.GetComponent<ImpactoCartas>();
                fx.vista = cam;
                fx.raycastTarget = false;
                var r = fx.rectTransform;
                r.SetParent(raiz.transform, false);
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            fx.golpes.Add(new Golpe { centro = centro, inicio = Time.time,
                fuerza = Mathf.Clamp(dano,1,10), heroe = heroe, local = local });
            fx.enabled = true;
            fx.SetVerticesDirty();
        }

        private void LateUpdate()
        {
            golpes.RemoveAll(g => Time.time - g.inicio >= Duracion);
            if (golpes.Count == 0) enabled = false;
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            foreach (var g in golpes)
            {
                Vector3 uv = vista.WorldToViewportPoint(g.centro);
                if (uv.z <= 0) continue;
                Vector2 centro = rect.min + Vector2.Scale(rect.size, uv);
                float t = Mathf.Clamp01((Time.time-g.inicio)/Duracion);
                float a = 1-t;
                float radio = rect.height * (.092f + .004f*g.fuerza) * (g.heroe ? 1.22f : 1);
                Color fuego = new(1,.105f,.025f,a);
                Color luz = new(1,.89f,.48f,a);
                if (g.local)
                {
                    var esquina = rect.min;
                    for (int k = 0; k < 4; k++)
                    {
                        var siguiente = esquina;
                        if (k%2 == 0) siguiente.x *= -1;
                        else siguiente.y *= -1;
                        Quad(vh, esquina, siguiente, siguiente*.72f, esquina*.72f,
                            new Color(.85f,0,0,.56f*a*a), Color.clear);
                        esquina = siguiente;
                    }
                }
                for (int i=0; i<28; i++)
                {
                    float angulo = i * (Mathf.PI*2/28);
                    Vector2 dir = new(Mathf.Cos(angulo), Mathf.Sin(angulo));
                    Vector2 otro = new(Mathf.Cos(angulo+Mathf.PI/14), Mathf.Sin(angulo+Mathf.PI/14));
                    float r = radio * (1-a*a);
                    Quad(vh, centro+dir*r, centro+otro*r, centro+otro*r*.72f, centro+dir*r*.72f,
                        new Color(1,.32f,.06f,a*a), Color.clear);
                    if (i%2 != 0) continue;
                    float largo = radio*(.82f+.4f*Mathf.Sin(i*13.2f));
                    Vector2 punta = centro + dir*largo*(.35f+1-a*a);
                    Trazo(vh, punta-dir*largo*.55f*a, punta, radio*.045f*a, fuego, luz);
                }
                Vector2 corte = new Vector2(.77f,.64f)*radio;
                for (int i=0; i<(g.heroe ? 2 : 1); i++)
                {
                    Vector2 extremo = centro + corte * Mathf.Min(1.13f, t*10);
                    Vector2 inicio = centro - corte * (1.13f-1.8f*t);
                    Trazo(vh, inicio, extremo, radio*.22f*a, fuego, fuego);
                    Trazo(vh, inicio, extremo, radio*.084f*a, luz, Color.white);
                    corte.x *= -1;
                }
            }
        }

        private static void Trazo(VertexHelper vh, Vector2 a, Vector2 b, float ancho, Color cola, Color punta)
        {
            var normal = Vector2.Perpendicular(b-a).normalized * ancho;
            var medio = Vector2.Lerp(a,b,.6f);
            Quad(vh, a, medio+normal, b, medio-normal, cola, punta);
        }

        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color exterior, Color interior)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, exterior, Vector2.zero);
            vh.AddVert(b, exterior, Vector2.zero);
            vh.AddVert(c, interior, Vector2.zero);
            vh.AddVert(d, interior, Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }
    }
}
