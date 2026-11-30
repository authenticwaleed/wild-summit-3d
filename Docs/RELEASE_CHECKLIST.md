# Release Checklist

Status: NOT STARTED (skeleton created in M0) · Last updated 2026-11-30

This file tracks the **release scope**: only content that is built **and VERIFIED**. The planned scope lives in `PLAN.md` (master §22: keep them distinct; never advertise missing chapters). Full release steps are PLAN M5-01…M5-08.

## Release scope (built + VERIFIED levels)
| Range | Levels verified | Notes |
|---|---|---|
| WS001–WS100 | 0 / 100 | Nothing released |

## Gates (fill with evidence at M5)
- [ ] Owner inputs: final app ID, upload key (owner-held), Play Console, privacy-policy URL, support contact, target audience, content-rating answers (M5-01)
- [ ] Current Google Play requirements re-verified from official sources, with date recorded (M5-02)
- [ ] Trademark / patent / asset-license check by owner; no trademark claims until cleared (M5-02b)
- [ ] Signed AAB: IL2CPP, ARM64, versionName 1.0.0, versionCode increment, page-size compliance, permissions reviewed (M5-03; KI-007)
- [ ] Release preflight: every advertised level VERIFIED in LEVEL_QA (M5-04)
- [ ] Store listing with real gameplay screenshots, data safety, content rating, ads declaration = **contains ads** + Data safety for the AdMob SDK (M5-05, AD-J)
- [ ] Production AdMob IDs from the owner; preflight blocks demo IDs and test-device code (AD-I)
- [ ] Closed testing per current rules with genuine testers (M5-06)
- [ ] Owner's explicit publish authorization recorded (M5-08)
