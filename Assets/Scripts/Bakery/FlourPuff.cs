using UnityEngine;
namespace FoxAndFlour
{
    public sealed class FlourPuff : MonoBehaviour
    {
        public Vector2 velocity;
        public float lifetime = .32f;
        float age;
        SpriteRenderer visual;
        void Awake() { visual = GetComponent<SpriteRenderer>(); }
        void Update()
        {
            age += Time.deltaTime;
            transform.position += (Vector3)velocity * Time.deltaTime;
            transform.localScale *= 1 + Time.deltaTime * .9f;
            if (visual) visual.color = new Color(1, .95f, .83f, Mathf.Clamp01(1 - age / lifetime) * .65f);
            if (age >= lifetime) Destroy(gameObject);
        }
    }
}
