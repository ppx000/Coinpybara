using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Tượng bảo vật lơ lửng: nghiêng sẵn một góc rồi xoay đều quanh trục ĐỨNG CỦA WORLD.
    ///
    /// Gắn trên object "Hover" trong prefab Relic_Statue — tầng nằm giữa gốc tượng (pivot dưới chân,
    /// nơi Player3DStation bật/tắt và làm hiệu ứng nảy) và model. Tâm model trùng gốc Hover nên
    /// tượng quay tại chỗ, không lắc vòng như con lắc. Độ cao lơ lửng chính là Position Y của Hover.
    ///
    /// Gán rotation theo world chứ không theo local, nên station nằm cạnh nào thì tượng cũng
    /// quay quanh trục thẳng đứng thật. Chỉ chạy lúc Play; tượng còn ẩn thì Update không chạy.
    /// </summary>
    public class RelicStatueFloat : MonoBehaviour
    {
        [Tooltip("Goc nghieng sang ben (do), quanh truc Z cua tuong")]
        public float tiltAngle = 20f;

        [Tooltip("Toc do xoay quanh truc dung (do/giay). Am = xoay nguoc chieu")]
        public float spinSpeed = 60f;

        [Tooltip("Moi tuong bat dau o mot goc ngau nhien, de khay 6 con khong quay nhu dan dong dien")]
        public bool randomStartAngle = true;

        private float angle;

        private void OnEnable()
        {
            angle = randomStartAngle ? Random.Range(0f, 360f) : 0f;
            Apply();   // gán ngay, để frame đầu tiên hiện lên không bị đứng thẳng rồi mới giật nghiêng
        }

        private void Update()
        {
            angle = Mathf.Repeat(angle + spinSpeed * Time.deltaTime, 360f);
            Apply();
        }

        private void Apply()
        {
            // Nghiêng trước (trong hệ của tượng), rồi mới xoay quanh trục đứng của world.
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.Euler(0f, 0f, tiltAngle);
        }
    }
}
