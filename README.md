# Training Day

**Training Day** turns the shooting range of your SPT hideout into a full training ground: daily challenges, medals, ranks, rewards sent by message, custom cardboard targets with real bullet holes, a night mode, a 7‑day streak safe and much more.

Version **1.1.22** · SPT **4.1.6** · Client (BepInEx) + server mod · 16 languages

![Training Day window](images/defis_en.png)

---

## ⚠️ Separate mod: read this if you used the old Hideout Posters beta

Training Day started as **Range Day**, a feature inside the **beta of Hideout Posters**. It is now a **standalone mod**, fully rewritten.

- Hideout Posters now only handles posters. Everything about the shooting range (challenges, TVs, spotter scope, ammo card, night mode…) lives in Training Day.
- If you still have the old Hideout Posters beta with Range Day, **update Hideout Posters** to a version without Range Day, or remove the old beta, so the two don't fight over the range.
- Your old Range Day progress (`HideoutPosters_rangeday.txt`) is picked up automatically the first time Training Day starts.
- Hideout Posters and Training Day work together, but each one also works on its own.

---

## Features

### The Training Day window (F6)
Walk up to the shooting range and press **F6** (configurable). The Training Day window opens inside a rugged **FONY** tablet, even with your weapon in hand. Press F6 again or Escape to close it.

A small FONY tablet reminder appears at the bottom left of your screen when you are in the range area.

![F6 reminder](images/pda_f6.png)

The window has two tabs:
- **Training**: the 7 permanent challenges, XP only (300 XP per day cap).
- **Daily challenge**: a new set of challenges every day, with conditions, double XP and reward cards.

For each challenge you see your record (with your actual holes on the target), the 4 medal thresholds, the reward for each medal, your rank and your streak. A small screen "glitch" plays now and then, and the power button turns the screen off.

### 7 challenges
| Challenge | Goal |
|---|---|
| **Grouping** | 5 shots on the same target: the gap between your two farthest holes is measured. |
| **Bullseye** | 3 shots as close to the center as possible: the average distance to the center is measured. |
| **Quick fire** | Hit 3 different targets as fast as possible, 15 shots maximum. |
| **One shot, one target** | 10 shots: +10 per hit, +5 near the center, −5 per miss. |
| **Single shot** | One single shot, as close to the center as possible. |
| **On command** | 20 seconds: the screen calls LEFT, MIDDLE or RIGHT on the moving rail targets. |
| **Night hunt** | 30 seconds, lights off: one of the 3 back targets lights up, then another every 1.6 s. Night vision is your friend. |

Precision challenges need **15 m minimum**. A bullet that misses the target (wall, floor…) makes the attempt **incomplete**. Results are shown in **cm at 100 m** in every language except French (French keeps MOA).

Every challenge has **Bronze, Silver, Gold and Platinum** medals, with thresholds adjusted to your weapon type (pistols, SMGs and shotguns get easier thresholds, bolt-action rifles harder ones).

### Daily challenges
- 2 to 5 daily challenges every day (easy, medium, hard), plus one big **Daily challenge** and sometimes a **mystery** challenge.
- Each one adds conditions: weapon type, fire mode, stance, hip fire, night mode, minimum distance.
- A **60‑second flash challenge** can pop up once per session.
- Breaking a condition fails the attempt right away and tells you why.

### Rewards
Training Day sends **real game items** to your messages. Items are picked by their in‑game value:

| Rarity | Item value |
|---|---|
| Basic | under 3,000 ₽ |
| Common | 3,000 – 15,000 ₽ |
| Rare | 40,000 – 120,000 ₽ |
| Epic | 120,000 – 450,000 ₽ |

Reward cards per medal (Bronze / Silver / Gold / Platinum):

| Daily challenge | Cards | XP |
|---|---|---|
| Easy | basic / common / common / rare | 50 / 75 / 100 / 125 |
| Medium | basic / common / common / rare | 100 / 150 / 200 / 250 |
| Flash 60 s | basic / common / common / rare | 75 / 112 / 150 / 188 |
| Hard | common / rare / epic / epic | 175 / 262 / 350 / 438 |
| Daily challenge | common / rare / epic / epic | 250 / 375 / 500 / 625 |

- When you win cards, you **pick one of 3 face‑down cards**. The item is shown and sent to your messages.
- Failing a daily challenge gives a small **basic consolation prize** (once per challenge), with a little taunt.
- Rare 5% **surprise** bonus: the reward goes up one rarity.
- Ammo is sent as a stack of **1 to 30 rounds**, depending on the round's value.
- Quest items, containers (Theta, THICC, Kappa…), medals and side armor plates are never given.
- Reward messages are written in your chosen language.
- You can turn rewards off completely (see settings).

### Ranks, achievements and mastery
- **100 ranks** with real military grades (BEAR or USEC names depending on your side). Each new grade gives epic reward cards; other ranks give a common item.
- **12 achievements** (first medal, sub‑0.5 MOA group, 1.5 s quick fire, 30‑day streak, gold with a .50 cal…).
- **Weapon mastery**: the more you use a weapon in challenges, the higher its mastery level (+3% XP per level).
- **Arsenal**: your best result with every weapon, for every challenge.

