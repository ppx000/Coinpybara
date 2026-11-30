using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using Coinpybara.Audio;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Cầu nối sang FMOD (AI tích hợp FMOD, 30/11/2026 — Docs/HANDOFF_Coinpybara_FMOD.md):
    /// Coinpybara ▸ Âm thanh ▸ FMOD: nối dự án + xuất danh mục —
    ///   • trỏ FMOD Settings tới dự án Fmod/Coinpybara/Coinpybara.fspro (Setup Wizard có lúc bỏ trống ô này);
    ///   • xuất Assets/Data/SoundCatalog.asset thành Fmod/Coinpybara/Scripts/coinpybara_catalog.json — script
    ///     Fmod/Coinpybara/Scripts/coinpybara.js trong FMOD Studio đọc file này để tạo sự kiện (menu Scripts ▸ Coinpybara).
    /// Chạy lại bất cứ lúc nào (ghi đè file JSON; danh mục trong Unity không đổi).
    /// </summary>
    internal static class FmodBridge
    {
        private const string Who = "FmodBridge";
        /// <summary>Đường dẫn dự án FMOD, tính từ thư mục project Unity (gốc repo).</summary>
        internal const string FmodProject = "Fmod/Coinpybara/Coinpybara.fspro";
        private const string CatalogJson = "Fmod/Coinpybara/Scripts/coinpybara_catalog.json";
        private const string DirScript = "Fmod/Coinpybara/Scripts/coinpybara_dir.js";

        [MenuItem("Coinpybara/Âm thanh/FMOD: nối dự án + xuất danh mục", false, 31)]
        private static void LinkAndExport()
        {
            if (!File.Exists(FmodProject))
            {
                Debug.LogError($"[{Who}] Không thấy {FmodProject} — mở FMOD Studio, File ▸ Save As đúng đường dẫn này.");
                return;
            }
            Link();
            Export();
        }

        /// <summary>Thư mục bank FMOD Studio build ra (cạnh .fspro) — như SettingsEditor.GetBankDirectory của gói FMOD.</summary>
        private static string BankFolder => Path.GetDirectoryName(FmodProject).Replace('\\', '/') + "/Build";

        /// <summary>
        /// Trỏ FMOD Settings tới dự án + thư mục bank, rồi làm mới bộ nhớ đệm bank của gói FMOD. Phải điền CẢ SourceBankPath:
        /// gói FMOD chỉ tự điền ô này khi đổi đường dẫn trong giao diện Edit Settings; ô trống thì Refresh Banks lặng lẽ xoá
        /// bộ nhớ đệm, game không nạp bank nào (lần chạy đầu Đợt 1, 30/11/2026: im lặng, thiếu 42 sự kiện).
        /// </summary>
        private static void Link()
        {
            var s = FMODUnity.Settings.Instance;
            if (!s.HasSourceProject || s.SourceProjectPath != FmodProject || s.SourceBankPath != BankFolder)
            {
                s.HasSourceProject = true;
                s.SourceProjectPath = FmodProject;
                s.SourceBankPath = BankFolder;
                EditorUtility.SetDirty(s);
                AssetDatabase.SaveAssets();
                Debug.Log($"[{Who}] FMOD Settings: dự án nguồn = {FmodProject}, bank = {BankFolder}.");
            }
            if (Directory.Exists(BankFolder)) FMODUnity.EventManager.RefreshBanks();
            else Debug.LogWarning($"[{Who}] Chưa có {BankFolder} — build trong FMOD Studio (Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ) rồi chạy lại menu này hoặc FMOD ▸ Refresh Banks.");
        }

        private sealed class ClipJson
        {
            public string path;
            public float length;
            public int channels;
        }

        private sealed class SoundJson
        {
            public string id, group;
            /// <summary>Chỗ trong dự án FMOD — theo <see cref="FmodRoute"/> (nguồn duy nhất, AudioService dùng cùng luật).</summary>
            public string folder, bus, bank, path;
            public bool voice;
            public float volumeDb, pitchJitter, cooldown, endCrossfade, startOffset;
            public int maxInstances;
            public List<ClipJson> clips = new List<ClipJson>();
        }

        private sealed class CatalogFile
        {
            public string exportedAt;
            public List<SoundJson> sounds = new List<SoundJson>();
        }

        private static void Export()
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoundCatalog>(SoundBuilder.CatalogPath);
            if (cat == null)
            {
                Debug.LogError($"[{Who}] Không có {SoundBuilder.CatalogPath} — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh.");
                return;
            }
            string root = Path.GetFullPath(".").Replace('\\', '/');
            var file = new CatalogFile { exportedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            var missing = new List<string>();
            foreach (var d in cat.sounds)
            {
                if (d == null || string.IsNullOrEmpty(d.id)) continue;
                var s = new SoundJson
                {
                    id = d.id, group = d.group.ToString(), voice = d.voice, volumeDb = d.volumeDb, pitchJitter = d.pitchJitter,
                    folder = FmodRoute.Folder(d), bus = FmodRoute.Bus(d), bank = FmodRoute.Bank(d), path = FmodRoute.EventPath(d),
                    cooldown = d.cooldown, endCrossfade = d.endCrossfade, startOffset = d.startOffset, maxInstances = d.maxInstances,
                };
                if (d.clips != null)
                    foreach (var c in d.clips)
                    {
                        string rel = c != null ? AssetDatabase.GetAssetPath(c) : null;
                        if (string.IsNullOrEmpty(rel)) { missing.Add(d.id); continue; }
                        s.clips.Add(new ClipJson { path = $"{root}/{rel}", length = c.length, channels = c.channels });
                    }
                file.sounds.Add(s);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogJson));
            File.WriteAllText(CatalogJson, JsonConvert.SerializeObject(file, Formatting.Indented));
            // Đường dẫn tuyệt đối của dự án FMOD trên máy này — dự phòng khi script không đọc được studio.project.filepath
            // (lần chạy đầu 30/11/2026). Theo máy nên không commit (.gitignore).
            string dir = Path.GetDirectoryName(Path.GetFullPath(FmodProject)).Replace('\\', '/');
            File.WriteAllText(DirScript, "// Tự sinh bởi Unity (Assets/Editor/FmodBridge.cs) — không sửa tay, không commit.\n" +
                                         $"this.COINPYBARA_DIR = \"{dir}\";\n");
            if (missing.Count > 0) Debug.LogError($"[{Who}] Mục thiếu file âm: {string.Join(", ", missing)}");
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Xuất {file.sounds.Count} âm ra {CatalogJson}. " +
                      "Trong FMOD Studio: Scripts ▸ Reload, rồi Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ.");
        }
    }
}
