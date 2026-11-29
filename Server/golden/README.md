# Bộ ván mẫu

Sinh bằng `npm run golden` trong `Server/worker`, từ chính bản TS của lõi luật (trước 29/11/2026 sinh từ bản C#; bản TS sinh lại ra y hệt). **Không sửa tay.** `npm test` so lõi với bộ này để bắt đổi luật ngoài ý muốn; cố ý đổi luật thì sinh lại.

| File | Nội dung |
|---|---|
| `random.json.gz` | 240 ván thường (bộ 88 lá có xáo), 80 ván mỗi loại 2 / 3 / 4 người |
| `scripted.json.gz` | 120 ván kịch bản kiểu màn Hướng dẫn: bộ bài, xúc xắc, đồng xu định sẵn; bỏ lượt; mức thắng 1–6; bảo vật và xu có sẵn; lương khác 2. Ván 0 có bộ bài rỗng (`DrawFailed`), ván 1 có Máy gắp khi đã đủ 6 bảo vật (`ClawFull`) |
| `rng.json` | Giá trị mẫu của máy ngẫu nhiên (`nextUInt`, `next(n)`, `derive`) |

Bộ ván mẫu có đủ mọi loại sự kiện và mọi mã bảng tin, trừ `MiniAllJailed`. Theo luật hiện tại trường hợp đó không xảy ra được: người mở minigame luôn đang không ở tù.

## Một ván

```jsonc
{
  "name": "random_007",
  "botSeed": 123,            // hạt giống máy ngẫu nhiên RIÊNG của bot
  "config": { ... },         // MatchConfig, enum ghi bằng tên
  "start": [ sự kiện ],      // sự kiện sau Start()
  "steps": [
    {
      "p":   { ... },        // Pending: lõi đang chờ ai làm gì (mọi trường)
      "bot": { ... },        // BotBrain.decide(state, p, botRng): gọi đúng một lần mỗi bước
      "bad": [ { "cmd": { ... }, "err": "câu từ chối" } ],   // (có thể không có) lệnh sai, phải bị từ chối, không sinh sự kiện
      "cmd": { ... },        // lệnh thật được gửi (75% theo bot, 25% một lệnh hợp lệ ngẫu nhiên)
      "ev":  [ sự kiện ]     // sự kiện sinh ra sau lệnh đó
    }
  ],
  "afterOver": [ { "cmd": ..., "err": "Ván đã kết thúc." } ],
  "final": { "pending", "round", "turnIndex", "winner", "drawPile", "discardPile", "players": [...] }
}
```

Mỗi sự kiện là một đối tượng có `"type"` bằng tên sự kiện (trùng tên lớp C# trong `Assets/Scripts/Rules/MatchEvents.cs`), các trường còn lại trùng tên field. Riêng `MinigameStarted.type` ghi thành `"minigameType"`.
