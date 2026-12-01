# Release Checklist

Status: **CLOSED TESTING PREPARED** (Chapter 1 early access, 5 levels) · Last updated 2026-12-01 (D-74)

This file tracks the **release scope**: only content that is built **and VERIFIED**. The planned scope lives in `PLAN.md` (master §22: keep them distinct; never advertise missing chapters). Full release steps are PLAN M5-01…M5-08. The owner's step-by-step Play Console guide is `Docs/release/PLAY_CONSOLE_CHECKLIST.md`.

## Release scope (built + bot-verified levels)
| Range | Levels | Notes |
|---|---|---|
| WS001–WS005 | 5 / 100 (Chapter 1 early access) | Bot-verified in the editor and on the emulator; **human phone tests pending** (KI-001/KI-012). The store text says "early access, more chapters coming" and never claims 100 levels. |

## Gates
- [x] **Package name** `com.wildsummit.game` (permanent), version 0.5.0 (code 1), company "Wild Summit". Evidence: `aapt dump badging` on the built APK.
- [x] **Current Play requirements re-verified 2026-12-01:** target API 36 for new apps since 31 Aug 2026; new personal accounts need a closed test with 12+ testers opted in for 14 days before production. Sources are in PLAY_CONSOLE_CHECKLIST.
- [x] **Target API 36**, ARM64, IL2CPP, 16 KB page alignment (`zipalign -c -P 16` PASS).
- [x] **Upload key** created outside the repo (`../keys/wildsummit-upload.jks`, PKCS12, RSA 4096, valid ~27 years). Passwords only in the git-ignored `.env`. **Owner: back up the key file and `.env` now** (losing the upload key means a key reset request to Google).
- [x] **Signed .aab build** (`Wild Summit/Build/Android Release AAB (signed)`) reads `.env`; no secrets are written to project files.
- [x] **Ads:** Google Mobile Ads 11.7.0 + UMP consent; pacing per MONETIZATION_GUIDE; rewarded revive optional; offline-safe. Real AdMob ids come from `.env` at build time; the repo holds only Google's test ids (EditMode test enforces this). Child-directed for the under-13 audience (D-74): max ad content rating G, child treatment, under-age-of-consent tag, non-personalised ads.
- [x] **Permissions reviewed (D-74):** INTERNET, ACCESS_NETWORK_STATE (ads), VIBRATE (haptics), WAKE_LOCK + FOREGROUND_SERVICE (Google WorkManager inside the ads SDK; no foreground-service type declared). AD_ID and ACCESS_ADSERVICES_AD_ID / _ATTRIBUTION / _TOPICS are removed from the built manifest (`AndroidManifestPatcher`); verified with aapt on the built APK: no advertising-ID permissions.
- [x] **Store assets:** icon 512×512, feature graphic 1024×500, 8 real gameplay screenshots at 2160×1080 (`Docs/release/art`, `Docs/release/screenshots`); listing text in `Docs/release/STORE_LISTING.md`.
- [x] **Privacy policy hosted** (2026-12-01) at https://havenclubstudio.blogspot.com/2026/12/wild-summit-3d-privacy-policy-effective.html (HTTP 200, public). Set in `.env` as `PRIVACY_POLICY_URL`; the release .aab opens it from the main-menu **Privacy policy** button after the grown-up check. Paste-ready copies: `Docs/release/privacy_policy_blogger.html` / `.txt`. *(owner: replace the 3 remaining `[your support email]` placeholders on the page; put the same URL in Play Console > App content > Privacy policy)*
- [ ] **AdMob account + app + ad units**; paste the ids into `.env`; then rebuild the .aab. Until then the build shows Google **test** ads (no revenue). *(owner)*
- [ ] **AdMob dashboard:** set the app's max ad content rating to **G** and block sensitive categories (children-only audience, D-74). *(owner)*
- [ ] **Play Console:** create the app, store listing, App content forms (ads = yes, data safety for AdMob, content rating, target audience under 13 (Families policy; see PLAY_CONSOLE_CHECKLIST), trader status), closed-testing track with 12+ testers, upload the .aab. *(owner, guide: PLAY_CONSOLE_CHECKLIST)*
- [ ] **14 days of closed testing**, then apply for production access. *(owner)*
- [ ] Trademark / asset-licence check for the name and the owner-supplied art (M5-02b). *(owner)*
- [ ] Owner's explicit publish authorization recorded (M5-08).
