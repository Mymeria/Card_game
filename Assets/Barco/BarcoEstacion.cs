using UnityEngine;
using UnityEngine.Events;

namespace Barco
{
    public sealed class BarcoEstacion : MonoBehaviour
    {
        public enum Tipo { Mesa, Cofre, Partida }
        [SerializeField] private Tipo tipo;
        [SerializeField] private Transform tapa;
        public Tipo Accion => tipo;
        [SerializeField] private GameObject manoCofre;
        public GameObject ManoCofre => manoCofre;
        public Transform Tapa => tapa;
        [SerializeField] private string titulo;
        [SerializeField] private UnityEvent alInteractuar = new UnityEvent();

        public string Titulo => titulo;
        public void Interactuar() => alInteractuar.Invoke();
    }
}
