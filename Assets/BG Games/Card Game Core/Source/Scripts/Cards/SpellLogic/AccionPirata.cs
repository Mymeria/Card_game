using System;
using BG_Games.Card_Game_Core.Cards.Aiming;
using BG_Games.Card_Game_Core.Cards.Controllers;
using BG_Games.Card_Game_Core.Cards.Descriptors;
using BG_Games.Card_Game_Core.Cards.Info;
using BG_Games.Card_Game_Core.Cards.SpellLogic.Basic;
using BG_Games.Card_Game_Core.Player;
using BG_Games.Card_Game_Core.Systems;
using Zenject;

namespace BG_Games.Card_Game_Core.Cards.SpellLogic
{
    internal sealed class AccionPirata : ISpellLogic
    {
        private readonly CartaBase carta;
        private readonly Player.Player jugador;
        private readonly PlayerRegistry jugadores;
        private readonly BattleLog registro;
        public event Action OnApply;
        public ITargetProvider Selector { get; }

        public AccionPirata(CartaBase carta, Player.Player jugador, PlayerRegistry jugadores,
            BattleLog registro, IInstantiator fabrica)
        {
            this.carta = carta;
            this.jugador = jugador;
            this.jugadores = jugadores;
            this.registro = registro;
            if (carta is CartaAtaque ataque && ataque.Objetivo != TipoObjetivo.HeroeRival)
            {
                ConcreteTargetProvider selector = ataque.Objetivo == TipoObjetivo.UnidadEnemiga
                    ? fabrica.Instantiate<SingleEnemyUnitProvider>()
                    : fabrica.Instantiate<SingleEnemyProvider>();
                selector.ForbiddenDescriptors.Add(new StealthDescriptor());
                Selector = selector;
            }
            else Selector = new MockTargetProvider();
        }

        public void CastSpell(ITargetProvider selector)
        {
            if (carta is CartaMana fuente)
            {
                jugador.Energy.ColocarFuente(fuente);
                carta.MostrarEfecto(jugador.Hero.Card.Position);
                registro.LogPlayCard(carta, jugador.ID);
            }
            else if (carta is CartaAtaque ataque)
            {
                ITroopCard destino = selector switch
                {
                    SingleEnemyProvider cualquiera => cualquiera.Target,
                    SingleEnemyUnitProvider unidad => unidad.Target,
                    _ => jugadores.GetOpponentOfPlayer(jugador.ID).Hero.Card
                };
                carta.MostrarEfecto(destino.Position);
                registro.LogPlaySpell(ataque, destino.Info, jugador.ID);
                destino.Logic.Attacked(ataque.DanoAtaque);
            }
            OnApply?.Invoke();
        }
    }
}
