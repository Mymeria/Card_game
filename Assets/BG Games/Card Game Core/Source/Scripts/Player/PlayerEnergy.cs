using System;
using System.Collections.Generic;
using BG_Games.Card_Game_Core.Cards.Info;
using UnityEngine;

namespace BG_Games.Card_Game_Core.Player
{
    public class PlayerEnergy : MonoBehaviour
    {
        [SerializeField] private int _startEnergy = 1;
        [SerializeField] private int _energyGain = 1;
        [SerializeField] private int _maxBalanace = 10;
        [SerializeField]private int _balance;

        public event Action<int> OnEnergyBalanceChanged; 

        private int _currentTurnEnergy;

        public int TurnEnergy
        {
            get => _currentTurnEnergy;
            set => _currentTurnEnergy = Mathf.Clamp(value, 0, _maxBalanace);
        }

        public int Balance
        {
            get => _balance;
            private set
            {
                _balance = value;
                OnEnergyBalanceChanged?.Invoke(_balance);
            }
        }

        private readonly List<CartaMana> fuentes = new List<CartaMana>();
        private readonly List<string> resultados = new List<string>();
        private bool usaFuentes;
        private PlayerId propietario;
        public IReadOnlyList<CartaMana> Fuentes => fuentes;

        public void ConfigurarMazo(bool pirata, PlayerId id)
        {
            propietario = id;
            usaFuentes = pirata;
            if (pirata) Balance = TurnEnergy = 0;
        }

        public void ColocarFuente(CartaMana fuente)
        {
            fuentes.Add(fuente);
            resultados.Add(fuente.NombreVisible + " · próximo turno");
        }

        // Zona de recursos independiente de las siete posiciones de combate.
        private void OnGUI()
        {
            if (fuentes.Count == 0) return;
            float alto = Mathf.Min(24, Screen.height * .36f / fuentes.Count);
            float y = propietario == PlayerId.Player1 ? Screen.height * .57f : Screen.height * .07f;
            for (int i = 0; i < fuentes.Count; i++)
                GUI.Box(new Rect(6, y + alto * i, Mathf.Min(245, Screen.width * .28f), alto), resultados[i]);
        }

        public void InitEnergy()
        {
            TurnEnergy = _startEnergy;
        }

        public void GainEnergy()
        {
            if (usaFuentes)
            {
                int total = 0;
                for (int i = 0; i < fuentes.Count; i++)
                {
                    var fuente = fuentes[i];
                    int mana = fuente.Generar(out int dado);
                    total += mana;
                    string resultado = dado == 0 ? "" : $" (tirada {dado})";
                    resultados[i] = $"{fuente.NombreVisible}{resultado} +{mana}";
                }
                _currentTurnEnergy = total;
            }
            else TurnEnergy += _energyGain;
            Balance = TurnEnergy;
        }

        public bool SpendEnergy(int amount)
        {
            if (CanSpend(amount))
            {
                Balance -= amount;
                
                return true;
            }
            else
                return false;
        }

        public bool CanSpend(int amount)
        {
            return amount >= 0 && amount <= Balance;
        }

        public void AddExtraEnergy(int amount)
        {
            Balance += amount;
        }
    }
}