### 7‑day streak and the safe
Complete at least one daily challenge per day to keep your streak. Days 1 to 6 give XP; on **day 7** a **safe** opens with **2 epic items**. Your streak also gives up to **+100% XP** on daily challenges.

### Custom cardboard targets
The 3 targets at the back of the range are replaced by **hand‑made cardboard targets** (Scavs, Raiders, bosses…), with a new random set every time you load your hideout. Every set has **1 or 2 hostage targets**.

![Cardboard targets](images/cartons_stand.png)

- Bullets make **real holes** that go through the cardboard, sized to the real caliber.
- **Don't hit the hostage**: touching the hostage fails the attempt.
- Press **F9** (configurable) to put fresh paper on every target and remove all bullet holes.

### Range TVs and spotter scope
- The range TVs show a clean **color picture** instead of the black and white one.
- When you hit a target, a TV **zooms on your hole** like a spotting scope, then goes back after a few seconds.
- An **ammo card** at the bottom of the zoomed picture shows your round, its penetration, its damage and the shot distance.

![Range TVs](images/tvs_cartons.png)

### Night mode and light switch
- A **light switch** (3D model) on the wall next to the firing line turns the range lights off and on. Look at it and press **F**.
- In the dark, the walls go black, the TVs and the laptop stay lit, and your night vision brings the range back in green.

![Light switch](images/interrupteur.png)

### Laptop and poppers course
- The yellow pop‑up targets of the game's training course are replaced by **new 3D poppers** that move exactly like the original ones.
- The laptop screen is redesigned: live timer and score during the course, then your score, record, hits, time and accuracy, with a little "hacked score" animation.
- New option in the laptop menu: **Start night training**. Lights off, with a separate night record.

![Poppers](images/poppers.png)
![Laptop](images/laptop_score.png)

### 16 languages
French, English, German, Spanish, Italian, Portuguese, Polish, Russian, Czech, Slovak, Turkish, Hungarian, Romanian, Chinese, Japanese and Korean. "Auto" follows your system language. When a translation is longer than the French text, it shrinks to fit its box.

---

## Installation

1. Download the zip.
2. Extract it into your SPT folder: it contains the `BepInEx` and `SPT_Runtime` folders. Merge them with yours.
   - Client: `BepInEx/plugins/TrainingDay.Client.dll`
   - Server: `SPT_Runtime/user/mods/TrainingDay/`
3. Start SPT. Both parts are needed: the server part sends the rewards.

To update, extract the new zip over the old one. Your progress is kept.

---

## Settings (F12)

| Setting | Default | What it does |
|---|---|---|
| Language | Auto | Training Day language (16 languages). Auto follows your system language. |
| Open key | F6 | Opens the Training Day window at the shooting range. |
| Clean targets key | F9 | Fresh paper on every target, all bullet holes removed. |
| Night mode | Off | Turns the range lights off (the switch on the wall does the same). |
| Rewards | On | Sends real game items. Turn off to leave your game economy untouched. |
| Reward multiplier | 1 | Number of items sent per reward (1 to 5). |
| TVs in color | On | Clean color picture on the range TVs. |
| Spotter scope on TVs | On | A TV zooms on your last hole. |
| Spotter scope close-up (cm) | 25 | How much of the target the TV shows around your hole (8 to 100). |
| Spotter scope zoom time (s) | 8 | How long the TV stays zoomed (1 to 120 s). |
| Ammo card on TVs | On | Ammo banner on the zoomed TV picture. |
| Bullet hole size | 1.5 | Size of the bullet holes (1 = real size, 0.5 to 4). |
| Debug logs | Off | Writes diagnostic lines in the BepInEx log, for bug reports. Warnings and errors are always written. |

---

## Performance

- Nothing runs in raid: Training Day only works in your hideout.
- The range TVs are found once when you enter the hideout, then never scanned again.
- Shots are processed in a few milliseconds; the ammo card is prepared when the hideout loads.
- The 18 poppers are drawn together to save performance.
- A short freeze can happen when the hideout loads, while targets and TVs are set up.

---

## Save files and reset

All files are in `BepInEx/config/`:

| File | Content |
|---|---|
| `TrainingDay.txt` | XP, rank, records, medals, streak, achievements, mastery |
| `TrainingDay_tirs.txt` | Your holes for the record and last shot of each challenge |
| `TrainingDay_nuit.txt` | Night training record (laptop course) |
| `TrainingDay_arsenal/` | Pictures of your weapons for the Arsenal |
| `praedlab.trainingday.cfg` | Your settings |

**To reset all progress**, close the game and delete `TrainingDay.txt`, `TrainingDay_tirs.txt` and `TrainingDay_nuit.txt`. Delete the `.cfg` file to reset the settings.

---

## Tested on

Tested on a **fresh SPT 4.1.6 profile**.

---

## Disclaimer

Training Day is a standalone mod made by one person, in my free time. I can't test every mod combination: **I'm not responsible for crashes, conflicts with other mods or lost saves**. Back up your profile before installing any mod.

Bugs and feedback: open an issue on GitHub.

---

## Credits

- Mod, cardboard targets, 3D switch and FONY tablet design: **PraED_TV** (PraED-lab)
- Safe sound: Sound Fishing (LESF license, royalty free)
- All other content is original.

License: MIT
