using UnityEngine;
using UnityEngine.Events;

namespace Barco
{
    public sealed class BarcoEstacion : MonoBehaviour
    {
        [SerializeField] private string titulo;
        [SerializeField] private UnityEvent alInteractuar = new UnityEvent();

        public string Titulo => titulo;
        public void Interactuar() => alInteractuar.Invoke();
    }
}
