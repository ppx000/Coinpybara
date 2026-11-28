using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Tô dải màu ngang trái → phải lên một Image (nhân với màu ảnh) theo bề ngang HIỆN TẠI của rect — như CSS
    /// linear-gradient(90deg…) trên một khối co giãn (thanh thời gian pop-up Bốc thẻ). Ảnh nên là hình trắng cắt 9 mảnh.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class HorizontalGradient : BaseMeshEffect
    {
        public Color left = Color.white;
        public Color right = Color.white;

        public void Set(Color l, Color r)
        {
            if (left == l && right == r) return;
            left = l;
            right = r;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var verts = new List<UIVertex>();
            vh.GetUIVertexStream(verts);
            var rect = graphic.rectTransform.rect;
            float w = Mathf.Max(1e-3f, rect.width);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                float k = Mathf.Clamp01((v.position.x - rect.xMin) / w);
                v.color = (Color32)((Color)v.color * Color.Lerp(left, right, k));
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
