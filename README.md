# Pocket Pet

A cozy life-sim game for iPhone, made with Unity 6 (URP). You look after a pet in a
house: it walks around, uses the furniture, and has six needs to keep happy.

- `Unity/PocketPetWorld`: the Unity project. The scene is built in code (`Assets/PocketPet/Scripts`).
- Art packs go in `Unity/PocketPetWorld/Assets/Resources/Packs` (see `CREDITS.md`).
- No Unity Editor is needed locally. `.github/workflows/unity.yml` builds the game in the cloud
  and saves simulator screenshots to `docs/screens/game` on every push.
- `.github/workflows/testflight.yml` builds, signs and uploads to TestFlight (see `docs/TESTFLIGHT.md`).
