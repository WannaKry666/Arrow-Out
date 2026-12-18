using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ArrowOut.Core;
using ArrowOut.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[assembly: InternalsVisibleTo("ArrowOut.Tests.PlayMode")]

namespace ArrowOut.Game
{
    /// <summary>Connects the game rules (GameSession) to visuals, taps and UI.</summary>
    public sealed class GameController : MonoBehaviour
    {
        // Screen share reserved for the board; above it are the timer and hearts, below it the hint and freeze buttons.
        const float BoardBottom = 0.13f, BoardTop = 0.84f, BoardTopWithTip = 0.78f;
        const float SideMargin = 0.5f; // cells
        const int GuidedTaps = 2;        // number of first arrows the hand points at

        [Tooltip("Camera nhìn bảng chơi, tự chỉnh cỡ cho vừa màn hình")]
        [SerializeField] Camera cam;
        [Tooltip("Giao diện trong ván: đồng hồ, tim, nút gợi ý, bảng thông báo")]
        [SerializeField] Hud hud;
        [Tooltip("Màn hình chính với nút Chơi")]
        [SerializeField] LevelMenu menu;
        [Tooltip("Bảng cài đặt nhạc và âm thanh")]
        [SerializeField] SettingsPanel settings;
        [Tooltip("Shop: dùng vàng mua booster")]
        [SerializeField] ShopPanel shop;
        [Tooltip("Bảng chiến thắng: dải băng số màn, lời khen, vàng thưởng, nút Tiếp tục")]
        [SerializeField] WinPanel winPanel;

        List<LevelFile> levels;
        int levelIndex;
        BoardView boardView;
        float fittedAspect;
        Rect fittedSafeArea;
        bool hasTip;
        GuideHand guide;
        Arrow guided;     // arrow the hand is pointing at; when set, only taps on it are accepted
        int guidedLeft;
        int combo;
        float lastEscape;
        LevelData testLevel; // level being play-tested from the level editor; null in normal play
        int reward;          // gold earned by the last win, shown on the win panel
        int startHearts;     // hearts the level started with, to rate the win
        string levelTitle;   // shown on the win panel ribbon

        /// <summary>Null while on the level select screen.</summary>
        internal GameSession Session { get; private set; }
        internal Hud Hud => hud;
        internal LevelMenu Menu => menu;
        internal SettingsPanel SettingsPanel => settings;
        internal ShopPanel Shop => shop;
        internal WinPanel WinPanel => winPanel;
        internal Camera Camera => cam;
        internal BoardView BoardView => boardView;
        internal GuideHand Guide => guide;
        internal IReadOnlyList<LevelFile> Levels => levels;

        /// <summary>The player's hints and freezes, shared by every level and saved on the device.</summary>
        internal static BoosterStock PlayerBoosters =>
            Boosters.Load(GameConfig.Current.startHints, GameConfig.Current.startFreezes);

        /// <summary>The player's gold, earned by winning levels for the first time and spent in the shop.</summary>
        internal static Wallet PlayerGold => Gold.Load(GameConfig.Current.startGold);

        void Awake()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            cam.backgroundColor = Palette.Background;
            Hud.ExitButton.onClick.AddListener(ConfirmExit);
            Hud.PauseButton.onClick.AddListener(Pause);
            Hud.HintButton.onClick.AddListener(ShowHint);
            Hud.FreezeButton.onClick.AddListener(FreezeClock);
            Hud.SettingsButton.onClick.AddListener(settings.Show);
            Menu.SettingsButton.onClick.AddListener(settings.Show);
            Menu.ShopButton.onClick.AddListener(OpenShop);
            // Only reads the catalog. Each level is read and checked when the player enters it;
            // the full check already ran in the Editor (when level files change and before a build).
            levels = LevelRepository.ListAll();
        }

        void Start()
        {
            Music.Refresh();
#if UNITY_EDITOR
            if (StartPlayTest()) return;
#endif
            ShowMenu();
        }

#if UNITY_EDITOR
        /// <summary>The level editor writes the temp level file path to this key before entering Play Mode.</summary>
        public const string PlayTestKey = "ArrowOut.PlayTest";

        /// <summary>The level picker writes the level file name (no extension) to this key before entering Play Mode.</summary>
        public const string PlayLevelKey = "ArrowOut.PlayLevel";

