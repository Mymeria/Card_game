using UnityEngine;
using UnityEngine.Events;

namespace Barco
{
    public sealed class BarcoEstacion : MonoBehaviour
    {
        public enum Tipo { Mesa, Cofre, Partida }
        [SerializeField] private Tipo tipo;
        [Header("Cofre")]
        [SerializeField] private AnimationClip abrir, cerrar;
        [SerializeField] private Material materialMano;
        public AnimationClip Apertura => abrir;
        public AnimationClip Cierre => cerrar;
        public Material MaterialMano => materialMano;
        public Tipo Accion => tipo;
        [SerializeField] private GameObject manoCofre;
        [SerializeField] private AnimationClip salidaMano;
        public AnimationClip SalidaMano => salidaMano;
        public GameObject ManoCofre => manoCofre;
        [SerializeField] private string titulo;
        [SerializeField] private UnityEvent alInteractuar = new UnityEvent();

        public string Titulo => titulo;
        public void Interactuar() => alInteractuar.Invoke();
    }
}
