public abstract class LayerKey
{
    public static class Name
    {
        public const string Ground = "Ground";
    }

    public static class Idx
    {
        public const int Default = 0;
        public const int TransparentFX = 1;
        public const int IgnoreRaycast = 2;
        public const int Water = 4;
        public const int UI = 5;
        public const int Ground = 6;
    }

    public static class Mask
    {
        public const int Default = 1 << Idx.Default;
        public const int TransparentFX = 1 << Idx.TransparentFX;
        public const int IgnoreRaycast = 1 << Idx.IgnoreRaycast;
        public const int Water = 1 << Idx.Water;
        public const int UI = 1 << Idx.UI;
        public const int Ground = 1 << Idx.Ground;
    }
}
