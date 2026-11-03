# Fox & Flour: Cookie Scramble

Open Assets/Scenes/BakeryScene.unity and press Play.

- Enter starts or retries a 45-second round.
- WASD / arrows move the fox. Space dashes; the bottom meter shows the cooldown.
- Touch flour, sugar, and one flavor to automatically make a cookie.
- Match the requested chocolate/berry flavor for 100 points, plus a streak bonus. The other flavor makes a surprise cookie worth 60 points.
- Escape pauses/resumes. M toggles sound.
- Your personal best is saved locally.

The room is built from the original tile and prop pack. FoxWalkSheet is a generated animation derivative of the original fox. The sixteen directional frames are sliced and normalized by the editor setup. The six ingredient/cookie icons were generated to match the bakery. Audio cues are synthesized in BakeryGame.cs.

Scripts are in Assets/Scripts/Bakery. Room and game setup commands are under Tools > Bakery. Rebuilding the original reference layout removes gameplay, so use Install Playable Cookie Scramble afterward.
