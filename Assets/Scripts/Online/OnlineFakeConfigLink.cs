using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>Assets/Resources/OnlineFakeConfigLink.asset → Assets/Data/OnlineFakeConfig.asset. Đọc qua <see cref="OnlineFake.Config"/>.</summary>
    public class OnlineFakeConfigLink : ScriptableObject
    {
        public const string ResourcePath = "OnlineFakeConfigLink";

        public OnlineFakeConfig config;
    }
}
