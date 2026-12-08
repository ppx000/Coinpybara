using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Ánh cầu vồng của thẻ đang tới (bàn giao Màn chọn màn mục 4): quầng xoay + dải chính + dải chéo, vẽ bằng MỘT shader
    /// (Coinpybara/UI/CardFoil) trên Image nằm GIỮA nền thẻ và nội dung thẻ. Gắn lên Image đó; builder đặt Image.material =
    /// CardFoil.mat (CardFoilAssets.FoilMaterial()).
    /// Chất lượng Vừa/Cao: _T chạy theo giờ thực (unscaled), ánh bám theo độ nghiêng của <see cref="tiltSource"/>.
    /// Chất lượng Thấp: đứng yên ở một khung cố định (dải màu rõ nằm chéo giữa thẻ), không nghiêng.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class CardFoil : MonoBehaviour
    {
        /// <summary>Transform đang nghiêng của thẻ (localEulerAngles: y ±9°, x ±3°) — góc ánh sáng bám theo. Null = coi như thẳng.</summary>
        public Transform tiltSource;

        const string ShaderName = "Coinpybara/UI/CardFoil";
        // Bội chung của các chu kỳ 6 s, 9 s, 14 s — bẻ _T về [0,126) không giật và không mất độ chính xác float sau nhiều giờ.
        const float Wrap = 126f;
        // Pha đóng băng ở Thấp: T = 1,5 s => dải chính đang ở giữa hành trình (ease 0,5): các chặng lục/lam nằm chéo giữa thẻ.
        const float FrozenT = 1.5f;
        const float TiltYDeg = 9f;
        const float TiltXDeg = 3f;

        static readonly int IdT = Shader.PropertyToID("_T");
        static readonly int IdTilt = Shader.PropertyToID("_Tilt");
        static readonly int IdRect = Shader.PropertyToID("_Rect");

        Graphic graphic;
        Material source;
        Material inst;
        float time;
        bool moves;

        void OnEnable()
        {
            graphic = GetComponent<Graphic>();
            if (inst == null)
            {
                source = graphic.material;
                if (source == null || source.shader == null || source.shader.name != ShaderName)
                {
                    Debug.LogError("[CardFoil] Image '" + name + "' chưa gán material dùng shader " + ShaderName +
                                   " (chạy lại builder: CardFoilAssets.FoilMaterial()).", this);
                    enabled = false;
                    return;
                }
                inst = new Material(source) { name = source.name + " (bản chạy)", hideFlags = HideFlags.HideAndDontSave };
                graphic.material = inst;
            }
            moves = MotionLevel.CardsMove;
            MotionLevel.Changed += OnMotionChanged;
        }

        void OnDisable()
        {
            MotionLevel.Changed -= OnMotionChanged;
        }

        void OnDestroy()
        {
            if (inst == null) return;
            if (graphic != null && graphic.material == inst) graphic.material = source;
            Destroy(inst);
            inst = null;
        }

        void OnMotionChanged()
        {
            moves = MotionLevel.CardsMove;
        }

        void LateUpdate()
        {
            if (inst == null || graphic == null) return;

            if (moves) time = (time + Time.unscaledDeltaTime) % Wrap;
            float t = moves ? time : FrozenT;

            Vector2 tilt = Vector2.zero;
            if (moves && tiltSource != null)
            {
                Vector3 e = tiltSource.localEulerAngles;
                tilt.x = Mathf.Clamp(Mathf.DeltaAngle(0f, e.y) / TiltYDeg, -1f, 1f);
                tilt.y = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x) / TiltXDeg, -1f, 1f);
            }

            Apply(inst, t, tilt);
            // Dưới Mask / RectMask2D, Unity vẽ bằng bản sao material có stencil (materialForRendering) — bản sao đó
            // chỉ chép thuộc tính lúc tạo, nên phải đặt _T / _Tilt lên cả nó mỗi khung.
            Material rendering = graphic.materialForRendering;
            if (rendering != null && rendering != inst) Apply(rendering, t, tilt);
        }

        void Apply(Material m, float t, Vector2 tilt)
        {
            Rect r = ((RectTransform)transform).rect;
            m.SetFloat(IdT, t);
            m.SetVector(IdTilt, new Vector4(tilt.x, tilt.y, 0f, 0f));
            m.SetVector(IdRect, new Vector4(r.x, r.y, r.width, r.height));
        }
    }
}
