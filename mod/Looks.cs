namespace QuestShaders
{
    public enum Look { Realistic, Cinematic, Vivid, GoldenHour, ColdNight, Horror, BlackAndWhite }
    public enum Resolution { Normal, High, Ultra_4K }

    class Recipe
    {
        public int Tonemap;              // 1 = neutral, 2 = ACES filmic
        public float Exposure, Contrast, Saturation, Temperature, Tint, Bloom, Vignette;
        public float Red = 1f, Green = 1f, Blue = 1f;

        public static Recipe For(Look look)
        {
            switch (look)
            {
                case Look.Cinematic:     return new Recipe { Tonemap = 2, Exposure = 0.25f, Contrast = 22, Saturation = -5, Temperature = 6, Bloom = 0.8f, Vignette = 0.28f, Red = 1f, Green = 0.97f, Blue = 0.93f };
                case Look.Vivid:         return new Recipe { Tonemap = 1, Exposure = 0.15f, Contrast = 18, Saturation = 35, Bloom = 0.7f, Vignette = 0.1f };
                case Look.GoldenHour:    return new Recipe { Tonemap = 2, Exposure = 0.35f, Contrast = 14, Saturation = 15, Temperature = 40, Tint = 6, Bloom = 1.2f, Vignette = 0.2f, Red = 1f, Green = 0.92f, Blue = 0.8f };
                case Look.ColdNight:     return new Recipe { Tonemap = 2, Exposure = -0.35f, Contrast = 20, Saturation = -20, Temperature = -35, Bloom = 0.9f, Vignette = 0.3f, Red = 0.82f, Green = 0.9f, Blue = 1f };
                case Look.Horror:        return new Recipe { Tonemap = 2, Exposure = -0.6f, Contrast = 35, Saturation = -45, Temperature = -10, Tint = -12, Bloom = 0.4f, Vignette = 0.45f, Red = 0.9f, Green = 1f, Blue = 0.9f };
                case Look.BlackAndWhite: return new Recipe { Tonemap = 1, Exposure = 0.1f, Contrast = 28, Saturation = -100, Bloom = 0.5f, Vignette = 0.3f };
                default:                 return new Recipe { Tonemap = 1, Exposure = 0.1f, Contrast = 14, Saturation = 8, Bloom = 0.5f, Vignette = 0.16f };
            }
        }
    }
}