        /// <summary>
        /// Opens a catalog level directly as in real play (a win saves progress, there is a Next button).
        /// Used by the level picker in the Editor; returns false if there is no level with that name.
        /// </summary>
        public bool PlayLevelFromEditor(string fileName)
        {
            int index = levels.FindIndex(l => l.FileName == fileName);
            if (index < 0)
            {
                Debug.LogError($"Không có màn {fileName} trong danh mục.");
                return false;
            }
            if (settings.Visible) settings.Hide();
            if (shop.Visible) shop.Hide();
            StartLevel(index);
            return true;
        }

        /// <summary>Opens the play-test level directly if the level editor left a file. The key is used only once.</summary>
        bool StartPlayTest()
        {
            string level = UnityEditor.EditorPrefs.GetString(PlayLevelKey, "");
            if (level != "")
            {
                UnityEditor.EditorPrefs.DeleteKey(PlayLevelKey);
                if (PlayLevelFromEditor(level)) return true;
            }

            string file = UnityEditor.EditorPrefs.GetString(PlayTestKey, "");
            if (file == "") return false;
            UnityEditor.EditorPrefs.DeleteKey(PlayTestKey);
            if (!System.IO.File.Exists(file)) return false;

            LevelFile f = LevelRepository.Parse(System.IO.Path.GetFileName(file), System.IO.File.ReadAllText(file));
            string error = f.Data == null ? f.ReadError : string.Join("\n", LevelValidator.Validate(f.Data).Errors);
            if (error != "")
            {
                Debug.LogError($"Chơi thử: {error}");
                return false;
            }
            testLevel = f.Data;
            StartTestLevel();
            return true;
        }
#endif

        void StartTestLevel() => StartLevel(testLevel, GameText.Get(GameText.LevelPlayTest, testLevel.name));

        void Replay()
        {
            if (testLevel != null) StartTestLevel();
            else StartLevel(levelIndex);
        }

        internal void ShowMenu()
        {
            StopAllCoroutines();
            if (shop.Visible) shop.Hide();
            Session = null;
            testLevel = null;
            if (boardView) Destroy(boardView.gameObject);
            Hud.HideOverlay();
            winPanel.Hide();
            Menu.Show(levels, StartLevel);
        }

        internal void StartLevel(int index)
        {
            levelIndex = index;
            testLevel = null;
            LevelFile file = levels[index];
            if (file.Data == null)
            {
                Debug.LogError($"{file.FileName}: {file.ReadError}");
                ShowMenu();
                return;
            }
            StartLevel(file.Data, GameText.Get(GameText.LevelTitle, index + 1));
        }

        internal void StartLevel(LevelData data, string title)
        {
            GameSession session;
            try
            {
                session = new GameSession(data, PlayerBoosters);
            }
            catch (System.ArgumentException e)
            {
                // Builds already block broken levels; if one still slips through, go back to the menu instead of sitting on an empty board.
                Debug.LogError($"{title}: {e.Message}");
                ShowMenu();
                return;
            }

            StopAllCoroutines();
            Session = session;

            if (boardView) Destroy(boardView.gameObject);
            boardView = new GameObject("Board").AddComponent<BoardView>();
            boardView.transform.SetParent(transform, false);
            boardView.Init(Session.Board);
            hasTip = !string.IsNullOrEmpty(data.tip);
            FitCamera();
            combo = 0;
            guidedLeft = data.guide ? GuidedTaps : 0;
            guided = null;

            Menu.Hide();
            Hud.HideOverlay();
            winPanel.Hide();
            startHearts = data.hearts;
            levelTitle = title;
            Hud.SetLevel(title, data.hearts, data.tip);
            RefreshHud();
            StartCoroutine(Play());

            IEnumerator Play()
            {
                yield return boardView.PopIn(GameConfig.Current.introSeconds);
                while (shop.Visible) yield return null; // an empty booster can open the shop while the board appears
                Session.Begin();
                MoveGuide();
                while (Session.State != GameState.Won && Session.State != GameState.Lost) yield return null;

                if (Session.State == GameState.Won)
                {
                    // Save right away in case the player quits before the win panel appears.
                    reward = testLevel == null ? AwardWin(levels[levelIndex]) : 0;
                    while (boardView.AnyMoving) yield return null;
                    ShowWin();
                }
                else
                {
                    yield return new WaitForSeconds(GameConfig.Current.losePause);
                    ShowLoss();
                }
            }
        }

