# Bàn giao phiên sau — Coinpybara (06/12/2026, chiều)

> Viết cho phiên Claude làm tiếp. Cách làm việc với user: memory của dự án (đề xuất → user chốt → làm; hỏi từng câu bằng hộp hỏi;
> giải thích bằng lời thường; chữ trong game NGẮN; lựa chọn tiêu cực luôn BÊN TRÁI; bảng neo đáy cách đáy 26; không commit / deploy
> khi user chưa bảo). Chi tiết thay đổi: `Docs/walkthrough.md` Phụ lục 79–82.

## 1. Trạng thái

- **Chưa commit gì** từ `6fa7aa6` (≈ 360 file đổi / mới). **Chưa deploy máy chủ.**
- Biên dịch kiểm tra Unity (Roslyn) sạch; máy chủ `npm test` 526/526.
- User đã chạy đủ menu Unity sau mọi thay đổi tới 14:40, kể cả **Dựng Canvas UI** (có nối font số ô khay) + Ctrl+S, rồi **đóng Unity**.
- Đã làm xong trong ngày: sửa theo trang soát giao diện (Phụ lục 80); **Cặp bảo vật — Xung khắc & Cộng hưởng** cả máy chủ lẫn Unity +
  **báo vòng mới** (Phụ lục 81); lựa chọn tiêu cực bên trái + căn đáy 26 + chân trang Loading/Đăng nhập theo đường chân chữ (Phụ lục 82);
  bỏ các dòng đếm ở Kho đồ ▸ Xem cả bộ thẻ; màn 10 Hướng dẫn chơi xong là mở Xếp hạng (thắng hay thua); bảng kết quả màn 10 gộp dòng
  mở khoá (hết đè dòng Quýt), bỏ "Lần thử thứ N"; số 1–6 trên ô khay trống.

## 2. Việc còn dở — làm theo thứ tự

> **Cập nhật phiên sau (06/12, ~15:30–16:00) — Phụ lục 83:** 2.1 XONG (user xác nhận lỗi = bảng công bố: nhãn cột mất nền viên →
> thêm IgnoreLayout; cột Đi tù thêm "+"; bảng tin Xung khắc luôn ghi mức phạt "−3 xu"). 2.2 đã chạy phan_tich_ui + ke_luoi trên
> `chup_06-12_soat2`; lệch thật cùng gốc `ShopBuilder.HText` căn Midline → user chốt đổi **Capline** ở hàm dùng chung (đã sửa).
> Biên dịch kiểm tra sạch. **Tiếp theo:** user chạy 12 menu ở Phụ lục 83 + Ctrl+S, đóng Unity → chụp lại TOÀN BỘ (không chỉ `-capOnly M`)
> → phân tích lại, soát căn chữ sau Capline + bảng CẶP BẢO VẬT + gửi user ảnh số ô khay mờ/rõ (2.3).

### 2.1 User báo: "UI Cộng hưởng, Xung khắc bị lỗi" + "sao hiện đè tùm lum lên nhau thế" — CHƯA rõ hết chi tiết
- Đã biết một phần là **lỗi của công cụ chụp**, không phải game: bảng CẶP BẢO VẬT đầu ván chờ người chơi chạm để đóng; `Tap()` của
  CaptureDriver thấy nút bị che thì "bấm thẳng" vào nút dưới → bảng không bao giờ đóng → mọi ảnh ván đấu sau đó bị bảng đè (lượt
  `chup_06-12_soat2`, ảnh 583 trở đi; `nhat_ky_bam.txt` có 45 dòng "BỊ CHE bởi …/PairIntroPanel/Dim"). Bảng chi tiết / kích hoạt / biểu
  ngữ ở ảnh 602–608 cũng chụp chồng lên bảng đó. **Đã sửa CaptureDriver** (chụp `M_CapBaoVat_CongBo` rồi chạm đóng) — chưa chạy lại.
- **Hỏi user** họ thấy lỗi ở đâu (chạy trong Editor hay xem ảnh), xin ảnh. Tự soát thêm các điểm nghi trên ảnh 583, 602–608:
  - hàng nhãn bảng công bố: icon tù dính sát chữ ("🏛XUNG KHẮC · Đi tù"), đường kẻ trang trí hai bên nhãn;
  - cột Xung khắc đi tù không có dấu "+" giữa 2 số (hai cột kia có) — đối chiếu board B01;
  - nghi dấu trừ kép "· −−3 xu" ở nhãn Xung khắc (đọc ảnh gốc 1600×720 để chắc);
  - tên mình bị cắt "Phương 45…" vì nhãn BẠN; số trên khay (bảng chi tiết) đè lên bảng công bố khi cả hai mở.
