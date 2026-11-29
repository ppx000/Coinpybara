using System.Collections.Generic;
using Coinpybara.Account;
using Coinpybara.Shop;

namespace Coinpybara.Online
{
    /// <summary>
    /// "Người" do bản giả sinh ra — chính là bot giấu kín của Ghép nhanh (HANDOFF mục 2, 3.2): tên người, nhân vật ngẫu nhiên
    /// trong catalog, có cả hồ sơ giả để bấm vào không bị lộ. Tên lấy từ mockup.
    /// </summary>
    public static class FakePeople
    {
        private static readonly string[] Names =
        {
            "Khôi", "Tuấn", "Hải Đăng", "Linh Chi", "Duy", "Thảo", "Minh Anh", "Bảo Ngọc", "Gia Huy", "Quỳnh", "Phương", "Nam",
        };

        public static readonly string[] Characters =
        {
            ShopIds.CapyCa, ShopIds.CapyGa, ShopIds.CapyCaSau, ShopIds.Vit, ShopIds.CapyVit, ShopIds.Bumblebara,
        };

        private static int serial;

        /// <summary>Mình (tên thật, nhân vật đang diện).</summary>
        public static OnlinePlayer Me()
        {
            string ch = EquippedCharacter.CurrentId;
            return new OnlinePlayer
            {
                id = MyId,
                name = GameServices.Account.DisplayName,
                characterId = string.IsNullOrEmpty(ch) ? ShopIds.CapyCa : ch,
            };
        }

        public static string MyId
        {
            get
            {
                // Mã của mình bên máy chủ (Firebase uid / vé dev) — trùng với id máy chủ gửi về trong phòng, ván.
                return Coinpybara.Net.ServerConfig.MyUid;
            }
        }

        /// <summary>Một người lạ, tên không trùng ai trong <paramref name="taken"/>.</summary>
        public static OnlinePlayer Stranger(IEnumerable<OnlinePlayer> taken)
        {
            var used = new HashSet<string>();
            if (taken != null) foreach (var p in taken) if (p != null) used.Add(p.name);
            var free = new List<string>();
            foreach (var n in Names) if (!used.Contains(n)) free.Add(n);
            string name = free.Count > 0 ? free[UnityEngine.Random.Range(0, free.Count)] : "Capy " + (serial + 1);
            return Person(name, Characters[UnityEngine.Random.Range(0, Characters.Length)]);
        }

        public static OnlinePlayer Person(string name, string characterId)
        {
            serial++;
            return new OnlinePlayer { id = "fake_" + serial + "_" + UnityEngine.Random.Range(1000, 9999), name = name, characterId = characterId };
        }

        // ============================================================
        //  HỒ SƠ GIẢ — sinh từ id nên mở lại vẫn ra cùng số liệu
        // ============================================================

        public static PlayerCard Card(OnlinePlayer p)
        {
            var r = new System.Random(StableHash(p.id));
            var card = new PlayerCard
            {
                self = false,
                name = p.name,
                characterId = p.characterId,
                idText = $"{r.Next(100, 999)} {r.Next(0, 999):000}",
            };
            card.played = r.Next(20, 320);
            card.wins = (int)(card.played * (0.12 + r.NextDouble() * 0.3));
            card.relics = card.played * r.Next(3, 6);
            card.auctions = (int)(card.played * (1.2 + r.NextDouble()));
            card.streak = r.Next(1, 31);
            for (int i = 0; i < 5; i++) card.recent.Add(r.Next(1, 5));
            card.areaDone[0] = r.Next(1, 10);
            card.areaDone[1] = r.Next(1, 10);
            card.areaDone[2] = r.Next(0, 4);

            var shop = ShopCatalogLink.Catalog;
            if (shop != null)
            {
                card.diceId = Pick(shop, ShopCategory.Dice, r);
                card.backId = Pick(shop, ShopCategory.CardBack, r);
            }
            return card;
        }

        private static string Pick(ShopCatalog shop, ShopCategory c, System.Random r)
        {
            var list = new List<ShopItem>(shop.InCategory(c));
            return list.Count > 0 ? list[r.Next(list.Count)].id : null;
        }

        /// <summary>FNV-1a — string.GetHashCode không chắc giữ nguyên giữa các lần chạy.</summary>
        private static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s ?? string.Empty) { h ^= ch; h *= 16777619; }
                return (int)(h & 0x7FFFFFFF);
            }
        }
    }
}
