> **PUBLISHED 2026-12-01** at https://havenclubstudio.blogspot.com/2026/12/wild-summit-3d-privacy-policy-effective.html (the Blogger copy was made from `privacy_policy_blogger.html`). Keep this file and the page in sync.
>
> **Original draft notes:**
> The owner must review this text (ideally with a legal adviser who knows children's privacy law, such as COPPA and the GDPR), fill in every `[placeholder]`, and check that every statement matches the final build. Then host it at a **public URL** on a normal web page that anyone can open without signing in (not a PDF download and not a private document). Put that same URL in Play Console (App content > Privacy policy) and in the game build, so the main menu **Privacy policy** button opens it. Delete this grey box before publishing.
>
> Things to check before publishing:
> - The final permission list in Play Console (App bundle explorer) matches section 4. In particular, `com.google.android.gms.permission.AD_ID` and the `ACCESS_ADSERVICES_*` permissions must **not** be in the list. Check again after every ads plugin update, because Android merges permissions from libraries back into the app.
> - The build you upload still has the children's ad settings described in section 5: child age treatment on every ad request, maximum ad content rating G, and "under the age of consent" set in Google's consent tool.
> - The consent messages you turned on in AdMob (Privacy & messaging) match section 6.
> - The button names in the game still match this policy: **Privacy policy** on the main menu and **Ad privacy choices** in Settings.
> - Unity's online services (Analytics, Cloud Diagnostics, Performance Reporting) are still turned off in the build. They were off in the project settings on 1 December 2026. If you ever turn one on, or add any other SDK, update this policy and the Data safety form first, and only use services that are allowed in apps for children.

# Wild Summit 3D Privacy Policy

**Effective date:** 1 December 2026

**Developer:** [developer name]
**Contact:** [support email]
**Website:** [website]

**Wild Summit 3D** (the "game") is an Android game made for **children under 13**. This policy explains, in plain words, what information is used when someone plays the game, and the choices parents and guardians have. In this policy, "we", "us" and "our" mean the developer named above. "Parent" means a parent or legal guardian.

---

## 1. Summary for parents

- Wild Summit 3D is a single-player climbing adventure that plays fully offline. There is **no account, no login, no chat, no sharing with other players, no in-app purchases, and no coins or shop**.
- **We do not collect, receive or store any personal information** from your child or from anyone else. We do not run any servers for this game.
- Game progress and settings are saved **only on the device**.
- The game shows ads from **Google AdMob**, set up for children:
  - every ad request is marked as **child-directed**;
  - ads are **not personalised** (no interest-based ads and no remarketing);
  - the ad content is limited to the **G (general audiences)** rating;
  - the game **does not use the advertising ID**.
- There are **no ads while your child is playing a level**. Ads never block progress. When the device is offline, no ads load and the game still works.
- Questions? Write to us at [support email].

---

## 2. Information saved on the device

The game saves the following on the device so your child can continue where they left off:

- level progress, unlocked levels and checkpoints;
- best results and earned stars for each level;
- story notes found in the levels;
- Daily Climb results and streak;
- settings (for example sound, vibration, camera view and left-handed controls).

This information stays on the device. It is not sent to us, and we cannot see it.

The Daily Climb uses the device's date to pick the day's challenge. It works offline and sends nothing to us.

**How to delete it:** uninstall the game, or clear the game's storage in the device settings (usually Settings > Apps > Wild Summit 3D > Storage > Clear storage; the names differ between devices).

**Android backup:** if Android's backup to a Google Account is turned on, Android may include the game's save data in that backup. Google handles that backup under the Google Account settings. We cannot access it.

---

## 3. Information we collect

**None.** The game never asks for a name, email address, phone number, photos, voice, contacts, precise location or any other personal information. There is no way to type or share messages in the game. The game does not include analytics or crash-reporting services of our own.

If a parent emails us, we use the email address and message only to reply, and we delete them when the question is answered. If we find out that a child has sent us personal information (for example in an email), we will use it only to reply if needed, and then delete it.

---

## 4. Device permissions

| Permission | Why |
|---|---|
| Internet and network state (`INTERNET`, `ACCESS_NETWORK_STATE`) | Used only to load ads and Google's consent tool, and to check whether the device is online. The game itself does not need the internet. |
| Vibrate (`VIBRATE`) | Plays short vibration effects (for example when Rowan grabs a ledge). No information is collected. Vibration can be turned off in Settings. |
| Keep awake and background work (`WAKE_LOCK`, `FOREGROUND_SERVICE`) | Added by a Google library (WorkManager) inside the ads code, so it can finish small background tasks for ads. No information is collected by us through these permissions. |

The game does **not** ask for location, camera, microphone, contacts, photos, files or storage permissions.

**Advertising ID:** the advertising ID permission (`com.google.android.gms.permission.AD_ID`) has been **removed** from the game. On Android, an app without this permission receives a string of zeros instead of the advertising ID. The Android ad-services permissions (`ACCESS_ADSERVICES_*`) have also been removed.

---

## 5. Ads: Google AdMob, set up for children

The game is free and uses **Google AdMob** (from Google LLC) to show ads:

- a **banner ad** on menu and results screens only, never while playing a level;
- sometimes a **full-screen ad** after the player taps **Next level**: at most on every second tap, at least 2 minutes apart, never right after the game starts, and always with a close button;
- an **optional rewarded ad** on the "fail" screen. It only plays if the child taps the button **"Watch an ad: retry with full health"**. Nothing is lost by not watching it.

**How the ads are set up for children:**

- **Child-directed:** every ad request tells Google the ad is for a child (Google calls this "child age treatment"). Google says child-directed treatment stops the advertising ID from being sent and turns off interest-based ads and remarketing for that ad request.
- **Non-personalised ads only:** ads are not chosen based on your child's past activity or interests.
- **Ad content rating G:** only ads suitable for general audiences, including children.
- **Under the age of consent:** the game tells Google's consent tool that the player is under the age of consent (see section 6). Google says this also turns off personalised ads, including remarketing, and requests to third-party ad vendors such as ad measurement pixels.
- **No advertising ID:** see section 4.
- Because the game is listed on Google Play for children, Google also serves only ads that follow the **Google Play Families policy** for this game.

**What Google may still process to show an ad.** Even with these settings, when the device is online, Google's ads code needs a small amount of technical information to deliver an ad, count it, and stop fraud. Based on Google's own data disclosure for the ads code, this may include:

- **IP address.** Google may use it to estimate the **general area** of the device, such as the country or region, so ads follow local rules and language. The game does not use GPS or precise location.
- **Device and app information**, such as device type, operating system version, language and screen settings, and the app's name and version.
- **The app set ID**, an ID that Android gives to apps from the same developer on one device. It is not the advertising ID.
- **Ad interactions**, such as an ad being shown, tapped or a video being watched, and app launches.
- **Diagnostic information** about the app and the ads code, such as crash logs, app launch time, hang rate and energy use.
- **The privacy settings**: the "under the age of consent" setting and any choices made in Google's consent tool, so that ads follow them.

**Why Google uses it:** to show an ad that fits the settings above, to count views and taps, to limit how often the same ad repeats, to prevent fraud and abuse, and to keep the service secure. It is not used by us for anything, and we never receive it.

**Security:** Google states that the data its ads code collects is encrypted in transit using TLS.

Google uses this information under its own policies. Please read:
- Google Privacy Policy: https://policies.google.com/privacy
- How Google uses information from sites or apps that use its services: https://policies.google.com/technologies/partner-sites
- How Google uses information in advertising: https://policies.google.com/technologies/ads

**When the device is offline, no ads load and no information is sent.**

---

## 6. Consent and ad privacy choices (Google's consent tool)

The game uses Google's consent tool, called the **User Messaging Platform** (UMP). Google uses it to manage privacy messages that the law requires in some places, for example in the European Economic Area (EEA), the United Kingdom and Switzerland. [Owner: list only the regions whose messages you turned on in AdMob > Privacy & messaging.]

- Because Wild Summit 3D is made for children, the game tells the consent tool that **the player is under the age of consent**. Google says that when this is set, the tool **does not ask the player for consent**. Ads are then shown with the children's protections in section 5.
- If Google's tool says a privacy choices option is needed, the game shows an **Ad privacy choices** button in **Settings**. A parent can use it to see or change the choices at any time.
- Any choices are saved on the device by the consent tool and sent with ad requests so that Google respects them.
- If the device is offline, the tool does not run, no ads load, and the game still works.

---

## 7. Children's privacy

Wild Summit 3D is made for children under 13, and its target audience on Google Play is children only. We built it so that it does not collect personal information from children.

### 7.1 United States: COPPA

The **Children's Online Privacy Protection Act (COPPA)** is a US law that protects children under 13 online. In plain words, it says that an app made for children must not collect a child's personal information without a parent's verified permission. Personal information includes things like a name, address, email, phone number, photos, voice, precise location, and IDs that can be used to follow a child across apps and websites over time.

How the game follows it:

- The game does **not ask a child for any personal information**, and it has no chat, accounts, sharing or purchases.
- Every ad request is marked as child-directed. There are **no interest-based ads, no remarketing, and no advertising ID**.
- The limited technical information Google processes (section 5) is used only to show and count ads, to limit repeats, and to prevent fraud. COPPA allows this kind of limited use without a parent's permission, as long as it is not used to build a profile of a child, to show ads based on their behaviour, or to contact them.

Because the game does not collect personal information from children, we do not ask parents for consent. If we ever wanted to collect personal information from children, we would first ask for a parent's verified permission where the law requires it, and we would update this policy before doing so.

### 7.2 Europe and the UK: GDPR rules for children

Under the **General Data Protection Regulation (GDPR)**, children's personal data gets extra protection. When an online service relies on consent, a parent must agree for children under a certain age. Each EEA country sets that age between 13 and 16. In the UK, the age is 13, and the UK **Age Appropriate Design Code** (also called the Children's Code) also applies.