- **ĐÃ BỎ (user chốt 06/12, cuối phiên):** 6 số trên khay của bảng chi tiết (bàn giao 3.4) — `PairDetailView` + `PairUIBuilder.BuildDetail`
  không còn ô số / chiếu ô khay; chạm một dòng chỉ sáng viền dòng đó. Cần user chạy lại **Dựng Canvas UI** (Gameplay) + Ctrl+S.
  Ghi chú cũ: user hỏi "6 số gì ở trên bàn chơi" (ảnh 602–603): đó là **số trên khay của bảng chi tiết** (bàn giao 3.4) — chỉ hiện khi bảng chi tiết
  mở, 6 ô 46×46 màu theo cặp (xanh Cộng hưởng, đỏ mất xu, tím đi tù; tô đặc = đã có), lệch vào trong sân so với ô khay; chạm một dòng
  thì 2 ô của cặp đó sáng vàng, ô khác mờ. Đã giải thích; nếu user vẫn thấy rối (ô nằm đè lên bảng công bố khi cả hai cùng mở, chữ
  số nhỏ trên nền mờ…) thì đề xuất cách khác (vd chỉ hiện 2 ô của dòng đang chọn) rồi để user chốt.
- Code: `Assets/Editor/PairUIBuilder.cs`, `Assets/Scripts/UI/Pairs/*`, mockup `Docs/xung-khac-mockup/B01…B05` (board tĩnh là chuẩn).
  Đo bằng `ui/*.json` của ảnh chụp, đừng ước lượng.

### 2.2 Chụp + kẻ lưới soát căn thẳng hàng (user yêu cầu)
- Lượt chụp đầy đủ `C:\Unity\Coinpybara_ChupManHinh\chup_06-12_soat2` **đã xong: 730 ảnh** (tới `730_R_ManHinhChinh_MoLai`). CHƯA chạy
  phan_tich_ui / ke_luoi. Phần ván đấu (từ ảnh 583) bị bảng công bố đè (2.1) → chạy lại riêng `-capOnly M` (xem 3.) SAU khi user dựng
  lại Canvas (bỏ số khay).
- Sau khi có ảnh: `node phan_tich_ui.js <thư mục>` rồi `powershell -ExecutionPolicy Bypass -File ke_luoi.ps1 <thư mục>`.
  Công cụ đã nâng cấp 06/12: CaptureDriver ghi `cap` = dải chữ hoa dòng đầu (chân chữ → đỉnh chữ hoa, không tính dấu);
  `phan_tich_ui.js` thêm mục 4b **chu_lech_doc** (chữ lệch dọc trong nút/viên, chỉ báo lệch XUỐNG ≥ 3 px hoặc lên ≥ 8 px vì nút
  FigmaSkin có gờ đáy) và 4c **chan_chu_lech** (hai chữ cùng hàng lệch chân chữ 2–10 px). Đọc bao_cao + xem ảnh lưới, lập danh sách
  chỗ lệch (số đo px + đơn vị canvas + file builder:dòng), **gửi user chốt rồi mới sửa**. Gốc lệch hay gặp: căn `Midline` với chữ có dấu
  (Ể Ỷ Ờ) → đổi sang `Capline` (đã làm ở nhãn độ hiếm, nút XÁC NHẬN MUA / NHẬN ĐƯỢC, link Điều khoản).
- Ảnh "Xem cả bộ thẻ" đủ các trang đã có trong lượt này: `566–570_K_BoSuuTapThe*` — gửi user (họ hỏi để soát thẻ).

### 2.3 Số 1–6 trên ô khay trống — user chọn bản mờ hay rõ
- `Player3DStation` tự tạo chữ (TextMeshPro 3D, phẳng trên mặt ô, đứng thẳng theo camera); ẩn khi có bảo vật. `cellNumberAlpha` mặc
  định 0,45. CaptureDriver chụp `M_SoOKhay_Mo` (0,45) và `M_SoOKhay_Ro` (1,0) trong `-capOnly M` → gửi user chọn → đặt mặc định
  (Player3DStation.cellNumberAlpha; giá trị đã lưu trong scene Gameplay = 0,45 — đổi mặc định thì user chạy lại Dựng Canvas UI hoặc sửa
  thẳng trong Inspector).

### 2.4 Deploy máy chủ (user tự chạy — agent bị chặn quyền deploy)
- Terminal: `cd C:\Unity\Coinpybara\Server\worker` → `npx.cmd wrangler deploy`. Có: RULES_VERSION 3 (Cặp bảo vật, RoundStarted trước
  lương), tên thẻ Huỷ giao dịch / Công tắc tự huỷ / Nghỉ dưỡng, thư người gửi "Capy Cá", màn 10 thua 1 lần là mở, mục /admin "Cặp bảo vật".
