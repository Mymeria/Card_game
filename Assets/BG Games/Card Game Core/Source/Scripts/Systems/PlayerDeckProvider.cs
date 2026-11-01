using System;
using BG_Games.Card_Game_Core.Cards;
using Cysharp.Threading.Tasks;
using Zenject;

namespace BG_Games.Card_Game_Core.Systems
{
    class PlayerDeckProvider:DeckProvider
    {
        private DeckData _deck;
        private DeckSelectUtility _deckSelectUtility;
        private IDeckSaveSystem _deckSaveSystem;

        [Inject]
        private void Construct(DeckSelectUtility selectUtility,IDeckSaveSystem deckSaveSystem)
        {
            _deckSelectUtility = selectUtility;
            _deckSaveSystem = deckSaveSystem;
        }

        public override UniTask<DeckData> GetDeck()
        {
            string selectedDeck = _deckSelectUtility.GetSelectedDeck();

            if (_deckSaveSystem.LoadDeck(selectedDeck, out _deck) == false)
                throw new Exception("Deck was not loaded properly");

            UniTask<DeckData> task = UniTask.FromResult<DeckData>(_deck);

            return task;
        }
    }
}
