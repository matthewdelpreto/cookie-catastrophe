# Cookie Catastrophe

Open Assets/Scenes/BakeryScene.unity and press Play.

- Enter starts or retries a batch of five cookies. There is no time limit. A stopwatch tracks active play and stops as soon as the final cookie is made; pauses stop the clock. The fastest completed batch is saved separately for each cookie goal.
- WASD / arrows move the fox. Space dashes; the bottom meter shows the cooldown.
- Touch a sock, soap, and either a bolt or pickle to automatically make a ridiculous cookie.
- Collect only the three ingredients shown at the top. Every cookie earns 100 points. Consecutive orders without touching a wrong ingredient earn 110, 120, then 130 points per cookie. A wrong ingredient stays on the floor, resets the streak, and removes the current cookie bonus; collect the correct ingredient to finish.
- Escape pauses/resumes. M toggles sound.
- The batch ends after the fifth cookie. Your personal best is saved locally for each cookie goal. Change Cookie Goal on the BakeryGame component to adjust batch length.

The room is built from the original tile and prop pack. FoxWalkSheet is a generated animation derivative of the original fox. The sixteen directional frames are sliced and normalized by the editor setup. The six OddIngredient icons and cookies were generated to match the absurd baking theme; original art is retained. Audio cues are synthesized in BakeryGame.cs.

Scripts are in Assets/Scripts/Bakery. Room and game setup commands are under Tools > Bakery. Rebuilding the original reference layout removes gameplay, so use Install Playable Cookie Catastrophe afterward.
