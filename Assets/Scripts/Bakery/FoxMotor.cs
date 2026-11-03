using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    /// <summary>Keyboard movement with a short, collision-safe dash and four directional walk cycles.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FoxMotor : MonoBehaviour
    {
        public SpriteRenderer visual;
        public SortingGroup depth;
        public Sprite[] walkFrames;
        public float walkSpeed = 4.5f;
        public float dashSpeed = 10.5f;
        public float dashDuration = .16f;
        public float dashCooldown = 1.25f;
        public BakeryGame game;
        Rigidbody2D body;
        Vector2 input, facing = Vector2.down, dashDirection;
        float dashLeft, cooldownLeft, animationClock, dustClock;
        int direction;
        public bool IsDashing => dashLeft > 0;
        public float DashCharge => 1 - Mathf.Clamp01(cooldownLeft / dashCooldown);

        void Awake() { body = GetComponent<Rigidbody2D>(); }
        void Update()
        {
            var keyboard = Keyboard.current;
            input = Vector2.zero;
            if (game && game.IsPlaying && keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                input = Vector2.ClampMagnitude(input, 1);
                cooldownLeft = Mathf.Max(0, cooldownLeft - Time.deltaTime);
                if (input.sqrMagnitude > .01f) facing = input.normalized;
                if (keyboard.spaceKey.wasPressedThisFrame && cooldownLeft <= 0 && input.sqrMagnitude > .01f)
                {
                    dashDirection = input.normalized;
                    dashLeft = dashDuration;
                    cooldownLeft = dashCooldown;
                    game.PlaySound(BakerySound.Dash);
                    game.SpawnDust(transform.position + Vector3.up * .12f, 7);
                }
                dashLeft = Mathf.Max(0, dashLeft - Time.deltaTime);
                if (IsDashing)
                {
                    dustClock -= Time.deltaTime;
                    if (dustClock <= 0) { game.SpawnDust(transform.position + Vector3.up * .12f, 2); dustClock = .035f; }
                }
            }
            else { dashLeft = 0; }
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y)) direction = facing.x < 0 ? 1 : 2;
            else direction = facing.y > 0 ? 3 : 0;
            bool moving = input.sqrMagnitude > .01f && game && game.IsPlaying;
            if (moving) animationClock += Time.deltaTime * (IsDashing ? 16 : 9);
            else animationClock = 1; // The contact pose is the idle pose in each row.
            if (visual && walkFrames != null && walkFrames.Length >= 16)
                visual.sprite = walkFrames[direction * 4 + ((int)animationClock % 4)];
            if (depth) depth.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 50);
        }
        void FixedUpdate()
        {
            // Velocity keeps the Rigidbody in charge of wall collisions, even during a dash.
            body.linearVelocity = game && game.IsPlaying ? (IsDashing ? dashDirection * dashSpeed : input * walkSpeed) : Vector2.zero;
        }
        public void ResetForRound(Vector2 position)
        {
            if (!body) body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            facing = Vector2.down;
            dashLeft = cooldownLeft = animationClock = 0;
        }
    }
}
