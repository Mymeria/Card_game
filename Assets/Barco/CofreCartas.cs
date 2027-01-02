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
        private readonly List<DeckCardInfo> premios = new();
        private readonly HashSet<string> nuevas = new();
        private AsyncOperationHandle<IList<CardInfo>> carga;
        private BarcoEstacion estacion;
        private AbismoCofre abismo;
        private float inicioBrillo;

        private static void Sonar(string recurso)
        {
            var clip = Resources.Load<AudioClip>(recurso);
            if (clip) ProjectContext.Instance.Container.Resolve<BG_Games.Card_Game_Core.Systems.Audio.AudioSystem>().PlaySFX(clip);
        }
        private Quaternion frontal;
        private bool errorCarga;
        private bool PuedeCerrar => errorCarga || (destacada == null && cartas.Count > 0 && visibles == cartas.Count &&
            cartas.TrueForAll(c => Time.unscaledTime - c.giro >= .52f));
        private Action alCerrar;
        private int visibles;
        private float inicio;
        private string mensaje;
        private GUIStyle texto;
        public void Abrir(BarcoEstacion cofre, Action cerrar)
        {
            if (Abierto) return;
            Abierto = true;
            alCerrar = cerrar;
            estacion = cofre;
            errorCarga = false;
            Sonar("AbrirCofre");
            StartCoroutine(Reproducir(cofre.Apertura));
            PrepararVista();
            premios.Clear();
            nuevas.Clear();
            visibles = 0;
            inicio = Time.unscaledTime;
            mensaje = "Abriendo el cofre…";
            StartCoroutine(Cargar());
        }

        // Mantener el último fotograma hasta que se solicite el siguiente clip.
        private IEnumerator Reproducir(AnimationClip clip)
        {
            for (float t=0; t<clip.length; t+=Time.unscaledDeltaTime)
            {
                clip.SampleAnimation(estacion.gameObject,t);
                yield return null;
            }
            clip.SampleAnimation(estacion.gameObject,clip.length);
        }

        private IEnumerator Cargar()
        {
            carga = Addressables.LoadAssetsAsync<CardInfo>("card", null);
            yield return carga;
            while (Time.unscaledTime - inicio < .24f) yield return null;
            if (carga.Status != AsyncOperationStatus.Succeeded)
            {
                errorCarga = true;
                mensaje = "No se pudo cargar la colección. Pulsa Esc para volver.";
                yield break;
            }
            try
            {
                var inventario = ProjectContext.Instance.Container.Resolve<IPlayerInventorySaveSystem>();
                Sortear(carga.Result, inventario);
                if (premios.Count == 0)
                {
                    errorCarga = true;
                    mensaje = "No hay cartas piratas registradas. Pulsa Esc para volver.";
                    yield break;
                }
                // El botín se conserva aunque el jugador cierre antes de verlo entero.
                foreach (string id in nuevas) inventario.AddCardId(id);
                PlayerPrefs.Save();
                mensaje = null;
                inicioBrillo = Time.unscaledTime;
                // Sortear deja la rareza más alta al final.
                abismo = AbismoCofre.Crear(estacion,premios[^1].Rarity);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                errorCarga = true;
                mensaje = "No se pudo completar la apertura. Pulsa Esc para volver.";
            }
        }

        private void Sortear(IEnumerable<CardInfo> catalogo, IPlayerInventorySaveSystem inventario)
        {
            var disponibles = catalogo.OfType<DeckCardInfo>()
                .Where(c => c is ICartaPirata && !string.IsNullOrEmpty(c.Id))
                .GroupBy(c => c.Id).Select(g => g.First()).ToList();
            bool Falta(DeckCardInfo c) => c.GoldPrice > 0 && !inventario.ContainsCardId(c.Id);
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
            public CanvasGroup grupo;
            public GameObject dorso, frente;
            public float giro = -1;
            public bool revelado;
        }

        private readonly List<Premio> cartas = new();
        private Camera camara;
        private Transform mano, palma;
        private float DuracionMano => estacion.SalidaMano ? estacion.SalidaMano.length : .7f;
        private Vector3 ojos, destino, salida;
        private Quaternion mirada, enfoque;
        private float fov, llegada, vibracion, fuerza;
        private bool cerrando;
        private const float Distancia = 1.18f;

        private Premio destacada;
        private Material aura;
        private Transform halo;
        private const float DuracionFoco = 2.18f;

        private void Revelar(Premio carta, CardRarity rareza)
        {
            Sonar(rareza switch
            {
                CardRarity.Legendary => "RevelarLegendaria",
                CardRarity.Epic => "RevelarEpica",
                CardRarity.Rare => "RevelarRara",
                _ => "RevelarComun"
            });
            if (rareza != CardRarity.Legendary) return;
            destacada = carta;
            var objeto = GameObject.CreatePrimitive(PrimitiveType.Quad);
            objeto.name = "Rosa de los vientos legendaria";
            objeto.GetComponent<Collider>().enabled = false;
            aura = new Material(Resources.Load<Shader>("AuraLegendaria"));
            objeto.GetComponent<Renderer>().sharedMaterial = aura;
            halo = objeto.transform;
            halo.SetParent(carta.raiz,false);
        }

        private void Enfocar(float ancho)
        {
            float t = Time.unscaledTime - destacada.giro - .26f;
            float peso = Mathf.SmoothStep(0,1,t/.56f) *
                Mathf.SmoothStep(0,1,(DuracionFoco-t)/.49f);
            var carta = destacada.raiz;
            carta.rotation = Quaternion.Slerp(carta.rotation,enfoque*Quaternion.Euler(0,180,0),peso);
            float distancia = ancho * Mathf.Max(1.52f/.81f, 1.2f/camara.aspect) /
                (2*Mathf.Tan(49*Mathf.Deg2Rad*.5f));
            var objetivo = carta.position - enfoque*Vector3.forward*distancia;
            camara.transform.position = Vector3.Lerp(camara.transform.position,objetivo,peso);
            foreach (var otra in cartas)
                if (otra != destacada) otra.grupo.alpha = 1-peso;
            halo.SetPositionAndRotation(carta.position+enfoque*Vector3.forward*.018f,enfoque);
            halo.localScale = Vector3.one*1800;
            aura.SetFloat("_Tiempo",t);
            aura.SetFloat("_Fuerza",Mathf.Min(1,peso*1.75f));
            if (t < DuracionFoco) return;
            Destroy(halo.gameObject);
            Destroy(aura);
            destacada = null;
        }

        private void PrepararVista()
        {
            camara = Camera.main;
            ojos = camara.transform.position;
            mirada = camara.transform.rotation;
            fov = camara.fieldOfView;
            var caja = estacion.GetComponent<BoxCollider>();
            frontal = estacion.transform.rotation * Quaternion.Euler(0,180,0);
            salida = estacion.transform.TransformPoint(caja.center + Vector3.up*caja.size.y*.18f);
            destino = salida + frontal * new Vector3(0,1.13f,-1.62f);
            enfoque = frontal * Quaternion.Euler(26,0,0);
            cerrando = false;
            fuerza = 0;
        }

        private void Mover(float t)
        {
            float avance = Mathf.SmoothStep(0,1,t);
            Vector3 punto = Vector3.Lerp(ojos,destino,avance) + Vector3.up * (.37f*Mathf.Sin(avance*Mathf.PI));
            Vector3 temblor = FoilCartas.Sacudida(Time.unscaledTime-vibracion,fuerza);
            camara.transform.SetPositionAndRotation(punto + enfoque*temblor, Quaternion.Slerp(mirada,enfoque,avance));
            camara.fieldOfView = Mathf.Lerp(fov,49, avance);
        }

        private void PrepararMano()
        {
            llegada = Time.unscaledTime;
            retirando = false;
            if (estacion.ManoCofre)
            {
                mano = Instantiate(estacion.ManoCofre, salida, frontal).transform;
                mano.localScale *= .87f;
                if (mano.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
                palma = mano.GetComponentsInChildren<Transform>().FirstOrDefault(h => h.name == "palm.02.L");
                var color = new MaterialPropertyBlock();
                color.SetColor("_Color",new Color(.98f,.91f,.78f));
                foreach (var piel in mano.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    piel.updateWhenOffscreen = true;
                    if (estacion.MaterialMano) piel.sharedMaterial = estacion.MaterialMano;
                    piel.SetPropertyBlock(color);
                }
            }
            foreach (var carta in premios) cartas.Add(CrearCarta(carta));
        }

        private void AnimarMano(float progreso)
        {
            if (!mano) return;
            if (estacion.SalidaMano)
                estacion.SalidaMano.SampleAnimation(mano.gameObject,progreso*DuracionMano);
            // Invertir el sentido de los dedos manteniendo la muñeca centrada.
            float avance = Mathf.SmoothStep(0,1,progreso);
            Quaternion giro = Quaternion.Euler(-30*avance,180,0);
            Vector3 pivote = new Vector3(0,.48f,.04f);
            Vector3 baseMano = new Vector3(0,Mathf.Lerp(-.77f,-.43f,avance),-.21f*avance);
            mano.SetPositionAndRotation(salida + frontal*(baseMano+pivote-giro*pivote),frontal*giro);
        }

        private IEnumerator RetirarMano()
        {
            for (float t=1; t>0; t-=Time.unscaledDeltaTime/DuracionMano)
            {
                AnimarMano(t);
                yield return null;
            }
            Destroy(mano.gameObject);
            mano = palma = null;
        }

        private bool retirando;

        private void Update()
        {
            if (!Abierto || cerrando) return;
            float tiempo = Time.unscaledTime-inicio;
            Mover(tiempo/.76f);
            if (tiempo >= estacion.Apertura.length && PuedeCerrar && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)))
            {
                StartCoroutine(Cerrar());
                return;
            }
            if (mensaje != null || tiempo < estacion.Apertura.length + .44f || Time.unscaledTime-inicioBrillo < .7f) return;
            if (cartas.Count == 0) PrepararMano();
            float edad = Time.unscaledTime-llegada;
            float alto = 2*Distancia*Mathf.Tan(49*Mathf.Deg2Rad*.5f);
            float ancho = Mathf.Min(alto*.31f, alto*camara.aspect*.178f);
            var centro = destino + enfoque*new Vector3(0,.143f,Distancia);
            float progreso = Mathf.Clamp01(edad/DuracionMano);
            const float pausa = .21f, desfase = .042f, despliegue = .65f;
            float fin = DuracionMano + pausa + (cartas.Count-1)*desfase + despliegue;
            float flotando = Mathf.Max(0, edad-fin);
            if (mano && !retirando)
            {
                if (edad < fin) AnimarMano(progreso);
                else
                {
                    retirando = true;
                    StartCoroutine(RetirarMano());
                }
            }
            var agarre = palma ? palma.position + frontal*new Vector3(0,.157f,-.065f) : salida;
            bool clic = destacada == null && edad >= fin && Input.GetMouseButtonDown(0);
            for (int i=0;i<cartas.Count;i++)
            {
                var c = cartas[i];
                float t = Mathf.SmoothStep(0,1,(edad-DuracionMano-pausa-desfase*i)/despliegue);
                float x = i-(cartas.Count-1)*.5f;
                float fase = flotando*2.15f + i*1.24f;
                float amplitud = Mathf.SmoothStep(0,1,flotando/.45f);
                float altura = ancho*.032f*amplitud*Mathf.Sin(fase);
                float balanceo = .85f*amplitud*Mathf.Sin(fase*.87f);
                Vector3 final = centro+enfoque*new Vector3(x*ancho*1.09f,-.012f*x*x+altura,.011f*x*x);
                Vector3 pos = Vector3.Lerp(agarre+Vector3.up*(i*.005f),final,t)
                    + Vector3.up*(.24f*Mathf.Sin(t*Mathf.PI));
                if (clic && c.giro < 0 && RectTransformUtility.RectangleContainsScreenPoint(c.raiz,Input.mousePosition,camara))
                {
                    c.giro = Time.unscaledTime;
                    if (premios[i].Rarity == CardRarity.Legendary) destacada = c;
                    clic = false;
                }
                float vuelta = c.giro<0 ? 0 : Mathf.SmoothStep(0,1,(Time.unscaledTime-c.giro)/.52f);
                if (vuelta>=.5f && !c.revelado)
                {
                    c.revelado = true;
                    c.dorso.SetActive(false);
                    c.frente.SetActive(true);
                    visibles++;
                    Revelar(c,premios[i].Rarity);
                    int nivel = (int)premios[i].Rarity;
                    if (nivel>0)
                    {
                        fuerza = nivel*.005f;
                        vibracion = Time.unscaledTime;
                    }
                }
                var rot = Quaternion.Slerp(frontal*Quaternion.Euler(83-45*progreso,0,0),enfoque,t);
                c.raiz.SetPositionAndRotation(pos - enfoque*Vector3.forward*(.105f*Mathf.Sin(vuelta*Mathf.PI)),
                    rot*Quaternion.Euler(0,0,-x*2*t+balanceo)*Quaternion.Euler(0,180*vuelta,0));
                c.raiz.localScale = Vector3.one*(ancho/300f)*Mathf.Lerp(.55f,1,t);
            }
            if (destacada != null && destacada.revelado) Enfocar(ancho);
        }

        private IEnumerator Cerrar()
        {
            cerrando = true;
            fuerza = 0;
            foreach (var carta in cartas) Destroy(carta.raiz.gameObject);
            cartas.Clear();
            while (mano) yield return null;
            if (abismo) abismo.Apagar();
            Sonar("CerrarCofre");
            yield return Reproducir(estacion.Cierre);
            if (abismo) Destroy(abismo.gameObject);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.64f)
            {
                Mover(1-t);
                yield return null;
            }
            Mover(0);
            if (carga.IsValid()) Addressables.Release(carga);
            FrameCierre = Time.frameCount;
            Abierto = false;
            alCerrar?.Invoke();
        }

        private void OnDestroy()
        {
            if (aura) Destroy(aura);
            if (abismo) Destroy(abismo.gameObject);
            if (mano) Destroy(mano.gameObject);
            foreach (var carta in cartas) if (carta.raiz) Destroy(carta.raiz.gameObject);
            if (carga.IsValid()) Addressables.Release(carga);
        }

        private Premio CrearCarta(DeckCardInfo carta)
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
            return new Premio { raiz=raiz, grupo=raiz.gameObject.AddComponent<CanvasGroup>(), dorso=vista.dorso.gameObject, frente=vista.frente.gameObject };
        }

        private void OnGUI()
        {
            if (!Abierto || cerrando || destacada != null) return;
            texto ??= new GUIStyle(GUI.skin.box) { alignment=TextAnchor.MiddleCenter, wordWrap=true };
            texto.fontSize = Mathf.Clamp(Screen.height/42,14,24);
            string accion = PuedeCerrar ? $"Colección actualizada · {nuevas.Count} nuevas   |   E para volver"
                : $"Clic en una carta para revelarla   ·   {visibles} / {premios.Count}";
            float w = Mathf.Min(Screen.width-12,760);
            GUI.Box(new Rect((Screen.width-w)/2,Screen.height-66,w,54),mensaje ?? accion,texto);
        }
    }
}
