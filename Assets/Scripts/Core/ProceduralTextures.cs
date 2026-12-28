using UnityEngine;

namespace Swordigo.Core
{
    public static class ProceduralTextures
    {
        private static Texture2D earthRockTex;
        private static Texture2D grassTopTex;
        private static Texture2D dungeonBrickTex;
        private static Texture2D stoneFloorTex;
        private static Texture2D woodTex;
        private static Sprite circleSprite;
        private static Sprite heartSprite;
        private static Sprite shardSprite;
        private static Sprite hexSprite;

        public static Material MakeLitMaterial(Color color, Texture2D tex = null, float smoothness = 0.15f, float metallic = 0f, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (tiling.HasValue)
                {
                    mat.mainTextureScale = tiling.Value;
                    if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                }
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material MakeEmissiveMaterial(Color color, Color emissionColor, float emissionIntensity = 2.0f)
        {
            var mat = MakeLitMaterial(color, null, 0.4f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
            return mat;
        }

        public static Texture2D LoadApkTexture(string baseName)
        {
            var tex = Resources.Load<Texture2D>("SwordigoTextures/" + baseName);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
            }
            return tex;
        }

        public static Texture2D GetEarthRockTexture()
        {
            if (earthRockTex != null) return earthRockTex;
            var apk = LoadApkTexture("fground1_2x");
            if (apk != null) { earthRockTex = apk; return earthRockTex; }
            int size = 128;
            earthRockTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            earthRockTex.wrapMode = TextureWrapMode.Repeat;

            // Voronoi-like cobblestone/faceted brown earth matching Swordigo screenshot 1!
            int pts = 18;
            Vector2[] seeds = new Vector2[pts];
            var rng = new System.Random(101);
            for (int i = 0; i < pts; i++) seeds[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 uv = new Vector2(x / (float)size, y / (float)size);
                    float d1 = 999f, d2 = 999f;
                    int best = 0;
                    for (int i = 0; i < pts; i++)
                    {
                        float dx = Mathf.Abs(uv.x - seeds[i].x);
                        float dy = Mathf.Abs(uv.y - seeds[i].y);
                        if (dx > 0.5f) dx = 1f - dx;
                        if (dy > 0.5f) dy = 1f - dy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < d1) { d2 = d1; d1 = d; best = i; }
                        else if (d < d2) { d2 = d; }
                    }

                    float edge = Mathf.Clamp01((d2 - d1) * 18f);
                    float shade = 0.72f + (best % 5) * 0.08f - d1 * 1.1f;
                    Color baseCol = new Color(0.56f, 0.34f, 0.14f) * shade;
                    Color crackCol = new Color(0.16f, 0.09f, 0.04f);
                    Color finalCol = Color.Lerp(crackCol, baseCol, Mathf.SmoothStep(0.1f, 0.75f, edge));
                    earthRockTex.SetPixel(x, y, finalCol);
                }
            }
            earthRockTex.Apply();
            return earthRockTex;
        }

