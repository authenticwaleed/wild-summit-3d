# Wild Summit 3D - Google Play Console Checklist

Prepared: 1 December 2026, for a **new personal developer account** (created after 13 November 2023) releasing **Chapter 1 early access** (5 levels) of `com.wildsummit.game`.

**Updated 1 December 2026: the target audience is now children only (under 13).** This means Google Play's **Families policy** applies to the whole app. Every section affected by that decision has been updated below. There is no "13+" advice left in this file; if you find any in older notes, ignore it.

Facts were checked against official Google pages on 1 December 2026 (list at the bottom). Google changes Play Console menus often. If a menu path below looks different, type the page name into the Play Console search bar.

Placeholders: `[support email]`, `[website]`, `[privacy policy URL]`, `[developer name]`, `[AdMob publisher ID]`. Never put real keys, passwords or personal data in this file.

---

## 0. Before you start: things found in the project that need the owner

Status of the items found in the project on 1 December 2026 (updated the same day after the fixes and the children-only decision). Check the open ones before step 4 (the first upload).

| # | Item | Why it matters |
|---|---|---|
| 0.1 | **Package name: DONE.** Set to `com.wildsummit.game` (verified in the built APK with aapt). | A package name is **permanent** on Google Play; this is the name to create in Play Console. |
| 0.2 | **AdMob + UMP consent, set up for children: DONE in the build.** Google Mobile Ads Unity plugin 11.7.0 (Android SDK `play-services-ads` 25.5.0) with Google's UMP consent SDK. Every ad request uses **child age treatment** with a **maximum ad content rating of G** (non-personalised ads only), and UMP is called with **`tagForUnderAgeOfConsent = true`**. Ads: a banner on menus/results only (never during play); an interstitial on every 2nd "Next level" tap, at least 2 minutes apart, never right after launch, with a close button; an optional rewarded ad on the fail screen ("Watch an ad: retry with full health"), only after the child taps it. | Answer the Ads, Advertising ID and Data safety forms for **child-directed AdMob** (sections 5.x below). The merged manifest now keeps only `INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `WAKE_LOCK` and `FOREGROUND_SERVICE` (the last two come from Google's WorkManager library inside the ads SDK; no foreground-service type is declared). `com.google.android.gms.permission.AD_ID` and the `ACCESS_ADSERVICES_*` permissions are **removed**. |
| 0.3 | **Target API level: DONE.** Pinned to **API 36** in Player Settings (verified: targetSdkVersion 36 in the APK). 16 KB page alignment verified with `zipalign -c -P 16`: PASS. | Meets the rule for new apps since 31 August 2026. |
| 0.4 | **Version numbers.** Version name **0.5.0**, version code **1** for the first closed-test upload. | Raise the version code by at least 1 for **every** later upload (Unity: Player Settings > Bundle Version Code). |
| 0.5 | **Production AdMob IDs.** The repo holds only Google's **test** ids. Put your real App ID and ad unit IDs into the private `.env` (`ADMOB_APP_ID_ANDROID`, `ADMOB_BANNER_ANDROID`, `ADMOB_INTERSTITIAL_ANDROID`, `ADMOB_REWARDED_ANDROID`) and rebuild the .aab; the build step uses them only for that build. Empty values = test ads (fine for the closed test, but they earn nothing). | Never click your own live ads. Add your phone as a **test device** in AdMob. |
| 0.6 | **Unity online services.** Unity Analytics, Cloud Diagnostics and Performance Reporting are **off** in `UnityConnectSettings.asset`. | Keep them off. An app for children must not include SDKs that are not approved for child-directed services. If any is turned on, the Data safety form and privacy policy must change. |
| 0.7 | **Owner decisions:** support email, website, privacy policy URL, developer name shown on Play, trader status (step 5.11), Google Play Games on PC (step 1.3), which under-13 age groups to tick (step 5.6), whether to opt in to Teacher Approved (step 5.6b), and whether to keep the one-time "rate the game" prompt (item 0.9). | Needed for the forms below. |
| 0.8 | **Self-certified ads SDK check (owner action).** Google's Families self-certified SDK list (checked 1 December 2026) shows **Google AdMob, `com.google.android.gms:play-services-ads`, "19.0.0 or later"**, so 25.5.0 is inside that range. The list also says to verify individual versions on the SDK's **Google Play SDK Index** page. Before sending the first release for review, open the list (link in Sources) and the SDK Index page for "Google Mobile Ads (GMA) SDK" in a normal browser, and confirm that **25.5.0** is not marked as outdated, non-compliant or removed from self-certification. | An app for children only may use **only** a self-certified version of a listed ads SDK. |
| 0.9 | **Rate prompt opens the Play Store (owner decision).** After 3 finished levels the game asks once whether to open its Google Play page for a rating. It is not a policy breach in the Families policy text checked today, but it sends a child out of the app. Consider removing it, or showing it only behind a simple grown-up check. | Teacher Approved reviewers look at how fair the game is for children under 13. Keeping children inside the game is the safer choice. |

---

## 1. Create the app

