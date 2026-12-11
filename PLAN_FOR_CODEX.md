# MASTER IMPLEMENTATION PLAN FOR CODEX — *Ăn Khế Trả Vàng* (Unity 6 + Python Hand-Tracking)

> **Target Engine:** Unity `6000.6.7f1` (2D URP Template)  
> **Target Framerate:** Locked **60 FPS**  
> **Project Root:** `D:\Đồ án game`  
> **Control Modes:** Selectable on Start Menu — **(1) Keyboard (`Space`/Click)** & **(2) Webcam Hand-Tracking (Method A: Digital Marionette Flick-Up)**

---

## 1. Hard Technical Constraints (READ FIRST)

1. **Unity 6 (`6000.6.7f1`) API Compliance:**
   * Always use `Rigidbody2D.linearVelocity` (NEVER obsolete `Rigidbody2D.velocity`).
   * Always use `Object.FindFirstObjectByType<T>()` (NEVER obsolete `FindObjectOfType<T>()`).
   * Wrap keyboard/mouse input with `#if ENABLE_INPUT_SYSTEM` / `#else` so it works cleanly regardless of whether the Unity project uses the New Input System, Old Input Manager, or Both.
2. **Locked 60 FPS:**
   * In `GameManager.Awake()`:
     ```csharp
     QualitySettings.vSyncCount = 0;
     Application.targetFrameRate = 60;
     ```
   * Set `Rigidbody2D.interpolation = RigidbodyInterpolation2D.Interpolate` on the Player.
   * Smooth all 30Hz UDP hand coordinates in `Update()` using `Vector3.Lerp(curr, target, Time.deltaTime * 20f)` so the hand wireframe and marionette strings render at a silky 60 FPS.
3. **Zero Webcam Conflict & Clean Shutdown:**
   * Python owns the webcam (`OpenCV + MediaPipe`) and streams lightweight JSON over UDP to `127.0.0.1:5055`.
   * Unity listens on a background `Thread` with `UdpClient`, queues the latest packet in a thread-safe lock/volatile struct, and **MUST** close `UdpClient` and abort/join the thread inside `OnApplicationQuit()` and `OnDestroy()`.
4. **No Runtime GC Spikes:**
   * Use **Object Pooling** (6 pre-allocated obstacle pairs + collectibles). Do NOT `Instantiate`/`Destroy` obstacles during gameplay.

---

## 2. Directory Structure (`D:\Đồ án game`)

```text
D:\Đồ án game\
├── PLAN_FOR_CODEX.md                  # This execution blueprint
├── RunGame.bat                        # 1-click launcher (starts Python tracker + Unity build)
├── RawAssets\                         # Provided source art (already copied here)
│   ├── character_parts.png            # Split sprite: Body+Rider (left) & Wing (right)
│   ├── background_village.jpg         # Watercolor Vietnamese countryside panorama
│   ├── character_reference.jpg        # Full concept + 7-color UI palette reference
│   └── obstacles_sheet.png            # Top starfruit canopy (left) & Bottom limestone cliff (right)
├── HandTracker\                       # Standalone Python Computer Vision module
│   ├── requirements.txt               # opencv-python, mediapipe
│   └── hand_tracker.py                # MediaPipe Hands -> Flick-Up detector -> UDP JSON sender
└── UnityProject\                      # Unity 6000.6.7f1 (2D URP) project
    └── Assets\
        ├── Art\
        │   ├── Sprites\               # Processed/sliced PNGs from RawAssets
        │   └── Materials\
        ├── Audio\                     # Optional BGM & SFX (flap, score, gold, hit)
        ├── Prefabs\
        │   ├── Player.prefab
        │   ├── ObstaclePair.prefab
        │   ├── CollectibleStarfruit.prefab
        │   └── CollectibleGold.prefab
        ├── Scenes\
        │   └── MainGame.unity         # Single-scene architecture (StartMenu -> Playing -> GameOver)
        └── Scripts\
            ├── Core\
            │   ├── GameManager.cs
            │   ├── ControlMode.cs
            │   └── ScoreManager.cs
            ├── Player\
            │   ├── BirdController.cs
            │   ├── BirdPuppetAnimator.cs
            │   └── BagWeightManager.cs
            ├── World\
            │   ├── ObstacleSpawner.cs
            │   ├── ObstaclePair.cs
            │   ├── CollectibleItem.cs
            │   └── ParallaxBackground.cs
            ├── HandTracking\
            │   ├── HandPacket.cs
            │   ├── UdpHandReceiver.cs
            │   └── MarionetteRigVisualizer.cs
            └── UI\
                ├── StartMenuUI.cs
                ├── GameHUD.cs
                └── GameOverUI.cs
```

