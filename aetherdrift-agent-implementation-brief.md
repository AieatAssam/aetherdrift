# AETHERDRIFT — Complete Technical & Creative Implementation Brief

**Document Purpose:** End-to-end blueprint for a coding agent to scaffold, build, and iterate on *Aetherdrift*—a nomadic, Dark Forest 4X space strategy game for **macOS and iOS**.\
**Engine:** Unity 6 (URP — Universal Render Pipeline, C#, Shader Graph, UI Toolkit)\
**Target Platforms:** macOS (Apple Silicon M1+, trackpad/keyboard) & iOS (iPhone 13+, OLED, touch-first UI, 60–120Hz ProMotion)

---

## 1. Core Premise & Airtight Lore

* **Title:** *Aetherdrift*
* **Genre:** Nomadic Dark Forest 4X (Explore, Expand, Exploit, Exterminate—reimagined around **Stealth vs. Signature/Noise**).
* **The World:** The galaxy is a **Dark Forest**. Open space is a lethal hunting ground where any civilization that emits excessive thermal, electromagnetic, or warp energy is silently extinguished by unseen predators (**The Hunters**).
* **Why Ruins Exist:** The ancient alien derelicts scattered through the nebulae were *struck down in place* for growing too loud. They are cold, unpowered hulls floating in ionized gas clouds—eerie warnings and high-value salvage sites.
* **The Player:** Commander of the ***Vesper***, a matte-black, cathedral-sized nomadic mothership ("Silent Ark") surviving inside dense, bioluminescent nebulae that naturally dampen thermal and sensor signatures.
* **The Core Loop:** Every 4X action generates **Noise (Signature)** alongside resources.
  * **Explore:** Launch low-signature stealth drones into uncharted nebula clouds.
  * **Expand:** Anchor temporary, camouflaged listening posts and shadow-refineries rather than loud permanent colonies.
  * **Exploit & Trade:** Mine isotopes and initiate encrypted handshake trades with paranoid nomadic enclaves—trusting they won't sell your coordinates.
  * **Exterminate / Defend:** Execute surgical, silent ambushes before targets broadcast a distress signal, or manage your Signature so Hunters pass by without locking on.

---

## 2. Visual Direction, Look & Feel

* **Aesthetic:** *Homeworld* meets *Dune* in high-contrast OLED HDR. Deep ink-black voids inside lush, painterly, bioluminescent nebula clouds (emerald, amber, deep indigo).
* **Ship Silhouettes:** Dark, matte industrial plating with sharp rim lighting and tiny amber navigation beacons. Ships look grounded, heavy, and scarred.
* **Diegetic UI (No Spreadsheet Clutter):**
  * **Noise/Signature Meter:** Rendered directly in 3D space as **rippling golden-red sonar rings** pulsing outward from the *Vesper* and active nodes.
    * *Stealth Upgrade:* Rings visibly shrink and cool to teal.
    * *Industrial Spike / Warp Jump:* A bright crimson shockwave ripples across the sector, alerting nearby sensors.
  * **Nebula Density Indicator:** Gas clouds visibly swirl and thicken where camouflage bonus is highest.
* **Touch-First UX (iPhone -> macOS):**
  * Design all menus for one-handed iPhone portrait/landscape comfort first (bottom-sheet drawers, radial tap rings around the *Vesper* and nodes).
  * Scale seamlessly to macOS with crisp hover tooltips, scroll-wheel zoom, and keyboard shortcuts (`Space` = End Turn, `1–4` = Action Rings).

---

## 3. Unity 6 Shader & Rendering Architecture

* **Pipeline:** Unity 6 **URP (Universal Render Pipeline)** — strictly mobile-friendly. No desktop-only ray-marched volumetrics or heavy screen-space reflections.
* **Nebula Shaders (Shader Graph):**
  * Stack **3–5 scrolling, depth-faded procedural noise quads/billboards** per sector using custom Shader Graph materials (`Transparent`, `Depth Fade`, vertex color tinting).
  * Parallax offset tied to camera pan/zoom creates convincing 3D volumetric depth at 120Hz on iPhone GPUs.
* **Rim-Light Ship Shader (Shader Graph):**
  * Matte albedo base with high-contrast Fresnel rim lighting driven by the sector's dominant nebula color, ensuring dark ships pop clearly against both dark voids and bright clouds.
* **Diegetic Noise Ring Shader:**
  * Additive expanding ring mesh with procedural dashed falloff, driven at runtime by `Shader.SetGlobalFloat("_VesperNoiseLevel", value)` for instant visual feedback.
* **Post-Processing:**
  * Lightweight URP **Bloom** (HDR threshold tuned solely for thruster plumes, derelict beacons, amber nav lights, and crimson Noise pulses).
  * Subtle **Color Grading (ACES)** + vignette to keep OLED blacks true.
* **Particle Atmosphere:**
  * Pooled drifting dust motes and faint embers flowing across the camera view to make static space feel alive.

---

## 4. Branching Chapter Structure

The game progresses across **4 Chapters**, driven by player milestones, Noise management, and faction trust choices.

### Chapter 1: *Running Dark* (Onboarding & First Survival)

* **State:** The *Vesper* drifts into a shallow emerald nebula with critically low **Isotopes (Fuel)** and **Alloy**.
* **Beats:**
  1. Launch a Stealth Drone to scan a nearby dead alien derelict.
  2. Harvest Alloy and decide whether to run refineries *Quiet* (slow, low Noise) or *Hot* (fast, triggers a faint pulse).
  3. First encounter with a paranoid enclave (**The Whispering Guild**).
* **Branching Choice:** Share coordinates for a lucrative trade discount, or spoof your signal and steal their salvage map.

### Chapter 2: *The Amber Drift* (Expansion & Faction Politics)

* **State:** The *Vesper* moves deeper into richer, contested amber gas clouds. Two more enclaves appear: **The Cinder Scavengers** (aggressive, salvage-focused) and **The Quiet Choir** (pacifist, stealth-obsessed).
* **Beats:**
  1. Anchor your first camouflaged **Shadow-Refinery** inside a dense nebula pocket.
  2. Survive your first **Hunter Sweep** (an unseen sensor probe passes through the sector; players must kill power, hide in dense gas, or redirect a decoy).
* **Branching Choice:** Commit resources toward **Stealth Tech** (Ghost path), **Relic Weaponry** (Apex path), **Encrypted Mesh Relays** (Broker path), or **Intelligence/Decoy Beacons** (Judas path).

### Chapter 3: *Echoes of the Silenced* (Escalation)

* **State:** Deep-indigo outer rim where colossal, shattered alien megastructures orbit dead stars. High reward, razor-thin camouflage margins.
* **Beats:**
  1. Uncover logs explaining *why* the previous empire was destroyed (they built an empire-wide trade beacon).
  2. A rival enclave threatens to broadcast your location unless you pay tribute, destroy them silently, or ally against a third faction.
* **Branching Choice:** Lock in your endgame trajectory by constructing the centerpiece module on the *Vesper*:
  * *Phase Baffle Core* (Ghost)
  * *Deterrence Array* (Apex)
  * *Nebula Mesh Spire* (Broker)
  * *Judas Relay* (Judas)

### Chapter 4: *The Quiet or the Fire* (4 Distinct Victory Climaxes)

1. **The Ghost (Silence Victory):** Drive fleet Noise to `0` at full output. The *Vesper* vanishes from the Hunter sensor spectrum forever.
2. **The Apex (Deterrence Victory):** Deliberately spike Noise to `100%` to draw out the Hunters. Survive the final siege wave to force mutually assured deterrence.
3. **The Broker (Trust Victory):** Link 3+ enclaves into an Encrypted Mesh, creating a permanent nebula-wide sanctuary dead zone.
4. **The Judas (Betrayal Victory):** Plant a high-powered decoy beacon inside a rival's sector, sacrificing them to distract the Hunters while you slip past the rim.

*Post-Victory Continuity:* Completed runs save the *Vesper* loadout to a local persistent JSON record so future runs can discover your previous ship as a derelict salvage event.

---

## 5. Core Data Architecture (C# / Unity 6)

Keep all game logic cleanly decoupled from MonoBehaviours using **ScriptableObjects** and a pure C# simulation layer:

* **`GameStateManager.cs`** — Turn controller, current Chapter (`1–4`), Victory Path progress, Noise threshold checks, iCloud-friendly JSON serialization.
* **`NoiseSystem.cs`** — Tracks `GlobalSignature` (`0–100`), applies nebula camouflage dampening multiplier, emits `OnNoisePulse(Vector3 origin, float intensity)` events to drive both audio and diegetic shader rings.
* **`SectorNodeSO.cs`** — ScriptableObject defining sector type (`NebulaPocket`, `Derelict`, `Enclave`, `DeadStar`), `CamouflageBonus`, `IsotopeYield`, `AlloyYield`, and `ChapterTag`.
* **`ShipModuleSO.cs`** — Upgradeable *Vesper* slots (`Drive`, `Refinery`, `Sensor`, `Hull/Stealth`, `Comms/Weapon`), specifying resource cost, passive output, and Noise delta.
* **`EnclaveSO.cs`** — Name, trust level (`-100` to `+100`), trade table, dialogue/choice event list, and betrayal risk threshold.
* **`ChapterEventSO.cs`** — Conditional narrative card triggered by Turn, Chapter, Noise level, or Faction Trust. Presents 2–3 choices with clear mechanical trade-offs.

---

## 6. Rapid First Cut / Vertical Slice Roadmap

**Goal:** Prove the visuals, diegetic Noise ring feel, and Chapter 1 core loop on **both Mac and iPhone** before building Chapters 2–4.

### Milestone 1: Visual & Scene Foundation

* Set up Unity 6 URP project targeting macOS (Metal) and iOS (Metal).
* Build **1 playable Nebula Sector** with layered parallax Shader Graph gas clouds, drifting dust particles, and HDR Bloom.
* Drop in a placeholder silhouette of the *Vesper* with Fresnel rim lighting and orbiting camera controls (touch pinch/pan + mouse drag/scroll).

### Milestone 2: Diegetic Noise Loop & Turn System

* Implement `NoiseSystem.cs` and wire it directly to the expanding Shader Graph sonar ring around the *Vesper*.
* Add **3 interactive nodes** in the sector: a *Dense Gas Pocket* (high stealth), an *Alien Derelict* (salvage), and *The Whispering Guild* (enclave).
* Add a minimal touch-friendly **Bottom Sheet / Radial Menu** with 4 buttons: `Scan (Drone)`, `Harvest (Quiet/Hot)`, `Trade`, `End Turn`.

### Milestone 3: Chapter 1 Event & Build Proof

* Add `ChapterEventSO` trigger for the first Hunter Sweep warning and the Whispering Guild branching choice.
* Verify win/fail states for the slice (survive 10 turns or trigger Chapter 2 transition; fail if Noise hits `100` during a sweep).
* Build and deploy to a physical iPhone + macOS app bundle to verify 60–120Hz performance, touch targets, and OLED contrast.

---

## 7. Consistency Checklist (Verified)

* \[x\] **No Storm Contradiction:** Replaced cosmic storm entirely with the **Dark Forest** premise; ruins exist because earlier civilizations were struck down in place and left as hollow husks.
* \[x\] **Visuals Match Mobile Hardware:** Unity 6 URP + layered Shader Graph nebulae (zero unsupported desktop volumetric clouds).
* \[x\] **UI Fits Both Platforms:** Touch-first bottom-sheet/radial UI on iPhone that scales cleanly to macOS mouse/keyboard.
* \[x\] **4X Verbs Align with Lore:** Every Explore/Expand/Exploit/Exterminate action affects the same unified `Noise` resource.
* \[x\] **Endgame Fits Dark Forest:** All 4 endings (*Ghost, Apex, Broker, Judas*) respect the stealth/deterrence rules instead of generic "paint the map" conquest.