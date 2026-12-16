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
    /// <summary>Nối luật chơi (GameSession) với hình, cú nhấn và giao diện.</summary>
    public sealed class GameController : MonoBehaviour
    {
        // Phần màn hình dành cho bảng; phía trên là đồng hồ và tim, phía dưới là nút gợi ý.
        const float BoardBottom = 0.13f, BoardTop = 0.84f, BoardTopWithTip = 0.79f;
        const float SideMargin = 0.5f; // ô
        const float IntroSeconds = 0.35f;
        const float LosePause = 0.6f;
        const int GuidedTaps = 2;        // số mũi tên đầu được bàn tay chỉ
        const int TickSeconds = 5;       // tích tắc khi còn ít giây
        const float ComboSeconds = 1.2f; // gỡ liên tiếp trong khoảng này thì âm cao dần
        const int MaxCombo = 10;

        [SerializeField] Camera cam;

        List<LevelFile> levels;
        int levelIndex;
        BoardView boardView;
        float fittedAspect;
        Rect fittedSafeArea;
        bool hasTip;
        GuideHand guide;
        int guidedLeft;
        int combo;
        float lastEscape;

        /// <summary>Null khi đang ở màn hình chọn màn.</summary>
        internal GameSession Session { get; private set; }
        internal Hud Hud { get; private set; }
        internal LevelMenu Menu { get; private set; }
        internal Camera Camera => cam;
        internal BoardView BoardView => boardView;
        internal GuideHand Guide => guide;
        internal IReadOnlyList<LevelFile> Levels => levels;

        void Awake()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            cam.backgroundColor = Palette.Background;
            Hud = new GameObject("Hud").AddComponent<Hud>();
            Hud.transform.SetParent(transform, false);
            Hud.Init(cam);
            Hud.PauseButton.onClick.AddListener(Pause);
            Hud.HintButton.onClick.AddListener(ShowHint);
            Menu = LevelMenu.Create(Hud.transform);
            levels = LoadPlayableLevels();
        }

        /// <summary>Bỏ qua file hỏng và báo rõ lý do, để một file sai không làm kẹt các màn khác.</summary>
        static List<LevelFile> LoadPlayableLevels()
        {
            var playable = new List<LevelFile>();
            foreach (LevelFile file in LevelRepository.LoadAll())
            {
                if (file.Data == null)
                {
                    Debug.LogError($"{file.FileName}: {file.ReadError}");
                    continue;
                }
                LevelReport report = LevelValidator.Validate(file.Data);
                if (report.IsValid) playable.Add(file);
                else Debug.LogError($"{file.FileName}: {string.Join("\n", report.Errors)}");
            }
            return playable;
        }

        void Start() => ShowMenu();

        internal void ShowMenu()
        {
            StopAllCoroutines();
            Session = null;
            if (boardView) Destroy(boardView.gameObject);
            Hud.HideOverlay();
            Menu.Show(levels, StartLevel);
        }

        internal void StartLevel(int index)
        {
            levelIndex = index;
            StartLevel(levels[index].Data, $"Màn {index + 1}: {levels[index].Data.name}");
        }

        internal void StartLevel(LevelData data, string title)
        {
            StopAllCoroutines();
            Session = new GameSession(data);

            if (boardView) Destroy(boardView.gameObject);
            boardView = new GameObject("Board").AddComponent<BoardView>();
            boardView.transform.SetParent(transform, false);
            boardView.Init(Session.Board);
            hasTip = !string.IsNullOrEmpty(data.tip);
            FitCamera();
            combo = 0;
            guidedLeft = data.guide ? GuidedTaps : 0;

            Menu.Hide();
            Hud.HideOverlay();
            Hud.SetLevel(title, data.hearts, data.tip);
            RefreshHud();
            StartCoroutine(Play());

            IEnumerator Play()
            {
                yield return boardView.PopIn(IntroSeconds);
                Session.Begin();
                MoveGuide();
                while (Session.State != GameState.Won && Session.State != GameState.Lost) yield return null;

                if (Session.State == GameState.Won)
                {
                    // Lưu ngay, phòng khi người chơi tắt game trước khi bảng thắng hiện ra.
                    Progress.MarkWon(levels[levelIndex]);
                    while (boardView.AnyMoving) yield return null;
                    ShowWin();
                }
                else
                {
                    yield return new WaitForSeconds(LosePause);
                    ShowLoss();
                }
            }
        }

        void ShowWin()
        {
            Sfx.Play(Sfx.Win);
            Confetti.Burst(cam, boardView.transform);
            string message = $"Còn {Mathf.CeilToInt(Session.TimeLeft)} giây";
            if (levelIndex + 1 < levels.Count)
                Hud.ShowOverlay("Chiến thắng!", message, "Màn tiếp", () => StartLevel(levelIndex + 1), ShowMenu);
            else
                Hud.ShowOverlay("Phá đảo!", message, "Chơi lại", () => StartLevel(levelIndex), ShowMenu);
        }

        void ShowLoss()
        {
            Sfx.Play(Sfx.Lose);
            Hud.ShowOverlay(Session.LoseReason == LoseReason.OutOfTime ? "Hết giờ!" : "Hết tim!",
                $"Còn {Session.Board.ArrowsLeft} mũi tên", "Chơi lại", () => StartLevel(levelIndex), ShowMenu);
        }

        void Update()
        {
            // Nút Back của Android cũng báo về phím Escape.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GoBack();
            if (Session == null) return;
            if (!Mathf.Approximately(cam.aspect, fittedAspect) || SafeArea.Normalized != fittedSafeArea) FitCamera();

            int before = Mathf.CeilToInt(Session.TimeLeft);
            Session.Tick(Time.deltaTime);
            int now = Mathf.CeilToInt(Session.TimeLeft);
            if (now < before && now > 0 && now <= TickSeconds) Sfx.Play(Sfx.Tick);

            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
                TapScreen(pointer.position.ReadValue());
            RefreshHud();
        }

        void GoBack()
        {
            if (Session == null) Application.Quit();
            else if (Hud.OverlayVisible) ShowMenu();
            else Pause();
        }

        void RefreshHud()
        {
            Hud.SetStatus(Session.TimeLeft, Session.HeartsLeft);
            Hud.SetHints(Session.HintsLeft, Session.HintsLeft > 0);
        }

        void ShowHint()
        {
            ArrowGroup group = Session.UseHint();
            if (group == null) return;
            boardView.ShowHint(group);
            Sfx.Play(Sfx.Hint);
        }

        internal void TapScreen(Vector2 screen)
        {
            Cell cell = BoardView.CellAt(cam.ScreenToWorldPoint(screen));
            Arrow target = Session.Board.ArrowAt(cell);
            // Nhấn lại khi mũi tên còn đang nhích về thì bỏ qua, không trừ tim lần nữa.
            if (target != null && boardView.IsMoving(target.Group)) return;

            switch (Session.Tap(cell, out Arrow arrow))
            {
                case TapResult.Escaped:
                    boardView.Escape(arrow.Group);
                    combo = Time.time - lastEscape < ComboSeconds ? Mathf.Min(combo + 1, MaxCombo) : 0;
                    lastEscape = Time.time;
                    Sfx.Play(Sfx.Escape, Mathf.Pow(2, combo / 12f)); // mỗi lần cao thêm nửa cung
                    guidedLeft--;
                    MoveGuide();
                    break;
                case TapResult.Blocked:
                    boardView.Bump(arrow.Group, Session.Board);
                    Sfx.Play(Sfx.Blocked);
                    Haptics.Vibrate();
                    break;
            }
        }

        void MoveGuide()
        {
            ArrowGroup next = guidedLeft > 0 ? HintPicker.Pick(Session.Board) : null;
            if (next == null)
            {
                if (guide) Destroy(guide.gameObject);
                return;
            }
            if (!guide) guide = GuideHand.Create(boardView.transform);
            IReadOnlyList<Cell> body = next.Arrows[0].Body;
            guide.PointAt(BoardView.Center(body[body.Count / 2]));
        }

        void Pause()
        {
            Session.Pause();
            if (Session.State != GameState.Paused) return;
            Hud.ShowOverlay("Tạm dừng", "Đồng hồ đang dừng", "Chơi tiếp", () =>
            {
                Hud.HideOverlay();
                Session.Resume();
            }, ShowMenu);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Session != null) Pause();
        }

        void FitCamera()
        {
            fittedAspect = cam.aspect;
            fittedSafeArea = SafeArea.Normalized;
            float bottom = Mathf.Lerp(fittedSafeArea.yMin, fittedSafeArea.yMax, BoardBottom);
            float top = Mathf.Lerp(fittedSafeArea.yMin, fittedSafeArea.yMax, hasTip ? BoardTopWithTip : BoardTop);
            float w = Session.Board.Width, h = Session.Board.Height;
            float half = Mathf.Max((h + 2 * SideMargin) / (top - bottom), (w + 2 * SideMargin) / cam.aspect) / 2;
            cam.orthographicSize = half;
            float center = (top + bottom) / 2; // vị trí giữa bảng trên màn hình, 0 là đáy
            cam.transform.position = new Vector3(w / 2, h / 2 + (0.5f - center) * 2 * half, -10);
        }
    }
}
