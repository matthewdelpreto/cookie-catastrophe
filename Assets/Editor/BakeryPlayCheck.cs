using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FoxAndFlour;
using Object = UnityEngine.Object;

// Editor-only integration checks exercise actual physics triggers and keyboard-driven movement.
[InitializeOnLoad]
public static class BakeryPlayCheck
{
    const string Flag="BakeryIntegrationChecks";
    const string Report="/Users/matthewdelpreto/Documents/Codex/2026-10-30/if-i/work/gameplay-checks.txt";
    static BakeryGame game;
    static Keyboard keyboard;
    static int step;
    static double at;
    static StringBuilder report;
    static bool active, hadBest;
    static int oldBest;
    static float pausedTime;
    static Vector2 pausedPosition;
    static Sprite previousFrame;
    static int runtimeErrors;
    static BakeryPlayCheck(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("Tools/Bakery/Run Gameplay Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before running the integration checks."); return; }
        SessionState.SetBool(Flag,true);
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange change)
    {
        if(change==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag,false))
        {
            active=true;step=0;at=EditorApplication.timeSinceStartup;report=new StringBuilder("Fox & Flour integration checks\n");runtimeErrors=0;
            hadBest=PlayerPrefs.HasKey("FoxAndFlour.BestScore.v1");oldBest=PlayerPrefs.GetInt("FoxAndFlour.BestScore.v1",0);
            Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
        }
        if(change==PlayModeStateChange.ExitingPlayMode && active) Finish(false,"Play mode ended before checks completed.");
    }
    static void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){runtimeErrors++;report.AppendLine("RUNTIME ERROR: "+message);}}
    static void SendKeys(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
    static void Next(){step++;at=EditorApplication.timeSinceStartup;}
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);report.AppendLine("PASS: "+message);}
    static void Touch(Ingredient ingredient)
    {
        var pickup=Object.FindObjectsByType<IngredientPickup>().First(p=>p.ingredient==ingredient);
        game.fox.ResetForRound((Vector2)pickup.transform.position-new Vector2(0,.19f));
        Physics2D.SyncTransforms();
    }
    static void Tick()
    {
        if(!active)return;
        try
        {
            double elapsed=EditorApplication.timeSinceStartup-at;
            switch(step)
            {
                case 0:
                    if(elapsed<.6)return;
                    game=Object.FindAnyObjectByType<BakeryGame>();Check(game&&game.State==RoundState.Ready,"Game opens on the ready screen.");
                    keyboard=InputSystem.AddDevice<Keyboard>();
                    Check(game.fox.walkFrames.Length==16 && game.fox.walkFrames.All(f=>f),"All sixteen directional fox frames are assigned.");
                    Check(game.ingredientSprites.Length==4&&game.cookieSprites.Length==2,"Ingredient and cookie art is assigned.");
                    game.StartRound();CheckReachability();game.StartRound();
                    game.fox.ResetForRound(new Vector2(1,2.7f));previousFrame=game.fox.visual.sprite;
                    SendKeys(Key.A,Key.Space);Next();break;
                case 1:
                    if(elapsed<.12)SendKeys(Key.A,Key.Space);else SendKeys(Key.A);
                    if(elapsed<.7)return;
                    Check(game.fox.transform.position.x>.47f && game.fox.transform.position.x<.70f,"A keyboard dash into the left wall stops at the wall.");
                    Check(game.fox.visual.sprite!=previousFrame,"Moving left selects a directional walk frame.");
                    Check(game.fox.DashCharge<1,"Dashing consumes the cooldown meter.");
                    SendKeys();Touch(Ingredient.Flour);Next();break;
                case 2:
                    if(elapsed<.14)return;
                    Check(game.HasFlour,"A physics trigger collects flour.");Touch(Ingredient.Sugar);Next();break;
                case 3:
                    if(elapsed<.14)return;
                    Check(game.HasSugar,"A physics trigger collects sugar.");Touch(game.RequestedFlavor);Next();break;
                case 4:
                    if(elapsed<.14)return;
                    Check(game.Score==100&&game.PerfectCookies==1,"Matching ingredients automatically creates a 100-point cookie.");Next();break;
                case 5:
                    if(elapsed<.65)return;
                    Check(Object.FindObjectsByType<IngredientPickup>().Length==4,"Completing a cookie spawns a fresh batch.");
                    Touch(game.RequestedFlavor==Ingredient.Chocolate?Ingredient.Berry:Ingredient.Chocolate);Next();break;
                case 6:
                    if(elapsed<.14)return;
                    Check(game.PickedFlavor.HasValue&&game.PickedFlavor.Value!=game.RequestedFlavor,"The alternate flavor is accepted as a happy accident.");Touch(Ingredient.Flour);Next();break;
                case 7:
                    if(elapsed<.14)return;
                    Touch(Ingredient.Sugar);Next();break;
                case 8:
                    if(elapsed<.14)return;
                    Check(game.Score==160&&game.SurpriseCookies==1&&game.Streak==0,"A surprise cookie adds 60 points and resets the perfect streak.");
                    game.TogglePause();pausedTime=game.TimeLeft;pausedPosition=game.fox.transform.position;SendKeys(Key.W);Next();break;
                case 9:
                    SendKeys(Key.W);if(elapsed<.30)return;
                    Check(game.State==RoundState.Paused&&Mathf.Abs(game.TimeLeft-pausedTime)<.01f,"Pause freezes the countdown.");
                    Check(Vector2.Distance(pausedPosition,game.fox.transform.position)<.05f,"Pause freezes player movement.");
                    SendKeys();game.TogglePause();game.roundSeconds=1.35f;game.StartRound();Touch(Ingredient.Flour);Next();break;
                case 10:
                    if(elapsed<.14)return;Touch(Ingredient.Sugar);Next();break;
                case 11:
                    if(elapsed<.14)return;Touch(game.RequestedFlavor);Next();break;
                case 12:
                    if(elapsed<1.5)return;
                    Check(game.State==RoundState.Results&&game.TimeLeft==0,"Timer expiry reaches the results screen.");
                    Check(game.Score==100&&game.Best>=100&&PlayerPrefs.GetInt("FoxAndFlour.BestScore.v1")==game.Best,"Results persist the personal best.");
                    Check(Object.FindObjectsByType<IngredientPickup>().Length==0,"Results clear the remaining pickups.");
                    game.roundSeconds=45;game.StartRound();
                    Check(game.Score==0&&game.CookiesMade==0&&game.TimeLeft>44.9f,"Retry resets the score, cookies, and full timer.");
                    Check(runtimeErrors==0,"The checked round produced no runtime errors.");
                    Finish(true,"All gameplay checks passed.");break;
            }
        }
        catch(Exception exception){Finish(false,exception.Message);}
    }
    static void CheckReachability()
    {
        // Flood-fill the walkable room using the fox's collider radius, then check shuffled batches.
        const float spacing=.2f;const int width=79,height=43;
        var walkable=new bool[width,height];var reachable=new bool[width,height];
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            var foot=new Vector2(.2f+x*spacing,-.4f+y*spacing);bool solid=false;
            foreach(var hit in Physics2D.OverlapCircleAll(foot+Vector2.up*.19f,.23f)) if(!hit.isTrigger&&!hit.GetComponent<FoxMotor>()){solid=true;break;}
            walkable[x,y]=!solid;
        }
        var queue=new Queue<Vector2Int>();var start=new Vector2Int(Mathf.RoundToInt((8-.2f)/spacing),Mathf.RoundToInt((1.15f+.4f)/spacing));queue.Enqueue(start);reachable[start.x,start.y]=true;
        var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
        while(queue.Count>0){var p=queue.Dequeue();foreach(var direction in directions){var n=p+direction;if(n.x<0||n.y<0||n.x>=width||n.y>=height||reachable[n.x,n.y]||!walkable[n.x,n.y])continue;reachable[n.x,n.y]=true;queue.Enqueue(n);}}
        for(int batch=0;batch<24;batch++)
        {
            game.StartRound();
            foreach(var pickup in Object.FindObjectsByType<IngredientPickup>())
            {
                var foot=(Vector2)pickup.transform.position-Vector2.up*.19f;int x=Mathf.RoundToInt((foot.x-.2f)/spacing),y=Mathf.RoundToInt((foot.y+.4f)/spacing);
                if(x<0||y<0||x>=width||y>=height||!reachable[x,y])throw new Exception("Ingredient spawned outside the reachable walking area: "+pickup.transform.position);
            }
        }
        report.AppendLine("PASS: All pickups in 24 shuffled batches are reachable around the furniture.");
    }
    static void Finish(bool success,string message)
    {
        if(!active)return;active=false;EditorApplication.update-=Tick;Application.logMessageReceived-=Log;SessionState.SetBool(Flag,false);
        if(keyboard!=null){SendKeys();InputSystem.RemoveDevice(keyboard);keyboard=null;}
        if(hadBest)PlayerPrefs.SetInt("FoxAndFlour.BestScore.v1",oldBest);else PlayerPrefs.DeleteKey("FoxAndFlour.BestScore.v1");PlayerPrefs.Save();
        report.AppendLine((success?"SUCCESS: ":"FAILED: ")+message);Directory.CreateDirectory(Path.GetDirectoryName(Report));File.WriteAllText(Report,report.ToString());
        if(success)Debug.Log(message);else Debug.LogError(message);
        EditorApplication.isPlaying=false;
    }
}
