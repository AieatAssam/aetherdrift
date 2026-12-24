# App Store Connect setup

One app record covers iPhone, iPad and Mac. Fill in the shared fields here once, then use the two listings:

- [app-store/listing.md](app-store/listing.md): iPhone and iPad
- [mac-store/listing.md](mac-store/listing.md): Mac

The support and privacy links only work once this folder is on `main`.

## 1. Create the record
Register the App ID `net.aieat.thequietdark` first, under **Certificates, Identifiers & Profiles**. Then **Apps → + → New App**

| Field | Value |
|---|---|
| Platforms | iOS **and** macOS |
| Name | `The Quiet Dark` (if it's taken, try `The Quiet Dark: Vesper`) |
| Primary language | English (U.K.) |
| Bundle ID | `net.aieat.thequietdark` |
| SKU | `thequietdark` |
| User access | Full |

## 2. App Information

| Field | Value |
|---|---|
| Subtitle | `Sci-fi survival by silence` |
| Primary category | Games, with subcategories **Strategy** and **Adventure** |
| Secondary category | Leave empty |
| Content rights | Yes, it contains third-party content, and you have the rights (ElevenLabs audio, two open fonts) |
| License agreement | Apple's standard one |

## 3. Age rating
Answer **None** or **No** to everything except these. *The reasons give away parts of the story.*

| Question | Answer | Why |
|---|---|---|
| Horror or fear themes | Frequent | Dread runs through the whole game |
| Cartoon or fantasy violence | Infrequent | Ships and people are lost, off screen or in words |
| Guns or other weapons | Infrequent | Ship weapons in Chapters 2 and 4 |
| Alcohol, tobacco or drug use or references | Infrequent | A drink is offered or mentioned |
| Realistic violence | None | Nobody is shown hurt |
| Gambling, contests, loot boxes | No | There are none |
| Messaging, user content, social media, ads | No | The game is offline and single-player |
| Unrestricted web access | No | Two links open in the browser, outside the game |

These answers should give 13+. App Store Connect shows the result before you save.

## 4. App Privacy

| Field | Value |
|---|---|
| Privacy policy URL | `https://github.com/AieatAssam/the-quiet-dark/blob/main/store/PRIVACY.md` |
| Do you or your partners collect data? | **No, we do not collect data from this app** |

Then press **Publish**. This was checked against the code and the built app: neither has any networking of its own.

## 5. Pricing and Availability

| Field | Value |
|---|---|
| Price | Free (0.00) |
| Availability | All countries except China mainland and Vietnam, which ask for a game licence |
| Apple Vision Pro | Untick. The game hasn't been tested on it |
| iPhone and iPad app on Mac | Untick if it's offered. The Mac has its own version |

## 6. Business and compliance
- **Agreements:** accept the free apps agreement under **Business**. Tax and bank details are only for paid apps.
- **EU trader status:** you have to declare it even for a free app. Apple says a hobbyist with no commercial aim may not count as a trader, but the choice is yours to make. Traders must publish an address, phone number and email.
- **Encryption:** already answered inside the iOS and Mac builds, so you shouldn't be asked.
- **Accessibility labels:** leave them empty. The game does not support VoiceOver or larger text yet.

## 7. TestFlight
Builds arrive after each push to `main`, once these repository secrets are set. The names are the same as in cyber-race, except the two Unity ones, which Godot doesn't need.

| Secret | What it is |
|---|---|
| `UNITY_EMAIL`, `UNITY_PASSWORD` | The Unity account that holds the free Personal licence. Two-step sign-in or signing in through Google or Apple may stop this working |
| `APPLE_CERTS_P12`, `APPLE_CERTS_PASSWORD` | Same as cyber-race |
| `APPLE_IOS_PROFILE`, `APPLE_MAC_PROFILE` | **New** App Store profiles for `net.aieat.thequietdark`. Without the Mac one, only iOS is sent |
| `APPLE_DEVID_P12`, `APPLE_DEVID_PASSWORD` | Same as cyber-race |
| `ASC_KEY_P8`, `ASC_KEY_ID`, `ASC_ISSUER_ID` | Same as cyber-race |

Create an internal group, add yourself and install through the TestFlight app. Internal testing doesn't need a public listing.

## 8. Submit
On each version page, fill in the listing, pick a build and press **Add for Review**. iOS and macOS are reviewed separately. **The version number must match the build**: App Store Connect starts at 1.0, but builds are numbered by date, such as 2026.12.24.
