using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Coinpybara.Audio;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Tạo Assets/Audio/MainMixer.mixer (HANDOFF Cài đặt mục 5.1): nhóm Music và SFX dưới Master, mở tham số âm lượng
    /// ra ngoài với tên MusicVol / SfxVol. Có rồi thì để yên (giữ GUID, giữ chỉnh tay).
    /// LoadingBuilder gọi khi dựng màn Loading — AudioService được tạo ở bước Loading và cần mixer này.
    ///
    /// Unity không có API công khai để tạo AudioMixer: dùng lớp nội bộ UnityEditor.Audio.AudioMixerController
    /// (đã kiểm tên hàm trên bản 2022.3.62f3). Đổi bản Unity mà lỗi thì tạo tay theo hướng dẫn trong lỗi.
    /// </summary>
    internal static class AudioMixerBuilder
    {
        internal const string MixerPath = "Assets/Audio/MainMixer.mixer";
        private const string Who = "AudioMixerBuilder";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        /// <summary>Có đủ nhóm Music, SFX và tham số MusicVol, SfxVol (đọc exposedParameters của lớp nội bộ).</summary>
        private static bool IsComplete(AudioMixer mixer)
        {
            if (mixer == null) return false;
            foreach (var g in new[] { AudioService.MusicGroup, AudioService.SfxGroup })
            {
                bool found = false;
                foreach (var m in mixer.FindMatchingGroups(g)) if (m.name == g) found = true;
                if (!found) return false;
            }
            var arr = mixer.GetType().GetProperty("exposedParameters", Any)?.GetValue(mixer) as Array;
            if (arr == null) return false;
            bool music = false, sfx = false;
            foreach (var p in arr)
            {
                string n = p.GetType().GetField("name", Any).GetValue(p) as string;
                music |= n == AudioService.MusicParam;
                sfx |= n == AudioService.SfxParam;
            }
            return music && sfx;
        }

        internal static AudioMixer EnsureMainMixer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null)
            {
                if (IsComplete(existing)) return existing;
                // Bản dở dang (lần chạy đầu 24/11 dừng giữa chừng: chỉ có nhóm Music, chưa mở tham số) → tạo lại.
                Debug.LogWarning($"[{Who}] {MixerPath} thiếu nhóm / tham số — xoá và tạo lại.");
                AssetDatabase.DeleteAsset(MixerPath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(MixerPath));
            try
            {
                var asm = typeof(Editor).Assembly;
                var ctrlType = asm.GetType("UnityEditor.Audio.AudioMixerController", true);
                var pathType = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);

                var mixer = ctrlType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
                var master = ctrlType.GetProperty("masterGroup", Any).GetValue(mixer);
                var createGroup = ctrlType.GetMethod("CreateNewGroup", Any);
                var addChild = ctrlType.GetMethod("AddChildToParent", Any);
                var addToView = ctrlType.GetMethod("AddGroupToCurrentView", Any);
                var addExposed = ctrlType.GetMethod("AddExposedParameter", Any);
                var exposedProp = ctrlType.GetProperty("exposedParameters", Any);

                foreach (var (group, param) in new[] { (AudioService.MusicGroup, AudioService.MusicParam), (AudioService.SfxGroup, AudioService.SfxParam) })
                {
                    var g = createGroup.Invoke(mixer, new object[] { group, false });
                    addChild.Invoke(mixer, new[] { g, master });
                    // Chỉ để nhóm hiện trong cửa sổ Audio Mixer. Mixer tạo bằng code chưa có "view" nào → hàm này ném
                    // IndexOutOfRange (log 24/11) và làm dừng cả việc tạo. Không ảnh hưởng âm thanh nên bỏ qua lỗi.
                    try { addToView.Invoke(mixer, new[] { g }); }
                    catch (TargetInvocationException) { }
                    var guid = g.GetType().GetMethod("GetGUIDForVolume", Any).Invoke(g, null);
                    addExposed.Invoke(mixer, new[] { Activator.CreateInstance(pathType, g, guid) });

                    // Tham số vừa mở mang tên tự đặt ("MyExposedParam") → đổi sang tên AudioService dùng.
                    var arr = (Array)exposedProp.GetValue(mixer);
                    for (int i = 0; i < arr.Length; i++)
                    {
                        object p = arr.GetValue(i);
                        var guidField = p.GetType().GetField("guid", Any);
                        if (!guidField.GetValue(p).Equals(guid)) continue;
                        p.GetType().GetField("name", Any).SetValue(p, param);
                        arr.SetValue(p, i);
                    }
                    exposedProp.SetValue(mixer, arr);
                }
                ctrlType.GetMethod("OnChangedExposedParameter", Any).Invoke(mixer, null);
                EditorUtility.SetDirty((UnityEngine.Object)mixer);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(MixerPath);
                var created = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                if (!IsComplete(created))
                    throw new Exception("tạo xong nhưng vẫn thiếu nhóm hoặc tham số");
                Debug.Log($"[{Who}] Tạo {MixerPath}: nhóm {AudioService.MusicGroup}, {AudioService.SfxGroup}; " +
                          $"tham số {AudioService.MusicParam}, {AudioService.SfxParam}.");
                return created;
            }
            catch (Exception e)
            {
                Debug.LogError($"[{Who}] Không tạo được {MixerPath} bằng code ({(e.InnerException ?? e).Message}). Tạo tay: " +
                               $"Project ▸ Create ▸ Audio Mixer đặt tên MainMixer trong Assets/Audio; thêm 2 nhóm con của Master là " +
                               $"\"{AudioService.MusicGroup}\" và \"{AudioService.SfxGroup}\"; chọn từng nhóm, chuột phải Volume ▸ " +
                               $"Expose… rồi đổi tên tham số thành \"{AudioService.MusicParam}\" / \"{AudioService.SfxParam}\" " +
                               "(cửa sổ Audio Mixer ▸ Exposed Parameters). Xong chạy lại menu này.");
                return null;
            }
        }
    }
}
