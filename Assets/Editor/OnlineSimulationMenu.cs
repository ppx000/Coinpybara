using UnityEditor;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Online;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Giả lập: thử các tình huống mạng trong ván online bản giả (HANDOFF Chơi online bản 2 mục 5.7).
    /// Thời gian mất mạng chỉnh ở Assets/Data/OnlineFakeConfig.asset.
    /// </summary>
    internal static class OnlineSimulationMenu
    {
        private const string SelfMenu = "Coinpybara/Giả lập/Mình rớt mạng (ván online)";
        private const string OtherMenu = "Coinpybara/Giả lập/Người khác rớt mạng (ván online)";

        [MenuItem(SelfMenu, false, 132)]
        private static void SelfOffline()
        {
            if (GameServices.Matches is LocalMatchService local) local.SimulateSelfOffline();
            else Debug.LogError("[Giả lập] Dịch vụ ván online không có chức năng giả lập.");
        }

        [MenuItem(OtherMenu, false, 133)]
        private static void OtherOffline()
        {
            if (GameServices.Matches is LocalMatchService local) local.SimulateOtherOffline();
            else Debug.LogError("[Giả lập] Dịch vụ ván online không có chức năng giả lập.");
        }

        [MenuItem(SelfMenu, true)]
        private static bool SelfValid() => Application.isPlaying && GameServices.Matches.Current != null;

        [MenuItem(OtherMenu, true)]
        private static bool OtherValid() => Application.isPlaying && GameServices.Matches.Current != null;
    }
}
