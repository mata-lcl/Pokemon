using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pokemon.CardPack
{
    [Serializable]
    internal sealed class CardAlbumSave
    {
        private const string SaveKey = "Pokemon.CardPack.Album.v1";

        [Serializable]
        internal sealed class Copy
        {
            public string cardId;
            public CardTrait[] traits;
        }

        [SerializeField] private List<Copy> copies = new List<Copy>();

        /// <summary>读取本机卡册，首次进入时创建空卡册。</summary>
        public static CardAlbumSave Load()
        {
            return PlayerPrefs.HasKey(SaveKey)
                ? JsonUtility.FromJson<CardAlbumSave>(PlayerPrefs.GetString(SaveKey))
                : new CardAlbumSave();
        }

        /// <summary>一次保存整包实际获得的卡面和各自抽取的词条。</summary>
        /// <param name="cards">本次撕开卡包获得的全部卡牌。</param>
        public void AddPack(DrawnPackCard[] cards)
        {
            foreach (var card in cards)
                copies.Add(new Copy { cardId = card.Definition.CollectionId, traits = card.Effects.ToArray() });
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        /// <summary>按卡面索引已获得的各张卡，组内保留获得顺序。</summary>
        public ILookup<string, Copy> IndexCopies() => copies.ToLookup(copy => copy.cardId);
    }
}
