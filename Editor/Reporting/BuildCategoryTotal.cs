namespace MultiPlatformBuilder
{

    public class BuildCategoryTotal
    {

        private readonly BuildAssetCategory _category;
        private readonly long _sizeBytes;
        private readonly int _assetCount;

        public BuildAssetCategory Category => _category;
        public long SizeBytes => _sizeBytes;
        public int AssetCount => _assetCount;

        public BuildCategoryTotal(BuildAssetCategory category, long sizeBytes, int assetCount)
        {
            _category = category;
            _sizeBytes = sizeBytes;
            _assetCount = assetCount;
        }
    }
}
