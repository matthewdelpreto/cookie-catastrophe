using UnityEngine;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    public enum Ingredient { Flour, Sugar, Chocolate, Berry }
    public sealed class IngredientPickup : MonoBehaviour
    {
        public Ingredient ingredient;
        public BakeryGame game;
        public Transform icon;
        public SortingGroup depth;
        Vector3 restPosition;
        float phase;
        bool consumed;
        void Start() { restPosition = icon.localPosition; phase = Random.value * Mathf.PI * 2; }
        void Update()
        {
            if (icon && game && game.IsPlaying) icon.localPosition = restPosition + Vector3.up * (Mathf.Sin(Time.time * 3 + phase) * .045f);
        }
        void OnTriggerEnter2D(Collider2D other) { TryPickup(other); }
        void OnTriggerStay2D(Collider2D other) { TryPickup(other); }
        void TryPickup(Collider2D other)
        {
            if (consumed || !game || !other.GetComponent<FoxMotor>()) return;
            if (game.TryCollect(ingredient))
            {
                consumed = true;
                game.SpawnDust(transform.position + Vector3.up * .2f, 4);
                game.RemovePickup(this);
                Destroy(gameObject);
            }
        }
    }
}
