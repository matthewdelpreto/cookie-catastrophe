// imports
using UnityEngine;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    // ingredient types
    public enum Ingredient { Sock, Soap, Bolt, Pickle }
    public sealed class IngredientPickup : MonoBehaviour
    {
        //--------------------------------------------------
        // PICKUP VARIABLES
        //--------------------------------------------------
        // pickup type, game, and sprite references
        public Ingredient ingredient;
        public BakeryGame game;
        public Transform icon;
        public SortingGroup depth;
        // bobbing position and collection status
        Vector3 restPosition;
        float phase;
        bool consumed, rejectedThisContact;
        //--------------------------------------------------
        // INGREDIENT ANIMATION
        //--------------------------------------------------
        // set starting icon position and random animation offset
        void Start() { restPosition = icon.localPosition; phase = Random.value * Mathf.PI * 2; }
        // bob ingredient up and down while playing
        void Update()
        {
            if (icon && game && game.IsPlaying) icon.localPosition = restPosition + Vector3.up * (Mathf.Sin(Time.time * 3 + phase) * .045f);
        }
        //--------------------------------------------------
        // CHECKING COLLISION WITH FOX
        //--------------------------------------------------
        // check collection when fox enters or stays inside trigger
        void OnTriggerEnter2D(Collider2D other) { TryPickup(other); }
        void OnTriggerStay2D(Collider2D other) { TryPickup(other); }
        // allow another wrong ingredient warning after fox leaves
        void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<FoxMotor>()) rejectedThisContact = false;
        }
        //--------------------------------------------------
        // COLLECTING INGREDIENT
        //--------------------------------------------------
        // ignore used pickups and anything that is not the fox
        void TryPickup(Collider2D other)
        {
            if (consumed || rejectedThisContact || !game || !other.GetComponent<FoxMotor>()) return;
            // check ingredient with game rules (wrong items stay on floor)
            bool wrong = game.IsPlaying && game.IsWrongIngredient(ingredient);
            bool collected = game.TryCollect(ingredient);
            if (wrong) rejectedThisContact = true;
            // collect ingredient, play dust effect, and remove from room
            if (collected)
            {
                consumed = true;
                game.SpawnDust(transform.position + Vector3.up * .2f, 4);
                game.RemovePickup(this);
                Destroy(gameObject);
            }
        }
    }
}
