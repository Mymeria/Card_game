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
        private float inicio;
        private string mensaje;
        private GUIStyle texto;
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
            PrepararVista();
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

        private sealed class Premio
        {
            public RectTransform raiz;
            public GameObject dorso, frente;
            public float giro = -1;
            public bool revelado;
        }

        private readonly List<Premio> cartas = new();
        private Camera camara;
        private Transform mano;
        private Vector3 ojos, destino, salida;
        private Quaternion mirada, enfoque;
        private float fov, llegada, vibracion, fuerza;
        private bool cerrando;
        private const float Distancia = 1.18f;

        private void PrepararVista()
        {
            camara = Camera.main;
            ojos = camara.transform.position;
            mirada = camara.transform.rotation;
            fov = camara.fieldOfView;
            var cofre = tapa.parent;
            salida = cofre.TransformPoint(0,.54f,0);
            destino = salida + cofre.rotation * new Vector3(0,1.13f,-1.62f);
            enfoque = cofre.rotation * Quaternion.Euler(26,0,0);
            cerrando = false;
            fuerza = 0;
        }

        private void Mover(float t, float apertura)
        {
            float avance = Mathf.SmoothStep(0,1,t);
            Vector3 punto = Vector3.Lerp(ojos,destino,avance) + Vector3.up * (.37f*Mathf.Sin(avance*Mathf.PI));
            Vector3 temblor = FoilCartas.Sacudida(Time.unscaledTime-vibracion,fuerza);
            camara.transform.SetPositionAndRotation(punto + enfoque*temblor, Quaternion.Slerp(mirada,enfoque,avance));
            camara.fieldOfView = Mathf.Lerp(fov,49, avance);
            var q = Quaternion.Euler(92*Mathf.SmoothStep(0,1,apertura),0,0);
            var bisagra = Vector3.forward*.52f;
            tapa.localPosition = origen + bisagra - q*bisagra;
            tapa.localRotation = q*rotacion;
        }

        private void PrepararMano()
        {
            llegada = Time.unscaledTime;
            mano = new GameObject("Anclaje mano del cofre").transform;
            var modelo = tapa.GetComponentInParent<BarcoEstacion>().ManoCofre;
            if (modelo) Instantiate(modelo,mano,false);
            else
            {
                // Palma y dedos provisionales. El prefab del inspector sustituye todo el conjunto.
                var madera = tapa.GetComponent<Renderer>().sharedMaterial;
                void Pieza(string nombre,Vector3 centro,Vector3 tam)
                {
                    var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pieza.name = nombre;
                    pieza.transform.SetParent(mano,false);
                    pieza.transform.localPosition = centro;
                    pieza.transform.localScale = tam;
                    pieza.GetComponent<Collider>().enabled = false;
                    pieza.GetComponent<Renderer>().sharedMaterial = madera;
                }
                Pieza("Palma",Vector3.zero,new Vector3(.23f,.12f,.085f));
                Pieza("Muñeca",new Vector3(0,-.18f,-.035f),new Vector3(.15f,.29f,.12f));
                for (int i=0;i<4;i++)
                    Pieza("Dedo",new Vector3((i-1.5f)*.052f,.072f,-.035f),new Vector3(.046f,.092f,.065f));
            }
            foreach (var carta in premios) cartas.Add(CrearCarta(carta));
        }

        private void Update()
        {
            if (!Abierto || cerrando) return;
            float tiempo = Time.unscaledTime-inicio;
            Mover(tiempo/.76f,(tiempo-.38f)/.62f);
            if (Input.GetKeyDown(KeyCode.Escape) || (visibles == premios.Count && visibles>0 &&
                Input.GetKeyDown(KeyCode.E)))
            {
                StopAllCoroutines();
                StartCoroutine(Cerrar());
                return;
            }
            if (mensaje != null || tiempo < 1) return;
            if (!mano) PrepararMano();
            float edad = Time.unscaledTime-llegada;
            float alto = 2*Distancia*Mathf.Tan(49*Mathf.Deg2Rad*.5f);
            float ancho = Mathf.Min(alto*.31f, alto*camara.aspect*.178f);
            var centro = destino + enfoque*new Vector3(0,.035f,Distancia);
            float subida = Mathf.SmoothStep(0,1,edad/.66f);
            mano.SetPositionAndRotation(Vector3.Lerp(salida-Vector3.up*.26f,
                centro+enfoque*new Vector3(0,-ancho*.79f-.117f,-.035f),subida),enfoque);
            bool clic = edad > 1.05f && Input.GetMouseButtonDown(0);
            for (int i=0;i<cartas.Count;i++)
            {
                var c = cartas[i];
                float t = Mathf.SmoothStep(0,1,(edad-.067f*i)/.74f);
                float x = i-(cartas.Count-1)*.5f;
                Vector3 final = centro+enfoque*new Vector3(x*ancho*1.09f,-.012f*x*x,.011f*x*x);
                Vector3 pos = Vector3.Lerp(salida+Vector3.up*(i*.005f),final,t)
                    + Vector3.up*(.24f*Mathf.Sin(t*Mathf.PI));
                if (clic && c.giro < 0 && RectTransformUtility.RectangleContainsScreenPoint(c.raiz,Input.mousePosition,camara))
                {
                    c.giro = Time.unscaledTime;
                    clic = false;
                }
                float vuelta = c.giro<0 ? 0 : Mathf.SmoothStep(0,1,(Time.unscaledTime-c.giro)/.52f);
                if (vuelta>=.5f && !c.revelado)
                {
                    c.revelado = true;
                    c.dorso.SetActive(false);
                    c.frente.SetActive(true);
                    visibles++;
                    int nivel = (int)premios[i].Rarity;
                    if (nivel>0)
                    {
                        fuerza = nivel*.005f;
                        vibracion = Time.unscaledTime;
                    }
                }
                var rot = Quaternion.Slerp(tapa.parent.rotation*Quaternion.Euler(90,0,0),enfoque,t);
                c.raiz.SetPositionAndRotation(pos - enfoque*Vector3.forward*(.105f*Mathf.Sin(vuelta*Mathf.PI)),
                    rot*Quaternion.Euler(0,0,-x*2*t)*Quaternion.Euler(0,180*vuelta,0));
                c.raiz.localScale = Vector3.one*(ancho/300f)*Mathf.Lerp(.55f,1,t);
            }
        }

        private IEnumerator Cerrar()
        {
            cerrando = true;
            fuerza = 0;
            if (mano) Destroy(mano.gameObject);
            foreach (var carta in cartas) Destroy(carta.raiz.gameObject);
            cartas.Clear();
            float tiempo = Time.unscaledTime-inicio;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.64f)
            {
                Mover(Mathf.Clamp01(tiempo/.76f)*(1-t),Mathf.Clamp01((tiempo-.38f)/.62f)*(1-t));
                yield return null;
            }
            Mover(0,0);
            tapa.SetLocalPositionAndRotation(origen,rotacion);
            if (carga.IsValid()) Addressables.Release(carga);
            FrameCierre = Time.frameCount;
            Abierto = false;
            alCerrar?.Invoke();
        }

        private void OnDestroy()
        {
            if (mano) Destroy(mano.gameObject);
            foreach (var carta in cartas) if (carta.raiz) Destroy(carta.raiz.gameObject);
            if (carga.IsValid()) Addressables.Release(carga);
        }

        private Premio CrearCarta(CartaBase carta)
        {
            var raiz = new GameObject("Carta del cofre", typeof(RectTransform), typeof(Canvas))
                .GetComponent<RectTransform>();
            var canvas = raiz.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camara;
            raiz.sizeDelta = new Vector2(300,456);
            var vista = VistaCarta.Crear(raiz,carta,nuevas.Contains(carta.Id));
            vista.frente.transform.localRotation = Quaternion.Euler(0,180,0);
            vista.Mostrar(false);
            return new Premio { raiz=raiz, dorso=vista.dorso.gameObject, frente=vista.frente.gameObject };
        }

        private void OnGUI()
        {
            if (!Abierto || cerrando) return;
            texto ??= new GUIStyle(GUI.skin.box) { alignment=TextAnchor.MiddleCenter, wordWrap=true };
            texto.fontSize = Mathf.Clamp(Screen.height/42,14,24);
            string accion = visibles == premios.Count ? $"Colección actualizada · {nuevas.Count} nuevas   |   E para volver"
                : $"Clic en una carta para revelarla   ·   {visibles} / {premios.Count}   |   Esc para salir";
            float w = Mathf.Min(Screen.width-12,760);
            GUI.Box(new Rect((Screen.width-w)/2,Screen.height-66,w,54),mensaje ?? accion,texto);
        }
    }
}