---

## 3. Exact Art & Sprite Mapping (From `RawAssets\`)

### 3.1. Color Palette (Extracted from `character_reference.jpg`)
Use these exact hex codes for UI panels, buttons, borders, and marionette strings so the UI matches the hand-painted art seamlessly:
* **Warm Brown (Outline/Text):** `#7B4A2D`
* **Indigo (Secondary UI/Buttons):** `#3B4C66`
* **Deep Teal (Headers/Frames):** `#275452`
* **Sage Green (Safe Bag Meter):** `#668D74`
* **Cream Parchment (Panels/Strings):** `#E7D6AC`
* **Charcoal Purple (Shadows):** `#4A4254`
* **Golden Yellow (Score/Gold/Highlights):** `#D69F43`

### 3.2. Sprite Slicing & Player Hierarchy (`character_parts.png`)
`character_parts.png` already has a clean white background and two isolated pieces:
* **Left piece (`bird_rider_body`):** Teal-gold mythical bird body + villager boy riding with the starfruit-tagged pouch.
* **Right piece (`bird_wing`):** Detached teal-gold feathered wing.
* *(Preprocessing step: remove white background cleanly to transparent PNG alpha, then slice into 2 sprites).*

Build `Player.prefab` with this exact hierarchy:
```text
Player (Rigidbody2D [Interpolate], CircleCollider2D [radius = 82% of body], BirdController, BirdPuppetAnimator, BagWeightManager)
├── WingBack         (SpriteRenderer: bird_wing, SortingOrder = 6, Tint = #B8C7C4, Pivot at shoulder joint)
├── BodyVisual       (SpriteRenderer: bird_rider_body, SortingOrder = 8)
│   ├── AnchorHead   (Empty Transform placed at the bird's orange crest — Marionette String 1 target)
│   └── AnchorBag    (Empty Transform placed at the pouch — particle emit point)
└── WingFront        (SpriteRenderer: bird_wing, SortingOrder = 10, Pivot at shoulder joint)
    └── AnchorWingTip (Empty Transform placed near outer feather tip — Marionette String 2 target)
```

### 3.3. Obstacles (`obstacles_sheet.png`)
Remove white background to transparent PNG and slice into 2 sprites:
* **Left piece (`obstacle_top_starfruit_canopy`):** Lush starfruit tree canopy hanging from the top of the screen (rounded bottom edge). Attach `PolygonCollider2D` or inset `BoxCollider2D` + `CapsuleCollider2D` matching the rounded bottom leaves.
* **Right piece (`obstacle_bottom_limestone_cliff`):** Mossy Vietnamese limestone cliff rising from the bottom of the screen (rounded peak). Attach forgiving `PolygonCollider2D` or inset `BoxCollider2D` + `CapsuleCollider2D`.

### 3.4. Background (`background_village.jpg`)
* Seamless horizontal scroller: place 2 copies side-by-side (`SpriteRenderer` width `W`), scroll left at `0.35x` obstacle speed, wrap when `x <= -W`.
* Optional: duplicate top sky strip or add translucent drifting cloud sprites scrolling at `0.12x` for extra depth.

---

## 4. Control Method A (Marionette Flick-Up) & UDP Protocol

