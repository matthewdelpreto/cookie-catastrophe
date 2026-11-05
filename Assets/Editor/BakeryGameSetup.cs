using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using FoxAndFlour;
using Object = UnityEngine.Object;

public static class BakeryGameSetup
{
    const string ScenePath = "Assets/Scenes/BakeryScene.unity";
    const string Art = "Assets/Sprites/Bakery/Gameplay";
    const string Pieces = "Assets/Sprites/Bakery/RoomPieces";
    const string Outputs = "/Users/matthewdelpreto/Documents/Codex/2026-10-30/if-i/outputs";

    [MenuItem("Tools/Bakery/1 - Polish Room for Cookie Catastrophe")]
    public static void PolishRoom()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory(Art);
        SaveRadial("SoftShadow", true);
        SaveRadial("PickupHalo", false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Import(Art + "/SoftShadow.png", 100, new Vector2(.5f,.5f));
        Import(Art + "/PickupHalo.png", 100, new Vector2(.5f,.5f));
        var marker = GameObject.Find("Room polish - cookie scramble");
        if (!marker)
        {
            marker = new GameObject("Room polish - cookie scramble");
            Find("04 - Central").position += Vector3.down * .22f;
            var tables = Find("06 - Two");
            tables.GetChild(0).position += new Vector3(-.15f,-.12f,0);
            tables.GetChild(1).position += new Vector3(.15f,-.12f,0);
            foreach (var transform in Object.FindObjectsByType<Transform>())
                if (transform.name.EndsWith("- interaction anchor")) Object.DestroyImmediate(transform.gameObject);
            var boundary = new GameObject("Entrance threshold - map boundary", typeof(BoxCollider2D));
            boundary.transform.SetParent(marker.transform,false); boundary.transform.position = new Vector3(8,-.70f,0); boundary.GetComponent<BoxCollider2D>().size = new Vector2(2.1f,.12f);
            foreach (var renderer in Find("02 - Pink").GetComponentsInChildren<SpriteRenderer>()) renderer.sortingOrder += 2000;
            Shadow(marker.transform,"Left table grounding",new Vector2(4.10f,1.12f),new Vector2(2.95f,.55f));
            Shadow(marker.transform,"Right table grounding",new Vector2(11.80f,1.12f),new Vector2(2.95f,.55f));
            foreach (var plant in Find("07 - Corner").GetComponentsInChildren<SpriteRenderer>())
            {
                var foot = new Vector2(plant.transform.position.x, plant.bounds.min.y + .12f);
                Shadow(marker.transform,plant.name + " soft shadow",foot,new Vector2(.62f,.20f));
                var collision = new GameObject(plant.name + " pot collision",typeof(CircleCollider2D)); collision.transform.SetParent(marker.transform,false); collision.transform.position = foot; collision.GetComponent<CircleCollider2D>().radius = .22f;
                Group(plant.transform,1000-Mathf.RoundToInt(foot.y*50));
            }
        }
        Group(Find("03 - Cookie"),595);
        Group(Find("04 - Central"),785);
        Group(Find("05 - Fitted"),825);
        foreach (Transform table in Find("06 - Two")) Group(table,945);
        var cream = AssetDatabase.LoadAssetAtPath<Tile>(Pieces+"/Floor_Cream.asset");
        var rose = AssetDatabase.LoadAssetAtPath<Tile>(Pieces+"/Floor_Rose.asset");
        var grout = AssetDatabase.LoadAssetAtPath<Tile>(Pieces+"/Floor_Grout.asset");
        rose.color = new Color(1,.72f,.84f);
        grout.color = new Color(.87f,.65f,.62f);
        foreach (var tile in new[] {cream,rose})
        {
            tile.transform = Matrix4x4.Scale(new Vector3(.994f/tile.sprite.bounds.size.x,.994f/tile.sprite.bounds.size.y,1));
            EditorUtility.SetDirty(tile);
        }
        EditorUtility.SetDirty(grout);
        foreach (var map in Object.FindObjectsByType<Tilemap>()) map.RefreshAllTiles();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene,ScenePath);
        SaveRoomPreview();
        Debug.Log("Room polished: softer floor joins, grounded furniture, wider rear aisle, depth sorting, and a closed map boundary.");
    }

    [MenuItem("Tools/Bakery/2 - Install Playable Cookie Catastrophe")]
    public static void InstallGame()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        if (!GameObject.Find("Room polish - cookie scramble")) { PolishRoom(); scene = EditorSceneManager.GetActiveScene(); }
        SliceSheet(Art+"/FoxWalkSheet.png",4,4,"FoxWalk",256,224,true);
        SliceSheet(Art+"/OddIngredientSheet.png",3,2,"OddIngredient",128,106,false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var frames = new Sprite[16];
        for(int i=0;i<16;i++) frames[i]=Import(Art+$"/FoxWalk_{i:00}.png",220,new Vector2(.5f,0));
        var icons = new Sprite[6];
        for(int i=0;i<6;i++) icons[i]=Import(Art+$"/OddIngredient_{i:00}.png",128,new Vector2(.5f,.5f));
        foreach (var old in Object.FindObjectsByType<BakeryGame>()) Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<FoxMotor>()) Object.DestroyImmediate(old.gameObject);
        var player = new GameObject("Fox Player",typeof(Rigidbody2D),typeof(CircleCollider2D),typeof(SortingGroup),typeof(FoxMotor));
        player.transform.position = new Vector3(8,1.15f,0);
        var body=player.GetComponent<Rigidbody2D>(); body.gravityScale=0; body.constraints=RigidbodyConstraints2D.FreezeRotation; body.interpolation=RigidbodyInterpolation2D.Interpolate; body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var material=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Art+"/FoxNoFriction.physicsMaterial2D");
        if(!material){material=new PhysicsMaterial2D("FoxNoFriction");AssetDatabase.CreateAsset(material,Art+"/FoxNoFriction.physicsMaterial2D");}
        material.friction=0; material.bounciness=0; EditorUtility.SetDirty(material);
        var collision=player.GetComponent<CircleCollider2D>(); collision.radius=.22f; collision.offset=new Vector2(0,.19f); collision.sharedMaterial=material;
        var motor=player.GetComponent<FoxMotor>(); motor.walkFrames=frames; motor.depth=player.GetComponent<SortingGroup>(); motor.depth.sortingOrder=943;
        var visual=new GameObject("Animated fox",typeof(SpriteRenderer));visual.transform.SetParent(player.transform,false);visual.transform.localPosition=new Vector3(0,-.035f,0);motor.visual=visual.GetComponent<SpriteRenderer>();motor.visual.sprite=frames[1];motor.visual.sortingOrder=1;
        var shadow=new GameObject("Fox grounding shadow",typeof(SpriteRenderer));shadow.transform.SetParent(player.transform,false);shadow.transform.localPosition=new Vector3(0,.10f,0);var shadowRenderer=shadow.GetComponent<SpriteRenderer>();shadowRenderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/SoftShadow.png");shadowRenderer.color=new Color(.25f,.10f,.15f,.32f);shadowRenderer.sortingOrder=0;shadow.transform.localScale=new Vector3(.53f/shadowRenderer.sprite.bounds.size.x,.20f/shadowRenderer.sprite.bounds.size.y,1);
        var game=new GameObject("Cookie Catastrophe - five impossible cookies",typeof(BakeryGame)).GetComponent<BakeryGame>();game.fox=motor;motor.game=game;game.ingredientSprites=icons.Take(4).ToArray();game.cookieSprites=icons.Skip(4).ToArray();game.haloSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/PickupHalo.png");game.dustSprite=game.haloSprite;
        var camera=Camera.main;
        if(!camera.GetComponent<BakeryCamera>())camera.gameObject.AddComponent<BakeryCamera>();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"COOKIE_SCRAMBLE_README.md"),
            "# Cookie Catastrophe\n\nOpen Assets/Scenes/BakeryScene.unity and press Play.\n\n- Enter starts or retries a batch of five cookies. There is no time limit. A stopwatch tracks active play and stops as soon as the final cookie is made; pauses stop the clock. The fastest completed batch is saved separately for each cookie goal.\n- WASD / arrows move the fox. Space dashes; the bottom meter shows the cooldown.\n- Touch a sock, soap, and either a bolt or pickle to automatically make a ridiculous cookie.\n- Collect only the three ingredients shown at the top. Every cookie earns 100 points. Consecutive orders without touching a wrong ingredient earn 110, 120, then 130 points per cookie. A wrong ingredient stays on the floor, resets the streak, and removes the current cookie bonus; collect the correct ingredient to finish.\n- Escape pauses/resumes. M toggles sound.\n- The batch ends after the fifth cookie. Your personal best is saved locally for each cookie goal. Change Cookie Goal on the BakeryGame component to adjust batch length.\n\nThe room is built from the original tile and prop pack. FoxWalkSheet is a generated animation derivative of the original fox. The sixteen directional frames are sliced and normalized by the editor setup. The six OddIngredient icons and cookies were generated to match the absurd baking theme; original art is retained. Audio cues are synthesized in BakeryGame.cs.\n\nScripts are in Assets/Scripts/Bakery. Room and game setup commands are under Tools > Bakery. Rebuilding the original reference layout removes gameplay, so use Install Playable Cookie Catastrophe afterward.\n");
        Debug.Log("Cookie Catastrophe installed. Press Play, then Enter. The fox has 16 directional animation frames.");
    }

    [MenuItem("Tools/Bakery/Capture Gameplay Preview")]
    public static void CaptureGameplay()
    {
        Directory.CreateDirectory(Outputs);
        ScreenCapture.CaptureScreenshot(Outputs+"/cookie-scramble-gameplay.png");
    }
    static Transform Find(string prefix) => Object.FindObjectsByType<Transform>().First(t=>t.name.StartsWith(prefix));
    static void Group(Transform root,int order){var group=root.GetComponent<SortingGroup>();if(!group)group=root.gameObject.AddComponent<SortingGroup>();group.sortingOrder=order;}
    static void Shadow(Transform parent,string name,Vector2 p,Vector2 size)
    {
        var go=new GameObject(name,typeof(SpriteRenderer));go.transform.SetParent(parent,false);go.transform.position=p;var renderer=go.GetComponent<SpriteRenderer>();renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/SoftShadow.png");renderer.color=new Color(.25f,.10f,.15f,.22f);renderer.sortingOrder=-1;go.transform.localScale=new Vector3(size.x/renderer.sprite.bounds.size.x,size.y/renderer.sprite.bounds.size.y,1);
    }
    static void SaveRadial(string name,bool shadow)
    {
        const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){float distance=Vector2.Distance(new Vector2(x+.5f,y+.5f),Vector2.one*32)/32;float alpha=shadow?Mathf.Pow(Mathf.Clamp01(1-distance),1.2f):Mathf.Clamp01((1-distance)*3);pixels[y*size+x]=new Color(1,1,1,alpha);}
        texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(Art+"/"+name+".png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
    }
    static Sprite Import(string path,float ppu,Vector2 pivot)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;importer.SetTextureSettings(settings);
        importer.spritePixelsPerUnit=ppu;importer.filterMode=path.Contains("Shadow")||path.Contains("Halo")?FilterMode.Bilinear:FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.maxTextureSize=512;importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }
    static void SliceSheet(string path,int columns,int rows,string prefix,int canvasSize,int desiredHeight,bool fox)
    {
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes(path));var pixels=source.GetPixels32();
        for(int row=0;row<rows;row++)for(int column=0;column<columns;column++)
        {
            int left=Mathf.RoundToInt(column*source.width/(float)columns),right=Mathf.RoundToInt((column+1)*source.width/(float)columns);
            int top=Mathf.RoundToInt(row*source.height/(float)rows),bottom=Mathf.RoundToInt((row+1)*source.height/(float)rows);
            int minX=right,minY=source.height-top,maxX=-1,maxY=-1;
            for(int y=source.height-bottom;y<source.height-top;y++)for(int x=left;x<right;x++)if(pixels[y*source.width+x].a>210){minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            if(maxX<0)throw new Exception("Empty sprite cell in "+path);
            int width=maxX-minX+1,height=maxY-minY+1;
            float scale=Mathf.Min(desiredHeight/(float)height,(canvasSize-16)/(float)width);
            int outputW=Mathf.RoundToInt(width*scale),outputH=Mathf.RoundToInt(height*scale);
            int offsetX=(canvasSize-outputW)/2,offsetY=fox?8:(canvasSize-outputH)/2;
            var output=new Texture2D(canvasSize,canvasSize,TextureFormat.RGBA32,false);var data=new Color32[canvasSize*canvasSize];
            for(int y=0;y<outputH;y++)for(int x=0;x<outputW;x++)
            {
                var p=pixels[(minY+Mathf.Min(height-1,Mathf.FloorToInt(y/scale)))*source.width+minX+Mathf.Min(width-1,Mathf.FloorToInt(x/scale))];
                if(p.a<210)p=new Color32(0,0,0,0);else p.a=255;
                data[(offsetY+y)*canvasSize+offsetX+x]=p;
            }
            output.SetPixels32(data);output.Apply();File.WriteAllBytes(Art+$"/{prefix}_{row*columns+column:00}.png",output.EncodeToPNG());Object.DestroyImmediate(output);
        }
        Object.DestroyImmediate(source);
    }
    static void SaveRoomPreview()
    {
        var camera=Camera.main;var target=new RenderTexture(1600,1100,24);var previous=camera.targetTexture;var active=RenderTexture.active;camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        var image=new Texture2D(1600,1100,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1100),0,0);image.Apply();Directory.CreateDirectory(Outputs);File.WriteAllBytes(Outputs+"/bakery-polished-room.png",image.EncodeToPNG());camera.targetTexture=previous;RenderTexture.active=active;target.Release();Object.DestroyImmediate(image);Object.DestroyImmediate(target);
    }
}
