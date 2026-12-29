using BG_Games.Card_Game_Core.Cards.Info;

namespace BG_Games.Card_Game_Core.UI.DeckAssembly.CollectionFilters
{
    internal sealed class FiltroPirata<T> : ICollectionFilter where T : CartaBase
    {
        public bool Filter(CardInfo info) => info is T;
    }
}