- Nếu user từng LƯU mục Phần thưởng trên /admin: chữ thư cũ trên KV thắng bản gốc mới → sửa trên trang.

### 2.5 Commit — chỉ khi user bảo
- Gồm cả `.meta` mới, `Server/golden/*`, `Assets/Resources/Rules/CardCatalog.json`, ảnh `Sprites/UI/Gameplay/Generated/Pair*`,
  `Icon_TuCap / Icon_TiaSet / Icon_HaiVong`, vật liệu `Fonts/Coinpybara SDF - Pair Outline *.mat`. Không đụng `Plugins/Android/FirebaseCrashlytics.androidlib` nếu user không nhắc (có từ trước phiên này).
- Thêm Phụ lục 83 vào walkthrough cho: số ô khay, bảng kết quả màn 10, Kho đồ bỏ dòng đếm, công cụ chụp nâng cấp (nếu chưa có).

## 3. Chạy công cụ chụp (Unity PHẢI đóng)
1. Đồng bộ bản sao, giữ 2 file vá riêng của bản sao (`ServerConfig.CaptureTokenSuffix`, `SafeAreaFitter.SimInsetPx`) và thư mục `_Capture`:
   ```
   $S='C:\Users\acccl\AppData\Local\Temp\claude\s\110992662997\scratchpad\cap_va'   # bản vá; mất thì lấy từ C:\CpTest\cp trước khi đồng bộ
   robocopy C:\Unity\Coinpybara C:\CpTest\cp /MIR /XD .git Temp Logs obj Library node_modules .wrangler _Test _Capture /XF _MatchTestRunner.cs* _CaptureRunner.cs*
   copy $S\ServerConfig.cs → C:\CpTest\cp\Assets\Scripts\Net\ ; copy $S\SafeAreaFitter.cs → C:\CpTest\cp\Assets\Scripts\UI\
   copy C:\Unity\Coinpybara_ChupManHinh\_cong_cu\CaptureDriver.cs → C:\CpTest\cp\Assets\_Capture\
   ```
   (robocopy trả mã 1–3 là thành công. Bản vá ở scratchpad có thể bị dọn: khi đó `git diff --no-index` hai file đó giữa dự án thật và
   bản sao TRƯỚC khi robocopy để giữ lại.)
2. Build: `Unity.exe -batchmode -quit -buildTarget Win64 -projectPath C:\CpTest\cp -executeMethod CaptureRunner.Run -logFile C:\CpTest\capbuildN.log` (≈ 3–5 phút, tìm "[Capture] BUILD Succeeded").
3. Máy chủ trên máy: `cd Server\worker; npm.cmd run dev -- --port 8787 --ip 127.0.0.1` (kiểm `curl http://127.0.0.1:8787/v1/health`).
4. Chạy: `C:\CpTest\capbuild\Coinpybara.exe -screen-width 1600 -screen-height 720 -screen-fullscreen 0 -capOut "<thư mục>" -capInset 70 -serverUrl http://127.0.0.1:8787 [-capOnly M|K|P] -logFile C:\CpTest\capplayerN.log`
   - đầy đủ ≈ 45–60 phút; `-capOnly M` = đăng nhập → HD 1–3 → Chơi với máy 4 người (Cặp bảo vật, biểu ngữ vòng, số ô khay) ≈ 12 phút.
5. Xong: tắt máy chủ dev; báo user mở lại Unity được.

## 4. Bẫy đã gặp trong phiên này
- **Bash tool gộp `\\` thành `\`** kể cả trong heredoc có nháy → chuỗi `\u`, `\n` trong script/JSON viết qua Bash bị hỏng. Viết file bằng
  Write tool, hoặc dùng `String.fromCharCode(92)`.
- Nhiều file C# / TS dùng **CRLF** → sửa bằng Edit tool hoặc `scratchpad/ed.js <file> <spec.json>` (tự đổi xuống dòng).
- **`Assets/Scripts/UI/CoinFlowView.cs` có SẴN** (xu bay giữa các khung, kể cả lương đầu vòng) — suýt bị ghi đè; tạo file mới phải kiểm
  `git ls-files` trước.
- Menu **Dựng Canvas UI** dựng vào scene ĐANG MỞ và **không tự lưu** → mở `Gameplay.unity` làm scene chính, chạy, rồi Ctrl+S.
- `TMP Capline` = chữ hoa nằm giữa ô (không tính dấu); `Baseline` = chân chữ ở giữa ô. Midline căn theo nét cao nhất (tính dấu) nên chữ
  có dấu bị tụt.
- Trợ lý phụ (Sonnet) có thể hết hạn mức giữa chừng → luôn kiểm phần nó làm dở (lần này nó viết PairUIBuilder nhưng CHƯA gọi trong
  CanvasBuilder.Build; đã nối lại).
