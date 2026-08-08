using UnityEditor;

namespace MultiPlatformBuilder
{

    public class BuildTemplateContext
    {

        private readonly string _version;
        private readonly string _product;
        private readonly string _platformToken;

        public string Version => _version;
        public string Product => _product;
        public string PlatformToken => _platformToken;

        public BuildTemplateContext(string version, string product, string platformToken)
        {
            _version = version;
            _product = product;
            _platformToken = platformToken;
        }

        public static BuildTemplateContext FromPlayerSettings(string platformToken) =>
            new BuildTemplateContext(PlayerSettings.bundleVersion.Replace('.', '_'), PlayerSettings.productName, platformToken);
    }
}