How the game follows these rules:

- We do not collect any personal data, so we do not need consent for ourselves.
- The game marks every player as **under the age of consent** and every ad request as **child-directed**. The consent tool does not ask children for consent, ads are **not personalised**, and the advertising ID is not used.
- Privacy-friendly settings are on by default. There is nothing a child needs to turn on or off to be protected.

### 7.3 For parents: questions and deletion requests

- **Questions:** email us at [support email]. We aim to reply within 30 days. [Owner: change the number of days if you choose another time.]
- **Deletion requests:** we do not hold any information about your child on any server, so there is nothing for us to delete on our side. If you emailed us, we will delete your email on request. To delete the game data on the device, clear the game's storage or uninstall the game (section 2).
- **Information processed by Google for ads:** we cannot see, access or delete it. Google handles it under its own privacy policy (links in section 5). We are happy to help you find the right Google tool. Contact us if you need help.
- **Stop ads at any time:** turn off Wi-Fi and mobile data. The game works fully offline and shows no ads.

---

## 8. Choices and controls

- **Ad privacy choices:** use **Settings > Ad privacy choices** in the game, when the button is shown (section 6).
- **Advertising ID:** the game does not use it. If you want, you can also delete it for the whole device in Android settings, usually **Settings > Privacy > Ads > Delete advertising ID** (on some devices **Settings > Google > Ads**). Names differ between devices.
- **Play without ads:** turn off Wi-Fi and mobile data. The game works fully offline.
- **Vibration:** turn it off in the game's Settings.
- **Delete game data:** clear the game's storage or uninstall it (section 2).