        /// <summary>Marks the level won. Gold is given only the first time: a level already won earns nothing.</summary>
        static int AwardWin(LevelFile level)
        {
            int gold = Progress.IsWon(level) ? 0 : GameConfig.Current.GoldFor(level.Data);
            PlayerGold.Add(gold);
            Progress.MarkWon(level);
            return gold;
        }

        void ShowWin()
        {
            Sfx.Play(Sfx.Win);
            Confetti.Burst(cam, boardView.transform);
            string rating = GameText.Get(RatingFor(startHearts - Session.HeartsLeft));
            if (testLevel != null)
                winPanel.Show(levelTitle, rating, 0, GameText.Get(GameText.Replay), StartTestLevel, ShowMenu);
            else if (levelIndex + 1 < levels.Count)
                winPanel.Show(levelTitle, rating, reward, GameText.Get(GameText.Continue), () => StartLevel(levelIndex + 1), ShowMenu);
            else
                winPanel.Show(levelTitle, GameText.Get(GameText.WinAllCleared), reward, GameText.Get(GameText.Replay), () => StartLevel(levelIndex), ShowMenu);
        }

        /// <summary>Praise for the win: no heart lost is perfect, one lost is great, more is good.</summary>
        internal static string RatingFor(int heartsLost) =>
            heartsLost <= 0 ? GameText.WinPerfect : heartsLost == 1 ? GameText.WinGreat : GameText.WinGood;

        void ShowLoss()
        {
            Sfx.Play(Sfx.Lose);
            bool outOfTime = Session.LoseReason == LoseReason.OutOfTime;
            Hud.ShowOverlay(outOfTime ? OverlayKind.OutOfTime : OverlayKind.OutOfHearts,
                GameText.Get(outOfTime ? GameText.OutOfTimeTitle : GameText.OutOfHeartsTitle),
                GameText.Get(outOfTime ? GameText.OutOfTimeMessage : GameText.OutOfHeartsMessage, Session.Board.ArrowsLeft),
                GameText.Get(GameText.Replay), Replay, ShowMenu);
        }

        void Update()
        {
            // Android's Back button also reports as the Escape key.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GoBack();
            if (Session == null) return;
            if (!Mathf.Approximately(cam.aspect, fittedAspect) || SafeArea.Normalized != fittedSafeArea) FitCamera();

            int before = Mathf.CeilToInt(Session.TimeLeft);
            Session.Tick(Time.deltaTime);
            int now = Mathf.CeilToInt(Session.TimeLeft);
            if (now < before && now > 0 && now <= GameConfig.Current.tickSeconds) Sfx.Play(Sfx.Tick);

            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
                TapScreen(pointer.position.ReadValue());
            RefreshHud();
        }

        void GoBack()
        {
            if (settings.Visible) settings.Hide();
            else if (shop.Visible) shop.Hide();
            else if (Session == null) Application.Quit();
            else if (Hud.OverlayVisible || winPanel.Visible) ShowMenu();
            else Pause();
        }

        void RefreshHud()
        {
            Hud.SetStatus(Session.TimeLeft, Session.HeartsLeft, Session.IsFrozen);
            Hud.SetHints(Session.HintsLeft, Session.HintsLeft > 0);
            Hud.SetFreezes(Session.FreezesLeft, Session.FrozenFor);
        }

        void ShowHint()
        {
            Hud.Punch(Hud.HintButton);
            Arrow arrow = Session.UseHint();
            if (arrow == null)
            {
                if (Session.State == GameState.Playing && Session.HintsLeft == 0) OpenShop();
                return;
            }
            boardView.ShowHint(arrow);
            Sfx.Play(Sfx.Hint);
        }

        void FreezeClock()
        {
            Hud.Punch(Hud.FreezeButton);
            if (Session.UseFreeze(GameConfig.Current.freezeSeconds)) Sfx.Play(Sfx.Freeze);
            else if (Session.State == GameState.Playing && Session.FreezesLeft == 0 && !Session.IsFrozen) OpenShop();
        }

