# Wild Summit 3D — AdMob Monetization Specification

Status: **OWNER REQUIREMENT, added 2026-11-30** ("also we need to apply ads"). It supersedes the v2 "no ads in the default launch" strategy (master §4, §8, §22). The v2 master spec files are unchanged; this document is the authority for monetization. The open conflicts with v2 and the resolutions the owner chose are recorded in `Docs/DECISIONS.md` (D-37…D-41). Implementation is scheduled in `Docs/PLAN.md` (Ads track). Report file: `Docs/MONETIZATION_REPORT.md` (created when implementation starts).

Source: owner-supplied text (pasted 2026-11-30), reproduced below with formatting only.

---

## Recommended advertisement placements (owner-supplied)

Integrate ads across all 100 levels through a centralized `AdManager`, not per level. Don't show banners during active climbing: in landscape they obstruct controls, reduce immersion and cause accidental clicks. Ads should be available in every level but appear mainly on non-gameplay screens and at natural breaks.

| Game screen | Ad type | Display rule |
|---|---|---|
| Main menu | Banner | Always visible |
| Chapter selection | Banner | Always visible |
| Level selection | Banner | Always visible |
| Level start screen | Banner | Visible |
| Active climbing | None | Hide advertisements |
| Pause menu | Banner | Visible if safely separated from controls |
| Inventory screen | None | Avoid accidental clicks |
| Level completion | Banner | Every level |
| Level completion | Interstitial | After every 3–5 completed levels |
| Game over | Rewarded | Optional checkpoint revival |
| Low stamina | Rewarded | Optional stamina recovery at safe locations |
| Equipment shop | Rewarded | Optional extra supplies |
| Final victory screen | Banner | Visible |

## 1. Objective
Implement a centralized, production-ready Google AdMob monetization system for Wild Summit 3D, supporting all 100 playable levels. It must maximize sustainable revenue without compromising gameplay, user experience, performance or Google Play policy compliance.

## 2. Advertisement types
- Adaptive banner advertisements.
- Interstitial advertisements.
- Rewarded video advertisements.

Do not introduce advertisements that interrupt active climbing, jumping or survival gameplay.

## 3. Banner advertisements — all 100 levels
Implement banner support globally across levels 1–100.

Display banners on:
- main menu;
- chapter selection;
- level selection;
- level introduction;
- pause screen, where sufficient safe space exists;
- level completion;
- game over, where appropriate;
- final campaign completion screen.

Banner requirements:
- Use anchored adaptive banners, preferably at the bottom in a dedicated advertisement area.
- Respect device safe areas and screen orientation.
- Never overlap gameplay controls, navigation buttons or HUD elements.
- Hide banners during active gameplay, cutscenes and loading.
- Reuse a centralized banner instance where supported; don't reload advertisements on every scene transition; use SDK-managed refresh.
- Disable banners when advertisement consent or eligibility requirements are not satisfied.

## 4. Interstitial advertisements
Show interstitials only during natural gameplay transitions.

Default configuration:
- No interstitial during the tutorial, nor during the first three levels.
- Show after every three eligible completed levels.
- At least 120 seconds between full-screen advertisements; at most three interstitials per ten minutes.
- Never show during active gameplay, immediately after application launch, when exiting the application, or immediately after a rewarded advertisement.

If an advertisement is unavailable, continue without blocking the player. Make every frequency limit configurable.

## 5. Rewarded advertisements
Offer optional rewarded advertisements for:
- **Checkpoint revival:** the player voluntarily watches an ad to revive at their latest valid checkpoint.
- **Stamina recovery:** restore a configurable amount of stamina at designated safe locations.
- **Health recovery:** restore a configurable amount of health.
- **Equipment rewards:** optional non-essential resources, such as food, rope or medical supplies.
- **Cosmetic rewards:** unlock original character outfits, accessories and cosmetic items.
- **Bonus coins:** optionally double eligible level-completion coin rewards.

