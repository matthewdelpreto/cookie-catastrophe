// imports
using UnityEngine;
namespace FoxAndFlour
{
    // dust and floating cookie animation
    public sealed class FlourPuff : MonoBehaviour
    {
        //--------------------------------------------------
        // EFFECT VARIABLES
        //--------------------------------------------------
        // movement speed, lifetime, and sprite
        public Vector2 velocity;
        public float lifetime = .32f;
        float age;
        SpriteRenderer visual;
        // get sprite renderer
        void Awake() { visual = GetComponent<SpriteRenderer>(); }
        //--------------------------------------------------
        // MOVEMENT AND FADING
        //--------------------------------------------------
        // update effect each frame
        void Update()
        {
            // move and enlarge effect over time
            age += Time.deltaTime;
            transform.position += (Vector3)velocity * Time.deltaTime;
            transform.localScale *= 1 + Time.deltaTime * .9f;
            // fade effect out
            if (visual) visual.color = new Color(1, .95f, .83f, Mathf.Clamp01(1 - age / lifetime) * .65f);
            // remove effect when finished
            if (age >= lifetime) Destroy(gameObject);
        }
    }
}
