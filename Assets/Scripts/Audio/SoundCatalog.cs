using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Audio
{
    public enum SoundGroup { Music, SFX }

    /// <summary>
    /// Một âm trong danh mục (HANDOFF Âm thanh đợt 1 mục 2). Lúc chạy game chỉ dùng <see cref="id"/>, <see cref="group"/>,
    /// <see cref="voice"/>, <see cref="endCrossfade"/>, <see cref="startOffset"/>; các thông số còn lại là NGUỒN cho script
    /// FMOD (âm lượng, cao độ, cooldown, số bản chồng nằm trong sự kiện FMOD — rà lỗi 02/12, Đợt C): sửa ở đây rồi chạy
    /// Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build.
    /// </summary>
    [Serializable]
    public class SoundDef
    {
        public string id;
        [Tooltip("Chi de nhap file moi: menu FMOD: dong bo + build chuyen thanh clipPaths roi xoa o nay (APK khong mang file am)")]
        public AudioClip[] clips;
        [Tooltip("File am (duong dan Assets/...) — chi Editor dung de dung su kien FMOD; khong vao ban build")]
        public string[] clipPaths;
        public SoundGroup group = SoundGroup.SFX;
        [Tooltip("Giong doc: mot AudioSource rieng (van ra nhom SFX), cau moi dung cau dang doc, nhac ha 4 dB khi doc")]
        public bool voice;
        [Tooltip("Am luong (dB), 0 = nguyen ban")]
        public float volumeDb;
        [Tooltip("Lech cao do ngau nhien ± phan tram (4 = ±4%)")]
        public float pitchJitter;
        [Tooltip("Khong phat lai am nay trong ngan nay giay")]
        public float cooldown;
        [Tooltip("So ban phat chong toi da; vuot thi ban cu nhat bi thay")]
        public int maxInstances = 1;
        [Tooltip("Chi nhac. 0 = doan lap lien mach (loop). > 0 = bai hoan chinh co doan ket: con ngan nay giay la het bai " +
                 "thi phat lai tu dau tren nguon thu hai va crossfade ngan nay giay")]
        public float endCrossfade;
        [Tooltip("Chi nhac. Bat dau (va noi vong) tu giay nay, bo qua doan dau lang / qua nho cua file")]
        public float startOffset;
    }

    /// <summary>
    /// Danh mục âm (Assets/Data/SoundCatalog.asset) — Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh tạo lần đầu,
    /// chạy lại không ghi đè. Thêm âm mới: thêm một dòng, gọi AudioService.Play("mã").
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Sound Catalog", fileName = "SoundCatalog")]
    public class SoundCatalog : ScriptableObject
    {
        public List<SoundDef> sounds = new List<SoundDef>();

        public SoundDef Find(string id)
        {
            foreach (var s in sounds) if (s != null && s.id == id) return s;
            return null;
        }
    }
}
