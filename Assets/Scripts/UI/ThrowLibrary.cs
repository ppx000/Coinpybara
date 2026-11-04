using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Thư viện cú ném đã BAKE sẵn (Coinpybara ▸ Bake cú ném xúc xắc + đồng xu): mỗi góc sân vài trăm cú, mỗi cú
    /// là dãy vị trí + góc xoay 50 Hz từ lúc rời bảng góc tới lúc nằm phẳng. Cú nào cũng đã tránh chồng bài và
    /// chỗ lá bài, nên lúc chơi bốc ngẫu nhiên một cú của đúng góc rồi phát lại — không lọc, không mô phỏng.
    ///
    /// File nhị phân Resources/Throws/&lt;tên&gt;.bytes — gọn hơn ScriptableObject nhiều (dữ liệu toàn số).
    /// Góc: 0 = Bạn (−x, −z), 1 = Bot Trái (−x, +z), 2 = Bot Trên (+x, +z), 3 = Bot Phải (+x, −z).
    /// </summary>
    public class ThrowLibrary
    {
        public class Entry
        {
            public int corner;
            public int flips;
            public Vector3[] pos;
            public Quaternion[] rot;
            public Vector3 Start => pos[0];
            public int Rest => pos.Length - 1;   // khung cuối = lúc vừa nằm phẳng
        }

        private const int Magic = 0x57524854;   // "THRW"
        // 2 (03/11/2026): xúc xắc bo góc, cú ném tránh cả chỗ lá bài — bản 1 thiếu điều này nên không nạp nữa.
        private const int Version = 2;

        public float Step = DiceThrowPlanner.Step;
        public readonly List<Entry>[] byCorner = { new List<Entry>(), new List<Entry>(), new List<Entry>(), new List<Entry>() };

        public int Count => byCorner[0].Count + byCorner[1].Count + byCorner[2].Count + byCorner[3].Count;

        /// <summary>Góc sân của một điểm trên mặt sân (theo dấu x, z).</summary>
        public static int CornerIndex(Vector3 p)
        {
            if (p.x < 0f) return (p.z < 0f) ? 0 : 1;
            return (p.z >= 0f) ? 2 : 3;
        }

        public static Vector3 CornerSign(int corner)
        {
            switch (corner)
            {
                case 0:  return new Vector3(-1f, 0f, -1f);
                case 1:  return new Vector3(-1f, 0f,  1f);
                case 2:  return new Vector3( 1f, 0f,  1f);
                default: return new Vector3( 1f, 0f, -1f);
            }
        }

        public void Add(Entry e) => byCorner[Mathf.Clamp(e.corner, 0, 3)].Add(e);

        /// <summary>Nạp Resources/Throws/&lt;name&gt;.bytes. Không có file thì trả null.</summary>
        public static ThrowLibrary Load(string name)
        {
            var asset = Resources.Load<TextAsset>($"Throws/{name}");
            if (asset == null) return null;
            try { return FromBytes(asset.bytes); }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ThrowLibrary] Đọc Throws/{name} hỏng ({e.Message}) — bake lại.");
                return null;
            }
        }

        public static ThrowLibrary FromBytes(byte[] bytes)
        {
            var lib = new ThrowLibrary();
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("sai định dạng");
                if (r.ReadInt32() != Version) throw new InvalidDataException("sai phiên bản");
                lib.Step = r.ReadSingle();
                int count = r.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var e = new Entry { corner = r.ReadByte(), flips = r.ReadByte() };
                    int n = r.ReadUInt16();
                    e.pos = new Vector3[n];
                    e.rot = new Quaternion[n];
                    for (int k = 0; k < n; k++)
                    {
                        e.pos[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        e.rot[k] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    }
                    lib.Add(e);
                }
            }
            return lib;
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(Magic);
                w.Write(Version);
                w.Write(Step);
                w.Write(Count);
                foreach (var list in byCorner)
                {
                    foreach (var e in list)
                    {
                        w.Write((byte)e.corner);
                        w.Write((byte)Mathf.Clamp(e.flips, 0, 255));
                        w.Write((ushort)e.pos.Length);
                        for (int k = 0; k < e.pos.Length; k++)
                        {
                            w.Write(e.pos[k].x); w.Write(e.pos[k].y); w.Write(e.pos[k].z);
                            w.Write(e.rot[k].x); w.Write(e.rot[k].y); w.Write(e.rot[k].z); w.Write(e.rot[k].w);
                        }
                    }
                }
                w.Flush();
                return ms.ToArray();
            }
        }
    }

    /// <summary>
    /// Bake thư viện: với mỗi góc sân, ném thử bằng DiceThrowPlanner cho tới khi đủ số cú đạt, cắt mỗi cú tới
    /// lúc vừa nằm phẳng. <c>blocks</c> là chồng bài + chỗ lá bài: cú nào chạm vào bị loại, kể cả khi lúc chơi
    /// lá bài không nằm đó. Capy không tính (user 03/11/2026: ném xuyên capy cũng ổn).
    /// </summary>
    public static class ThrowLibraryBaker
    {
        /// <summary>
        /// Tâm 4 bảng góc theo tỉ lệ màn hình (CanvasBuilder: bảng 356×125, cách mép 26, khung 1920×1080).
        /// Lúc chơi, điểm xuất phát thật lấy từ chính bảng góc; chỗ lệch nhỏ được kéo dần về đường đã bake.
        /// </summary>
        public static readonly Vector2[] PanelViewport =
        {
            new Vector2(0.10f, 0.085f), new Vector2(0.10f, 0.915f), new Vector2(0.90f, 0.915f), new Vector2(0.90f, 0.085f),
        };

        /// <summary>Đường ngắm từ camera qua điểm (u, v) của khung hình có tỉ lệ <paramref name="aspect"/>.</summary>
        public static Ray ViewportRay(Vector3 camPos, Quaternion camRot, float fovDeg, float aspect, Vector2 uv)
        {
            float ty = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            var local = new Vector3((uv.x * 2f - 1f) * ty * aspect, (uv.y * 2f - 1f) * ty, 1f);
            return new Ray(camPos, (camRot * local).normalized);
        }

        public static List<ThrowLibrary.Entry> Bake(DiceThrowPlanner planner, Vector3 camPos, Quaternion camRot,
                                                     float fovDeg, float aspect, float startHeight, float edgeMargin,
                                                     List<Bounds> blocks, int perCorner, System.Action<float> progress = null)
        {
            var s = planner.S;
            var result = new List<ThrowLibrary.Entry>();
            var floor = new Plane(Vector3.up, new Vector3(0f, s.floorTopY, 0f));
            var startPlane = new Plane(Vector3.up, new Vector3(0f, s.floorTopY + startHeight, 0f));
            float inner = Mathf.Max(0f, s.fieldHalfSize - edgeMargin - s.diceSize);

            for (int c = 0; c < 4; c++)
            {
                var ray = ViewportRay(camPos, camRot, fovDeg, aspect, PanelViewport[c]);
                if (!startPlane.Raycast(ray, out float hs) || !floor.Raycast(ray, out float hf)) continue;
                Vector3 start = ray.GetPoint(hs);
                Vector3 onFloor = ray.GetPoint(hf);
                var corner = new Vector3(Mathf.Clamp(onFloor.x, -inner, inner), 0f, Mathf.Clamp(onFloor.z, -inner, inner));

                int got = 0, guard = 0;
                while (got < perCorner && guard++ < perCorner * 6)
                {
                    var rec = planner.Plan(corner, blocks, start);
                    progress?.Invoke((c + got / (float)perCorner) / 4f);
                    if (rec == null) continue;

                    int n = rec.restIndex + 1;
                    var e = new ThrowLibrary.Entry
                    {
                        corner = c,
                        flips = rec.flips,
                        pos = rec.pos.GetRange(0, n).ToArray(),
                        rot = rec.rot.GetRange(0, n).ToArray(),
                    };
                    result.Add(e);
                    got++;
                }
            }
            return result;
        }
    }
}
