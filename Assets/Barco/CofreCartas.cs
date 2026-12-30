using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BG_Games.Card_Game_Core.Cards.Info;
using BG_Games.Card_Game_Core.Systems;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Zenject;
using Random = UnityEngine.Random;

namespace Barco
{
    public sealed class CofreCartas : MonoBehaviour
    {
        public bool Abierto { get; private set; }
        public int FrameCierre { get; private set; } = -1;
        private readonly List<CartaBase> premios = new();
        private readonly HashSet<string> nuevas = new();
        private AsyncOperationHandle<IList<CardInfo>> carga;
        private Transform tapa;
        private Vector3 origen;
        private Quaternion rotacion;
        private Action alCerrar;
        private int visibles;
        private float inicio, giro;
        private string mensaje;
        private GUIStyle texto;
        private static readonly string[] Rarezas = { "Común", "Rara", "Épica", "Legendaria" };
        private static readonly Color[] Bordes =
        {
            new(.78f,.76f,.65f), new(.35f,.78f,1), new(.84f,.51f,1), new(1,.74f,.22f)
        };

        public void Abrir(Transform cubierta, Action cerrar)
        {
            if (Abierto) return;
            Abierto = true;
            alCerrar = cerrar;
            tapa = cubierta;
            if (tapa)
            {
                origen = tapa.localPosition;
                rotacion = tapa.localRotation;
            }
            premios.Clear();
            nuevas.Clear();
            visibles = 0;
            inicio = Time.unscaledTime;
            mensaje = "Abriendo el cofre…";
            StartCoroutine(Cargar());
        }

        private IEnumerator Cargar()
        {
            carga = Addressables.LoadAssetsAsync<CardInfo>("card", null);
            yield return carga;
            while (Time.unscaledTime - inicio < .7f) yield return null;
            if (carga.Status != AsyncOperationStatus.Succeeded)
            {
                mensaje = "No se pudo cargar la colección. Pulsa Esc para volver.";
                yield break;
            }
            try
            {
                var inventario = ProjectContext.Instance.Container.Resolve<IPlayerInventorySaveSystem>();
                Sortear(carga.Result, inventario);
                if (premios.Count == 0)
                {
                    mensaje = "No hay cartas piratas registradas. Pulsa Esc para volver.";
                    yield break;
                }
                // El botín se conserva aunque el jugador cierre antes de verlo entero.
                foreach (string id in nuevas) inventario.AddCardId(id);
                PlayerPrefs.Save();
                mensaje = null;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                mensaje = "No se pudo completar la apertura. Pulsa Esc para volver.";
            }
        }

        private void Sortear(IEnumerable<CardInfo> catalogo, IPlayerInventorySaveSystem inventario)
        {
            var disponibles = catalogo.OfType<CartaBase>().Where(c => !string.IsNullOrEmpty(c.Id))
                .GroupBy(c => c.Id).Select(g => g.First()).ToList();
            bool Falta(CartaBase c) => c.GoldPrice > 0 && !inventario.ContainsCardId(c.Id);
            var pendientes = disponibles.Where(Falta).ToList();
            if (pendientes.Count > 0)
            {
                var garantizada = pendientes[Random.Range(0, pendientes.Count)];
                premios.Add(garantizada);
                disponibles.Remove(garantizada);
            }
            while (premios.Count < 5 && disponibles.Count > 0)
            {
                int indice = Random.Range(0, disponibles.Count);
                premios.Add(disponibles[indice]);
                disponibles.RemoveAt(indice);
            }
            foreach (var carta in premios)
                if (Falta(carta)) nuevas.Add(carta.Id);
            premios.Sort((a,b) => a.Rarity.CompareTo(b.Rarity));
        }

        private void Update()
        {
            if (!Abierto) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Cerrar(); return; }
            if (tapa)
            {
                var q = Quaternion.Euler(85 * Mathf.SmoothStep(0, 1, (Time.unscaledTime - inicio) / .65f), 0, 0);
                var bisagra = Vector3.forward * .52f;
                tapa.localPosition = origen + bisagra - q * bisagra;
                tapa.localRotation = q * rotacion;
            }
            if (mensaje != null || (visibles > 0 && Time.unscaledTime - giro < .32f)) return;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
            {
                if (visibles == premios.Count) { Cerrar(); return; }
                visibles++;
                giro = Time.unscaledTime;
            }
        }