Reward requirements:
- Explain the reward clearly before showing an advertisement, and always require explicit player interaction.
- Grant rewards only after the official SDK reward callback, and prevent duplicate reward claims.
- Never make advertisements mandatory for campaign progression, or for obtaining essential quest items.
- Preserve the original offline gameplay experience.

## 6. Centralized architecture
Components: `AdManager.cs`, `AdMobProvider.cs`, `IAdProvider.cs`, `AdConfiguration.cs`, `AdFrequencyController.cs`, `AdRewardHandler.cs`, `AdConsentManager.cs`, `AdPlacementController.cs`, `AdEventLogger.cs`, `MockAdProvider.cs`.
- Use one persistent manager across all scenes, never a separate manager for each of the 100 levels.
- Use an explicit game-state and screen-state system to decide whether advertisements may appear.
- Handle SDK initialization, loading, display, callbacks, failures, disposal and application lifecycle events safely.

## 7. AdMob configuration
Use a centralized configuration (ScriptableObject or equivalent) containing:
- Android AdMob App ID; Android Banner, Interstitial and Rewarded Ad Unit IDs;
- test mode;
- global, banner, interstitial and rewarded enable/disable flags;
- interstitial frequency, advertisement cooldown, maximum advertisement frequency;
- reward amounts.

Rules:
- Use official Google test advertisement identifiers during development.
- Never invent production identifiers; request the real ones from the project owner before release.
- AdMob identifiers are application configuration values, not secrets. But never commit service-account credentials, signing passwords or private keys.

## 8. SDK installation
Use the official Google Mobile Ads Unity plugin. Before installing:
- inspect existing Unity dependencies;
- verify compatibility with Unity 6.3 LTS and the official installation instructions;
- use a compatible, pinned plugin version.

Then resolve Android dependency conflicts, and verify SDK initialization and the Android manifest configuration. Avoid unofficial or unnecessary advertising SDKs.

## 9. Privacy and consent
Integrate Google's User Messaging Platform where applicable:
- consent information updates, required consent forms, privacy options access;
- advertisement request eligibility checks;
- regional privacy compliance;
- appropriate age-related advertisement settings.

Don't request advertisements before the required consent and eligibility checks are complete. Verify current Google Play and AdMob policies before production release. Complete Google Play's advertising and data safety declarations accurately.

## 10. Offline gameplay
The game must remain playable without internet access. Offline:
- hide unavailable advertisements;
- disable or clearly explain unavailable rewarded options;
- continue normal campaign progression;
- prevent repeated network requests;
- avoid blocking loading screens;
- preserve save data and progress.

Advertisements must never become a mandatory dependency for completing any of the 100 levels.

## 11. Advertisement error handling
Handle:
- loading failure, no inventory, network failure, SDK initialization failure, missing configuration;
- consent restrictions;
- dismissal, incomplete rewarded ads, duplicate reward callbacks;
- application backgrounding, scene transitions, orientation changes.

Use bounded retries with appropriate delays. Never create infinite loading loops or repeated full-screen advertisement requests.

## 12. Testing requirements
Use automated tests with a mock provider to verify:
- placement rules across all 100 levels;
- banner visibility on supported screens and hiding during gameplay;
- interstitial frequency limits and tutorial exclusions;
- reward delivery and duplicate-reward prevention;
- offline behavior and consent restrictions;
- scene transitions, loading failure, pause/resume;
- safe-area positioning and mobile UI responsiveness.

Test official Google test ads on physical Android devices. **Never click live production advertisements during development or testing.**

## 13. Performance requirements
No significant FPS drops, excessive memory use, gameplay input interruptions, crashes, ANRs, repeated SDK initialization or unnecessary network requests. Measure performance before and after integration.

## 14. Optional future monetization
The architecture should support a future one-time "Remove Ads" purchase that disables banners and interstitials while keeping optional rewarded ads. Do not implement paid purchases without project-owner approval.