        /// <summary>Opens the shop. During play the clock stops until the shop closes.</summary>
        internal void OpenShop()
        {
            if (shop.Visible) return;
            GameSession playing = Session != null && Session.State == GameState.Playing ? Session : null;
            playing?.Pause();
            shop.Show(() =>
            {
                // Still the same level and nothing else paused it meanwhile.
                if (playing != null && Session == playing && !Hud.OverlayVisible) playing.Resume();
            });
        }

        internal void TapScreen(Vector2 screen)
        {
            Cell cell = BoardView.CellAt(cam.ScreenToWorldPoint(screen));
            Arrow target = Session.Board.ArrowAt(cell);
            // While guiding, only the move the hand points at is allowed; tapping elsewhere does nothing.
            if (guided != null && target != guided) return;
            // Tapping again while the arrow is still bouncing back is ignored, no second heart lost.
            if (target != null && boardView.IsMoving(target)) return;

            switch (Session.Tap(cell, out Arrow arrow))
            {
                case TapResult.Escaped:
                    boardView.Escape(arrow);
                    GameConfig config = GameConfig.Current;
                    combo = Time.time - lastEscape < config.comboSeconds ? Mathf.Min(combo + 1, config.maxCombo) : 0;
                    lastEscape = Time.time;
                    Sfx.Play(Sfx.Escape, Mathf.Pow(2, combo / 12f)); // a semitone higher each time
                    guidedLeft--;
                    MoveGuide();
                    break;
                case TapResult.Blocked:
                    boardView.Bump(arrow, Session.Board);
                    Sfx.Play(Sfx.Blocked);
                    break;
            }
        }

        void MoveGuide()
        {
            Arrow next = guidedLeft > 0 ? HintPicker.Pick(Session.Board) : null;
            guided = next;
            if (next == null)
            {
                if (guide) Destroy(guide.gameObject);
                return;
            }
            if (!guide) guide = GuideHand.Create(boardView.transform);
            IReadOnlyList<Cell> body = next.Body;
            guide.PointAt(BoardView.Center(body[body.Count / 2]));
        }

        void Pause()
        {
            Session.Pause();
            if (Session.State != GameState.Paused) return;
            Hud.ShowOverlay(OverlayKind.Paused, GameText.Get(GameText.PausedTitle), GameText.Get(GameText.PausedMessage), GameText.Get(GameText.Resume), () =>
            {
                Hud.HideOverlay();
                Session.Resume();
            }, ShowMenu);
        }

        /// <summary>Stops the clock and asks before leaving the level; the level is not saved.</summary>
        void ConfirmExit()
        {
            Session.Pause();
            if (Session.State != GameState.Paused) return;
            Hud.ShowOverlay(OverlayKind.Exit, GameText.Get(GameText.ExitTitle), GameText.Get(GameText.ExitMessage), GameText.Get(GameText.Resume), () =>
            {
                Hud.HideOverlay();
                Session.Resume();
            }, ShowMenu, menuText: GameText.Get(GameText.Exit));
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Session != null && !shop.Visible) Pause();
        }

        void FitCamera()
        {
            fittedAspect = cam.aspect;
            fittedSafeArea = SafeArea.Normalized;
            float bottom = Mathf.Lerp(fittedSafeArea.yMin, fittedSafeArea.yMax, BoardBottom);
            float top = Mathf.Lerp(fittedSafeArea.yMin, fittedSafeArea.yMax, hasTip ? BoardTopWithTip : BoardTop);
            float w = Session.Board.Width, h = Session.Board.Height;
            // Cell size flexes with the board: it aims for boardWidthShare of the screen width, but a small board is not
            // blown up past minCellsAcross and a medium one does not shrink past maxCellsAcross unless it has to, to fit.
            GameConfig config = GameConfig.Current;
            float wanted = Mathf.Clamp(w / config.boardWidthShare, config.minCellsAcross, Mathf.Max(config.minCellsAcross, config.maxCellsAcross));
            float across = Mathf.Max(w + 2 * SideMargin, wanted);
            float half = Mathf.Max((h + 2 * SideMargin) / (top - bottom), across / cam.aspect) / 2;
            cam.orthographicSize = half;
            boardView.SetStroke(GameConfig.Current.strokeScreenShare * 2 * half * cam.aspect);
            float center = (top + bottom) / 2; // board center on screen, 0 is the bottom
            cam.transform.position = new Vector3(w / 2, h / 2 + (0.5f - center) * 2 * half, -10);
        }
    }
}
