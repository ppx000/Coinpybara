using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Cards
{
    /// <summary>
    /// Bảng tra mặt thẻ theo bộ (món CardFace của Cửa hàng): id bộ → ảnh từng cardId.
    /// Nằm ở Assets/Resources/CardFaceSets.asset, do Coinpybara ▸ Dựng màn Kho đồ tạo lại mỗi lần chạy — đừng sửa tay.
    /// Bộ gốc (Capy Nguyên Bản) trỏ vào Resources/CardsRounded; bộ khác lấy ảnh ở Assets/Sprites/CardFaces/&lt;id bộ&gt;/&lt;cardId&gt;.png.
    /// </summary>
    public class CardFaceSet : ScriptableObject
    {
        public const string ResourcePath = "CardFaceSets";

        [Serializable]
        public struct Card
        {
            public string cardId;
            public Sprite face;
        }

        [Serializable]
        public class Set
        {
            public string itemId;
            public Card[] cards = new Card[0];
        }

        public Set[] sets = new Set[0];

        public Set Find(string itemId)
        {
            foreach (var s in sets) if (s != null && s.itemId == itemId) return s;
            return null;
        }

        /// <summary>Ảnh lá <paramref name="cardId"/> của bộ <paramref name="itemId"/>; bộ không có lá đó thì null.</summary>
        public Sprite Get(string itemId, string cardId)
        {
            var s = Find(itemId);
            if (s == null) return null;
            foreach (var c in s.cards) if (c.cardId == cardId) return c.face;
            return null;
        }

        /// <summary>Bộ có đủ ảnh cho mọi mẫu thẻ (mới mở được Xem cả bộ thẻ).</summary>
        public bool IsComplete(string itemId, IEnumerable<CardDatabase.CardKind> kinds)
        {
            if (Find(itemId) == null) return false;
            foreach (var k in kinds) if (Get(itemId, k.cardId) == null) return false;
            return true;
        }

        private static CardFaceSet cached;

        public static CardFaceSet Load()
        {
            if (cached == null) cached = Resources.Load<CardFaceSet>(ResourcePath);
            return cached;
        }
    }
}
