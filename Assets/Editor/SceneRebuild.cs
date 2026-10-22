using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Khung dựng lại một scene từ đầu, dùng chung cho các builder (Loading, màn hình chính):
    /// <see cref="Begin"/> mở một scene trống để dựng, <see cref="End"/> lưu vào đường dẫn và trả editor về như cũ.
    ///
    /// Unity không cho mở hai scene chưa đặt tên (Untitled) cùng lúc, nên không phải lúc nào cũng tạo scene
    /// chồng lên (Additive) được. Khi chỉ còn scene đích hoặc scene Untitled đang mở thì dựng ở chế độ Single
    /// (thay hẳn scene đó), dựng xong để nguyên scene vừa lưu trên màn hình.
    /// </summary>
    internal sealed class SceneRebuild
    {
        public Scene Scene { get; private set; }

        private string path;
        private bool single, reopen;
        private Scene previousActive;

        /// <summary>Mở scene trống để dựng <paramref name="path"/>. Trả về null nếu người dùng bấm Huỷ ở hộp hỏi lưu.</summary>
        internal static SceneRebuild Begin(string path)
        {
            var r = new SceneRebuild { path = path };

            // Scene đích đang mở: hỏi lưu, rồi đóng để dựng lại (mở lại ở End).
            var opened = SceneManager.GetSceneByPath(path);
            if (opened.isLoaded)
            {
                if (opened.isDirty && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { opened }))
                    return null;
                r.reopen = true;
                if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(opened, true);
            }

            // Scene Untitled (người dùng đã chọn không lưu ở hộp hỏi lưu) chặn việc tạo scene Additive → đóng đi.
            // Unity không cho đóng scene cuối cùng, nên còn đúng một scene thì để chế độ Single thay nó.
            for (int i = SceneManager.sceneCount - 1; i >= 0 && SceneManager.sceneCount > 1; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (string.IsNullOrEmpty(s.path)) EditorSceneManager.CloseScene(s, true);
            }
            var last = SceneManager.GetSceneAt(0);
            r.single = SceneManager.sceneCount == 1 && (string.IsNullOrEmpty(last.path) || last.path == path);

            r.previousActive = SceneManager.GetActiveScene();
            r.Scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                                                  r.single ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(r.Scene);   // RenderSettings (ánh sáng môi trường) ghi vào scene đang active
            return r;
        }

        /// <summary>Lưu scene đã dựng, đóng nó nếu dựng chồng, và mở lại scene đích nếu trước đó nó đang mở.</summary>
        internal void End()
        {
            EditorSceneManager.SaveScene(Scene, path);
            if (single) return;   // scene vừa lưu là scene duy nhất đang mở — để nguyên

            if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            EditorSceneManager.CloseScene(Scene, true);
            if (reopen) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }
    }
}
