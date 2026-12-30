using UnityEngine;

namespace Barco
{
    [RequireComponent(typeof(Camera))]
    public sealed class VistaDuelo : MonoBehaviour
    {
        private Camera camara;
        private float aspecto;
        private float inicio, intensidad;
        public void Vibrar(int nivel)
        {
            if (Time.unscaledTime-inicio < .15f && nivel < intensidad) return;
            inicio = Time.unscaledTime;
            intensidad = nivel;
        }
        public static Quaternion Rotacion => Quaternion.Euler(-46, 0, 0);
        public static Vector3 Posicion => new Vector3(0, -.32f, 0) - Rotacion * Vector3.forward * 14f;
        public static float CampoVisual(float aspecto) =>
            2f * Mathf.Atan(Mathf.Max(.375f, .68f / aspecto)) * Mathf.Rad2Deg;

        private void Awake()
        {
            camara = GetComponent<Camera>();
            camara.orthographic = false;
            // El tablero del paquete está en XY. El jugador ocupa el lado -Y.
            transform.SetPositionAndRotation(Posicion, Rotacion);
            Ajustar();
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(aspecto, camara.aspect)) Ajustar();
            if (intensidad <= 0) return;
            float tiempo = Time.unscaledTime - inicio;
            Vector3 offset = FoilCartas.Sacudida(tiempo, intensidad * .035f);
            transform.position = Posicion + Rotacion * offset;
            if (tiempo >= .32f) intensidad = 0;
        }

        private void Ajustar()
        {
            aspecto = camara.aspect;
            // Encuadra ambas manos y deja margen para los héroes laterales.
            camara.fieldOfView = CampoVisual(aspecto);
        }

        public static Vector3 Proyectar(Camera cam, Vector3 pantalla, float z = 0)
        {
            if (cam.orthographic) return cam.ScreenToWorldPoint(pantalla);
            var rayo = cam.ScreenPointToRay(pantalla);
            return rayo.GetPoint((z - rayo.origin.z) / rayo.direction.z);
        }
    }
}
