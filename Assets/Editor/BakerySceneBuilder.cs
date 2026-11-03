using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Assembles a room from individual pieces of the supplied bakery pack.
// The flattened bakery scene and the user's reference image are never loaded here.
public static class BakerySceneBuilder
{
    const string ScenePath = "Assets/Scenes/BakeryScene.unity";
    const string PieceFolder = "Assets/Sprites/Bakery/RoomPieces";
    const string PreviewPath = "/Users/matthewdelpreto/Documents/Codex/2026-10-30/if-i/outputs/bakery-tile-scene.png";
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static string Root => Directory.GetParent(Application.dataPath).FullName;
    static Color Rose = new Color(1f, .47f, .63f);
    static Color DarkRose = new Color(.36f, .13f, .20f);

    [MenuItem("Tools/Bakery/Build Reference Layout")]
    public static void BuildBakery()
    {
        Directory.CreateDirectory(PieceFolder);
        using (var sheets = new SheetSources())
        {
            // Extract the actual tile interiors, excluding the sample-sheet frames.
            Save("FloorSquare", Crop(sheets.tiles, 280 + 42, 280 + 42, 42, 42));
            Save("WallPanel", Crop(sheets.tiles, 35, 560 + 30, 220, 207));
            Save("CounterPanel", Crop(sheets.tiles, 35, 560 + 30, 220, 207));
            Save("Wood", Crop(sheets.tiles, 35, 280 + 39, 210, 208));
            Save("Tablecloth", Crop(sheets.tiles, 280 + 39, 280 + 40, 211, 207));
            Save("EntranceMat", Crop(sheets.tiles, 1120 + 55, 280 + 94, 171, 96));
            var plant = Crop(sheets.tiles, 1960 + 65, 840 + 43, 140, 177);
            FloodOutside(plant, true);
            Save("Plant", Trim(plant));
            string[] names = { "BrickOven", "PastryCase", "Espresso", "CafeTable", "FlourSacks", "BreadShelf", "CakeStand", "CroissantBasket", "MixingBowl" };
            // Hand-fitted bounds avoid clipping a prop or picking up pixels from a neighbouring row.
            RectInt[] bounds = {
                new RectInt(90, 0, 470, 442), new RectInt(670, 15, 600, 420), new RectInt(1370, 20, 480, 415),
                new RectInt(25, 490, 610, 355), new RectInt(730, 445, 500, 410), new RectInt(1315, 445, 580, 410),
                new RectInt(100, 870, 490, 405), new RectInt(705, 875, 540, 400), new RectInt(1315, 860, 555, 415)
            };
            for (int i = 0; i < names.Length; i++)
            {
                var b = bounds[i];
                var piece = Crop(sheets.props, b.x, b.y, b.width, b.height);
                FloodOutside(piece, false);
                Save(names[i], Trim(piece));
            }
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        sprites.Clear();
        foreach (string file in Directory.GetFiles(PieceFolder, "*.png"))
        {
            string path = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = 100;
            importer.spritePivot = new Vector2(.5f, .5f);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            sprites[Path.GetFileNameWithoutExtension(file)] = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
        }
        CreateTile("Floor_Cream", "FloorSquare", Color.white, .98f);
        CreateTile("Floor_Rose", "FloorSquare", new Color(1f, .66f, .80f), .98f);
        CreateTile("Floor_Grout", "FloorSquare", new Color(.81f, .57f, .55f), 1f);
        CreateTile("Back_Wainscot", "WallPanel", Color.white, 1f);
        CreateEntryTile("Entry_Cream", Color.white);
        CreateEntryTile("Entry_Grout", new Color(.81f, .57f, .55f));
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(8, 4.8f, -10);
        var camera = cameraGo.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6.05f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.045f, .025f, .035f);
        var light = new GameObject("Warm Global Light", typeof(Light2D)).GetComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1;
        var grid = new GameObject("01 - Joined floor and back wall", typeof(Grid));
        Map(grid.transform, "Grout", -30);
        Map(grid.transform, "Pink and cream checker floor", -20);
        Map(grid.transform, "Back wall wainscot", -5);

        var frame = new GameObject("02 - Pink room frame and open entrance").transform;
        // Layered edge strips use the same cropped floor tile, tinted to match the pink cabinetry.
        FrameStrip(frame, "Left wall", new Vector2(.10f, 5.05f), new Vector2(.42f, 10.65f));
        FrameStrip(frame, "Right wall", new Vector2(15.90f, 5.05f), new Vector2(.42f, 10.65f));
        FrameStrip(frame, "Back wall cap", new Vector2(8, 10.18f), new Vector2(16.2f, .44f));
        FrameStrip(frame, "Front wall left", new Vector2(3.45f, .08f), new Vector2(7.12f, .42f));
        FrameStrip(frame, "Front wall right", new Vector2(12.55f, .08f), new Vector2(7.12f, .42f));
        FrameStrip(frame, "Entry left jamb", new Vector2(6.98f, -.29f), new Vector2(.28f, .9f));
        FrameStrip(frame, "Entry right jamb", new Vector2(9.02f, -.29f), new Vector2(.28f, .9f));
        Piece(frame, "Entry threshold", "Wood", new Vector2(8, -.64f), new Vector2(2.08f, .22f), 12);
        Piece(frame, "Welcome mat", "EntranceMat", new Vector2(8, -.18f), new Vector2(1.64f, .54f), 13, new Color(1, .83f, .95f));

        var kitchen = new GameObject("03 - Cookie production line").transform;
        Counter(kitchen, "Ingredient and mixing bench", 1.0f, 6.85f, 8.57f, 1.25f);
        Counter(kitchen, "Cooling and drinks bench", 9.15f, 15.0f, 8.57f, 1.25f);
        Piece(kitchen, "01 Ingredients - flour sacks", "FlourSacks", new Vector2(2.25f, 9.12f), new Vector2(1.23f, 1.11f), 20);
        Piece(kitchen, "02 Mix and shape - dough bowl", "MixingBowl", new Vector2(5.25f, 9.13f), new Vector2(1.25f, 1.08f), 20);
        Piece(kitchen, "03 Bake - brick oven", "BrickOven", new Vector2(8, 8.95f), new Vector2(2.15f, 2.18f), 22);
        Piece(kitchen, "04 Cooling - pastry basket", "CroissantBasket", new Vector2(10.55f, 9.13f), new Vector2(1.18f, .9f), 20);
        Piece(kitchen, "Coffee machine", "Espresso", new Vector2(13.25f, 9.15f), new Vector2(1.36f, 1.12f), 20);
        Obstacle(kitchen, "Oven footprint", new Vector2(8, 8.52f), new Vector2(2.0f, 1.1f));
        Anchor(kitchen, "01 - Collect ingredients", new Vector2(2.25f, 7.65f));
        Anchor(kitchen, "02 - Mix cookie dough", new Vector2(5.25f, 7.65f));
        Anchor(kitchen, "03 - Bake cookie", new Vector2(8, 7.48f));
        Anchor(kitchen, "04 - Cool cookie", new Vector2(10.55f, 7.65f));

        var island = new GameObject("04 - Central display and serving island").transform;
        Counter(island, "Joined island cabinets", 4.0f, 12.15f, 5.33f, 1.13f);
        Piece(island, "Long glass pastry display", "PastryCase", new Vector2(8.0f, 6.25f), new Vector2(4.72f, 1.72f), 25);
        Piece(island, "Croissant basket at service end", "CroissantBasket", new Vector2(4.72f, 6.03f), new Vector2(1.0f, .78f), 26);
        Piece(island, "Celebration cake", "CakeStand", new Vector2(11.3f, 6.13f), new Vector2(.84f, 1.11f), 26);
        Piece(island, "Small island plant", "Plant", new Vector2(12.0f, 6.14f), new Vector2(.45f, .68f), 27);
        Obstacle(island, "Complete island footprint", new Vector2(8.08f, 5.72f), new Vector2(8.15f, 1.82f));
        Anchor(island, "05 - Serve finished cookie", new Vector2(8, 4.33f));

        var shelves = new GameObject("05 - Fitted bread shelves").transform;
        for (int i = 0; i < 3; i++)
            Piece(shelves, "Bread shelf " + (i + 1), "BreadShelf", new Vector2(1.12f, 6.57f - i * 1.14f), new Vector2(1.46f, 1.18f), 15 + i);
        Obstacle(shelves, "Shelf footprint", new Vector2(1.12f, 5.25f), new Vector2(1.5f, 3.7f));

        var cafe = new GameObject("06 - Two cafe seating areas").transform;
        CafeTable(cafe, "Left cafe table", new Vector2(4.25f, 2.05f));
        CafeTable(cafe, "Right cafe table", new Vector2(11.65f, 2.05f));
        var greenery = new GameObject("07 - Corner greenery").transform;
        Piece(greenery, "Back left plant", "Plant", new Vector2(.95f, 9.43f), new Vector2(.68f, .99f), 28);
        Piece(greenery, "Right side plant", "Plant", new Vector2(14.9f, 7.15f), new Vector2(.82f, 1.2f), 28);
        Piece(greenery, "Front right plant", "Plant", new Vector2(14.9f, 1.03f), new Vector2(.86f, 1.24f), 28);
        new GameObject("Player Spawn - entrance").transform.position = new Vector3(8, 1.2f, 0);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorApplication.delayCall += FinishTilemaps;
    }