### 4.1. Python Hand Tracker (`HandTracker/hand_tracker.py`)
* **Dependencies (`requirements.txt`):** `opencv-python`, `mediapipe` (Python 3.10 or 3.11 recommended).
* **Webcam Settings:** Capture at `640x480`, mirror horizontally (`cv2.flip(frame, 1)`).
* **MediaPipe Config:**
  ```python
  mp_hands.Hands(
      static_image_mode=False,
      max_num_hands=1,
      model_complexity=0,
      min_detection_confidence=0.6,
      min_tracking_confidence=0.5,
  )
  ```
* **Flick-Up Algorithm (Method A):**
  * Compute average normalized Y of Index Tip (`landmark[8].y`) and Middle Tip (`landmark[12].y`).
  * Because screen Y goes downward, upward velocity is `delta_y = prev_avg_y - curr_avg_y`.
  * Trigger `flap = 1` when:
    * `delta_y > 0.032` (configurable constant `FLICK_THRESHOLD`)
    * AND `(now - last_flap_time) >= 0.20` (debounce cooldown prevents double-flaps).
* **UDP Output (`127.0.0.1:5055`, UTF-8 JSON, ~30 packets/sec):**
  ```json
  {
    "hand": 1,
    "flap": 0,
    "ix": 0.421,
    "iy": 0.352,
    "mx": 0.478,
    "my": 0.331,
    "pts": [[0.45,0.62], [0.41,0.58], ...]
  }
  ```
  * When no hand is visible, send `{"hand":0,"flap":0,"ix":0.5,"iy":0.2,"mx":0.5,"my":0.2,"pts":[]}`.
* **Optional Preview Window:** Add `--preview` CLI flag (default off or small corner window) so during demo the user can see raw camera if needed, while Unity renders the crisp 60 FPS wireframe directly inside the game.

### 4.2. Unity Receiver & Marionette Visualizer
* **`UdpHandReceiver.cs`:**
  * Opens `UdpClient(5055)` on a background thread only when `ControlMode == WebcamHand`.
  * Parses JSON into `HandPacket` (using lightweight `JsonUtility` or minimal custom parser for zero GC overhead).
  * When `packet.flap == 1`, sets a thread-safe `pendingFlap = true` flag consumed once in `Update()` on the main thread to invoke `OnHandFlap` event.
  * Cleanly shuts down socket & thread in `OnDestroy()` / `OnApplicationQuit()`.