---

## 9. How long information is kept

We keep no personal information. Saved game data stays on the device until it is deleted. If a parent emails us, we delete the email when the question is answered. Google keeps the information it processes through AdMob according to its own privacy policy.

---

## 10. Rights of parents and players

Depending on where you live (for example under COPPA in the US, the GDPR in the EEA, the UK GDPR, or privacy laws in California and other US states), you may have the right to see, correct or delete personal information about your child, to refuse further collection, to object to or limit its use, and to withdraw consent.

- Because we do not hold any personal information about your child, we have nothing to show, change or delete.
- For information processed by Google for ads, use Google's privacy tools listed in section 5. You can also change ad privacy choices in the game (section 6) when the option is shown.
- You can contact us at [support email], and we will help you as far as we can.
- You have the right to complain to your local data protection authority (in the US, you can contact the Federal Trade Commission).

---

## 11. International processing

Google may process information in countries other than the one where you live. Google describes the safeguards it uses in its own privacy policy.

---

## 12. Changes to this policy

We may update this policy, for example when we add new chapters or features. When we do, we will change the effective date at the top and post the new version at this same address. If a change is important, we will also mention it in the game's update notes. We will not start collecting personal information from children without first updating this policy and asking for a parent's verified permission where the law requires it.

---

## 13. Contact us

Parents, guardians and players can contact us with any question about this policy or about privacy:

[developer name]
Email: [support email]
Website: [website]
Privacy policy: https://havenclubstudio.blogspot.com/2026/12/wild-summit-3d-privacy-policy-effective.html
[postal address, if you must show one, for example if you declare trader status on Google Play]