    static void FinishTilemaps()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var maps = Object.FindObjectsByType<Tilemap>();
        var grout = maps.First(m => m.name == "Grout");
        var floor = maps.First(m => m.name == "Pink and cream checker floor");
        var wall = maps.First(m => m.name == "Back wall wainscot");
        var cream = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Floor_Cream.asset");
        var rose = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Floor_Rose.asset");
        var groutTile = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Floor_Grout.asset");
        var wallTile = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Back_Wainscot.asset");
        var entryCream = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Entry_Cream.asset");
        var entryGrout = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/Entry_Grout.asset");
        for (int y = 0; y < 10; y++) for (int x = 0; x < 16; x++)
        {
            grout.SetTile(new Vector3Int(x, y, 0), groutTile);
            floor.SetTile(new Vector3Int(x, y, 0), (x + y) % 2 == 0 ? cream : rose);
        }
        for (int x = 7; x <= 8; x++) { grout.SetTile(new Vector3Int(x, -1, 0), entryGrout); floor.SetTile(new Vector3Int(x, -1, 0), entryCream); }
        for (int x = 0; x < 16; x++) wall.SetTile(new Vector3Int(x, 9, 0), wallTile);
        foreach (var map in maps) { map.RefreshAllTiles(); EditorUtility.SetDirty(map); }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorApplication.delayCall += SavePreview;
        Debug.Log("Reference-inspired bakery assembled from the supplied tile and prop sheets. Floor tiles: " + floor.GetUsedTilesCount());
    }

    static void SavePreview()
    {
        var camera = Camera.main;
        if (!camera) return;
        var target = new RenderTexture(1600, 1100, 24);
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var texture = new Texture2D(1600, 1100, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 1600, 1100), 0, 0);
        texture.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(PreviewPath));
        File.WriteAllBytes(PreviewPath, texture.EncodeToPNG());
        camera.targetTexture = previous;
        RenderTexture.active = active;
        target.Release();
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(target);
    }

    static void CafeTable(Transform parent, string name, Vector2 position)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        Piece(root, "Wood table and chairs", "CafeTable", position, new Vector2(3.1f, 1.82f), 18);
        Piece(root, "Pink checker tablecloth", "Tablecloth", position + new Vector2(0, .22f), new Vector2(1.36f, 1.13f), 19, new Color(1f, .72f, .86f));
        Piece(root, "Tiny cake centerpiece", "CakeStand", position + new Vector2(0, .3f), new Vector2(.40f, .53f), 20);
        Obstacle(root, "Table and chairs footprint", position, new Vector2(2.8f, 1.45f));
    }

    static void Counter(Transform parent, string name, float left, float right, float y, float height)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        float width = right - left;
        Piece(root, "Ground shadow", "FloorSquare", new Vector2((left + right) / 2, y - height * .5f - .06f), new Vector2(width + .12f, .16f), 6, new Color(.22f, .09f, .12f, .6f));
        int count = Mathf.CeilToInt(width);
        float section = width / count;
        for (int i = 0; i < count; i++)
            Piece(root, "Cabinet section " + (i + 1), "CounterPanel", new Vector2(left + section * (i + .5f), y), new Vector2(section + .005f, height), 10);
        Piece(root, "Continuous cream worktop", "FloorSquare", new Vector2((left + right) / 2, y + height * .5f - .05f), new Vector2(width + .12f, .20f), 12);
        Piece(root, "Wooden base trim", "Wood", new Vector2((left + right) / 2, y - height * .5f + .04f), new Vector2(width + .04f, .12f), 12, new Color(.74f, .53f, .48f));
        Obstacle(root, "Cabinet footprint", new Vector2((left + right) / 2, y - .12f), new Vector2(width, height * .80f));
    }

    static void FrameStrip(Transform parent, string name, Vector2 p, Vector2 size)
    {
        bool vertical = size.y > size.x;
        Piece(parent, name + " outline", "FloorSquare", p, size + Vector2.one * .07f, 35, DarkRose);
        Piece(parent, name, "FloorSquare", p, size, 36, Rose);
        Piece(parent, name + " highlight", "FloorSquare", p + (vertical ? new Vector2(.04f, 0) : new Vector2(0, .06f)), vertical ? new Vector2(.09f, size.y) : new Vector2(size.x, .08f), 37, new Color(1f, .74f, .82f));
        Obstacle(parent, name + " collider", p, size);
    }

    static GameObject Piece(Transform parent, string name, string key, Vector2 p, Vector2 size, int order, Color? tint = null)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(p.x, p.y, 0);
        var renderer = go.GetComponent<SpriteRenderer>();
        var sprite = sprites.ContainsKey(key) ? sprites[key] : AssetDatabase.LoadAllAssetsAtPath(PieceFolder + "/" + key + ".png").OfType<Sprite>().First();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.color = tint ?? Color.white;
        go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
        return go;
    }
    static void Obstacle(Transform parent, string name, Vector2 p, Vector2 size)
    {
        var go = new GameObject(name, typeof(BoxCollider2D));
        go.transform.SetParent(parent, false);
        go.transform.position = p;
        go.GetComponent<BoxCollider2D>().size = size;
    }
    static void Anchor(Transform parent, string name, Vector2 p)
    {
        var go = new GameObject(name + " - interaction anchor");
        go.transform.SetParent(parent, false);
        go.transform.position = p;
    }
    static void Map(Transform parent, string name, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
    }
    static void CreateTile(string name, string spriteKey, Color color, float scale)
    {
        string path = PieceFolder + "/" + name + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
        var sprite = sprites[spriteKey];
        tile.sprite = sprite;
        tile.color = color;
        tile.colliderType = Tile.ColliderType.None;
        tile.transform = Matrix4x4.Scale(new Vector3(scale / sprite.bounds.size.x, scale / sprite.bounds.size.y, 1));
        EditorUtility.SetDirty(tile);
    }
    static void CreateEntryTile(string name, Color color)
    {
        CreateTile(name, "FloorSquare", color, 1f);
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(PieceFolder + "/" + name + ".asset");
        var sprite = sprites["FloorSquare"];
        tile.transform = Matrix4x4.TRS(new Vector3(0, .15f, 0), Quaternion.identity, new Vector3(1 / sprite.bounds.size.x, .7f / sprite.bounds.size.y, 1));
        EditorUtility.SetDirty(tile);
    }
    static Texture2D Crop(Texture2D source, int x, int top, int width, int height)
    {
        var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.SetPixels(source.GetPixels(x, source.height - top - height, width, height));
        result.Apply();
        return result;
    }
    static void FloodOutside(Texture2D texture, bool darkOutline)
    {
        int w = texture.width, h = texture.height;
        var pixels = texture.GetPixels32();
        var seen = new bool[pixels.Length];
        var queue = new Queue<int>();
        Action<int> add = i =>
        {
            if (seen[i]) return;
            var p = pixels[i];
            bool dark = p.r < 65 && p.g < 75 && p.b < 65;
            bool green = p.g > p.r * 1.05f && p.g > p.b * 1.15f;
            bool pass = darkOutline ? !(dark || green) : (p.r > 235 && p.g > 235 && p.b > 235);
            if (!pass) return;
            seen[i] = true; queue.Enqueue(i);
        };
        for (int x = 0; x < w; x++) { add(x); add((h - 1) * w + x); }
        for (int y = 0; y < h; y++) { add(y * w); add(y * w + w - 1); }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), x = i % w, y = i / w;
            pixels[i].a = 0;
            if (x > 0) add(i - 1); if (x < w - 1) add(i + 1);
            if (y > 0) add(i - w); if (y < h - 1) add(i + w);
        }
        texture.SetPixels32(pixels); texture.Apply();
    }
    static Texture2D Trim(Texture2D texture)
    {
        var pixels = texture.GetPixels32();
        int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
        for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
            if (pixels[y * texture.width + x].a > 0) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        if (maxX < 0) throw new Exception("Piece was empty after removing its background.");
        var result = new Texture2D(maxX - minX + 1, maxY - minY + 1, TextureFormat.RGBA32, false);
        result.SetPixels(texture.GetPixels(minX, minY, result.width, result.height)); result.Apply();
        Object.DestroyImmediate(texture);
        return result;
    }
    static void Save(string name, Texture2D texture)
    {
        File.WriteAllBytes(PieceFolder + "/" + name + ".png", texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }
    sealed class SheetSources : IDisposable
    {
        public Texture2D tiles = Read("bakery_interior_tileset_topdown.png");
        public Texture2D props = Read("bakery_props_sheet_topdown.png");
        static Texture2D Read(string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(Root, "OriginalArtBackup", name)));
            return texture;
        }
        public void Dispose() { Object.DestroyImmediate(tiles); Object.DestroyImmediate(props); }
    }
}
