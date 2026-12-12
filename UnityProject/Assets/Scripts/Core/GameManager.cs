using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AnKhe
{
    [DefaultExecutionOrder(10)]
    public sealed class GameManager : MonoBehaviour
    {
        public Camera view;
        public BirdController bird;
        public ScoreManager score;
        public ObstacleSpawner obstacles;
        public ParallaxBackground landscape;
        public StartMenuUI startMenu;
        public GameHUD hud;
        public GameOverUI gameOver;
        public ParticleSystem sparkles;
        public UdpHandReceiver hand;

        private bool airborne;
        private bool paused;
        private float shake;
        private float retryAt;
        private int transitionFrame;
        private Vector3 cameraHome;
        private GameAudio gameAudio;

        public GameState State { get; private set; }
        public ControlMode Mode { get; private set; }
        public float FlightLimit => view.orthographicSize - 0.19f;
        private float HalfWidth => view.orthographicSize * view.aspect;
        private Vector2 BirdStart => new(-Mathf.Min(3.6f, HalfWidth * 0.48f), -0.3f);

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Time.fixedDeltaTime = 1f / 60f;
            cameraHome = view.transform.position;
            gameAudio = GetComponent<GameAudio>();
        }

        private void Start()
        {
            startMenu.keyboard.onClick.AddListener(() => StartRun(ControlMode.Keyboard));
            startMenu.webcam.onClick.AddListener(() => StartRun(ControlMode.WebcamHand));
            gameOver.retry.onClick.AddListener(() => StartRun(Mode));
            gameOver.changeMode.onClick.AddListener(ReturnToMenu);
            hud.pause.onClick.AddListener(TogglePause);
            hud.resume.onClick.AddListener(TogglePause);
            hud.menu.onClick.AddListener(ReturnToMenu);
            hand.OnHandFlap += OnHandFlap;
            ReturnToMenu();
        }

        public void StartRun(ControlMode mode)
        {
            Mode = mode;
            State = GameState.Playing;
            transitionFrame = Time.frameCount;
            Time.timeScale = 1f;
            paused = airborne = false;
            shake = 0f;
            score.ResetScore();
            obstacles.ResetPool();
            bird.gameObject.SetActive(true);
            bird.Place(this, BirdStart);
            startMenu.gameObject.SetActive(false);
            gameOver.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            hud.Begin(mode);
            gameAudio?.SetMix(State);
            hand.SetListening(mode == ControlMode.WebcamHand);
            EventSystem.current.SetSelectedGameObject(null);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            State = GameState.StartMenu;
            transitionFrame = Time.frameCount;
            paused = airborne = false;
            shake = 0;
            view.transform.position = cameraHome;
            hand.SetListening(false);
            obstacles.ResetPool();
            bird.gameObject.SetActive(false);
            hud.gameObject.SetActive(false);
            gameOver.gameObject.SetActive(false);
            startMenu.gameObject.SetActive(true);
            startMenu.Show(score.Best);
            gameAudio?.SetMix(State);
        }

        public void TogglePause()
        {
            if (State != GameState.Playing) return;
            paused = !paused;
            transitionFrame = Time.frameCount;
            Time.timeScale = paused ? 0f : 1f;
            hud.ShowPause(paused);
            gameAudio?.SetMix(State, paused);
        }

        private void Update()
        {
            if (State == GameState.GameOver && Time.unscaledTime >= retryAt && SpacePressed())
            {
                StartRun(Mode);
                return;
            }
            if (State != GameState.Playing || Time.frameCount == transitionFrame) return;
            if (PausePressed())
            {
                TogglePause();
                return;
            }
            if (!paused && Mode == ControlMode.Keyboard && (SpacePressed() || ClickedInWorld()))
                Flap();
            if (Mode == ControlMode.WebcamHand) hud.ShowTracker(hand);
            hud.Refresh(bird.Bag.Normalized);
        }

        private void FixedUpdate()
        {
            if (State == GameState.Playing && airborne)
                obstacles.Step(score.Score, HalfWidth, Mode == ControlMode.WebcamHand);
        }

        private void LateUpdate()
        {
            float speed = State == GameState.Playing && airborne ? obstacles.Speed : 0f;
            landscape.Move(speed);
            if (shake <= 0f) return;
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            view.transform.position = cameraHome + (Vector3)(Random.insideUnitCircle * (shake * 0.55f));
        }

        private void Flap()
        {
            if (!airborne)
            {
                airborne = true;
                hud.Launch();
            }
            bird.Flap();
            gameAudio?.PlayFlap();
        }

        private void OnHandFlap()
        {
            if (State == GameState.Playing && Mode == ControlMode.WebcamHand && !paused
                && Time.frameCount != transitionFrame)
                Flap();
        }

        public bool Collect(bool gold, Vector3 position)
        {
            if (State != GameState.Playing || !airborne || paused) return false;
            score.Add(gold ? 3 : 1);
            bird.Bag.Add(gold ? 22f : -15f);
            hud.ShowScore(score.Score);
            sparkles.transform.position = position;
            sparkles.Emit(9);
            gameAudio?.PlayPickup(gold);
            return true;
        }

        public void EndRun()
        {
            if (State != GameState.Playing || !airborne) return;
            State = GameState.GameOver;
            retryAt = Time.unscaledTime + 0.35f;
            shake = 0.2f;
            gameAudio?.SetMix(State);
            gameAudio?.PlayImpact();
            bird.Fall();
            hud.gameObject.SetActive(false);
            bool record = score.SaveRecord();
            gameOver.gameObject.SetActive(true);
            gameOver.Show(score.Score, score.Best, record);
        }

        private void OnDestroy()
        {
            if (hand != null) hand.OnHandFlap -= OnHandFlap;
            Time.timeScale = 1f;
        }

        private static bool SpacePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current?.spaceKey.wasPressedThisFrame == true;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current?.escapeKey.wasPressedThisFrame == true;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private static bool ClickedInWorld()
        {
#if ENABLE_INPUT_SYSTEM
            bool clicked = Mouse.current?.leftButton.wasPressedThisFrame == true;
#else
            bool clicked = Input.GetMouseButtonDown(0);
#endif
            return clicked && !EventSystem.current.IsPointerOverGameObject();
        }
    }
}
