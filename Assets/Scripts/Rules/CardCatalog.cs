using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>Một mẫu thẻ — chỉ có luật, không có ảnh/màu (CardDatabase gắn phần hiển thị).</summary>
    public sealed class CardDef
    {
        public string id;
        public string name;
        public string description;
        public CardType type;
        public int basePrice;
        /// <summary>Số bản trong bộ chuẩn.</summary>
        public int copies;
        public int diceRolls;
        public CardActionType action;
        public EffectTargetType target;
        public MinigameType minigame;
        public int param1;
        public int param2;
    }

    /// <summary>
    /// 35 mẫu thẻ / 88 lá của bộ chuẩn, theo đúng thứ tự trong bộ — để HIỂN THỊ (tên, mô tả, giá, loại thẻ).
    /// Luật chạy trên máy chủ (29/11/2026), nên bảng thẻ chỉ có MỘT bản gốc: Server/worker/src/rules/cardCatalog.ts.
    /// Máy chủ xuất ra Assets/Resources/Rules/CardCatalog.json (Server/worker: <c>npm run catalog</c>); Unity chỉ đọc file đó.
    /// Sửa thẻ ở bản TS rồi chạy lệnh trên — quên thì <c>npm test</c> báo.
    /// </summary>
    public static class CardCatalog
    {
        /// <summary>Đường dẫn Resources của file bảng thẻ (không đuôi).</summary>
        public const string ResourcePath = "Rules/CardCatalog";

        private static List<CardDef> all;
        private static Dictionary<string, CardDef> byId;

        public static IReadOnlyList<CardDef> All { get { Load(); return all; } }

        public static CardDef Get(string id)
        {
            Load();
            return id != null && byId.TryGetValue(id, out var d) ? d : null;
        }

        private static void Load()
        {
            if (all != null) return;
            var file = Resources.Load<TextAsset>(ResourcePath);
            if (file == null)
            {
                Debug.LogError($"[CardCatalog] Thiếu Assets/Resources/{ResourcePath}.json — chạy npm run catalog trong Server/worker.");
                all = new List<CardDef>();
            }
            else
            {
                all = JsonConvert.DeserializeObject<List<CardDef>>(file.text, new StringEnumConverter()) ?? new List<CardDef>();
                Resources.UnloadAsset(file);
            }
            byId = new Dictionary<string, CardDef>();
            foreach (var d in all) if (d != null && d.id != null) byId[d.id] = d;
        }
    }
}