* **`MarionetteRigVisualizer.cs` (Active only in `WebcamHand` mode):**
  * Maps normalized hand coordinates `(x, y)` into the **top 28% band of the Unity 2D camera** (so the player sees their glowing green/gold hand wireframe floating directly above the gameplay area, just like a puppeteer's hand!).
  * Uses `Vector3.Lerp(current, target, Time.deltaTime * 20f)` on all 21 joint positions for 60 FPS smoothness.
  * Renders:
    1. **Hand Skeleton Wireframe:** `LineRenderer` segments connecting standard MediaPipe 21-hand bones (glowing sage/mint green `#7FFFD4` with cream joint dots).
    2. **2 Marionette Strings (`LineRenderer`, thin `#E7D6AC`, width `0.03f`):**
       * **String 1:** Smoothed Index Tip (`ix, iy`) $\rightarrow$ `AnchorHead.position`.
       * **String 2:** Smoothed Middle Tip (`mx, my`) $\rightarrow$ `AnchorWingTip.position`.
  * When `hand == 0` or `GameState == GameOver`: smoothly hide/disable strings (no null errors, no crash).

---

## 5. Gameplay Mechanics & Balancing Parameters

### 5.1. Bird Flight & Puppet Animation (`BirdController.cs` + `BirdPuppetAnimator.cs`)
* **Physics Defaults (16:9 Ortho Camera, `orthographicSize = 5`):**
  * `flapForce = 7.2f`
  * `baseGravity = 2.1f`
  * `maxGravity = 3.3f` (at 100% Bag Weight — still comfortably liftable with `flapForce = 7.2f`!)
  * `maxFallSpeed = -9.5f` (clamp `rb.linearVelocity.y` so heavy falls stay controllable)
* **Wing Flap Animation (Procedural Pivot Rotation):**
  * On `Flap()`: launch coroutine/timer (`0.16s`) sweeping `WingFront` from `+32°` $\rightarrow$ `-42°` (and `WingBack` slightly offset `+25°` $\rightarrow$ `-35°`), then smoothly easing back to glide angle `+12°`.
  * **Body Pitch:** Map `rb.linearVelocity.y` to body Z-rotation (`+20°` rising $\rightarrow$ `-32°` falling) using `Mathf.LerpAngle`.
  * **Game Juice:** Emit 4–6 small teal/gold feather particles on flap; on collision trigger `0.2s` Camera Shake and spin-fall.

### 5.2. Bag Weight System (`BagWeightManager.cs`)
* `currentWeight` clamped `[0f, 100f]` (starts at `0f`).
* **Starfruit (`CollectibleStarfruit`):** `+1` score, `currentWeight -= 15f` (clamped `>= 0`). Gentle vertical bobbing via `Mathf.Sin`.
* **Gold Nugget (`CollectibleGold`):** `+3` score, `currentWeight += 22f` (clamped `<= 100`).
* **Visual Feedback:**
  * HUD `BAG` progress bar updates smoothly (`Image.fillAmount = currentWeight / 100f`).
  * Color shifts: `< 45%` Sage Green (`#668D74`), `45–75%` Golden Yellow (`#D69F43`), `> 75%` Alert Red-Orange (`#D94326`) with subtle pulse animation.

### 5.3. Obstacle Spawning & Object Pooling (`ObstacleSpawner.cs`)
* Pre-instantiate **6 `ObstaclePair` objects** at startup.
* **Spacing & Gap:**
  * Horizontal spawn interval: `2.1s` (scales gently down to `1.55s` as score increases).
  * Scroll speed: starts at `3.2f`, ramps smoothly up to `4.6f` by score 40.
  * Vertical gap height: `4.0f` units (fair for webcam hand-tracking; gently narrows to `3.4f` at high scores).
  * Center gap Y range: `[-1.8f, +1.5f]` (keeps gap clear of the top 28% hand-skeleton band in Webcam mode!).
* Inside each gap: 60% chance to spawn a **Starfruit**, 35% chance to spawn a **Gold Nugget** (slightly offset for risk/reward), 5% empty.

---

## 6. UI Flow (Single Scene `MainGame.unity`)

1. **StartMenuUI:**
   * Title: **ĂN KHẾ TRẢ VÀNG** (styled with `#E7D6AC` parchment scroll & `#7B4A2D` border).
   * High Score display (`PlayerPrefs.GetInt("HighScore", 0)`).
   * 2 prominent Mode Buttons:
     * `[ Chơi bằng Bàn Phím (Space) ]` $\rightarrow$ sets `ControlMode.Keyboard`, starts game.
     * `[ Chơi bằng Tay (Webcam - Rối Dây) ]` $\rightarrow$ sets `ControlMode.WebcamHand`, shows small connection indicator (`Waiting for HandTracker...` / `Hand Connected`), starts game.
2. **GameHUD:**
   * Top-left: Score counter with Starfruit icon.
   * Top-center: `BAG` Weight Meter bar.
   * Top-right: Mode badge (`[SPACE]` or `[HAND]`) + Pause button (`Esc` / button).
   * Brief 3-second control hint on first flight (*"Nhấn Space để vỗ cánh"* or *"Hất ngón tay lên để kéo dây vỗ cánh"*).
3. **GameOverUI:**
   * Current Score, Best Score (highlight `"Kỷ lục mới!"` if beaten), `[ Chơi lại ]` button (also triggered by `Space`), and `[ Đổi chế độ ]` button back to StartMenu.

---

## 7. Ordered Execution Checklist for Codex

Execute these phases strictly in order and verify each phase before moving to the next:

- [x] **Phase 1 — Python Hand Tracker (`HandTracker\`):**
  1. Create `requirements.txt` and `hand_tracker.py`.
  2. Implement MediaPipe Hands (`model_complexity=0`, `max_num_hands=1`, `640x480`), Method A flick-up detection (`cooldown=0.20s`), and UDP JSON streaming to `127.0.0.1:5055`.
  3. Add a `--test-sim` flag to `hand_tracker.py` that sends synthetic hand/flap UDP packets for testing without a webcam.
- [x] **Phase 2 — Asset Preparation (`RawAssets\` $\rightarrow$ `UnityProject\Assets\Art\Sprites\`):**
  1. Write a small Python utility script (using Pillow / numpy threshold or `rembg`) to strip white backgrounds cleanly from `character_parts.png` and `obstacles_sheet.png`, and auto-crop them into 4 clean transparent PNGs: `bird_rider_body.png`, `bird_wing.png`, `obstacle_top_starfruit.png`, `obstacle_bottom_cliff.png`.
  2. Copy `background_village.jpg` into `UnityProject\Assets\Art\Sprites\`.
  3. Generate/create clean sprite icons for `starfruit_item.png`, `gold_item.png`, and `bag_icon.png` matching the 7-color palette.
- [x] **Phase 3 — Unity Core Gameplay (Keyboard Mode, 60 FPS):**
  1. Scaffold all C# scripts under `UnityProject\Assets\Scripts\` following Unity `6000.6.7f1` APIs (`linearVelocity`, `FindFirstObjectByType`).
  2. Configure `MainGame.unity` (or provide a clean Unity Editor setup script `Editor/SetupAnKheGameScene.cs` that auto-builds the entire scene, prefabs, Canvas UI, sorting layers, and colliders in 1 click!).
  3. Verify Keyboard `Space` gameplay, Object Pooling, Bag Weight gravity scaling, and Parallax scrolling.
- [x] **Phase 4 — UDP Receiver & Marionette Visualizer:**
  1. Implement `UdpHandReceiver.cs` (background thread, safe cleanup on quit) and `MarionetteRigVisualizer.cs` (21-joint wireframe + 2 strings to `AnchorHead` & `AnchorWingTip` with 60 FPS Lerp).
  2. Wire StartMenu mode selection (`Keyboard` vs `WebcamHand`) so both modes call the exact same `BirdController.Flap()`.
- [x] **Phase 5 — Polish, Launcher & Verification:**
  1. Add feather/sparkle Particle Systems, Camera Shake, High Score persistence (`PlayerPrefs`), and `RunGame.bat`.
  2. Run full verification checklist below.

---

## 8. Verification & QA Checklist

* [x] **Compile Check:** Zero compiler errors or obsolete API warnings in Unity `6000.6.7f1`.
* [x] **60 FPS Check:** `Application.targetFrameRate == 60`, `Rigidbody2D.interpolation == Interpolate`, no `Instantiate`/`Destroy` during active gameplay.
* [x] **Hitbox Fairness:** Player `CircleCollider2D` is ~18% smaller than the central body radius. The gap stays at least `3.4` units and below the hand-wireframe band in webcam mode.
* [x] **Bag Weight Sanity:** The automated test fills the bag to `100%`, checks `maxGravity = 3.3f`, and verifies that the shared flap method still lifts the bird.
* [x] **UDP & Receiver Lifecycle (simulated input):**
  * Run `python hand_tracker.py --test-sim` and confirm Unity receives packets and animates strings + flaps smoothly.
  * A no-hand UDP packet hides the strings cleanly without a `NullReferenceException`.
  * Stop Play Mode & re-enter Play Mode $\rightarrow$ zero `"Address/Port already in use"` socket error.
* [x] **Physical webcam connection:** MediaPipe processed camera frames using the installed Python 3.12 environment.
* [ ] **Physical gesture trial:** Perform a real flick and move the hand out of camera view during a demo session.

The Windows player is in `Build/AnKheTraVang.exe`. Run `RunGame.bat` to start it alongside HandTracker. Scene references are serialized, so the gameplay uses no object lookup API.
