using UnityEditor;

namespace MultiPlatformBuilder
{

    public class BuildPlatformDefinition
    {

        private readonly BuildTarget _target;
        private readonly BuildTargetGroup _group;
        private readonly string _friendlyName;
        private readonly string _extension;
        private readonly BuildOutputKind _outputKind;
        private readonly bool _requiresPlatformSwitch;

        public BuildTarget Target => _target;
        public BuildTargetGroup Group => _group;
        public string FriendlyName => _friendlyName;
        public string Extension => _extension;
        public BuildOutputKind OutputKind => _outputKind;
        public bool RequiresPlatformSwitch => _requiresPlatformSwitch;

        public BuildPlatformDefinition(BuildTarget target, BuildTargetGroup group, string friendlyName, string extension, BuildOutputKind outputKind, bool requiresPlatformSwitch)
        {
            _target = target;
            _group = group;
            _friendlyName = friendlyName;
            _extension = extension;
            _outputKind = outputKind;
            _requiresPlatformSwitch = requiresPlatformSwitch;
        }
    }
}
