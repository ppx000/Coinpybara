using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Vệt sáng quét mỏng của thẻ đang tới (bàn giao mục 4.2, lớp trên cùng — nằm TRÊN nội dung thẻ), shader Coinpybara/UI/CardSheen.
    /// Gắn lên Image phủ kín thẻ (trong vùng cắt bo góc của thẻ); builder đặt Image.material = CardSheen.mat (CardFoilAssets.SheenMaterial()).
    /// Chất lượng Vừa/Cao: _T chạy theo giờ thực (unscaled). Chất lượng Thấp: ẩn hẳn (_Strength = 0).
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class CardSheen : MonoBehaviour
    {
        const string ShaderName = "Coinpybara/UI/CardSheen";
        // Bội của chu kỳ 6 s — bẻ _T để không mất độ chính xác float sau nhiều giờ (cùng giá trị với CardFoil).
        const float Wrap = 126f;

        static readonly int IdT = Shader.PropertyToID("_T");
        static readonly int IdStrength = Shader.PropertyToID("_Strength");
        static readonly int IdRect = Shader.PropertyToID("_Rect");

        Graphic graphic;
        Material source;
        Material inst;
        float baseStrength = 1f;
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
                    Debug.LogError("[CardSheen] Image '" + name + "' chưa gán material dùng shader " + ShaderName +
                                   " (chạy lại builder: CardFoilAssets.SheenMaterial()).", this);
                    enabled = false;
                    return;
                }
                inst = new Material(source) { name = source.name + " (bản chạy)", hideFlags = HideFlags.HideAndDontSave };
                baseStrength = source.GetFloat(IdStrength);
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
            float strength = moves ? baseStrength : 0f;

            Apply(inst, strength);
            // Dưới Mask / RectMask2D Unity vẽ bằng bản sao có stencil (materialForRendering), chỉ chép thuộc tính lúc tạo.
            Material rendering = graphic.materialForRendering;
            if (rendering != null && rendering != inst) Apply(rendering, strength);
        }

        void Apply(Material m, float strength)
        {
            Rect r = ((RectTransform)transform).rect;
            m.SetFloat(IdT, time);
            m.SetFloat(IdStrength, strength);
            m.SetVector(IdRect, new Vector4(r.x, r.y, r.width, r.height));
        }
    }
}