## 15. Implementation milestones (owner-supplied)
A. Inspect the project and verify SDK compatibility.
B. Centralized ad architecture + mock provider.
C. Integrate the Google Mobile Ads SDK with test IDs.
D. Banners across supported screens for all 100 levels.
E. Interstitial frequency controls.
F. Rewarded ads + reward validation.
G. Consent, privacy and offline behavior.
H. Automated tests and Android device testing.
I. Production IDs supplied by the owner.
J. Ad compliance and release verification.

## 16. Definition of done
- Unity compiles; relevant automated tests pass; test ads display correctly.
- All 100 levels use the centralized system.
- Banners never obstruct gameplay or controls; interstitials respect the limits; rewarded ads grant correct rewards.
- Offline play works; consent and privacy requirements are satisfied.
- Physical Android testing is complete; the production configuration is verified; documentation is updated.

Don't mark unverified tasks as completed. Maintain `MONETIZATION_REPORT.md` (status, configuration, placements, test results, known issues, remaining requirements).

## Development test configuration (owner-supplied 2026-11-30; verified against Google's official pages the same day)
Sources: https://developers.google.com/admob/android/test-ads (demo ad unit table) and https://developers.google.com/admob/android/quick-start (sample App ID). Every value matched the owner's list exactly. These are Google's **public** demo IDs. They are safe to commit, and test ads are safe to click.

| Use in this game | Format | Demo ID |
|---|---|---|
| Android manifest `com.google.android.gms.ads.APPLICATION_ID` | Sample **App ID** | `ca-app-pub-3940256099942544~3347511713` |
| Menus / results / pause banners | Anchored Adaptive Banner | `ca-app-pub-3940256099942544/9214589741` |
| Every-3-levels break | Interstitial | `ca-app-pub-3940256099942544/1033173712` |
| Optional rewards | Rewarded | `ca-app-pub-3940256099942544/5224354917` |
| Not planned | App Open `…/9257395921` · Inline Adaptive Banner `…/9214589741` · Fixed Size Banner `…/6300978111` · Rewarded Interstitial `…/5354046379` · Native `…/2247696110` · Native Video `…/1044960115` · Picture-in-picture `…/9657123429` · Squeezeback `…/9983381271` | (all `ca-app-pub-3940256099942544/…`) |

Google's rules (quoted on the test-ads page):
- Enable test ads during development: "If you click too many ads without being in test mode, you risk your account being flagged for invalid activity."
- "Before publishing your app, make sure that you replace these IDs with your ad unit ID."
- Test device IDs set with `RequestConfiguration.Builder.setTestDeviceIds()` must be removed before release.
- Emulators are automatically test devices.

The build must refuse to produce a release AAB that still contains demo IDs, and refuse to produce a development build that contains production IDs without test mode (preflight check, Ads track).

## IDs the owner must provide (from the Google AdMob dashboard; needed only before release)
Android App ID · Banner Ad Unit ID · Interstitial Ad Unit ID · Rewarded Ad Unit ID. **Test mode stays enabled until production release verification.**

## Final configuration (owner-supplied starting values; tune from real data)
| Setting | Value |
|---|---|
| Banner-supported levels | All 100 |
| Banner during active gameplay | Disabled |
| Banner on level completion | Enabled |
| Banner on pause screen | Enabled when layout permits |
| Interstitial frequency | Every 3 eligible completed levels |
| Interstitial cooldown | 120 seconds |
| Rewarded checkpoint revival | Enabled |
| Rewarded stamina recovery | Enabled |
| Rewarded bonus coins | Enabled |
| Rewarded cosmetic unlocks | Enabled |
| Offline gameplay | Enabled |
| Future Remove Ads purchase | Supported by architecture |

The frequency limits are proposed starting settings, not Google-mandated limits. Adjust them using real retention, revenue and compliance testing.
