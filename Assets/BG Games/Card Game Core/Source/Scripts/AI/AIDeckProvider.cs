using System;
using System.Collections.Generic;
using BG_Games.Card_Game_Core.Cards;
using BG_Games.Card_Game_Core.Systems;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Zenject;

namespace BG_Games.Card_Game_Core.AI
{
    class AIDeckProvider:DeckProvider
    {
        [SerializeField] private AssetLabelReference _aiDecksLabel;
        
        private DeckSelectUtility _deckSelectUtility;

        [Inject]
        private void Construct(DeckSelectUtility selectUtility)
        {
            _deckSelectUtility = selectUtility;
        }

        private async UniTask<IList<TextAsset>> LoadDecksByLabel(AssetLabelReference label)
        {
            AsyncOperationHandle<IList<TextAsset>> handle = Addressables.LoadAssetsAsync<TextAsset>(label, null);
            await handle.ToUniTask(PlayerLoopTiming.PostLateUpdate);

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                IList<TextAsset> decks = handle.Result;

                Addressables.Release(handle);
                return decks;
            }
            else
            {
                throw new Exception($"Failed to load deck assets with label '{label.labelString}'");
            }
        }

        public override async UniTask<DeckData> GetDeck()
        {
            IList<TextAsset> decks = await LoadDecksByLabel(_aiDecksLabel);

            if (decks.Count == 0)
            {
                throw new Exception("There are no decks pre-build for AI");
            }

            string deckName = _deckSelectUtility.GetAISelectedDeck();

            foreach (var deck in decks)
            {
                DeckData result = JsonUtility.FromJson<DeckData>(deck.text);
                
                if (result.Name == deckName)
                {
                    return result;
                }
            }
            
            throw new Exception($"Wrong deck name for AI {deckName}"); 
        }
    }
}
