# Bộ ván mẫu

Sinh bằng `Tools/RulesGolden/run.ps1 golden` từ bản C# của lõi luật. **Không sửa tay.** Bản TS kiểm bằng `npm test` trong `Server/worker`.

| File | Nội dung |
|---|---|
| `random.json.gz` | 240 ván thường (bộ 88 lá có xáo), 80 ván mỗi loại 2 / 3 / 4 người |
| `scripted.json.gz` | 120 ván kịch bản kiểu màn Hướng dẫn: bộ bài, xúc xắc, đồng xu định sẵn; bỏ lượt; mức thắng 1–6; bảo vật và xu có sẵn; lương khác 2. Ván 0 có bộ bài rỗng (`DrawFailed`), ván 1 có Máy gắp khi đã đủ 6 bảo vật (`ClawFull`) |
| `rng.json` | Giá trị mẫu của máy ngẫu nhiên (`nextUInt`, `next(n)`, `derive`) |
| `catalog.json` | Bảng 35 mẫu thẻ |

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
      "bot": { ... },        // BotBrain.Decide(state, p, botRng): gọi đúng một lần mỗi bước
      "bad": [ { "cmd": { ... }, "err": "câu từ chối" } ],   // (có thể không có) lệnh sai, phải bị từ chối, không sinh sự kiện
      "cmd": { ... },        // lệnh thật được gửi (75% theo bot, 25% một lệnh hợp lệ ngẫu nhiên)
      "ev":  [ sự kiện ]     // sự kiện sinh ra sau lệnh đó
    }
  ],
  "afterOver": [ { "cmd": ..., "err": "Ván đã kết thúc." } ],
  "final": { "pending", "round", "turnIndex", "winner", "drawPile", "discardPile", "players": [...] }
}
```

Mỗi sự kiện là một đối tượng có `"type"` bằng tên lớp C#, các trường còn lại đúng tên field C#. Riêng `MinigameStarted.type` ghi thành `"minigameType"`.
