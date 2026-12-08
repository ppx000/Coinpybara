using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Cards;

namespace Coinpybara.Player
{
    /// <summary>
    /// Quản lý khu vực 3D của người chơi trên bàn cờ:
    /// - Khay bảo vật cong 6 ô: khi thu thập được Bảo vật 1->6, tượng Capybara hiện lên trong ô
    ///   tương ứng (kèm hiệu ứng pop nảy) và ô đó sáng màu vàng kim.
    /// - Khi tới lượt người chơi này, mô hình nhân vật và khay bảo vật của họ sáng lên.
    /// </summary>
    public class Player3DStation : MonoBehaviour
    {
        [Header("Player Configuration")]
        [Tooltip("ID của người chơi: 0 = Bạn (Capy Cam), 1 = Bot 1, 2 = Bot 2, 3 = Bot 3")]
        public int targetPlayerId = 0;

        [Tooltip("Mô hình/Token 3D đại diện cho người chơi tại trạm này (Capsule/Cylinder)")]
        public GameObject playerModel;

        [Header("6 Capybara Statues (1 to 6)")]
        [Tooltip("Kéo 6 GameObject tượng Capybara trong 6 ô khay vào danh sách này (Index 0 = Bảo vật 1, ..., Index 5 = Bảo vật 6)")]
        public List<GameObject> relicStatues = new List<GameObject>();

        [Header("Mo hinh tuong")]
        [Tooltip("Thu vien mo hinh. Moi bao vat nhan duoc se boc ngau nhien 1 con, khong trung voi cac tuong khac trong khay nay.")]
        public RelicModelLibrary modelLibrary;

        [Header("6 O Khay (tuy chon)")]
        [Tooltip("Keo Renderer cua 6 o khay vao day de o sang len khi nhan bao vat. De trong cung duoc - tuong van hien binh thuong.")]
        public List<Renderer> relicCells = new List<Renderer>();

        // Ô trống cũng mang màu ghế, chỉ pha tối đi (user chốt 04/11/2026, sân đá): nhìn khay là biết của ai,
        // mà ô đã có bảo vật vẫn sáng rõ hơn ô trống. Tên mới để bỏ màu nâu cố định cũ đã lưu trong scene.
        [Tooltip("O khay khi CHUA co bao vat: mau nguoi choi pha voi mau toi nay...")]
        public Color cellEmptyShadeColor = new Color(0.16f, 0.14f, 0.12f);

        [Tooltip("...theo ty le nay (0 = mau nguoi choi nguyen ven, 1 = toi han)")]
        [Range(0f, 1f)] public float cellEmptyShade = 0.6f;

        // Ô ĐÃ CÓ bảo vật mang màu của chính người chơi (PlayerController.playerColor), còn lúc
        // vừa trúng ô mới thì loé màu đó pha sáng thêm — không còn ô màu nào phải chỉnh tay.
        [Header("O khay nhap nhay khi tung trung so do")]
        [Tooltip("Pha bao nhieu phan tram trang vao mau nguoi choi khi loe len luc trung o MOI")]
        [Range(0f, 1f)] public float cellHitWhiten = 0.55f;

        // Tên mới (không phải cellMissColor) để bỏ giá trị đỏ cũ đã lưu trong scene — màu đỏ
        // trùng với người chơi đỏ, nhìn không ra là trúng hay hụt.
        [Tooltip("Mau loe len khi do trung o DA CO roi (hut) - xam toi de khong lan voi mau nguoi choi nao")]
        public Color cellMissFlashColor = new Color(0.12f, 0.12f, 0.13f);

        [Tooltip("Loe bao lau")]
        public float cellFlashDuration = 0.9f;

        [Tooltip("Loe may nhip trong khoang thoi gian tren")]
        public int cellFlashPulses = 3;

