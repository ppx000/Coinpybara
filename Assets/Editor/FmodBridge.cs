using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using Coinpybara.Audio;
using Debug = UnityEngine.Debug;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Cầu nối sang FMOD (AI tích hợp FMOD — Docs/HANDOFF_Coinpybara_FMOD.md). Menu Coinpybara ▸ Âm thanh:
    ///   • <b>FMOD: đồng bộ + build</b> (rà lỗi 02/12, Đợt C — không cần mở FMOD Studio): nối dự án, xuất danh mục, chạy
    ///     fmodstudiocl với script Fmod/Coinpybara/Scripts/coinpybara.js (dựng / sửa sự kiện, thông số, Tension, sidechain,
    ///     build bank), đọc báo cáo, làm mới bank trong Unity, tắt Unity Audio (game chỉ còn FMOD). FMOD Studio đang mở đúng dự
    ///     án này thì đóng trước (dự án bị khoá).
    ///   • <b>FMOD: nối dự án + xuất danh mục</b>: chỉ hai bước đầu — dùng khi muốn chạy script trong FMOD Studio (Scripts ▸
    ///     Coinpybara ▸ Đồng bộ toàn bộ).
    ///   • <b>Kiểm tra sự kiện FMOD</b> (FMOD Đợt 4): mọi mã trong danh mục đều có sự kiện trong bank, sự kiện trong bank không
    ///     có mã nào thì báo. Chạy trước mỗi lần build.
    /// Xuất danh mục cũng chuyển ô <c>clips</c> (AudioClip) của từng âm thành <c>clipPaths</c> rồi xoá ô cũ: danh mục nằm trong
    /// scene Loading, còn trỏ AudioClip thì APK mang cả file WAV lẫn bank FMOD (rà lỗi 02/12 K10).
    /// </summary>
    internal static class FmodBridge
    {
        private const string Who = "FmodBridge";
        /// <summary>Đường dẫn dự án FMOD, tính từ thư mục project Unity (gốc repo).</summary>
        internal const string FmodProject = "Fmod/Coinpybara/Coinpybara.fspro";
        private const string ScriptsDir = "Fmod/Coinpybara/Scripts";
        private const string CatalogJson = ScriptsDir + "/coinpybara_catalog.json";
        private const string DirScript = ScriptsDir + "/coinpybara_dir.js";
        private const string SyncScript = ScriptsDir + "/coinpybara.js";
        private const string ReportFile = "Fmod/Coinpybara/ai_report.txt";
        /// <summary>EditorPrefs: đường dẫn fmodstudiocl.exe nếu cài FMOD Studio ở chỗ khác.</summary>
        private const string ClPrefKey = "Coinpybara.FmodStudioCl";
        private const int SyncTimeoutMs = 10 * 60_000;

        [MenuItem("Coinpybara/Âm thanh/FMOD: đồng bộ + build", false, 30)]
        private static void SyncAndBuild()
        {
            if (!File.Exists(FmodProject))
            {
                Debug.LogError($"[{Who}] Không thấy {FmodProject}.");
                return;
            }
            string cl = FindStudioCl();
            if (cl == null)
            {
                Debug.LogError($"[{Who}] Không tìm thấy fmodstudiocl.exe (FMOD Studio 2.03). Cài FMOD Studio vào chỗ mặc định, hoặc đặt " +
                               $"đường dẫn: EditorPrefs \"{ClPrefKey}\".");
                return;
            }
            Link(refresh: false);
            if (!Export()) return;

            // Script chạy một lần: thư mục dự án + coinpybara.js + lệnh đồng bộ không hộp thoại. Để trong Temp/ (không commit).
            string projectDir = Path.GetDirectoryName(Path.GetFullPath(FmodProject)).Replace('\\', '/');
            string runner = Path.GetFullPath("Temp/coinpybara_run.js");
            File.WriteAllText(runner, $"this.COINPYBARA_DIR = \"{projectDir}\";\n" + File.ReadAllText(SyncScript) +
                                      "\ncoinpybara.syncAll({ headless: true });\n");
            if (File.Exists(ReportFile)) File.Delete(ReportFile);

            var psi = new ProcessStartInfo(cl, $"-script \"{runner}\" \"{Path.GetFullPath(FmodProject)}\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = projectDir,
            };
            string output;
            int exit;
            try
            {
                EditorUtility.DisplayProgressBar("FMOD", "Đồng bộ sự kiện + build bank (fmodstudiocl)…", 0.5f);
                using (var p = Process.Start(psi))
                {
                    var stdout = p.StandardOutput.ReadToEndAsync();
                    var stderr = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(SyncTimeoutMs))
                    {
                        p.Kill();
                        Debug.LogError($"[{Who}] fmodstudiocl chạy quá {SyncTimeoutMs / 60000} phút — đã dừng. FMOD Studio có đang mở dự án này không?");
                        return;
                    }
                    output = stdout.Result + stderr.Result;
                    exit = p.ExitCode;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            string report = File.Exists(ReportFile) ? File.ReadAllText(ReportFile) : null;
            bool ok = report != null && report.TrimEnd().EndsWith("XONG");
            if (!ok)
            {
                Debug.LogError($"[{Who}] Đồng bộ FMOD có lỗi (mã thoát {exit}). Báo cáo: {ReportFile}\n{report ?? "(không có báo cáo)"}\n--- fmodstudiocl ---\n{Tail(output, 3000)}");
                return;
            }
            Link(refresh: true);
            DisableUnityAudio();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Đồng bộ + build bank FMOD, đã làm mới bank trong Unity.\n{report}");
            CheckEvents();
        }

        [MenuItem("Coinpybara/Âm thanh/FMOD: nối dự án + xuất danh mục", false, 31)]
        private static void LinkAndExport()
        {
            if (!File.Exists(FmodProject))
            {
                Debug.LogError($"[{Who}] Không thấy {FmodProject} — mở FMOD Studio, File ▸ Save As đúng đường dẫn này.");
                return;
            }
            Link(refresh: true);
            if (Export())
                Debug.Log($"[{Who}] Trong FMOD Studio: Scripts ▸ Reload, rồi Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ " +
                          "(hoặc dùng menu FMOD: đồng bộ + build, không cần mở FMOD Studio).");
        }

        [MenuItem("Coinpybara/Âm thanh/Kiểm tra sự kiện FMOD", false, 32)]
        private static void CheckEventsMenu() => CheckEvents();

        /// <summary>Mã trong danh mục ↔ sự kiện trong bank đã build (bộ nhớ đệm của gói FMOD — sau Refresh Banks).</summary>
        private static bool CheckEvents()
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoundCatalog>(SoundBuilder.CatalogPath);
            if (cat == null)
            {
                Debug.LogError($"[{Who}] Không có {SoundBuilder.CatalogPath}.");
                return false;
            }
            var inBanks = new HashSet<string>(FMODUnity.EventManager.Events.Where(e => e != null).Select(e => e.Path));
            var wanted = new HashSet<string>();
            var missing = new List<string>();
            foreach (var d in cat.sounds)
            {
                if (d == null || string.IsNullOrEmpty(d.id)) continue;
                string path = FmodRoute.EventPath(d);
                wanted.Add(path);
                if (!inBanks.Contains(path)) missing.Add(path);
            }
            var extra = inBanks.Where(p => p.StartsWith("event:/") && !wanted.Contains(p)).OrderBy(p => p).ToList();
            if (missing.Count == 0)
                Debug.Log($"[{Who}] Kiểm tra sự kiện FMOD: đủ {wanted.Count} sự kiện cho {wanted.Count} mã." +
                          (extra.Count > 0 ? $" Sự kiện trong bank không có mã nào (thừa, không sao): {string.Join(", ", extra)}" : ""));
            else
                Debug.LogError($"[{Who}] Kiểm tra sự kiện FMOD: thiếu {missing.Count} sự kiện: {string.Join(", ", missing)}. " +
                               "Chạy Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build.");
            return missing.Count == 0;
        }

        /// <summary>Thư mục bank FMOD Studio build ra (cạnh .fspro) — như SettingsEditor.GetBankDirectory của gói FMOD.</summary>
        private static string BankFolder => Path.GetDirectoryName(FmodProject).Replace('\\', '/') + "/Build";

        /// <summary>
        /// Trỏ FMOD Settings tới dự án + thư mục bank, rồi (tuỳ chọn) làm mới bộ nhớ đệm bank của gói FMOD. Phải điền CẢ
        /// SourceBankPath: gói FMOD chỉ tự điền ô này khi đổi đường dẫn trong giao diện Edit Settings; ô trống thì Refresh Banks
        /// lặng lẽ xoá bộ nhớ đệm, game không nạp bank nào (lần chạy đầu Đợt 1, 30/11/2026: im lặng, thiếu 42 sự kiện).
        /// </summary>
        private static void Link(bool refresh)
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
            if (!refresh) return;
            if (Directory.Exists(BankFolder)) FMODUnity.EventManager.RefreshBanks();
            else Debug.LogWarning($"[{Who}] Chưa có {BankFolder} — chạy Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build.");
        }

        /// <summary>
        /// Game chỉ phát âm bằng FMOD (không còn AudioSource / AudioMixer nào) → tắt Unity Audio (Project Settings ▸ Audio ▸
        /// Disable Unity Audio — FMOD Đợt 4; FMOD khuyên tắt để hai hệ thống không tranh thiết bị âm thanh).
        /// </summary>
        private static void DisableUnityAudio()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var p = so.FindProperty("m_DisableAudio");
            if (p == null || p.boolValue) return;
            p.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Đã tắt Unity Audio (Project Settings ▸ Audio ▸ Disable Unity Audio) — âm thanh chỉ còn FMOD.");
        }

        private static string FindStudioCl()
        {
            string pref = EditorPrefs.GetString(ClPrefKey, string.Empty);
            if (!string.IsNullOrEmpty(pref) && File.Exists(pref)) return pref;
            foreach (var root in new[] { @"C:\Program Files\FMOD SoundSystem", @"C:\Program Files (x86)\FMOD SoundSystem" })
            {
                if (!Directory.Exists(root)) continue;
                var found = Directory.GetDirectories(root, "FMOD Studio 2.03*")
                    .OrderByDescending(d => d)
                    .Select(d => Path.Combine(d, "fmodstudiocl.exe"))
                    .FirstOrDefault(File.Exists);
                if (found != null) return found;
            }
            return null;
        }

        private static string Tail(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s : "…" + s.Substring(s.Length - max);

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

        /// <summary>
        /// Ô <c>clips</c> (AudioClip — chỉ để nhập file mới) → <c>clipPaths</c>, rồi xoá ô cũ: danh mục không còn trỏ AudioClip
        /// nào nên APK không mang file WAV (rà lỗi 02/12 K10). Trả true nếu đã đổi danh mục.
        /// </summary>
        private static bool MigrateClips(SoundCatalog cat)
        {
            bool changed = false;
            foreach (var d in cat.sounds)
            {
                if (d == null || d.clips == null || d.clips.Length == 0) continue;
                var paths = new List<string>(d.clipPaths ?? new string[0]);
                foreach (var c in d.clips)
                {
                    string rel = c != null ? AssetDatabase.GetAssetPath(c) : null;
                    if (!string.IsNullOrEmpty(rel) && !paths.Contains(rel)) paths.Add(rel);
                }
                d.clipPaths = paths.ToArray();
                d.clips = new AudioClip[0];
                changed = true;
            }
            if (changed)
            {
                EditorUtility.SetDirty(cat);
                AssetDatabase.SaveAssets();
                Debug.Log($"[{Who}] Danh mục âm: chuyển ô clips (AudioClip) sang clipPaths — APK không còn mang file WAV.");
            }
            return changed;
        }

        private static bool Export()
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoundCatalog>(SoundBuilder.CatalogPath);
            if (cat == null)
            {
                Debug.LogError($"[{Who}] Không có {SoundBuilder.CatalogPath} — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh.");
                return false;
            }
            MigrateClips(cat);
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
                foreach (var rel in d.clipPaths ?? new string[0])
                {
                    var c = string.IsNullOrEmpty(rel) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(rel);
                    if (c == null) { missing.Add($"{d.id} ({rel})"); continue; }
                    s.clips.Add(new ClipJson { path = $"{root}/{rel}", length = c.length, channels = c.channels });
                }
                if (s.clips.Count == 0 && !missing.Any(m => m.StartsWith(d.id + " "))) missing.Add(d.id);
                file.sounds.Add(s);
            }
            Directory.CreateDirectory(ScriptsDir);
            File.WriteAllText(CatalogJson, JsonConvert.SerializeObject(file, Formatting.Indented));
            // Đường dẫn tuyệt đối của dự án FMOD trên máy này — dự phòng khi script không đọc được studio.project.filepath
            // (lần chạy đầu 30/11/2026). Theo máy nên không commit (.gitignore).
            string dir = Path.GetDirectoryName(Path.GetFullPath(FmodProject)).Replace('\\', '/');
            File.WriteAllText(DirScript, "// Tự sinh bởi Unity (Assets/Editor/FmodBridge.cs) — không sửa tay, không commit.\n" +
                                         $"this.COINPYBARA_DIR = \"{dir}\";\n");
            if (missing.Count > 0) Debug.LogError($"[{Who}] Mục thiếu file âm: {string.Join(", ", missing)}");
            Debug.Log($"[{Who}] Xuất {file.sounds.Count} âm ra {CatalogJson}.");
            return true;
        }
    }
}
