using UnityEngine;
using Zenject;
using BG_Games.Card_Game_Core.Systems;

namespace Barco
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class BarcoJugador : MonoBehaviour
    {
        [SerializeField] private Camera vista;
        [SerializeField, Min(0)] private float velocidad = 4f;
        [SerializeField, Min(0)] private float sensibilidad = 2f;
        [SerializeField, Min(0)] private float alcance = 3f;

        private CharacterController cuerpo;
        private float inclinacion;
        private float velocidadVertical;
        private BarcoEstacion objetivo;
        private CofreCartas cofre;
        private bool cambiando;
        private static Vector3 posicion;
        private static Quaternion giro;
        private static float angulo;
        private static bool volver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar() => volver = false;

        public static bool VolverAlBarco()
        {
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
                var loader = ProjectContext.Instance.Container.Resolve<SceneLoader>();
                posicion = transform.position;
                giro = transform.rotation;
                angulo = inclinacion;
                volver = cambiando = true;
                loader.LoadDeckBuilding();
            }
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
