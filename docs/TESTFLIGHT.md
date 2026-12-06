# Shipping Pocket Pet to TestFlight

The app is set up so a build can go to TestFlight two ways: from GitHub with one
button, or from Xcode on your Mac. Both need the same one-time Apple setup.

| Thing | Value |
| --- | --- |
| App bundle id | `com.meridianugc.pocketpet` |
| Widget bundle id | `com.meridianugc.pocketpet.widget` |
| App Group | `group.group.com.meridianugc.pocketpet` |
| Version | `1.0.0` (`MARKETING_VERSION` in `project.yml`) |
| Build number | GitHub run number + 100, or `CURRENT_PROJECT_VERSION` |

To use different ids, change `BUNDLE_ID_PREFIX` in `project.yml` and the App
Group in `App/PocketPet.entitlements`, `Widget/PocketPetWidget.entitlements`
and `PetCore/Sources/PetCore/PetIdentity.swift`.

## One-time Apple setup (needs you)

1. **Apple Developer Program.** A paid membership ($99/year) is required for
   TestFlight. Enroll at <https://developer.apple.com/programs/enroll/>.
   Your **Team ID** is under Account → Membership details.

2. **Register the ids** at <https://developer.apple.com/account/resources/identifiers/list>.
   - App Groups → `+` → the identifier must end up as `group.group.com.meridianugc.pocketpet` (this is the one already registered)
   - App IDs → `+` → App → `com.meridianugc.pocketpet`, tick **App Groups**,
     then Configure → pick the group above.
   - App IDs → `+` → App → `com.meridianugc.pocketpet.widget`, same App Groups setting.

   Xcode can usually create these itself, but doing it by hand avoids a common
   first-upload failure with App Groups.

3. **Create the app in App Store Connect** at <https://appstoreconnect.apple.com/apps>
   → `+` → New App. Platform iOS, bundle id `com.meridianugc.pocketpet`,
   SKU anything (for example `pocketpet`). The name has to be unique on the
   App Store; if "Pocket Pet" is taken, try something like "Pocket Pet: Alien Friend".
   The name on the home screen stays "Pocket Pet" either way.

4. **App Store Connect API key** (only for the GitHub button).
   Users and Access → Integrations → App Store Connect API → `+`.
   Role **Admin** (needed for cloud signing). Download the `.p8` file once and
   note the Key ID and the Issuer ID shown above the list.

5. **GitHub secrets** (only for the GitHub button). In the repo:
   Settings → Secrets and variables → Actions → New repository secret.
   - `APPLE_TEAM_ID` → your Team ID
   - `ASC_KEY_ID` → the Key ID
   - `ASC_ISSUER_ID` → the Issuer ID
   - `ASC_PRIVATE_KEY` → open the `.p8` in a text editor and paste all of it,
     including the `BEGIN` and `END` lines

## Upload from GitHub

Actions → **TestFlight** → Run workflow. It takes about 15 minutes. When it is
green, the build shows in App Store Connect → your app → TestFlight after Apple
finishes processing (usually 5 to 30 minutes).

## Upload from Xcode on your Mac

1. `brew install xcodegen`, then in the repo folder `xcodegen generate` and
   `open PocketPet.xcodeproj`.
2. Put your Team ID in `Config/Signing.xcconfig` (`DEVELOPMENT_TEAM = ABCDE12345`),
   or choose your team in each target's Signing & Capabilities tab.
3. Scheme **PocketPet**, destination **Any iOS Device (arm64)**.
4. Product → Archive. When the Organizer opens, Distribute App →
   **TestFlight & App Store** → Distribute.
5. Before each new upload, raise the build number (`CURRENT_PROJECT_VERSION`).

## Testers

In App Store Connect → TestFlight:

- **Internal testing**: add up to 100 people from your App Store Connect team.
  No review needed; builds are available as soon as they finish processing.
- **External testing**: make a group, add emails or a public link. The first
  build of each version goes through a short Beta App Review (usually under a
  day). You will be asked for a test description, a contact email, and whether
  sign-in is needed (it is not).

Export compliance is already answered in `Info.plist`
(`ITSAppUsesNonExemptEncryption = NO`), so builds won't stop on that question.
