using UnityEngine;
using Zenject;
using BG_Games.Card_Game_Core.Systems;
using BG_Games.Card_Game_Core.Cards;
using System.Linq;
using System.Collections;

namespace Barco
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class BarcoJugador : MonoBehaviour
    {
        [SerializeField] private Camera vista;
        [SerializeField] private GameObject dueloPrefab;
        [SerializeField] private Transform cubierta, popa;
        private GameObject partida;
        private Transform mesa, marco;
        private const float escala = .19f;
        private Vector3 ojos, asiento, centro;
        private Quaternion plano;
        private Quaternion mirada, orientacion;
        private float fov;
        private static BarcoJugador anfitrion;
        [SerializeField, Min(0)] private float velocidad = 4f;
        [SerializeField, Min(0)] private float sensibilidad = 2f;
        [SerializeField, Min(0)] private float alcance = 3f;

        private CharacterController cuerpo;
        private float inclinacion;
        private float velocidadVertical;
        private BarcoEstacion objetivo;
        private CofreCartas cofre;
        private bool cambiando;
        private DeckData[] mazos;
        private Vector2 scroll;
        private int seleccionado;
        public static bool PartidaDesdeBarco => anfitrion != null;
        private static Vector3 posicion;
        private static Quaternion giro;
        private static float angulo;
        private static bool volver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar()
        {
            volver = false;
            anfitrion = null;
        }

        public static bool VolverAlBarco()
        {
            if (anfitrion)
            {
                if (anfitrion.partida) anfitrion.StartCoroutine(anfitrion.Levantarse());
                return true;
            }
            if (!volver) return false;
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("barco_main");
            return true;
        }
        private GUIStyle texto;

        private void Awake()
        {
            cuerpo = GetComponent<CharacterController>();
            inclinacion = Mathf.DeltaAngle(0, vista.transform.localEulerAngles.x);
            if (volver)
            {
                volver = false;
                cuerpo.enabled = false;
                transform.SetPositionAndRotation(posicion, giro);
                cuerpo.enabled = true;
                inclinacion = angulo;
                vista.transform.localRotation = Quaternion.Euler(angulo, 0, 0);
            }
            cofre = gameObject.AddComponent<CofreCartas>();
        }

        private void OnEnable() => Capturar(true);
        private void OnDisable() => Capturar(false);

        private static void Capturar(bool activo)
        {
            Cursor.lockState = activo ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !activo;
        }

        private void Update()
        {
            if (cambiando || cofre.Abierto || cofre.FrameCierre == Time.frameCount) return;
            if (mazos != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CerrarSelector();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Capturar(false);
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Input.GetMouseButtonDown(0)) Capturar(true);
                return;
            }

            transform.Rotate(0, Input.GetAxisRaw("Mouse X") * sensibilidad, 0);
            inclinacion = Mathf.Clamp(inclinacion - Input.GetAxisRaw("Mouse Y") * sensibilidad, -80, 85);
            vista.transform.localRotation = Quaternion.Euler(inclinacion, 0, 0);

            float x = Eje(KeyCode.D, KeyCode.A);
            float z = Eje(KeyCode.W, KeyCode.S);
            Vector3 direccion = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1);
            velocidadVertical = cuerpo.isGrounded ? -2f : velocidadVertical + Physics.gravity.y * Time.deltaTime;
            cuerpo.Move((direccion * velocidad + Vector3.up * velocidadVertical) * Time.deltaTime);

            objetivo = BuscarEstacion();
            if (objetivo != null && Input.GetKeyDown(KeyCode.E))
            {
                objetivo.Interactuar();
                Capturar(false);
                if (objetivo.Accion == BarcoEstacion.Tipo.Cofre)
                {
                    cofre.Abrir(objetivo.Tapa, () => Capturar(true));
                    return;
                }
                if (objetivo.Accion == BarcoEstacion.Tipo.Partida)
                {
                    mesa = objetivo.transform;
                    mazos = new DeckLocalSave().LoadDecks()
                        .Where(m => m.Cards != null && m.Cards.Length > 0 && m.IsFull()
                            && !string.IsNullOrEmpty(m.Hero)).OrderBy(m => m.Name).ToArray();
                    seleccionado = 0;
                    scroll = Vector2.zero;
                }
                else CambiarEscena(false);
            }
        }

        private void CambiarEscena(bool jugar)
        {
            var servicios = ProjectContext.Instance.Container;
            if (jugar)
            {
                var seleccion = servicios.Resolve<DeckSelectUtility>();
                seleccion.SetSelectedDeck(mazos[seleccionado]);
                seleccion.SetAISelectedDeck(new DeckData { Name = "Piratas" });
                mazos = null;
                cambiando = true;
                StartCoroutine(Sentarse());
                return;
            }
            posicion = transform.position;
            giro = transform.rotation;
            angulo = inclinacion;
            volver = cambiando = true;
            servicios.Resolve<SceneLoader>().LoadDeckBuilding();
        }

        private IEnumerator MoverVista(bool entrar)
        {
            float destino = VistaDuelo.CampoVisual(vista.aspect);
            for (float tiempo = 0; ; tiempo += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, tiempo / .85f);
                if (!entrar) t = 1 - t;
                vista.transform.SetPositionAndRotation(
                    Vector3.Lerp(ojos, asiento, t) + Vector3.up * (.32f * Mathf.Sin(t * Mathf.PI)),
                    Quaternion.Slerp(mirada, orientacion, t));
                vista.fieldOfView = Mathf.Lerp(fov, destino, t);
                if (tiempo >= .85f) yield break;
                yield return null;
            }
        }

        private IEnumerator Sentarse()
        {
            ojos = vista.transform.position;
            mirada = vista.transform.rotation;
            fov = vista.fieldOfView;
            centro = mesa.TransformPoint(0, 1.06f, 0);
            var lado = mesa.InverseTransformPoint(ojos).z > 0 ? 180f : 0f;
            // Correspondencia entre el tapete XZ y las coordenadas XY de Physics2D.
            plano = mesa.rotation * Quaternion.Euler(0, lado, 0) * Quaternion.Euler(90, 0, 0);
            asiento = centro + plano * (VistaDuelo.Posicion * escala);
            orientacion = plano * VistaDuelo.Rotacion;
            yield return MoverVista(true);

            foreach (Transform pieza in mesa)
                if (pieza.name == "Carta" || pieza.name == "Mazo") pieza.gameObject.SetActive(false);

            // Cambiar el marco de referencia de la cubierta deja intactos los
            // raycasts, los colliders y las distancias del motor de cartas.
            marco = new GameObject("Marco temporal del tapete").transform;
            marco.SetPositionAndRotation(centro, plano);
            marco.localScale = Vector3.one * escala;
            cubierta.SetParent(marco, true);
            popa.SetParent(marco, true);
            mesa.SetParent(marco, true);
            marco.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            marco.localScale = Vector3.one;
            vista.gameObject.SetActive(false);
            anfitrion = this;
            partida = Instantiate(dueloPrefab);
            var cam = partida.GetComponentInChildren<Camera>(true);
            cam.gameObject.AddComponent<VistaDuelo>();
            foreach (var canvas in partida.GetComponentsInChildren<Canvas>(true))
                if (canvas.renderMode == RenderMode.ScreenSpaceCamera) canvas.planeDistance = 1;
            partida.SetActive(true);
        }

        private IEnumerator Levantarse()
        {
            partida.SetActive(false);
            Destroy(partida);
            partida = null;
            // Recuperar exactamente los transform locales guardados en el marco.
            marco.SetPositionAndRotation(centro, plano);
            marco.localScale = Vector3.one * escala;
            marco.DetachChildren();
            Destroy(marco.gameObject);
            foreach (Transform pieza in mesa)
                if (pieza.name == "Carta" || pieza.name == "Mazo") pieza.gameObject.SetActive(true);
            vista.gameObject.SetActive(true);
            yield return MoverVista(false);
            anfitrion = null;
            cambiando = false;
            Capturar(true);
        }

        private void CerrarSelector()
        {
            mazos = null;
            Capturar(true);
        }

        private void Selector()
        {
            float w = Mathf.Min(480, Screen.width - 20);
            float h = Mathf.Min(420, Screen.height - 20);
            GUI.color = new Color(.02f, .06f, .08f, .96f);
            var area = new Rect((Screen.width-w)/2, (Screen.height-h)/2, w, h);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(area.x+20, area.y+16, w-40, h-32));
            var titulo = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleCenter };
            titulo.normal.textColor = new Color(1,.8f,.45f);
            GUILayout.Label("Duelo contra la IA", titulo);
            GUILayout.Label("Rival: Piratas    ·    Elige un mazo completo");
            scroll = GUILayout.BeginScrollView(scroll);
            if (mazos.Length == 0)
                GUILayout.Label("Aún no tienes un mazo completo. Crea uno y vuelve a esta mesa.");
            for (int i = 0; i < mazos.Length; i++)
            {
                GUI.backgroundColor = seleccionado == i ? new Color(.25f,.92f,.7f) : Color.white;
                if (GUILayout.Button((seleccionado == i ? "✓   " : "") + mazos[i].Name +
                    "    ·    " + mazos[i].Cards.Length + " cartas", GUILayout.Height(44))) seleccionado = i;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndScrollView();
            bool jugar = mazos.Length > 0 && GUILayout.Button("Empezar partida", GUILayout.Height(46));
            GUILayout.BeginHorizontal();
            bool editar = GUILayout.Button("Crear o editar mazos", GUILayout.Height(36));
            bool salir = GUILayout.Button("Volver al barco", GUILayout.Height(36));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (jugar || editar) CambiarEscena(jugar);
            else if (salir) CerrarSelector();
        }

        private static int Eje(KeyCode positivo, KeyCode negativo) =>
            (Input.GetKey(positivo) ? 1 : 0) - (Input.GetKey(negativo) ? 1 : 0);

        private BarcoEstacion BuscarEstacion()
        {
            var rayo = new Ray(vista.transform.position, vista.transform.forward);
            return Physics.Raycast(rayo, out var hit, alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<BarcoEstacion>() : null;
        }

        private void OnGUI()
        {
            if (mazos != null && !cambiando) { Selector(); return; }
            if (Event.current.type != EventType.Repaint) return;
            texto ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            texto.fontSize = Mathf.Clamp(Screen.height / 44, 14, 24);
            texto.normal.textColor = Color.white;
            float x = Screen.width / 2f, y = Screen.height / 2f;
            if (cambiando || cofre.Abierto) return;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cartel(y, "Clic para volver al barco", 2);
                return;
            }
            GUI.color = objetivo ? new Color(1f, .79f, .35f) : Color.white;
            GUI.DrawTexture(new Rect(x - 2, y - 2, 4, 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (objetivo) Cartel(y + 52, "[E]  " + objetivo.Titulo, 2);
            else if (Time.timeSinceLevelLoad < 8f)
                Cartel(Screen.height - 54, "WASD  ·  Ratón para mirar  ·  E para interactuar", 2);
        }

        private void Cartel(float y, string mensaje, int lineas)
        {
            float ancho = Mathf.Min(Screen.width - 16, texto.CalcSize(new GUIContent(mensaje)).x + 40);
            float alto = texto.lineHeight * lineas;
            var rect = new Rect((Screen.width - ancho) / 2, y - alto / 2, ancho, alto);
            GUI.color = new Color(.025f, .07f, .09f, .92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, mensaje, texto);
        }
    }
}
