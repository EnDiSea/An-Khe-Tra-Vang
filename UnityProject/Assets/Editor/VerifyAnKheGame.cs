using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace AnKhe.Editor
{
    [InitializeOnLoad]
    public static partial class VerifyAnKheGame
    {
        private const string Running = "AnKhe.SmokeRunning";
        private const string Reentering = "AnKhe.SmokeReentering";
        private static GameManager game;
        private static Rigidbody2D birdBody;
        private static int phase;
        private static double deadline;
        private static float backgroundX;
        private static int previousRecord;
        private static bool hadRecord;
        private static bool restoreRecord;
        private static bool awaitingPlayStop;
#if ENABLE_INPUT_SYSTEM
        private static Keyboard keyboard;
#endif

        static VerifyAnKheGame()
        {
            if (SessionState.GetBool(Running, false)) Subscribe();
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run verification in Unity batch mode.");
            EditorSceneManager.OpenScene("Assets/Scenes/MainGame.unity");
            SessionState.SetBool(Running, true);
            SessionState.SetBool(Reentering, false);
            Subscribe();
            EditorApplication.isPlaying = true;
        }

        private static void Subscribe()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChange;
            Application.logMessageReceived += OnLog;
            deadline = EditorApplication.timeSinceStartup + 30;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || awaitingPlayStop) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException($"Gameplay verification timed out at phase {phase}.");
                if (SessionState.GetBool(Reentering, false)) CheckReenteredPlayMode();
                else Step();
            }
            catch (Exception error)
            {
                Finish(error.ToString());
            }
        }

        private static void Step()
        {
            switch (phase)
            {
                case 0:
                    game = GameObject.Find("Game")?.GetComponent<GameManager>();
                    if (game == null || !game.startMenu.gameObject.activeSelf) return;
                    Require(Application.targetFrameRate == 60 && QualitySettings.vSyncCount == 0, "Frame cap");
                    Require(game.obstacles.transform.childCount == 6, "Six preallocated obstacle pairs");
                    var audio = game.GetComponent<GameAudio>();
                    Require(audio != null && audio.music != null && audio.music.clip != null && audio.music.loop
                        && audio.music.playOnAwake, "Looping background music is configured");
                    Require(audio.effects != null && audio.wingFlap != null && audio.starfruit != null
                        && audio.gold != null && audio.impact != null, "Gameplay audio clips are configured");
                    previousRecord = game.score.Best;
                    hadRecord = PlayerPrefs.HasKey("HighScore");
                    restoreRecord = true;
#if ENABLE_INPUT_SYSTEM
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode =
                        InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    keyboard = InputSystem.AddDevice<Keyboard>();
#endif
                    game.startMenu.keyboard.onClick.Invoke();
                    birdBody = game.bird.GetComponent<Rigidbody2D>();
                    Require(game.State == GameState.Playing && game.Mode == ControlMode.Keyboard, "Keyboard menu");
                    Require(birdBody.interpolation == RigidbodyInterpolation2D.Interpolate, "Bird interpolation");
                    phase++;
                    break;
                case 1:
                    if (Time.frameCount < 4) return;
                    PressSpace();
                    phase++;
                    break;
                case 2:
                    if (birdBody.linearVelocity.y <= 0) return;
                    ReleaseSpace();
                    backgroundX = game.landscape.first.transform.position.x;
                    for (int i = 0; i < 5; i++) Require(game.Collect(true, Vector3.zero), "Gold collection");
                    Require(game.bird.Bag.Weight == 100 && game.score.Score == 15, "Full bag cap and gold score");
                    phase++;
                    break;
                case 3:
                    if (Mathf.Abs(birdBody.gravityScale - 3.3f) > 0.001f) return;
                    Require(game.landscape.first.transform.position.x != backgroundX, "Parallax moves after takeoff");
                    Require(game.obstacles.GetComponentInChildren<ObstaclePair>() != null, "First obstacle spawned");
                    PressSpace();
                    phase++;
                    break;
                case 4:
                    if (birdBody.linearVelocity.y < 6.5f) return;
                    ReleaseSpace();
                    Require(game.Collect(false, Vector3.zero), "Starfruit collection");
                    Require(game.bird.Bag.Weight == 85 && game.score.Score == 16, "Starfruit lightens bag and scores");
                    game.TogglePause();
                    Require(Time.timeScale == 0f && game.hud.pausePanel.activeSelf, "Pause");
                    game.TogglePause();
                    Require(Time.timeScale == 1f, "Resume");
                    phase++;
                    break;
                case 5:
                    if (game.State != GameState.GameOver) return;
                    Require(game.gameOver.gameObject.activeSelf && game.score.Best >= 16, "Game over and high score");
                    game.gameOver.retry.onClick.Invoke();
                    Require(game.State == GameState.Playing && game.score.Score == 0 && game.bird.Bag.Weight == 0,
                        "Retry resets flight");
                    Require(game.obstacles.transform.childCount == 6, "Obstacle pool reused after retry");
                    game.ReturnToMenu();
                    phase++;
                    break;
                default:
                    bool complete = false;
                    VerifyHandTracking(ref complete);
                    if (complete) ReenterPlayMode();
                    break;
            }
        }

        private static void ReenterPlayMode()
        {
            RestoreRecord();
            SessionState.SetBool(Reentering, true);
            awaitingPlayStop = true;
            EditorApplication.isPlaying = false;
        }

        private static void OnPlayModeChange(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Reentering, false)) return;
            awaitingPlayStop = false;
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        private static void CheckReenteredPlayMode()
        {
            var sceneGame = GameObject.Find("Game")?.GetComponent<GameManager>();
            if (sceneGame == null || !sceneGame.startMenu.gameObject.activeSelf) return;
            sceneGame.startMenu.webcam.onClick.Invoke();
            Require(sceneGame.hand.Listening, "Port 5055 is available after exiting and reentering Play Mode");
            Finish(null);
        }

        private static void PressSpace()
        {
#if ENABLE_INPUT_SYSTEM
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
#else
            throw new InvalidOperationException("The packaged project uses the Input System for automated keyboard QA.");
#endif
        }

        private static void ReleaseSpace()
        {
#if ENABLE_INPUT_SYSTEM
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
#endif
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check failed: {label}");
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type is (LogType.Exception or LogType.Assert) && stack.Contains("AnKhe."))
                Finish(message + "\n" + stack);
        }

        private static void Finish(string failure)
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChange;
            Application.logMessageReceived -= OnLog;
            SessionState.SetBool(Running, false);
            SessionState.SetBool(Reentering, false);
            RestoreRecord();
            if (failure == null) Debug.Log("An Khe gameplay verification passed.");
            else Debug.LogError(failure);
            EditorApplication.Exit(failure == null ? 0 : 1);
        }

        private static void RestoreRecord()
        {
            if (!restoreRecord) return;
            restoreRecord = false;
            if (hadRecord) PlayerPrefs.SetInt("HighScore", previousRecord);
            else PlayerPrefs.DeleteKey("HighScore");
            PlayerPrefs.Save();
        }
    }
}