        // Tới lượt thì CHỈ khay sáng lên, pha màu của chính người chơi (không còn màu vàng cố định).
        // Con capy đứng yên màu, không nhấp nháy.
        [Header("Sang len khi toi luot nguoi nay")]
        [Tooltip("Renderer cua thanh khay bao vat. De trong cung duoc.")]
        public Renderer trayRenderer;

        [Tooltip("TAT CA renderer cua khay (6 de o). Chi gan mot cai vao Tray Renderer thi " +
                 "toi luot chi sang len DUNG MOT O, trong rat ky.")]
        public List<Renderer> trayRenderers = new List<Renderer>();

        [Tooltip("Pha bao nhieu phan tram mau nguoi choi vao khay (0 = tat hieu ung sang)")]
        [Range(0f, 1f)] public float activeTurnStrength = 0.55f;

        [Tooltip("Nhip tho cua anh sang, 0 = sang deu khong nhap nhay")]
        public float activeTurnPulseSpeed = 2.2f;

        [Header("Animation Settings")]
        public bool animateOnAcquire = true;
        public float popDuration = 0.35f;

        [Header("Mat bao vat")]
        [Tooltip("Tuong rung + nhay do bao lau truoc khi vo")]
        public float breakShakeSeconds = 0.45f;
        [Tooltip("Rung manh bao nhieu (don vi world)")]
        public float breakShakeAmount = 0.06f;
        [Tooltip("Co lai roi bien mat trong bao lau")]
        public float breakShrinkSeconds = 0.22f;
        [Tooltip("Mau nhay len luc sap vo")]
        public Color breakFlashColor = new Color(1f, 0.25f, 0.2f);

        [Header("Bi cuop: tuong bay sang khay nguoi cuop")]
        public float stealFlightSeconds = 0.9f;
        [Tooltip("Duong bay vong len cao bao nhieu (don vi world)")]
        public float stealArcHeight = 3f;

        [Header("Kiem tra hinh anh")]
        [Tooltip("Bat len thi Play la hien ca 6 tuong ngay (moi con mot mo hinh khac nhau), khong can tung trung. " +
                 "Chi de xem thu - o khay van sang/toi theo bao vat that. Chon ca 4 station roi tick mot lan cho nhanh.")]
        public bool previewAllStatues = false;

        private PlayerController boundPlayer;
        private List<Vector3> originalScales = new List<Vector3>();

        // Mô hình đang đứng trong từng ô: prefab (để so trùng) và bản sinh ra (để xoá khi mất).
        private readonly GameObject[] slotModelPrefab = new GameObject[6];
        private readonly GameObject[] slotModelInstance = new GameObject[6];
        private readonly List<GameObject> modelsInUse = new List<GameObject>();

        /// <summary>
        /// Bảo vật đang được chuyển từ tay người này sang người khác (thẻ Cướp kho bạc).
        /// Người mất ghi mô hình của mình vào đây, người nhận lấy ra dùng nếu khay mình chưa có con đó.
        /// Chỉ có giá trị trong đúng frame gọi PrepareRelicTransfer — quá frame là coi như bỏ.
        /// </summary>
        private struct RelicHandOff
        {
            public int fromPlayerId, relic, frame;
            public GameObject model;

            /// <summary>Chính con tượng của người mất, đã tách khỏi khay — người cướp nhận về để cho bay sang.</summary>
            public GameObject flying;
        }
        private static RelicHandOff handOff = new RelicHandOff { frame = -1 };

        /// <summary>
        /// Gọi NGAY TRƯỚC cặp RemoveRelic (người mất) → AddRelic (người nhận), trong cùng một frame,
        /// để tượng mang nguyên mô hình sang tay người nhận thay vì bốc con mới.
        /// </summary>
        public static void PrepareRelicTransfer(int fromPlayerId, int relicNumber1To6)
        {
            handOff = new RelicHandOff
            {
                fromPlayerId = fromPlayerId,
                relic = relicNumber1To6,
                frame = Time.frameCount,
                model = null
            };
        }

