using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    public enum RoundState { Ready, Playing, Paused, Results }
    public enum BakerySound { Pickup, Dash, PerfectCookie, SurpriseCookie, Finish, Click }

    /// <summary>One self-contained cookie-goal batch with no time limit. Touch ingredients; complete cookies automatically.</summary>
    public sealed class BakeryGame : MonoBehaviour
    {
        public FoxMotor fox;
        public Sprite[] ingredientSprites;
        public Sprite[] cookieSprites;
        public Sprite haloSprite;
        public Sprite dustSprite;
        [Min(1)] public int cookieGoal = 5;
        public int CookieGoal => Mathf.Max(1, cookieGoal);
        public const string BestKey = "FoxAndFlour.CookieGoal.BestScore.v2";
        string BestForGoal => BestKey + "." + CookieGoal;
        string FastestForGoal => "FoxAndFlour.CookieGoal.FastestSeconds.v1." + CookieGoal;
        double elapsedBeforeSegment, stopwatchStartedAt;
        bool stopwatchRunning;
        // The stopwatch measures active play, including time between recipes, but excludes pauses
        // and the final celebration. Freeze it at the exact pickup that completes the goal.
        public double ElapsedSeconds => elapsedBeforeSegment + (stopwatchRunning ? Time.unscaledTimeAsDouble - stopwatchStartedAt : 0);
        public float FastestSeconds { get; private set; }
        public bool IsNewTimeRecord { get; private set; }
        public static string FormatTime(double seconds)
        {
            long hundredths = (long)System.Math.Floor(System.Math.Max(0, seconds) * 100);
            return (hundredths / 6000).ToString("00") + ":" + ((hundredths / 100) % 60).ToString("00") + "." + (hundredths % 100).ToString("00");
        }
        void StopStopwatch()
        {
            elapsedBeforeSegment = ElapsedSeconds;
            stopwatchRunning = false;
        }
        public RoundState State { get; private set; } = RoundState.Ready;
        public bool IsPlaying => State == RoundState.Playing;
        public int Score { get; private set; }
        public int Best { get; private set; }
        public int PerfectCookies { get; private set; }
        public int SurpriseCookies { get; private set; }
        public int Streak { get; private set; }
        public bool HasSock { get; private set; }
        public bool HasSoap { get; private set; }
        public Ingredient? PickedFlavor { get; private set; }
        public Ingredient RequestedFlavor { get; private set; } = Ingredient.Bolt;
        public bool Muted { get; private set; }
        public string Toast { get; private set; } = "";
        public bool ToastIsSurprise { get; private set; }
        public float ToastAlpha => Mathf.Clamp01(toastLeft * 2);
        public int CookiesMade => PerfectCookies + SurpriseCookies;
        readonly List<IngredientPickup> pickups = new List<IngredientPickup>();
        readonly List<Vector2> validSpawns = new List<Vector2>();
        AudioSource audioSource;
        AudioClip[] sounds;
        BakeryHUD hud;
        float nextRecipeIn, toastLeft, duplicateHintCooldown;
        Transform pickupRoot, effectRoot;
        static readonly Vector2[] SpawnPoints = {
            new Vector2(1.2f,1.1f), new Vector2(2.1f,2.35f), new Vector2(6.3f,1.3f), new Vector2(9.6f,1.3f), new Vector2(14.3f,2.5f),
            new Vector2(2.8f,3.3f), new Vector2(5.8f,3.5f), new Vector2(8,3.15f), new Vector2(10.2f,3.5f), new Vector2(13.7f,3.4f),
            new Vector2(2.85f,5.5f), new Vector2(13.65f,5.5f), new Vector2(2.85f,7.25f), new Vector2(5.4f,7.25f), new Vector2(10.8f,7.25f), new Vector2(13.4f,7.25f)
        };
        void Awake()
        {
            Best = PlayerPrefs.GetInt(BestForGoal, 0);
            FastestSeconds = PlayerPrefs.GetFloat(FastestForGoal, 0);
            Muted = PlayerPrefs.GetInt("FoxAndFlour.Muted.v1", 0) == 1;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            audioSource.volume = .30f;
            sounds = new[] { Tone("Pickup", .10f, 660, 990), Tone("Dash", .12f, 420, 160), Tone("Perfect cookie", .32f, 523, 784, true), Tone("Happy accident", .27f, 440, 659, true), Tone("Round finished", .50f, 784, 392, true), Tone("Click", .07f, 440, 550) };
            pickupRoot = new GameObject("Live ingredient pickups").transform;
            effectRoot = new GameObject("Sock and pickup effects").transform;
            hud = gameObject.AddComponent<BakeryHUD>();
            hud.Build(this);
            fox.game = this;
        }
        void Start()
        {
            Physics2D.SyncTransforms();
            foreach (var point in SpawnPoints)
            {
                bool blocked = false;
                foreach (var hit in Physics2D.OverlapCircleAll(point, .42f))
                    if (!hit.isTrigger && !hit.GetComponent<FoxMotor>()) { blocked = true; break; }
                if (!blocked) validSpawns.Add(point);
            }
            if (validSpawns.Count < 4) Debug.LogError("The bakery needs at least four reachable ingredient positions.");
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.mKey.wasPressedThisFrame) ToggleMute();
                if (keyboard.escapeKey.wasPressedThisFrame && (State == RoundState.Playing || State == RoundState.Paused)) TogglePause();
                if ((keyboard.enterKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame) && (State == RoundState.Ready || State == RoundState.Results)) StartRound();
            }
            if (!IsPlaying) return;
            toastLeft = Mathf.Max(0, toastLeft - Time.deltaTime);
            duplicateHintCooldown = Mathf.Max(0, duplicateHintCooldown - Time.deltaTime);
            if (nextRecipeIn > 0)
            {
                nextRecipeIn -= Time.deltaTime;
                if (nextRecipeIn <= 0)
                {
                    if (CookiesMade >= CookieGoal) EndRound();
                    else BeginRecipe();
                }
            }
        }
        public void StartRound()
        {
            Best = PlayerPrefs.GetInt(BestForGoal, 0);
            FastestSeconds = PlayerPrefs.GetFloat(FastestForGoal, 0);
            ClearPickups();
            foreach (Transform effect in effectRoot) Destroy(effect.gameObject);
            Score = PerfectCookies = SurpriseCookies = Streak = 0;
            elapsedBeforeSegment = 0;
            stopwatchStartedAt = Time.unscaledTimeAsDouble;
            stopwatchRunning = true;
            IsNewTimeRecord = false;
            toastLeft = nextRecipeIn = 0;
            State = RoundState.Playing;
            fox.ResetForRound(new Vector2(8, 1.15f));
            BeginRecipe();
            PlaySound(BakerySound.Click);
        }
        public void TogglePause()
        {
            if (State == RoundState.Playing)
            {
                StopStopwatch();
                State = RoundState.Paused;
            }
            else if (State == RoundState.Paused)
            {
                State = RoundState.Playing;
                stopwatchStartedAt = Time.unscaledTimeAsDouble;
                stopwatchRunning = CookiesMade < CookieGoal;
            }
            PlaySound(BakerySound.Click);
        }
        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt("FoxAndFlour.Muted.v1", Muted ? 1 : 0);
            PlayerPrefs.Save();
            PlaySound(BakerySound.Click);
        }
        void BeginRecipe()
        {
            HasSock = HasSoap = false;
            PickedFlavor = null;
            RequestedFlavor = Random.value < .5f ? Ingredient.Bolt : Ingredient.Pickle;
            SpawnBatch();
        }
        public bool TryCollect(Ingredient ingredient)
        {
            if (!IsPlaying || nextRecipeIn > 0 || CookiesMade >= CookieGoal) return false;
            if ((ingredient == Ingredient.Sock && HasSock) || (ingredient == Ingredient.Soap && HasSoap) || ((ingredient == Ingredient.Bolt || ingredient == Ingredient.Pickle) && PickedFlavor.HasValue)) return false;
            if (ingredient == Ingredient.Sock) HasSock = true;
            else if (ingredient == Ingredient.Soap) HasSoap = true;
            else
            {
                PickedFlavor = ingredient;
                if (ingredient != RequestedFlavor) ShowToast("Wrong ingredient? The customer calls it gourmet!", true, 1.5f);
            }
            PlaySound(BakerySound.Pickup);
            if (HasSock && HasSoap && PickedFlavor.HasValue) CompleteCookie();
            return true;
        }
        void CompleteCookie()
        {
            if (CookiesMade + 1 >= CookieGoal) StopStopwatch();
            bool perfect = PickedFlavor.Value == RequestedFlavor;
            int points;
            if (perfect) { Streak++; PerfectCookies++; points = 100 + Mathf.Min(Streak - 1, 3) * 10; }
            else { Streak = 0; SurpriseCookies++; points = 100; }
            Score += points;
            string cookieName = PickedFlavor.Value == Ingredient.Pickle ? "Sock-Pickle Swirl" : "Bubble-Bolt Crunch";
            ShowToast(cookieName + (perfect ? "! Order matched  +" : "! Happy accident  +") + points, !perfect, 2.3f);
            PlaySound(perfect ? BakerySound.PerfectCookie : BakerySound.SurpriseCookie);
            SpawnDust(fox.transform.position + Vector3.up * .3f, 10);
            // A brief cookie pop makes completion readable even while the player keeps moving.
            var reward = new GameObject("Fresh cookie reward", typeof(SpriteRenderer), typeof(FlourPuff));
            reward.transform.SetParent(effectRoot, false);
            reward.transform.position = fox.transform.position + Vector3.up * .85f;
            var rewardRenderer = reward.GetComponent<SpriteRenderer>();
            rewardRenderer.sprite = cookieSprites[PickedFlavor.Value == Ingredient.Pickle ? 1 : 0];
            rewardRenderer.sortingOrder = 1200;
            reward.transform.localScale = Vector3.one * (.6f / Mathf.Max(rewardRenderer.sprite.bounds.size.x, rewardRenderer.sprite.bounds.size.y));
            reward.GetComponent<FlourPuff>().velocity = Vector2.up * .5f;
            reward.GetComponent<FlourPuff>().lifetime = .8f;
            // Give the reward time to register and prevent collecting two batches in one physics step.
            nextRecipeIn = CookiesMade >= CookieGoal ? 1.8f : .65f;
            ClearPickups();
        }
        void EndRound()
        {
            StopStopwatch();
            State = RoundState.Results;
            if (CookiesMade >= CookieGoal && (FastestSeconds <= 0 || ElapsedSeconds < FastestSeconds))
            {
                FastestSeconds = (float)ElapsedSeconds;
                IsNewTimeRecord = true;
                PlayerPrefs.SetFloat(FastestForGoal, FastestSeconds);
                PlayerPrefs.Save();
            }
            ClearPickups();
            if (Score > Best) { Best = Score; PlayerPrefs.SetInt(BestForGoal, Best); PlayerPrefs.Save(); }
            PlaySound(BakerySound.Finish);
        }
        void ShowToast(string message, bool surprise, float seconds) { Toast = message; ToastIsSurprise = surprise; toastLeft = seconds; }
        void SpawnBatch()
        {
            ClearPickups();
            if (validSpawns.Count < 4) return;
            var choices = new List<Vector2>(validSpawns);
            var selected = new List<Vector2>();
            for (int i = 0; i < 4; i++)
            {
                Vector2 point = choices[0];
                for (int attempt = 0; attempt < choices.Count * 2; attempt++)
                {
                    point = choices[Random.Range(0, choices.Count)];
                    bool close = Vector2.Distance(point, fox.transform.position) < 1.15f;
                    foreach (var previous in selected) if (Vector2.Distance(point, previous) < 1.75f) close = true;
                    if (!close) break;
                }
                selected.Add(point); choices.Remove(point);
                SpawnPickup((Ingredient)i, point);
            }
        }
        void SpawnPickup(Ingredient ingredient, Vector2 point)
        {
            var go = new GameObject(ingredient + " pickup", typeof(SortingGroup), typeof(CircleCollider2D), typeof(IngredientPickup));
            go.transform.SetParent(pickupRoot, false);
            go.transform.position = point;
            var pickup = go.GetComponent<IngredientPickup>();
            pickup.ingredient = ingredient; pickup.game = this;
            pickup.depth = go.GetComponent<SortingGroup>();
            pickup.depth.sortingOrder = 1000 - Mathf.RoundToInt(point.y * 50) + 2;
            var collider = go.GetComponent<CircleCollider2D>(); collider.radius = .32f; collider.isTrigger = true;
            var halo = new GameObject("Collectible glow", typeof(SpriteRenderer));
            halo.transform.SetParent(go.transform, false);
            halo.transform.localPosition = new Vector3(0, .08f, 0);
            var haloRenderer = halo.GetComponent<SpriteRenderer>(); haloRenderer.sprite = haloSprite; haloRenderer.sortingOrder = 0;
            haloRenderer.color = ingredient == Ingredient.Pickle ? new Color(1, .52f, .68f, .55f) : new Color(1, .88f, .45f, .6f);
            halo.transform.localScale = new Vector3(.8f / haloSprite.bounds.size.x, .48f / haloSprite.bounds.size.y, 1);
            var icon = new GameObject("Ingredient icon", typeof(SpriteRenderer)); icon.transform.SetParent(go.transform, false); icon.transform.localPosition = new Vector3(0, .29f, 0);
            var renderer = icon.GetComponent<SpriteRenderer>(); renderer.sprite = ingredientSprites[(int)ingredient]; renderer.sortingOrder = 1;
            float size = .57f / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
            icon.transform.localScale = Vector3.one * size;
            pickup.icon = icon.transform;
            pickups.Add(pickup);
        }
        public void RemovePickup(IngredientPickup pickup) { pickups.Remove(pickup); }
        void ClearPickups()
        {
            foreach (var pickup in pickups) if (pickup) { pickup.gameObject.SetActive(false); Destroy(pickup.gameObject); }
            pickups.Clear();
        }
        public void SpawnDust(Vector3 position, int count)
        {
            if (!dustSprite) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Sock puff", typeof(SpriteRenderer), typeof(FlourPuff)); go.transform.SetParent(effectRoot, false); go.transform.position = position;
                float size = Random.Range(.09f, .19f); go.transform.localScale = Vector3.one * (size / dustSprite.bounds.size.x);
                var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = dustSprite; renderer.sortingOrder = 1100;
                go.GetComponent<FlourPuff>().velocity = Random.insideUnitCircle * .7f;
            }
        }
        public void PlaySound(BakerySound sound) { if (!Muted && sounds != null) audioSource.PlayOneShot(sounds[(int)sound]); }
        static AudioClip Tone(string name, float duration, float from, float to, bool chord = false)
        {
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(duration * rate)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += Mathf.Lerp(from, to, t) * Mathf.PI * 2 / rate;
                float wave = Mathf.Sin(phase);
                if (chord) wave = (wave + .5f * Mathf.Sin(phase * 1.25f) + .35f * Mathf.Sin(phase * 1.5f)) / 1.85f;
                data[i] = wave * Mathf.Sin(Mathf.PI * Mathf.Min(t * 12, 1) * .5f) * Mathf.Pow(1 - t, 2) * .7f;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        void OnDestroy() { if (sounds != null) foreach (var clip in sounds) if (clip) Destroy(clip); }
    }
}