        public static Texture2D GetGrassTopTexture()
        {
            if (grassTopTex != null) return grassTopTex;
            var apk = LoadApkTexture("grass_grass_2x");
            if (apk != null) { grassTopTex = apk; return grassTopTex; }
            int size = 128;
            grassTopTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            grassTopTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    float streak = Mathf.Sin(x * 0.38f + n * 3f) * 0.5f + 0.5f;
                    Color c1 = new Color(0.16f, 0.58f, 0.08f);
                    Color c2 = new Color(0.38f, 0.88f, 0.14f);
                    grassTopTex.SetPixel(x, y, Color.Lerp(c1, c2, Mathf.Clamp01(n * 0.7f + streak * 0.35f)));
                }
            }
            grassTopTex.Apply();
            return grassTopTex;
        }

        public static Texture2D GetDungeonBrickTexture()
        {
            if (dungeonBrickTex != null) return dungeonBrickTex;
            var apk = LoadApkTexture("cavewalls_2x");
            if (apk != null) { dungeonBrickTex = apk; return dungeonBrickTex; }
            int size = 128;
            dungeonBrickTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            dungeonBrickTex.wrapMode = TextureWrapMode.Repeat;
            int rows = 4;
            int cols = 2;
            int rh = size / rows;
            int cw = size / cols;
            for (int y = 0; y < size; y++)
            {
                int r = y / rh;
                int offset = (r % 2 == 0) ? 0 : cw / 2;
                int ly = y % rh;
                for (int x = 0; x < size; x++)
                {
                    int lx = (x + offset) % cw;
                    bool mortar = ly < 3 || lx < 3;
                    float n = Mathf.PerlinNoise(x * 0.14f + 5f, y * 0.14f + 9f);
                    if (mortar)
                    {
                        dungeonBrickTex.SetPixel(x, y, new Color(0.08f, 0.05f, 0.04f));
                    }
                    else
                    {
                        float cellTone = 0.82f + (((r * 7 + ((x + offset) / cw) * 13) % 5) * 0.07f);
                        Color baseC = new Color(0.28f, 0.18f, 0.12f) * cellTone * (0.8f + n * 0.4f);
                        dungeonBrickTex.SetPixel(x, y, baseC);
                    }
                }
            }
            dungeonBrickTex.Apply();
            return dungeonBrickTex;
        }

        public static Texture2D GetStoneFloorTexture()
        {
            if (stoneFloorTex != null) return stoneFloorTex;
            var apk = LoadApkTexture("stone_2x");
            if (apk != null) { stoneFloorTex = apk; return stoneFloorTex; }
            int size = 128;
            stoneFloorTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            stoneFloorTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.09f + 2f, y * 0.09f + 4f);
                    float n2 = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    float v = 0.36f + n * 0.22f + n2 * 0.08f;
                    stoneFloorTex.SetPixel(x, y, new Color(v, v * 0.99f, v * 1.02f));
                }
            }
            stoneFloorTex.Apply();
            return stoneFloorTex;
        }

        public static Texture2D GetWoodTexture()
        {
            if (woodTex != null) return woodTex;
            var apk = LoadApkTexture("fwood2_2x");
            if (apk != null) { woodTex = apk; return woodTex; }
            int size = 64;
            woodTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            woodTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.Sin(y * 0.45f + Mathf.PerlinNoise(x * 0.15f, y * 0.1f) * 3f) * 0.5f + 0.5f;
                    woodTex.SetPixel(x, y, Color.Lerp(new Color(0.32f, 0.18f, 0.08f), new Color(0.55f, 0.35f, 0.15f), grain));
                }
            }
            woodTex.Apply();
            return woodTex;
        }

        public static Sprite GetCircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.85f, 1.0f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return circleSprite;
        }

        public static Sprite GetHeartSprite()
        {
            if (heartSprite != null) return heartSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float py = (y / (float)(size - 1)) * 2.4f - 1.15f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x / (float)(size - 1)) * 2.4f - 1.2f;
                    // Implicit heart curve
                    float a = px * px + py * py - 0.85f;
                    float val = a * a * a - px * px * py * py * py;
                    if (val <= 0f)
                    {
                        float shade = Mathf.Clamp01(0.75f + (py + 0.4f) * 0.35f - Mathf.Abs(px) * 0.15f);
                        bool rim = val > -0.09f;
                        tex.SetPixel(x, y, rim ? Color.white : new Color(0.95f * shade, 0.12f * shade, 0.12f * shade, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            heartSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return heartSprite;
        }

        public static Sprite GetShardSprite()
        {
            if (shardSprite != null) return shardSprite;
            int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float py = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Abs(px) * 1.35f + Mathf.Abs(py);
                    if (d <= 0.85f)
                    {
                        float glint = Mathf.Clamp01(1f - Mathf.Abs(px + 0.25f) * 2.2f);
                        Color col = Color.Lerp(new Color(0.15f, 0.55f, 0.95f), new Color(0.85f, 0.97f, 1f), glint * 0.8f);
                        if (d > 0.72f) col = new Color(0.9f, 0.95f, 1f);
                        tex.SetPixel(x, y, col);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            shardSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48);
            return shardSprite;
        }

        public static Sprite GetHexSprite()
        {
            if (hexSprite != null) return hexSprite;
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float py = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x / (float)(size - 1)) * 2f - 1f;
                    // Flat-top hexagon SDF
                    float ax = Mathf.Abs(px);
                    float ay = Mathf.Abs(py);
                    float d = Mathf.Max(ay, ax * 0.866f + ay * 0.5f);
                    if (d <= 0.92f)
                    {
                        bool rim = d > 0.78f;
                        tex.SetPixel(x, y, rim ? new Color(1f, 0.95f, 0.80f, 1f) : new Color(1f, 1f, 1f, 0.94f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            hexSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64);
            return hexSprite;
        }
    }
}
