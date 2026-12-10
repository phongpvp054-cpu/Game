using UnityEngine;

namespace BlockBlast
{
    public enum AmmoType { ArmorPiercing, Incendiary, Frost, Recovery, Emp, Acid, Cluster, BlackHole }

    public enum SpecialBlockType
    {
        None = 0,
        StripedHorizontal = 1,
        StripedVertical = 2,
        Wrapped = 3,
        ColorBomb = 4
    }

    [System.Serializable]
    public sealed class SpecialBlockAppearance
    {
        public SpecialBlockType type;
        public Sprite sprite;
        public bool replaceFruitSprite;
        [Min(0.1f)] public float scale = 1f;
        public Vector2 localOffset;
        public float rotation;
        public int sortingOrder = 3;
        public Color tint = Color.white;
    }

    public static class SpecialBlockCode
    {
        public const int FirstCode = 18;
        public const int FruitColorCount = 8;

        public static int Encode(SpecialBlockType type, BlockColor fruitColor)
        {
            if (type == SpecialBlockType.None || (int)fruitColor < (int)BlockColor.Yellow ||
                (int)fruitColor > (int)BlockColor.Pink)
                return 0;
            return FirstCode + ((int)type - 1) * FruitColorCount + ((int)fruitColor - 1);
        }

        public static bool TryDecode(int code, out SpecialBlockType type, out BlockColor fruitColor)
        {
            int offset = code - FirstCode;
            if (offset < 0 || offset >= 4 * FruitColorCount)
            {
                type = SpecialBlockType.None;
                fruitColor = default;
                return false;
            }

            type = (SpecialBlockType)(offset / FruitColorCount + 1);
            fruitColor = (BlockColor)(offset % FruitColorCount + 1);
            return true;
        }
    }

                                     
    public enum BlockColor
    {
        Yellow = 1,
        Red = 2,
        Purple = 3,
        Silver = 4,
        Blue = 5,
        Green = 6,
        Orange = 7,
        Pink = 8,
        Rocket = 9                                                           
    }

                                                                
    public enum RocketState
    {
        Idle,                                                                   
        Ignited,                                                        
        Launched                                                                          
    }

                                                                   
    [System.Serializable]
    public class BlockData
    {
        public BlockColor colorType;
        public AmmoType ammoType;
        [Tooltip("Mã dùng cho tool xếp level: Vàng=1, Đỏ=2, Tím=3, Bạc=4, Rocket=9.")]
        public int EditorCode => (int)colorType;
        public Sprite blockSprite;
        public Color glowColor;
    }
}