        private void Cerrar()
        {
            StopAllCoroutines();
            if (tapa) tapa.SetLocalPositionAndRotation(origen, rotacion);
            if (carga.IsValid()) Addressables.Release(carga);
            Abierto = false;
            FrameCierre = Time.frameCount;
            alCerrar?.Invoke();
        }

        private void OnDestroy()
        {
            if (carga.IsValid()) Addressables.Release(carga);
        }

        private static void Fondo(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void Rotulo(Rect r, string valor, int tam, Color color)
        {
            texto.fontSize = tam;
            texto.normal.textColor = color;
            GUI.Label(r, valor, texto);
        }

        private void OnGUI()
        {
            if (!Abierto || Event.current.type != EventType.Repaint) return;
            texto ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float escala = Mathf.Min(Screen.width / 1200f, Screen.height / 700f);
            Fondo(new Rect(0,0,Screen.width,Screen.height), new Color(.02f,.06f,.09f,mensaje == null ? .94f : .45f));
            var anterior = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width/2f, Screen.height/2f,0), Quaternion.identity, Vector3.one * escala);
            if (visibles > 0)
            {
                float tiempo = Time.unscaledTime - giro - .25f;
                if (tiempo > 0)
                {
                    var sacudida = FoilCartas.Sacudida(tiempo, 4f * (int)premios[visibles-1].Rarity);
                    GUI.matrix *= Matrix4x4.Translate(sacudida);
                }
            }
            Color oro = Bordes[3];
            Rotulo(new Rect(-580,-306,1160,64), "COFRE DEL CAPITÁN", 36, oro);
            if (mensaje == null)
            {
                for (int i = 0; i < premios.Count; i++)
                {
                    float x = (i - (premios.Count-1)*.5f)*226;
                    float progreso = i == visibles-1 ? Mathf.Clamp01((Time.unscaledTime-giro)/.32f) : 1;
                    float ancho = 208 * Mathf.Abs(Mathf.Cos(progreso * Mathf.PI));
                    var carta = premios[i];
                    bool frente = i < visibles && progreso >= .5f;
                    Color borde = frente ? Bordes[(int)carta.Rarity] : oro;
                    Fondo(new Rect(x-ancho/2,-180,ancho,320), borde);
                    if (ancho < 10) continue;
                    Fondo(new Rect(x-ancho/2+4,-176,ancho-8,312), new Color(.045f,.16f,.19f));
                    if (ancho < 190) continue;
                    if (!frente)
                    {
                        Rotulo(new Rect(x-90,-90,180,130), "?", 72, oro);
                        continue;
                    }
                    if (carta.Arte)
                    {
                        var sprite = carta.Arte;
                        var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                        GUI.DrawTextureWithTexCoords(new Rect(x-88,-164,176,124), sprite.texture,
                            Rect.MinMaxRect(uv.x,uv.y,uv.z,uv.w));
                    }
                    if (carta.Rarity != CardRarity.Common)
                        FoilCartas.DibujarEnCofre(new Rect(x-ancho/2,-180,ancho,320), carta.Rarity);
                    Rotulo(new Rect(x-96,-38,192,58), carta.NombreVisible, 19, Color.white);
                    Rotulo(new Rect(x-94,20,188,78), carta.DescripcionVisible, 15, Color.white);
                    Rotulo(new Rect(x-94,98,188,32), Rarezas[(int)carta.Rarity]+" · "+carta.Cost+" maná", 16, borde);
                    Rotulo(new Rect(x-98,148,196,36), nuevas.Contains(carta.Id) ? "NUEVA" : "Ya disponible", 17, borde);
                }
            }
            string accion = visibles == premios.Count ? $"Colección actualizada · {nuevas.Count} nuevas   |   E para volver"
                : $"E o clic para revelar   ·   {visibles} / {premios.Count}     |     Esc para salir";
            Rotulo(new Rect(-580,225,1160,76), mensaje ?? accion, 23, Color.white);
            GUI.matrix = anterior;
        }
    }
}