        private bool isActiveTurn;
        private readonly List<Renderer> highlightRenderers = new List<Renderer>();
        private readonly List<Color> highlightBaseColors = new List<Color>();

        // Ai đang tới lượt theo nhịp đi bình thường; tiêu điểm tạm nằm ở TurnSpotlight.
        private int baseTurnId = -1;
        private Coroutine cellFlashRoutine;

        /// <summary>Tất cả trạm đang sống — để lá bài biết bay về phía ai khi được mua.</summary>
        private static readonly List<Player3DStation> stations = new List<Player3DStation>();

        public static Player3DStation Find(int playerId)
        {
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i] != null && stations[i].targetPlayerId == playerId) return stations[i];
            }
            return null;
        }

        /// <summary>Chỗ mà lá bài mua được nên bay về — mô hình nhân vật, hoặc chính trạm.</summary>
        public Transform HomeAnchor => (playerModel != null) ? playerModel.transform : transform;

        private void Awake()
        {
            if (!stations.Contains(this)) stations.Add(this);
            CacheHighlightRenderers();

            // Cache original scales
            for (int i = 0; i < relicStatues.Count; i++)
            {
                if (relicStatues[i] != null)
                {
                    originalScales.Add(relicStatues[i].transform.localScale);
                    // Ẩn hết lúc đầu; Bind() mới bật lên (kể cả chế độ xem trước) và gắn mô hình.
                    relicStatues[i].SetActive(false);
                }
                else
                {
                    originalScales.Add(Vector3.one);
                }
            }
        }

        private void Start()
        {
            SubscribeToMatch();

            // Nếu game đã khởi tạo sẵn player từ trước
            if (GameManager.Instance != null)
            {
                var player = GameManager.Instance.GetPlayerById(targetPlayerId);
                if (player != null)
                {
                    Bind(player);
                }
            }
        }

        private void SubscribeToMatch()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;

            TurnSpotlight.OnChanged -= ApplySpotlight;
            TurnSpotlight.OnChanged += ApplySpotlight;
        }

        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            switch (e)
            {
                case PlayersReady r: HandlePlayersSetup(r.players); break;
                // Ngoài phiên đấu giá: sáng theo người đang tới lượt rút bài.
                case Coinpybara.Rules.TurnStarted t: baseTurnId = t.player; ApplySpotlight(); break;
                // Trong phiên đấu giá: sáng theo người đang tới lượt đặt giá.
                case Coinpybara.Rules.BidderTurn b: baseTurnId = b.player; ApplySpotlight(); break;
                case Coinpybara.Rules.AuctionWon _:
                case Coinpybara.Rules.AuctionCancelled _:
                    RestoreTurnHighlight();
                    break;
                // Ô khay loé lên đúng con số vừa tung — kể cả khi tung hụt, để người chơi thấy
                // rõ mình vừa trượt ô nào. OnRelicChanged chỉ bắn khi TRÚNG nên không đủ.
                case Coinpybara.Rules.RelicRollResult r:
                    if (r.player == targetPlayerId) FlashCell(r.value, r.isNew);
                    break;
            }
        }

        private static int Id(PlayerController p) => (p != null) ? p.playerId : -1;

        private void RestoreTurnHighlight()
        {
            baseTurnId = Id((GameManager.Instance != null) ? GameManager.Instance.CurrentPlayer : null);
            ApplySpotlight();
        }

        private void ApplySpotlight()
        {
            int lit = TurnSpotlight.HasFocus ? TurnSpotlight.CurrentId : baseTurnId;
            SetActiveTurn(lit == targetPlayerId);
        }

        private void OnDestroy()
        {
            stations.Remove(this);
            TurnSpotlight.OnChanged -= ApplySpotlight;
            MatchFeed.OnEvent -= HandleEvent;

            if (boundPlayer != null)
            {
                boundPlayer.OnRelicChanged -= HandleRelicChanged;
            }
        }

        private void HandlePlayersSetup(List<PlayerController> players)
        {
            if (players == null) return;
            var player = players.Find(p => p.playerId == targetPlayerId);
            if (player != null)
            {
                Bind(player);
            }
        }

        public void Bind(PlayerController player)
        {
            if (boundPlayer != null)
            {
                boundPlayer.OnRelicChanged -= HandleRelicChanged;
            }

            boundPlayer = player;
            boundPlayer.OnRelicChanged += HandleRelicChanged;

            // Đồng bộ trạng thái hiện tại
            for (int i = 1; i <= 6; i++)
            {
                SetStatueState(i, boundPlayer.HasRelic(i), playAnim: false);
            }
        }

        private void HandleRelicChanged(int relicNumber1To6, bool isAcquired)
        {
            SetStatueState(relicNumber1To6, isAcquired, playAnim: animateOnAcquire);
        }

        private void SetStatueState(int relicNumber1To6, bool isAcquired, bool playAnim)
        {
            int index = relicNumber1To6 - 1;
            if (index < 0) return;

            var statue = (index < relicStatues.Count) ? relicStatues[index] : null;
            bool canAnimate = playAnim && !previewAllStatues && gameObject.activeInHierarchy && statue != null;

            // Mất bảo vật có hoạt ảnh: bị cướp thì tượng bay đi, bị phá thì rung rồi vỡ.
            // Ô khay giữ màu cho tới khi tượng vỡ xong — tắt ngay thì lộ kết quả trước hoạt ảnh.
            if (!isAcquired && canAnimate && statue.activeSelf && slotModelInstance[index] != null)
            {
                if (IsBeingStolen(index)) SendFlying(index, statue);
                else StartCoroutine(BreakRoutine(index, statue));
                return;
            }

            SetCellState(index, isAcquired);
            if (statue == null) return;

            // Mất bảo vật thì trả mô hình lại — và nếu đang bị cướp thì gửi nó sang người cướp.
            if (!isAcquired) ReleaseModel(index);

            if (isAcquired || previewAllStatues)
            {
                AssignModel(index, statue);
                statue.SetActive(true);

                // Tượng cướp được đang bay tới: chờ nó đáp xuống rồi mới nảy lên.
                var flying = isAcquired && canAnimate ? TakeFlying(index) : null;
                if (flying != null)
                {
                    StartCoroutine(FlyInRoutine(index, statue, flying));
                }
                else if (isAcquired && canAnimate)
                {
                    StopCoroutine(PopRoutine(statue.transform, originalScales[index]));
                    StartCoroutine(PopRoutine(statue.transform, originalScales[index]));
                }
                else
                {
                    statue.transform.localScale = originalScales[index];
                }
            }
            else
            {
                statue.SetActive(false);
            }
        }

        // ============================================================
        //  MAT BAO VAT: VO / BI CUOP BAY DI
        // ============================================================

        private bool IsBeingStolen(int index) =>
            handOff.frame == Time.frameCount && handOff.fromPlayerId == targetPlayerId && handOff.relic == index + 1;

        /// <summary>
        /// Tách con tượng khỏi khay mình, gửi vào handOff để người cướp (AddRelic ngay sau, cùng frame)
        /// nhận lấy và cho bay về khay họ. Không ai nhận thì frame sau tự xoá.
        /// </summary>
        private void SendFlying(int index, GameObject statue)
        {
            var inst = slotModelInstance[index];
            handOff.model = slotModelPrefab[index];
            handOff.flying = inst;
            inst.transform.SetParent(null, true);   // giữ nguyên chỗ đứng và cỡ trên sân

            slotModelInstance[index] = null;
            slotModelPrefab[index] = null;
            statue.SetActive(false);
            SetCellState(index, false);

            StartCoroutine(DestroyIfUnclaimed(inst));
        }

        private static IEnumerator DestroyIfUnclaimed(GameObject inst)
        {
            yield return null;
            if (handOff.flying == inst)
            {
                // Người cướp đã có bảo vật số này rồi (AddRelic trả false) — bảo vật coi như mất trắng.
                handOff.flying = null;
                if (inst != null)
                {
                    Effects.ArenaFx.RelicBreak(inst.transform.position);
                    Destroy(inst);
                }
            }
        }

        private GameObject TakeFlying(int index)
        {
            if (handOff.frame != Time.frameCount || handOff.relic != index + 1
                || handOff.fromPlayerId == targetPlayerId || handOff.flying == null)
                return null;

            var f = handOff.flying;
            handOff.flying = null;
            return f;
        }

        /// <summary>
        /// Tượng của người bị cướp bay vòng cung sang ô này, xoay tròn. Đáp xuống thì loé sáng, con tượng
        /// của khay mình mới nảy lên (có thể là mô hình khác nếu khay mình đã có con đó — luật không trùng).
        /// </summary>
        private IEnumerator FlyInRoutine(int index, GameObject statue, GameObject flying)
        {
            PresentationGate.Acquire();
            var st = statue.transform;
            try
            {
                // Đo điểm đáp khi tượng còn đủ cỡ, rồi mới thu về 0 để giấu cho tới lúc đáp.
                st.localScale = originalScales[index];
                Vector3 to = (slotModelInstance[index] != null) ? slotModelInstance[index].transform.position : st.position;
                st.localScale = Vector3.zero;

                var ft = flying.transform;
                Vector3 from = ft.position;
                Quaternion rot0 = ft.rotation;
                Vector3 scale0 = ft.localScale;
                Vector3 ctrl = (from + to) * 0.5f + Vector3.up * stealArcHeight;

                float t = 0f;
                while (t < stealFlightSeconds && flying != null)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / stealFlightSeconds);
                    float e = k * k * (3f - 2f * k);
                    float u = 1f - e;
                    ft.position = u * u * from + 2f * u * e * ctrl + e * e * to;
                    ft.rotation = Quaternion.AngleAxis(720f * e, Vector3.up) * rot0;
                    ft.localScale = scale0 * (1f + 0.35f * Mathf.Sin(k * Mathf.PI));
                    yield return null;
                }

                Effects.ArenaFx.RelicArrive(to);
            }
            finally
            {
                if (flying != null) Destroy(flying);
                PresentationGate.Release();
            }

            if (boundPlayer != null && boundPlayer.HasRelic(index + 1) && statue.activeSelf)
                yield return PopRoutine(st, originalScales[index]);
            else
                st.localScale = originalScales[index];
        }

        /// <summary>Tượng rung, nháy đỏ, co lại và vỡ thành khói. Xong mới tắt ô khay.</summary>
        private IEnumerator BreakRoutine(int index, GameObject statue)
        {
            PresentationGate.Acquire();
            var st = statue.transform;
            Vector3 basePos = st.localPosition;
            Vector3 baseScale = originalScales[index];
            var inst = slotModelInstance[index];

            // Tách khỏi sổ sách ngay: ô này đã trống về mặt dữ liệu, lỡ có ai trả lại bảo vật giữa chừng
            // thì AssignModel bốc con mới, không đụng con đang vỡ.
            slotModelInstance[index] = null;
            slotModelPrefab[index] = null;

            var renderers = inst.GetComponentsInChildren<Renderer>();
            var block = new MaterialPropertyBlock();
            try
            {
                float t = 0f;
                while (t < breakShakeSeconds && inst != null)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / breakShakeSeconds);
                    st.localPosition = basePos + Random.insideUnitSphere * breakShakeAmount * (0.4f + k);

                    // Nháy đỏ 3 nhịp, đậm dần.
                    float flash = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * (0.4f + 0.6f * k);
                    SetTint(renderers, block, Color.Lerp(Color.white, breakFlashColor, flash));
                    yield return null;
                }
                st.localPosition = basePos;

                Effects.ArenaFx.RelicBreak(inst != null ? inst.transform.position : st.position);

                t = 0f;
                while (t < breakShrinkSeconds)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / breakShrinkSeconds);
                    // Bẹp xuống trước rồi mới biến mất — như bị đập.
                    st.localScale = new Vector3(baseScale.x * (1f + 0.4f * k), baseScale.y * (1f - k), baseScale.z * (1f + 0.4f * k)) * (1f - k * k);
                    yield return null;
                }
            }
            finally
            {
                st.localPosition = basePos;
                if (inst != null) Destroy(inst);

                // Bị trả lại bảo vật giữa lúc đang vỡ (hiếm) thì để yên cho con mới.
                bool backAgain = boundPlayer != null && boundPlayer.HasRelic(index + 1);
                if (!backAgain)
                {
                    statue.SetActive(false);
                    st.localScale = baseScale;
                }
                SetCellState(index, backAgain);
                PresentationGate.Release();
            }
        }

        private static void SetTint(Renderer[] renderers, MaterialPropertyBlock block, Color c)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);   // URP Lit
                block.SetColor("_Color", c);       // Built-in / shader khác
                r.SetPropertyBlock(block);
            }
        }

        // ============================================================
        //  MO HINH TUONG
        // ============================================================

        /// <summary>
        /// Gắn mô hình cho ô <paramref name="index"/> nếu ô đó chưa có: ưu tiên mô hình vừa được
        /// chuyển sang (bị cướp), còn không thì bốc ngẫu nhiên một con chưa có trong khay này.
        /// </summary>
        private void AssignModel(int index, GameObject statue)
        {
            if (slotModelInstance[index] != null || modelLibrary == null) return;

            modelsInUse.Clear();
            for (int i = 0; i < slotModelPrefab.Length; i++)
            {
                if (i != index && slotModelPrefab[i] != null) modelsInUse.Add(slotModelPrefab[i]);
            }

            var pick = TakeHandOff(index, modelsInUse);
            if (pick == null) pick = modelLibrary.PickRandom(modelsInUse);
            if (pick == null) return;

            // Mô hình đứng dưới Hover để ăn theo độ cao, góc nghiêng và vòng xoay của RelicStatueFloat.
            var hover = statue.GetComponentInChildren<RelicStatueFloat>(true);
            var mount = (hover != null) ? hover.transform : statue.transform;

            slotModelInstance[index] = Instantiate(pick, mount, false);
            slotModelPrefab[index] = pick;
        }

        private void ReleaseModel(int index)
        {
            if (handOff.frame == Time.frameCount && handOff.fromPlayerId == targetPlayerId
                && handOff.relic == index + 1)
            {
                handOff.model = slotModelPrefab[index];
            }

            if (slotModelInstance[index] != null) Destroy(slotModelInstance[index]);
            slotModelInstance[index] = null;
            slotModelPrefab[index] = null;
        }

        /// <summary>
        /// Lấy mô hình đang được chuyển sang cho đúng bảo vật này. Khay mình đã có con đó rồi thì
        /// bỏ qua (trả null) để bốc con khác — giữ luật không trùng trong một khay.
        /// </summary>
        private GameObject TakeHandOff(int index, List<GameObject> inUse)
        {
            if (handOff.frame != Time.frameCount || handOff.relic != index + 1
                || handOff.fromPlayerId == targetPlayerId || handOff.model == null)
                return null;

            var model = handOff.model;
            handOff.model = null;   // chỉ một người được nhận
            return inUse.Contains(model) ? null : model;
        }

        // ============================================================
        //  O KHAY BAO VAT
        // ============================================================

        private void SetCellState(int index, bool isAcquired)
        {
            if (relicCells == null || index < 0 || index >= relicCells.Count) return;

            var cell = relicCells[index];
            if (cell == null) return;

            cell.material.color = isAcquired ? OwnerColor : EmptyCellColor;
            EnsureCellNumbers();
            if (index < cellNumbers.Length && cellNumbers[index] != null) cellNumbers[index].gameObject.SetActive(!isAcquired);
        }

        // ---------- Số 1–6 trên ô khay CHƯA có bảo vật (user chốt 06/12/2026: nhìn khay là biết còn thiếu số nào) ----------

        [Header("So tren o khay trong")]
        [Tooltip("Font so 1-6 tren o khay chua co bao vat — Coinpybara ▸ Dựng Canvas UI tu noi (Coinpybara SDF)")]
        public TMPro.TMP_FontAsset cellNumberFont;

        [Tooltip("Do dac cua so (1 = trang ro, nho hon = mo)")]
        [Range(0f, 1f)] public float cellNumberAlpha = 0.45f;

        [Tooltip("Khung chu so so voi canh o khay (Baloo dong cao 1,6 em nen so cao ~ nua khung)")]
        [Range(0.3f, 1.2f)] public float cellNumberSize = 0.9f;

        private TMPro.TextMeshPro[] cellNumbers;

        /// <summary>Tạo một lần: chữ số nằm phẳng trên mặt ô, xoay cho đứng thẳng theo hướng camera nhìn xuống bàn.</summary>
        private void EnsureCellNumbers()
        {
            if (cellNumbers != null) return;
            cellNumbers = new TMPro.TextMeshPro[relicCells != null ? relicCells.Count : 0];
            if (cellNumbers.Length == 0) return;
            if (cellNumberFont == null)
            {
                Debug.LogError($"[Player3DStation] Ghế {targetPlayerId}: chưa nối font số ô khay (cellNumberFont) — chạy Coinpybara ▸ Dựng Canvas UI.");
                return;
            }
            var cam = Camera.main;
            Vector3 away = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) : Vector3.forward;
            if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
            var rot = Quaternion.LookRotation(Vector3.down, away.normalized);   // mặt chữ ngửa lên trời, đầu chữ quay ra xa camera

            for (int i = 0; i < cellNumbers.Length; i++)
            {
                var cell = relicCells[i];
                if (cell == null) continue;
                var b = cell.bounds;
                float side = Mathf.Min(b.size.x, b.size.z) * cellNumberSize;
                var go = new GameObject($"SoO_{i + 1}");
                go.transform.SetParent(transform, true);
                go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y + 0.004f, b.center.z), rot);
                var t = go.AddComponent<TMPro.TextMeshPro>();
                t.font = cellNumberFont;
                t.text = (i + 1).ToString();
                t.alignment = TMPro.TextAlignmentOptions.Center;
                t.enableWordWrapping = false;
                t.rectTransform.sizeDelta = new Vector2(side, side);
                t.enableAutoSizing = true;
                t.fontSizeMin = 0.1f;
                t.fontSizeMax = 200f;
                t.fontStyle = TMPro.FontStyles.Bold;
                t.raycastTarget = false;
                cellNumbers[i] = t;
            }
            SetCellNumberAlpha(cellNumberAlpha);
        }

        /// <summary>Đổi độ đậm của số ô khay lúc chạy (công cụ chụp so bản mờ / bản rõ).</summary>
        public void SetCellNumberAlpha(float alpha)
        {
            cellNumberAlpha = Mathf.Clamp01(alpha);
            if (cellNumbers == null) return;
            foreach (var t in cellNumbers)
                if (t != null) t.color = new Color(1f, 1f, 1f, cellNumberAlpha);
        }

        /// <summary>Màu của người giữ khay này — lấy từ người chơi thật, chưa bind thì từ bảng màu.</summary>
        private Color OwnerColor => (boundPlayer != null) ? boundPlayer.playerColor : PlayerPalette.Get(targetPlayerId);

        private Color EmptyCellColor => Color.Lerp(OwnerColor, cellEmptyShadeColor, cellEmptyShade);

        /// <summary>
        /// Loé ô ứng với con số vừa tung được. Gọi SAU khi cục xúc xắc đã dừng — nếu không thì
        /// ô sáng lên trước cả lúc người chơi kịp đọc mặt xúc xắc, coi như lộ kết quả trước.
        /// </summary>
        public void FlashCell(int relicNumber1To6, bool isNew)
        {
            int index = relicNumber1To6 - 1;
            if (relicCells == null || index < 0 || index >= relicCells.Count) return;
            if (relicCells[index] == null || !gameObject.activeInHierarchy) return;

            if (cellFlashRoutine != null) StopCoroutine(cellFlashRoutine);
            cellFlashRoutine = StartCoroutine(FlashCellRoutine(index, isNew));
        }

        private IEnumerator FlashCellRoutine(int index, bool isNew)
        {
            var cell = relicCells[index];
            Color flash = isNew ? Color.Lerp(OwnerColor, Color.white, cellHitWhiten) : cellMissFlashColor;

            float elapsed = 0f;
            while (elapsed < cellFlashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / cellFlashDuration);

                // Nhấp nháy rồi tắt dần, nên nhìn ra ngay ô nào vừa được gọi tên.
                float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * cellFlashPulses)) * (1f - t);
                cell.material.color = Color.Lerp(RestingCellColor(index), flash, pulse);
                yield return null;
            }

            cell.material.color = RestingCellColor(index);
            cellFlashRoutine = null;
        }

        private Color RestingCellColor(int index)
        {
            bool filled = boundPlayer != null && boundPlayer.HasRelic(index + 1);
            return filled ? OwnerColor : EmptyCellColor;
        }

        // ============================================================
        //  SANG LEN KHI TOI LUOT
        // ============================================================

        private void CacheHighlightRenderers()
        {
            highlightRenderers.Clear();
            highlightBaseColors.Clear();

            if (trayRenderer != null)
            {
                highlightRenderers.Add(trayRenderer);
                highlightBaseColors.Add(trayRenderer.material.color);
            }

            // Cả khay cùng sáng, không phải mỗi một ô.
            if (trayRenderers != null)
            {
                foreach (var r in trayRenderers)
                {
                    if (r == null || r == trayRenderer) continue;
                    highlightRenderers.Add(r);
                    highlightBaseColors.Add(r.material.color);
                }
            }
        }

        /// <summary>Bật/tắt hiệu ứng sáng báo "đang tới lượt người này".</summary>
        public void SetActiveTurn(bool active)
        {
            isActiveTurn = active;
            if (!active) ApplyHighlight(0f);
        }

        private void Update()
        {
            if (!isActiveTurn || highlightRenderers.Count == 0) return;

            float t = activeTurnStrength;
            if (activeTurnPulseSpeed > 0f)
            {
                // Tho nhe quanh muc activeTurnStrength thay vi nhay tat/bat
                t *= 0.72f + 0.28f * Mathf.Sin(Time.time * activeTurnPulseSpeed);
            }
            ApplyHighlight(t);
        }

        private void ApplyHighlight(float t)
        {
            Color tint = OwnerColor;
            for (int i = 0; i < highlightRenderers.Count; i++)
            {
                var r = highlightRenderers[i];
                if (r == null) continue;
                r.material.color = Color.Lerp(highlightBaseColors[i], tint, t);
            }
        }

        private IEnumerator PopRoutine(Transform target, Vector3 targetScale)
        {
            float elapsed = 0f;
            target.localScale = Vector3.zero;

            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popDuration;
                // Elastic bounce ease out
                float scaleMultiplier = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
                if (t > 0.8f)
                {
                    scaleMultiplier = Mathf.Lerp(1.15f, 1.0f, (t - 0.8f) / 0.2f);
                }
                target.localScale = targetScale * scaleMultiplier;
                yield return null;
            }

            target.localScale = targetScale;
        }
    }
}