1.1. Sign in to [Play Console](https://play.google.com/console) with the developer account. Turn on 2-Step Verification for the account if it is not on yet.

1.2. Click **Create app** and fill in:
- **App name:** `Wild Summit 3D` (you can change it later).
- **Default language:** English (United States) or English (United Kingdom). Pick one.
- **App or game:** **Game**.
- **Free or paid:** **Free**. (Google Play does not let a published free app become paid later. The game earns from ads, so free is correct.)
- **Contact email:** `[support email]`. Shown to users and used by parents.
- **Declarations:** read and accept the Developer Program Policies, US export laws and the Play App Signing Terms of Service.
- The **package name** is fixed by the first .aab you upload. Make sure it is `com.wildsummit.game` (item 0.1).

1.3. Note: Google says **free games appear on Google Play Games on PC by default**. Wild Summit 3D is built for touch screens in landscape. Decide whether you want it on PC. If not, look for the Google Play Games on PC settings in Play Console (search "PC") and opt out, or test it there first.

1.4. Click **Create app**. You land on the **Dashboard**, which lists the setup tasks in order. This checklist follows the same tasks.

---

## 2. Play App Signing and your upload key

2.1. New apps are **enrolled in Play App Signing automatically** when you upload the first app bundle.
- **App signing key:** Google creates it and keeps it safe. Google uses it to sign the APKs that go to phones. You never handle it.
- **Upload key:** this is **your** key. You sign each .aab with it before uploading, and Google checks it to confirm the upload is from you.

2.2. Your upload key (keystore file) **already exists on your computer**. Rules:
- **Never share it** with anyone or any tool. Never email it, upload it to a chat, or put it in a shared folder.
- **Never commit it to git** or any repository, and never put its passwords in project files. Unity should ask for the passwords at build time or read them from a place outside the project.
- Keep **two backups** in safe places (for example an encrypted USB drive and a password manager attachment). Store the keystore password and key alias password in a password manager.
- Write down (in a private place, not in the repo) the key alias name.

2.3. In Unity: Player Settings > Publishing Settings > use the existing keystore and alias, then build an **Android App Bundle (.aab)** (Build Settings > "Build App Bundle (Google Play)").

2.4. After the first upload, open the **Play app signing** page (current Play Console: *Protected with Play > Play Store protection > Manage Play app signing*; in older layouts *Test and release > App integrity*). Here you can see:
- the **App signing key** certificate fingerprints (SHA-1 / SHA-256). You need these if a Google service ever asks for your app's signing certificate.
- the **Upload key** certificate.

2.5. **If you ever lose the upload key:** create a new key, export its certificate as a PEM file (`keytool -export -rfc ...`), then on the Play app signing page click **Request upload key reset**, give a reason and upload the PEM file. Google can reset an upload key. Google cannot recover a lost app signing key, which is why letting Google keep it is the safe default.

---

## 3. Set up the closed testing track (required for new personal accounts)

**The rule:** Google Play requires personal developer accounts created after 13 November 2023 to run a **closed test with at least 12 testers who have been opted in continuously for at least 14 days** before the app can go to production.
- Testers who opt in, test for fewer than 14 days and then opt out **do not count**.
- If a tester opts out and back in, the **14 days must be consecutive** to count.
- **At least 12 testers must still be opted in when you apply** for production access.
- If you have too few testers or too little engagement, Google may ask you to keep testing longer.

3.1. **Recruit 15 to 20 testers**, not just 12. Some people will forget, switch phones or opt out. Use friends, family, colleagues or gaming communities. Each tester needs a **Google account** and an **Android phone**. Because the game is for children, the testers should be **adults** (for example parents who let their children play the game with them watching). Do not collect children's names, emails or photos, and do not ask children to join the test with their own accounts. Tell every tester:
- "Please stay opted in for at least 14 days in a row. Do not leave the test."
- "Install the game from the Play Store link, play it, and keep it installed."
- "Use the same Google account on your phone's Play Store as the email you gave me."
- "Send feedback through the Play Store (private feedback) or to [support email]."

3.2. In Play Console go to **Test and release > Testing > Closed testing**. A first closed track exists by default (usually called "Closed testing" or "Alpha"). Click **Manage track**.

3.3. **Countries/regions tab:** add the countries where your testers live.

3.4. **Testers tab.** Choose **one** way to add testers:

**Option A - Email list (simplest)**
1. Click **Create email list**, name it (for example "Wild Summit testers").
2. Type the testers' Gmail/Google account addresses separated by commas, **or** upload a CSV file with one address per line (no commas, not "UTF-8 with BOM"). Uploading a CSV replaces addresses you typed before.
3. Save, and tick the list for this track.
- Limits: up to 2,000 testers per list, 50 lists per track.

**Option B - Google Group (best if testers change often)**
1. Create a group at [groups.google.com](https://groups.google.com) (for example "wild-summit-testers"). Set who can join (for example "anyone with the link can ask to join", or invite by email).
2. In the Testers tab, enter the group's email address.
3. Testers must **join the group first**, then use the opt-in link. Anyone who leaves the group stops being a tester, so ask them to stay in.
- A group has no size limit.

3.5. **Feedback URL or email:** enter `[support email]` (or a feedback form URL). It is shown on the tester opt-in page. Testers cannot leave public reviews on test versions, but they can send you private feedback through Google Play.

3.6. **The opt-in link:** in the Testers tab, under the section about how testers join, there is a **Copy link** button. The link appears **only after the closed test release is published** (status "Published"), not while it is a draft or in review. After the first publish it can take **several hours** before the link works.

3.7. Send the link to every tester. Each tester opens it **on the phone or in a browser signed in with the invited Google account**, taps **Become a tester** (accepting the tester terms), then follows the link to the Play Store and installs the game. Ask each tester to send you a short message when they have installed it, and keep a private list of the dates they joined. Day 1 of the 14 days is the day they opted in.

3.8. **Updating during the test:** you can upload fixed builds to the same closed track at any time (with a higher version code). Testers stay opted in and get the update through the Play Store. Do not delete the track or remove the tester list during the 14 days.

---

## 4. Build and upload the .aab to the closed test

4.1. **Check the build first:**
- Package name `com.wildsummit.game` (item 0.1).
- Target API 36 (item 0.3). Minimum API is currently 25.
- IL2CPP, **ARM64** (64-bit). Google Play requires 64-bit support for apps with native code.
- **16 KB memory page size support.** Apps with native code (every Unity game) must support 16 KB page sizes. Play Console warns at upload if they do not. If you see that warning, fix it before testing.
- Version code higher than any previous upload (item 0.4).
- Production AdMob App ID and ad unit IDs, with no test-device code meant only for development (item 0.5). AdMob + UMP consent work on a real phone, online and offline.
- **Children's ad settings are in the build** (item 0.2): child age treatment, maximum ad content rating G, `tagForUnderAgeOfConsent = true`.
- **Permissions:** after upload, open **App bundle explorer** > your version > Permissions and check that `com.google.android.gms.permission.AD_ID` and `ACCESS_ADSERVICES_*` are **not** listed, and that only `INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `WAKE_LOCK` and `FOREGROUND_SERVICE` remain. No location permission (Google's Families policy says apps only for children may not request location permission).
- The privacy policy URL is set in the build, so the main menu **Privacy policy** button opens it (step 5.1).
- Signed with the upload key (step 2).

4.2. Go to **Test and release > Testing > Closed testing > Create new release**.

4.3. Upload the `.aab` file. If Play Console offers it, also upload the **native debug symbols** (Unity can create a `symbols.zip`: Build Settings > "Create symbols.zip"). This makes crash reports readable. It is optional but recommended.

4.4. **Release name:** for example `0.5.0 (1) - Chapter 1 closed test`.

4.5. **Release notes:** paste the "What's new" text from `STORE_LISTING.md` section 6 between the language tags (limit 500 characters).

4.6. Click **Next**, read any errors (you must fix errors) and warnings (you can publish, but fix them if you can), then **Save**.

4.7. Do not send it for review yet. Finish steps 5 and 6 first; Play Console will not let you publish until the required App content forms and the store listing are complete.

---

## 5. App content forms

Go to **Monitor and improve > Policy and programs > App content** (in some layouts *Policy > App content*). Complete every section below. Answers marked "suggested" assume the build contains child-directed AdMob + UMP and nothing else that sends data (see item 0.2).

### 5.1 Privacy policy
- Host `PRIVACY_POLICY.md` (after review) as a public web page, for example `https://[website]/privacy`. It must open without a login, must not be limited to some countries, and must not be a PDF download or private document.
- Paste the URL into **Privacy policy** and save. Google requires a privacy policy for **every** app, even apps that collect no data.
- **For a children's game the policy must cover children.** Google's Families policy says the privacy policy must accurately describe how data is collected and handled, and the target audience form cannot be finished without a privacy policy. `PRIVACY_POLICY.md` section 7 covers COPPA, the GDPR rules for children and how parents can contact you.
- **In-app link:** Google's User Data policy requires a privacy policy link (or text) **inside the app** as well as in Play Console. The game already has a **Privacy policy** button on the main menu. Put the hosted URL into the build so the button opens the real page, and check it works before you send the release for review.
- The developer name in the policy must match the developer name on the store listing.

### 5.2 Ads
- **Does your app contain ads?** **Yes**, because of AdMob banners, interstitials and rewarded ads. (If the build has no ads yet, answer No and change it when ads arrive.)
- This adds the **"Contains ads"** label to the store listing. Lying about ads is a policy violation.
- The ads must also follow the Families ad rules (step 5.6a).

### 5.3 App access
- Suggested: **"All functionality in my app is available without any access restrictions."** There is no login, no account, no membership and no region lock.
- Optional: in "Any other instructions", you can tell reviewers: "Made for children under 13. Levels unlock in order. No login is needed. The game works offline; ads need an internet connection. All ad requests are child-directed with a G content rating, and the advertising ID permission is removed. No ads show during gameplay."

### 5.4 Advertising ID
- **Does your app use advertising ID?** Suggested: **No.**
  - The `AD_ID` permission has been removed from the manifest (item 0.2), and every ad request is child-directed. Google says child-directed treatment prevents the advertising ID from being sent.
  - Google's Families policy says: apps only for children **should not request the AD_ID permission** when targeting Android API 33 or higher. This game targets API 36, so the permission must stay out.
  - Without the permission, Android gives the app a string of zeros instead of the advertising ID.
- Make sure the answer matches the upload. Check **App bundle explorer** > your version > Permissions: `com.google.android.gms.permission.AD_ID` must **not** be listed. If it appears (for example after an ads plugin update merges it back), fix the build before you publish. Play Console may show an error or warning if this answer and the manifest do not match.

### 5.5 Content rating (IARC questionnaire)
1. Click **Start**.
2. **Email address:** `[support email]`. IARC uses it to send the rating certificate.
3. **Category:** choose the **Game** option and click **Next**.
4. Answer every question **truthfully** for the Chapter 1 build. Suggested answers (question wording changes, so read each one):

| Topic | Suggested answer | Notes |
|---|---|---|
| Violence | **No** violence against people, animals or characters | No fighting, weapons, blood or gore. Rowan can be hurt by falls, falling rocks and a collapsing bridge, but nobody attacks anyone. If a question asks specifically about injury to the player character in a non-realistic setting, answer Yes and choose the mildest option. |
| Fear / horror | **No** | There are tense moments (rumbling rocks, a bridge giving way) but no horror or scary creatures. |
| Sexuality / nudity | **No** | |
| Language (swearing, crude words) | **No** | Check the story notes and receiver messages for any swear words first. |
| Drugs, alcohol, tobacco | **No** | Check the notes text. |
| Crude humour | **No** | |
| Gambling or simulated gambling | **No** | Stars are earned by playing. There are no loot boxes, random paid rewards or casino games. |
| Users can talk to or share content with other users | **No** | Single player, offline. No chat. |
| Shares the user's physical location with others | **No** | |
| Digital purchases / in-app purchases | **No** | No in-app purchases, no coins and no shop. |
| Unrestricted internet access / web browser | **No** | The only web link is the privacy policy (and the optional rate prompt, item 0.9), which opens the phone's browser or Play Store. |

5. Review the **Summary** page, then click **Submit**. Expect low ratings (for example ESRB "Everyone" and PEGI 3 or 7). The final ratings come from your answers and the rating authorities.
6. Lying in this form can lead to removal or suspension. Google's Families policy also requires accurate content rating answers. If later chapters add new kinds of content, fill in the questionnaire again.
7. The content rating does not set the target audience. That is done in step 5.6. Keep AdMob ads at **G** (step 10.4).

### 5.6 Target audience and content
- **Target age groups:** tick **only under-13 groups**. Suggested: **6-8** and **9-12**.
  - Do **not** tick 13-15, 16-17 or 18 and over. Ticking any of them as well would make the game a **mixed-audience** app, which needs a neutral age screen in the game. The game has no age screen, and the owner's decision is children only.
  - Think carefully before ticking **5 and under**. Google describes that group as non-readers or early readers, and says content for them should avoid fine motor demands and penalties. The game has timed jumps, a stamina bar, a fail screen and story notes to read. Tick only the groups the game is really designed for. Google reviews this choice.
  - "Restrict minor access" is not available; it only applies to 18+-only apps.
- **What changes because the audience is children only:**
  - The whole app must follow the **Google Play Families policy** (step 5.6a). Google may reject or remove an app that breaks it.
  - Ads may come **only** from a **Families self-certified ads SDK** (item 0.8). AdMob automatically serves only Families-policy-compliant ads to apps that select only child age groups, so you may see **fewer ads and lower earnings**.
  - No advertising ID, no other device identifiers, no location permission, and no SDKs that are not approved for child-directed services.
  - The store listing may now be written for children and parents (see `STORE_LISTING.md`). It must still match the real game.
  - The game can be considered for **Teacher Approved** (step 5.6b).
  - Google may take longer to review: target audience reviews can take **up to 7 days, or longer in exceptional cases**.
- **Could the app or its store listing appeal to children?** If Play Console still asks this, answer **Yes**. The game is made for children.
- **Ads question in this form:** **Yes, the app contains ads** (same as 5.2).
- Save. Google reviews this section with the app.

### 5.6a Families policy and the Families Ads Program
Because the target audience is children only, the game must meet the Families policy. Check each item on a real phone before sending the release for review:

| Rule (from Google's Families policy and Families Self-Certified Ads SDK Policy) | How Wild Summit 3D meets it | Owner check |
|---|---|---|
| Use **only Families self-certified ads SDKs** to show ads to children. | Google AdMob only, no mediation and no other ad networks. AdMob is on the self-certified list ("19.0.0 or later"). | Confirm **25.5.0** on the list and the SDK Index page (item 0.8). Do not add mediation partners unless they are self-certified too. |
| **No interest-based ads and no remarketing** for children. | Child age treatment on every request, `tagForUnderAgeOfConsent = true`, non-personalised ads only. | Keep these settings in every build. |
| Ads must be **suitable for children**. | Maximum ad content rating **G** in the code. | Also set G in AdMob (step 10.4). |
| Do **not** send the advertising ID (AAID), SIM serial, build serial, BSSID, MAC, SSID, IMEI or IMSI from children. Apps only for children should not request `AD_ID` when targeting API 33+. | `AD_ID` removed; child-directed treatment stops the ad ID from being sent; the game reads no other identifiers. | Check App bundle explorer permissions (step 4.1). |
| No **interstitial ads right when the app starts**. | Interstitials only after a "Next level" tap, never right after launch. | Test a cold start: no full-screen ad. |
| Ads that interfere with play, including rewarded ads, must have a **clear way to close**, and must be **closeable after 5 seconds**. | Interstitials have a close button; rewarded ads only start after a tap. AdMob serves Families-compliant ads for this app. | On a phone (online, test ads), check that every full-screen ad shows a close button within about 5 seconds. |
| **No ads that interfere with normal play**, no ads that look like game content, no ads that trick children into tapping. | No ads during gameplay. The rewarded button says "Watch an ad: retry with full health". | Check the banner never covers game buttons. |
| **Only one ad placement on a screen.** | One banner on menus and results screens. | Check the banner hides while a full-screen ad shows, and no screen shows two ads. |
| No location permission or precise location for apps only for children. | No location permissions. | Step 4.1. |
| The privacy policy, Data safety form and content rating must be **accurate**. | Steps 5.1, 5.5 and 5.7. | Re-check after every SDK update. |
| Follow children's privacy laws, such as **COPPA** (US) and the **GDPR** (EU). | No personal data collected; child-directed ads. | Have the privacy policy reviewed by a legal adviser. |

### 5.6b Teacher Approved (optional)
- Apps that follow the Families policy can **opt in** to be considered for the **Teacher Approved** program. It is **optional**, and Google does not guarantee that an app is accepted.
- Teachers and children's media specialists rate apps on design, appeal, enrichment (for example creativity or learning), age appropriateness, and whether ads, purchases and cross-promotion are fair to children under 13.
- Approved apps can appear on the **Kids** tab on Google Play and show a Teacher Approved badge.
- Where: look for the Teacher Approved option inside the **Target audience and content** form (in recent layouts it is in the "Store presence" step). If you do not see it, search "Teacher Approved" in Play Console.
- Suggestion: wait until the game is stable in production, then decide. Ads and the rate prompt (item 0.9) may count against the game in this review.

### 5.7 Data safety (suggested answers for child-directed AdMob + UMP)
The game itself sends nothing off the phone, but Google counts data sent by **SDKs** in your app as **your** app's data. Google's AdMob disclosure (for Google Mobile Ads SDK 25.5.0) says the SDK automatically **collects and shares** these data types, for advertising, analytics and fraud prevention, encrypted in transit with TLS. With the children's setup, the **advertising ID is not collected** (permission removed and child-directed treatment), but the other items can still be collected. Data that stays only on the phone (the save file) does **not** need to be declared.

**Overview questions**

| Question | Suggested answer |
|---|---|
| Does your app collect or share any of the required user data types? | **Yes** |
| Is all of the user data collected by your app encrypted in transit? | **Yes** (Google states the SDK uses TLS) |
| Which methods of account creation does your app support? | **My app does not allow users to create an account** (or the "no accounts" option shown) |
| Do you provide a way for users to request that their data is deleted? | Owner decision. Suggested **No**: you hold no user data on any server, and ad data is held by Google. The privacy policy (section 7.3) tells parents how to contact you, how to clear local data, and where to find Google's tools. If you answer Yes, you must really be able to act on requests sent to `[support email]`. |
| Families Policy badge ("Committed to follow the Play Families Policy") | If Play Console offers it, choose to show it. It must be true, and it is true only if every row in step 5.6a is met. |

**Data types to tick** (everything else: not collected)

| Play category > data type | Collected | Shared | Processed ephemerally? | Required or optional | Purposes (tick for both collected and shared) |
|---|---|---|---|---|---|
| **Location > Approximate location** (estimated from IP address, for example the country) | Yes | Yes | No | Required | Advertising or marketing; Analytics; Fraud prevention, security and compliance |
| **App activity > App interactions** (app launches, taps, ad and video views) | Yes | Yes | No | Required | Advertising or marketing; Analytics; Fraud prevention, security and compliance |
| **App info and performance > Crash logs** | Yes | Yes | No | Required | Advertising or marketing; Analytics; Fraud prevention, security and compliance |
| **App info and performance > Diagnostics** (launch time, hang rate, energy use) | Yes | Yes | No | Required | Advertising or marketing; Analytics; Fraud prevention, security and compliance |
| **Device or other IDs** (the **app set ID** only; **not** the advertising ID) | Yes | Yes | No | Required | Advertising or marketing; Analytics; Fraud prevention, security and compliance |

Do **not** tick: Personal info, Financial info, Health and fitness, Messages, Photos and videos, Audio, Files and docs, Calendar, Contacts, Web browsing, Precise location, In-app search history, Installed apps, Other user-generated content, Other actions. Do **not** tick the purposes App functionality, **Personalization**, Account management or Developer communications. (Ads are not personalised.)

Notes:
- "Advertising or marketing" stays ticked even though the ads are not personalised: the data is still used to show and count ads.
- "Device or other IDs" stays because Google's disclosure lists the **app set ID**, and nothing on Google's pages says child-directed requests stop it. If Google later confirms that the app set ID is not collected for child-directed requests, you can remove this row.
- "Required" is the safe choice because the player cannot turn this collection off inside the app (except by playing offline).
- Google says **you** are responsible for these answers. Re-check Google's AdMob disclosure page whenever you update the ads plugin, because data collection can change between SDK versions. The guidance used here was for Google Mobile Ads SDK (Legacy) version 25.5.0.
- The Data safety form applies to closed, open and production tracks (only internal-test-only apps are exempt), so complete it before the closed test.
- If you add Unity Analytics, crash reporting, Firebase or any other SDK later, update this form. For a children's app, add only SDKs that are approved for child-directed services.

### 5.8 Government apps
- **Is your app developed by or on behalf of a government?** **No.**

### 5.9 Financial features
- If Play Console shows this form: **"My app doesn't provide any financial features."** (No in-app purchases, no payments, no loans, no crypto.)

### 5.10 Health apps
- Google requires **every** developer with an app on Play (including closed testing) to complete this declaration, even with no health features.
- Answer: **"My app doesn't provide any health features."**

### 5.11 News apps and other declarations
- **Is your app a news app?** **No.**
- Answer any other declaration Play Console lists (for example COVID-19 apps) with **No / not applicable**, unless it really applies.
- **Trader status (owner decision, important):** Google now requires every account to declare whether the developer is a **trader** under EEA and UK consumer law. New accounts must declare it immediately when the account is created; existing accounts by **1 February 2027**. Set it in **Manage account > Account details > About you**; traders then confirm it per app in App content.
  - Google lists **ad-sponsored apps** as an example of a profit-seeking motive, which points towards "trader".
  - For **personal accounts that are traders**, Google will show a **phone number and address publicly** from **1 March 2027**.
  - Declaring "non-trader" when you are a trader can lead to removal or account suspension. Google does not give legal advice; if you are unsure, ask a legal adviser.

---

## 6. Store listing

6.1. **Grow users > Store presence > Store listings > Main store listing:** paste the app name, short description and full description from `STORE_LISTING.md` (sections 1 to 3), and upload the graphics (section 7): 512 x 512 icon, 1024 x 500 feature graphic, at least 2 (recommended 4 to 8) phone screenshots in 16:9 landscape at 1920 x 1080 or larger, and optionally a YouTube preview video. The text is written for children and parents, and its "FOR PARENTS" part explains safety and ads.

6.2. **Grow users > Store presence > Store settings:** category **Adventure**, up to 5 tags, contact email `[support email]`, website `[website]` (required for app-ads.txt, step 10), phone optional.

6.3. Save. Make sure the listing text matches the build: only 5 levels are available, and the ad description matches how ads really work. Google's policies do not allow a listing that promises things the game does not have, and the Families policy checks that the listing fits the real game content.

---

## 7. Send the closed test for review

7.1. Open the **Publishing overview** page. All changes waiting for review are listed under "Changes not yet sent for review". Changes are **not** sent automatically.

7.2. Click **Send changes for review** (or open the closed testing release and click **Start rollout to Closed testing**, then send for review).

7.3. Google reviews closed test releases too. For new developer accounts, Google says reviews can take **up to 7 days, or longer in exceptional cases**. Apps for children are checked against the Families policy, which can take longer. If the app is rejected, Play Console shows why; fix it and resubmit (or appeal).

7.4. When the status is **Published**, copy the opt-in link (step 3.6) and send it to your testers.

7.5. Optional: open the **Pre-launch report** after the build is processed. Google runs the app on test devices and reports crashes and problems.

---

## 8. Run the 14-day closed test

8.1. Count 14 **consecutive** days from the day the 12th tester opted in. Keep at least 12 testers opted in the whole time (aim for 15 or more as a buffer).

8.2. Ask testers to actually play: try all 5 levels, the Daily Climb, stars, vibration, left-handed controls and both camera views. Ask them to check the ads: a banner only on menus and results, never during a level; a full-screen ad at most every second "Next level" tap, with a close button; the rewarded ad only when they tap "Watch an ad"; and the game still works offline. No consent form is expected (the game marks players as under the age of consent); if one appears, ask them to tell you. Ask parents whether the game felt right for their child's age. Google asks about engagement when you apply.

8.3. Collect feedback in one place (a simple private document). Write down: what testers reported, how you collected it, and what you changed. Do not store children's personal details. You will need this for step 9.

8.4. Ship fixes as new builds to the same closed track (higher version code each time). This does not restart the testers' 14 days.

---

## 9. Apply for production access

9.1. When the test is done, go to the **Dashboard** and click **Apply for production**. At least 12 testers must **still** be opted in when you apply.

9.2. The form has three parts. Prepare honest, specific answers:
- **About your closed test:** how easy it was to recruit testers; whether testers used all features; whether their use matched how real players will play; a summary of the feedback and how you collected it.
- **About your app/game:** target audience (children under 13, matching the age groups you ticked in step 5.6, and their parents); what makes it valuable (safe for children: offline, no chat, no purchases, child-directed G-rated ads; fair traps that always warn first; stars and the Daily Climb); estimated installs in the first year (choose a realistic range).
- **About your production readiness:** the changes you made because of the test (list real fixes); how you decided it was ready (for example: all 5 levels finished by testers, no crashes in Android vitals or the pre-launch report, every Families check in step 5.6a done).

9.3. Google says this review **usually takes 7 days or less, but can sometimes take longer**. If Google says the test was not enough, keep the closed test running, add testers or engagement, and apply again.

---

## 10. AdMob setup (consent, app-ads.txt, store link)

10.1. **Add the app in AdMob before the closed test** as an **unpublished** app (Android). Create the banner, interstitial and rewarded ad units and put the IDs in the build (item 0.5). Until the app is public on Google Play and linked in AdMob, AdMob may give **limited ad serving**, so testers may see few or no ads. That is normal. Do not set up AdMob mediation with other ad networks; if you ever do, use only Families self-certified ad sources (AdMob blocks the others for apps for children).

10.2. **Consent messages (UMP):** in AdMob go to **Privacy & messaging** and create the consent message for the **EEA, UK and Switzerland** (GDPR). The game calls Google's consent tool every time it starts, before loading any ad, with **`tagForUnderAgeOfConsent = true`**. Google says that with this tag, the consent tool **does not ask the user for consent**, so players should not see the form. Google also says the consent tool does **not** pass this tag on to the ads SDK, which is why the game sets child age treatment on every ad request as well. Make sure the game:
- checks consent every time it starts, before loading any ad;
- only requests ads when the UMP SDK says ads can be requested;
- shows the **Ad privacy choices** button in Settings when UMP says it is required.
- Whether to also turn on the **US state regulations** message is an owner decision (a legal adviser can help).

10.3. **After the production release is live and public:** in AdMob, **link the app to its Google Play listing** (Apps > App settings > link to store). This starts AdMob's app review, which **typically takes 2 to 3 days**. After approval, the ad serving limit is lifted. Once the app is linked and its Play target audience is children only, AdMob automatically serves only Families-policy-compliant ads to it.

10.4. **Ad content settings for children:** the build already sets the **maximum ad content rating to G** and **child age treatment** on every request (Google says settings made in the SDK override the AdMob website). Also set the maximum ad content rating to **G** in AdMob **Blocking controls**, so both places agree. This app **is** child-directed: never remove the child settings from the build.

10.5. **app-ads.txt:**
1. You need a website on a domain you control, for example `https://[website]`. The same website must be entered as the **Website** in the Play store listing contact details (step 6.2). You can host the privacy policy on the same site.
2. In AdMob go to **Apps > View all apps > app-ads.txt > How to set up app-ads.txt** and copy your personal line. It looks like this, with your own publisher ID:
   `google.com, pub-[AdMob publisher ID], DIRECT, f08c47fec0942fa0`
   Always copy the exact line from your AdMob account.
3. Save it in a plain text file named `app-ads.txt` at the **root** of the domain, so it opens at `https://[website]/app-ads.txt`. (AdMob also checks `http://`. It ignores `www.` and `m.`, and checks only one subdomain level, so `https://www.example.com` is treated as `example.com`. Redirects are allowed.)
4. Open the URL in a browser to check it shows the line.
5. AdMob can take **up to 24 hours** to crawl and verify the file. You can click "Check for updates" in AdMob, but the status can still take 24 hours to change. Verification only works once the app is public on Google Play and linked in AdMob.

---

## 11. Production release

11.1. After production access is granted, go to **Test and release > Production > Create new release**. Promote the tested build from the closed track (or upload the final .aab with a higher version code).

11.2. Choose countries/regions. Add release notes (you can adapt the "What's new" text: remove "test release").

11.3. Consider a **staged rollout** (for example 20% first) so you can stop the rollout if a crash appears.

11.4. Send for review from **Publishing overview**. If you want to choose the exact launch moment, turn on **Managed publishing** first: after approval, you decide when the changes go live. Google suggests leaving at least a week between submitting and the planned launch.

11.5. After launch: do step 10.3 (link AdMob) and 10.5 (app-ads.txt check), watch Android vitals (crashes, ANRs) and reply to reviews. Reviews may come from parents; answer kindly and never ask for a child's personal details.

---

## 12. Review timing: what to expect

| Stage | Typical time (from Google's pages) |
|---|---|
| First closed test review | Up to **7 days** for new accounts, sometimes longer |
| Target audience / Families review | Up to **7 days**, longer in exceptional cases (runs with the app review) |
| Opt-in link working after first publish | **Several hours** |
| Closed test with 12+ testers | **14 consecutive days** minimum |
| Production access application review | Usually **7 days or less**, sometimes longer |
| Production release review | Up to **7 days** for new accounts, sometimes longer. Later updates are usually faster |
| AdMob app review after linking to Play | **2 to 3 days** usually |
| AdMob app-ads.txt verification | Up to **24 hours** |
| Category and tag changes showing on Play | Up to **24 hours** |

**Realistic total:** about **4 to 6 weeks** from the first closed test upload to being live in production, if nothing is rejected. Plan for it.

---

## 13. Keep it compliant after launch

- Every update needs a higher version code and must meet the target API rule in force at that time (API 36 or higher today).
- Update the Data safety form, privacy policy and ads declaration whenever you add or update an SDK or change what data is used.
- **After every ads plugin update:** check that the new `play-services-ads` version is still on Google's Families self-certified list (and its SDK Index page), that `AD_ID` and `ACCESS_ADSERVICES_*` are still missing from the permissions, and that the child settings (child age treatment, G rating, under age of consent) are still in the build.
- Never add an SDK that is not approved for child-directed services (no analytics, social or login SDKs that collect children's data).
- Fill in the content rating questionnaire again if new chapters add new kinds of content.
- Only describe chapters that are really in the game. Update the store description when new chapters ship.

---

## Sources (official Google pages, checked 1 December 2026)

Testing requirement and production access
- App testing requirements for new personal developer accounts: https://support.google.com/googleplay/android-developer/answer/14151465
- Set up an open, closed or internal test: https://support.google.com/googleplay/android-developer/answer/9845334

Creating the app, signing and releases
- Create and set up your app: https://support.google.com/googleplay/android-developer/answer/9859152
- Use Play App Signing: https://support.google.com/googleplay/android-developer/answer/9842756
- Prepare and roll out a release (release notes limit): https://support.google.com/googleplay/android-developer/answer/9859348
- Publish your app (review times): https://support.google.com/googleplay/android-developer/answer/9859751
- Control when app changes are reviewed and published (managed publishing): https://support.google.com/googleplay/android-developer/answer/9859654

Target API level and technical requirements
- Meet Google Play's target API level requirement: https://developer.android.com/google/play/requirements/target-sdk
- Target API level requirements for Google Play apps: https://support.google.com/googleplay/android-developer/answer/11926878
- Play Console technical quality requirements (64-bit, 16 KB page sizes): https://support.google.com/googleplay/android-developer/answer/17492799
- Support 16 KB page sizes: https://developer.android.com/guide/practices/page-sizes

App content forms
- Prepare your app for review (privacy policy, ads, app access, target audience, content ratings): https://support.google.com/googleplay/android-developer/answer/9859455
- User Data policy (privacy policy link in Play Console and inside the app): https://support.google.com/googleplay/android-developer/answer/10144311
- Provide information for Google Play's Data safety section (Families Policy badge, SDK data, approximate location from IP): https://support.google.com/googleplay/android-developer/answer/10787469
- Advertising ID: https://support.google.com/googleplay/android-developer/answer/6048248
- Content ratings (policy): https://support.google.com/googleplay/android-developer/answer/9898843
- Content ratings for apps and games (questionnaire steps, rating authorities): https://support.google.com/googleplay/android-developer/answer/188189
- Target audience and app content (age groups, review times, Teacher Approved eligibility): https://support.google.com/googleplay/android-developer/answer/9867159
- Health apps declaration: https://support.google.com/googleplay/android-developer/answer/14738291
- Requirements for apps that communicate government information: https://support.google.com/googleplay/android-developer/answer/9514050
- Trader status declaration: https://support.google.com/googleplay/android-developer/answer/17594752

Families policy and children
- Google Play Families policies (ads, identifiers, AD_ID, location, privacy policy, Teacher Approved, COPPA and GDPR): https://support.google.com/googleplay/android-developer/answer/9893335
- Families Self-Certified Ads SDK Policy: https://support.google.com/googleplay/android-developer/answer/12918983
- Families self-certified ads SDKs (the list; AdMob `play-services-ads` "19.0.0 or later"): https://support.google.com/googleplay/android-developer/answer/12955712
- Google Play SDK Index, Google Mobile Ads (GMA) SDK (check the 25.5.0 status here): https://play.google.com/sdks/details/com-google-android-gms-play-services-ads
- Teacher Approved program: https://google.play/business/programs/teacherapproved/

Store listing
- Add preview assets to showcase your app (icon, feature graphic, screenshots, video): https://support.google.com/googleplay/android-developer/answer/9866151
- Google Play icon design specifications: https://developer.android.com/distribute/google-play/resources/icon-design-specifications
- Choose a category and tags for your app or game: https://support.google.com/googleplay/android-developer/answer/9859673

AdMob
- Comply with Google Play's Families Policy using AdMob (child age treatment, G rating, self-certified ad sources): https://support.google.com/admob/answer/6223431
- Targeting for Android (age treatment, child-directed treatment, under age of consent, max ad content rating): https://developers.google.com/admob/android/targeting
- UMP for Android, tag for under age of consent (consent tool does not ask, tag not forwarded to the ads SDK): https://developers.google.com/admob/android/privacy/gdpr
- UMP Unity reference, `ConsentRequestParameters.TagForUnderAgeOfConsent`: https://developers.google.com/admob/unity/reference/class/google-mobile-ads/ump/api/consent-request-parameters
- Google Mobile Ads SDK data disclosure for Google Play (Android, version 25.5.0): https://developers.google.com/admob/android/privacy/play-data-disclosure
- Google Mobile Ads Unity plugin data disclosure for Google Play: https://developers.google.com/admob/unity/privacy/play-data-disclosure
- Get started with UMP (Unity, privacy options entry point): https://developers.google.com/admob/unity/privacy
- Set up an app-ads.txt file for your app: https://support.google.com/admob/answer/9363762
- About app readiness (AdMob app review): https://support.google.com/admob/answer/10564477
- Link your app to an app store: https://support.google.com/admob/answer/10037806
