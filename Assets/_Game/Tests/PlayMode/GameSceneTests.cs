using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArrowOut.Tests
{
    /// <summary>Chơi thật trong scene Game: nhấn theo tọa độ màn hình, không gọi thẳng luật chơi.</summary>
    public class GameSceneTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Game.unity";
        const string ShotFolder = "Temp/ArrowOutShots";

        GameController game;
        RenderTexture screen;
        GameObject displayCamera;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            Progress.KeyPrefix = "test.won."; // không đụng vào tiến độ thật
            foreach (LevelFile level in LevelRepository.LoadAll()) PlayerPrefs.DeleteKey(Progress.KeyPrefix + level.FileName);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            game = Object.FindFirstObjectByType<GameController>();
            screen = new RenderTexture(1080, 1920, 24);
            game.Camera.targetTexture = screen; // màn hình dọc cố định, không phụ thuộc cửa sổ Game
            AddDisplayCamera();
            yield return null;
            yield return null;
            game.StartLevel(0);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.timeScale = 1;
            Time.captureDeltaTime = 0;
            foreach (LevelFile level in LevelRepository.LoadAll()) PlayerPrefs.DeleteKey(Progress.KeyPrefix + level.FileName);
            Progress.KeyPrefix = "won.";
            if (game) game.Camera.targetTexture = null;
            if (displayCamera) Object.Destroy(displayCamera);
            Object.Destroy(screen);
            yield return null;
        }

        /// <summary>Camera của game đang vẽ vào <see cref="screen"/>; phần này chiếu lại hình đó lên cửa sổ Game để người xem theo dõi được test.</summary>
        void AddDisplayCamera()
        {
            displayCamera = new GameObject("Test Display Camera");
            var cam = displayCamera.AddComponent<Camera>();
            cam.cullingMask = 0; // chỉ tô nền, để cửa sổ Game không báo "No cameras rendering"
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = game.Camera.backgroundColor;
            cam.depth = game.Camera.depth - 1;

            // Không có GraphicRaycaster nên không chặn cú nhấn của test.
            var canvas = new GameObject("Mirror").AddComponent<Canvas>();
            canvas.transform.SetParent(displayCamera.transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var size = new Vector2(screen.width, screen.height);
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); // co vừa cửa sổ, giữ đúng tỉ lệ
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = size;
            var mirror = new GameObject("Image").AddComponent<RawImage>();
            mirror.transform.SetParent(canvas.transform, false);
            mirror.texture = screen;
            mirror.raycastTarget = false;
            mirror.rectTransform.sizeDelta = size;
        }

        static IEnumerator WaitUntil(Func<bool> done, string what)
        {
            float limit = Time.realtimeSinceStartup + 10;
            while (!done())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "chờ quá lâu: " + what);
                yield return null;
            }
        }

        IEnumerator WaitPlaying() => WaitUntil(() => game.Session.State == GameState.Playing, "vào ván");

        Vector2 ScreenPoint(Cell c) => game.Camera.WorldToScreenPoint(new Vector3(c.X + 0.5f, c.Y + 0.5f));

        void Tap(Cell c) => game.TapScreen(ScreenPoint(c));

        ArrowGroup Free() => HintPicker.Pick(game.Session.Board);

        ArrowGroup Blocked() => game.Session.Board.Remaining.First(g => !game.Session.Board.CanEscape(g));

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = screen;
            image.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
            RenderTexture.active = before;
            Directory.CreateDirectory(ShotFolder);
            File.WriteAllBytes($"{ShotFolder}/{name}.png", image.EncodeToPNG());
            Object.Destroy(image);
        }

        [UnityTest]
        public IEnumerator ClearingLevel_ShowsWin_ThenGoesToNextLevel()
        {
            yield return WaitPlaying();
            yield return Shot("1_bat_dau");
            int total = game.Session.Board.ArrowsLeft;

            while (game.Session.State == GameState.Playing)
            {
                Tap(Free().Arrows[0].Head);
                yield return null;
                yield return null;
                yield return null;
                if (game.Session.Board.ArrowsLeft == total - 2) yield return Shot("2_dang_truon");
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(3));
            yield return WaitUntil(() => game.Hud.OverlayVisible, "bảng thắng");
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo("Chiến thắng!"));
            yield return new WaitForSeconds(0.7f);
            yield return Shot("3_thang");

            game.Hud.ActionButton.onClick.Invoke();
            yield return WaitPlaying();
            Assert.That(game.Hud.OverlayVisible, Is.False);
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[1].Data.arrows.Length));
        }

        [UnityTest]
        public IEnumerator WrongTaps_CostHearts_ThenLose()
        {
            yield return WaitPlaying();
            Cell head = Blocked().Arrows[0].Head;
            Tap(head);
            Tap(head); // còn đang nhích: không trừ lần hai
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(2));
            yield return null;
            yield return null;
            yield return Shot("4_nhan_sai");

            for (int left = 1; left >= 0; left--)
            {
                yield return new WaitForSeconds(0.8f);
                Tap(head);
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(left));
            }
            yield return WaitUntil(() => game.Hud.OverlayVisible, "bảng thua");
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo("Hết tim!"));
            yield return Shot("5_het_tim");

            game.Hud.ActionButton.onClick.Invoke();
            yield return WaitPlaying();
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(3), "chơi lại thì đầy tim");
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[0].Data.arrows.Length));
        }

        [UnityTest]
        public IEnumerator TimeRunsOut_Loses()
        {
            yield return WaitPlaying();
            Time.timeScale = 20;
            yield return WaitUntil(() => game.Session.TimeLeft < 8, "gần hết giờ");
            yield return Shot("6_gan_het_gio");
            yield return WaitUntil(() => game.Hud.OverlayVisible, "bảng thua");
            Assert.That(game.Session.LoseReason, Is.EqualTo(LoseReason.OutOfTime));
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo("Hết giờ!"));
        }

        [UnityTest]
        public IEnumerator Pause_StopsClock_AndHidesBoard()
        {
            yield return WaitPlaying();
            game.Hud.PauseButton.onClick.Invoke();
            float before = game.Session.TimeLeft;
            yield return new WaitForSeconds(0.3f);
            Assert.That(game.Session.TimeLeft, Is.EqualTo(before));
            yield return Shot("7_tam_dung");
            game.Hud.ActionButton.onClick.Invoke();
            yield return new WaitForSeconds(0.2f);
            Assert.That(game.Session.TimeLeft, Is.LessThan(before));
        }

        [UnityTest]
        public IEnumerator Menu_UnlocksNextLevel_AfterWin_AndRemembersIt()
        {
            game.ShowMenu();
            yield return null;
            Assert.That(game.Menu.Buttons.Select(b => b.interactable),
                Is.EqualTo(game.Levels.Select((_, i) => i == 0)), "mới vào chỉ mở màn 1");
            yield return Shot("b4_menu_dau");

            game.Menu.Buttons[0].onClick.Invoke();
            Assert.That(game.Menu.Visible, Is.False);
            yield return WaitPlaying();
            yield return WinByHints();
            yield return WaitUntil(() => game.Hud.OverlayVisible, "bảng thắng");
            game.Hud.MenuButton.onClick.Invoke();
            yield return null;
            Assert.That(game.Menu.Visible, Is.True);
            Assert.That(game.Session, Is.Null);
            Assert.That(game.Menu.Buttons[1].interactable, Is.True);
            Assert.That(game.Menu.Buttons[2].interactable, Is.False);
            yield return Shot("b4_menu_sau");

            // Mở lại scene như khi tắt rồi bật game.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            game = Object.FindFirstObjectByType<GameController>();
            yield return null;
            Assert.That(game.Menu.Visible, Is.True);
            Assert.That(game.Menu.Buttons[1].interactable, Is.True);
        }

        IEnumerator WinByHints()
        {
            while (game.Session.State == GameState.Playing)
            {
                Tap(Free().Arrows[0].Head);
                yield return null;
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
        }

        /// <summary>Chơi lần lượt mọi màn bằng nút "Màn tiếp", không cần biết có bao nhiêu màn.</summary>
        [UnityTest]
        public IEnumerator EveryLevel_CanBeWon_InOrder()
        {
            for (int i = 0; i < game.Levels.Count; i++)
            {
                yield return WaitPlaying();
                Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[i].Data.arrows.Length));
                yield return Shot($"b4_man_{i + 1}");
                yield return WinByHints();
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(game.Levels[i].Data.hearts));
                yield return WaitUntil(() => game.Hud.OverlayVisible, "bảng thắng");
                bool last = i == game.Levels.Count - 1;
                Assert.That(game.Hud.OverlayTitle, Is.EqualTo(last ? "Phá đảo!" : "Chiến thắng!"));
                if (last) yield return Shot("b4_pha_dao");
                else game.Hud.ActionButton.onClick.Invoke();
            }
            Assert.That(game.Levels.All(Progress.IsWon), Is.True);
        }

        [UnityTest]
        public IEnumerator Guide_PointsAtRightArrows_ThenLeaves()
        {
            yield return WaitPlaying();
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                Assert.That(game.Guide, Is.Not.Null.And.Not.EqualTo(null));
                if (i == 0) yield return Shot("b5_huong_dan");
                game.TapScreen(game.Camera.WorldToScreenPoint(game.Guide.Target));
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(3), "bàn tay phải chỉ đúng mũi tên đi được");
            }
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[0].Data.arrows.Length - 2));
            yield return null;
            Assert.That(game.Guide == null, Is.True);
        }

        [UnityTest]
        public IEnumerator Sounds_FollowEvents_AndCanBeMuted()
        {
            bool sound = Settings.Sound;
            try
            {
                Settings.Sound = true;
                yield return WaitPlaying();
                game.Hud.HintButton.onClick.Invoke();
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Hint));
                Tap(Blocked().Arrows[0].Head);
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Blocked));
                Tap(Free().Arrows[0].Head);
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Escape));
                foreach (string name in new[] { Sfx.Click, Sfx.Escape, Sfx.Blocked, Sfx.Hint, Sfx.Tick, Sfx.Win, Sfx.Lose })
                    Assert.That(Resources.Load<AudioClip>("Audio/" + name), Is.Not.Null, name);

                game.Hud.PauseButton.onClick.Invoke();
                game.Hud.OverlaySettings.SoundButton.onClick.Invoke();
                Assert.That(Settings.Sound, Is.False);
                Sfx.LastPlayed = null;
                game.Hud.ActionButton.onClick.Invoke();
                Tap(Free().Arrows[0].Head);
                Assert.That(Sfx.LastPlayed, Is.Null);
            }
            finally
            {
                Settings.Sound = sound;
            }
        }

        [UnityTest]
        public IEnumerator HintButton_LightsFreeArrow_UntilItLeaves()
        {
            yield return WaitPlaying();
            int hints = game.Session.HintsLeft;
            ArrowGroup expected = Free();
            game.Hud.HintButton.onClick.Invoke();
            game.Hud.HintButton.onClick.Invoke(); // bấm lại khi chưa dùng: không tốn thêm lượt
            Assert.That(game.Session.HintsLeft, Is.EqualTo(hints - 1));
            ArrowView view = game.BoardView.ViewOf(expected.Arrows[0]);
            Assert.That(view.IsHinted, Is.True);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("8_goi_y");

            Tap(expected.Arrows[0].Head);
            Assert.That(view.IsHinted, Is.False);
            while (game.Session.HintsLeft > 0)
            {
                game.Hud.HintButton.onClick.Invoke();
                Tap(Free().Arrows[0].Head);
            }
            yield return null;
            Assert.That(game.Hud.HintButton.interactable, Is.False);
        }

        // ---- Màn thử nhỏ, mỗi yếu tố một màn và một màn gộp ----

        const string CornerLevel = @"{ ""width"": 5, ""height"": 5, ""timeLimit"": 60, ""arrows"": [
            { ""id"": ""a"", ""x"": 0, ""y"": 1, ""path"": ""RR"", ""color"": ""blue"" },
            { ""id"": ""b"", ""x"": 3, ""y"": 3, ""path"": ""RU"", ""color"": ""red"" } ],
            ""corners"": [ { ""x"": 4, ""y"": 1, ""open"": ""LU"" }, { ""x"": 0, ""y"": 4, ""open"": ""RD"" } ] }";

        const string PipeLevel = @"{ ""width"": 6, ""height"": 6, ""timeLimit"": 60, ""arrows"": [
            { ""id"": ""a"", ""x"": 0, ""y"": 0, ""path"": ""R"", ""color"": ""blue"" },
            { ""id"": ""b"", ""x"": 3, ""y"": 5, ""path"": ""RR"", ""color"": ""red"" } ],
            ""pipes"": [ { ""x"": 2, ""y"": 0, ""path"": ""RRUU"" } ] }";

        const string LinkLevel = @"{ ""width"": 6, ""height"": 5, ""timeLimit"": 60, ""arrows"": [
            { ""id"": ""a"", ""x"": 1, ""y"": 0, ""path"": ""UU"", ""color"": ""blue"" },
            { ""id"": ""b"", ""x"": 4, ""y"": 1, ""path"": ""UR"", ""color"": ""green"" },
            { ""id"": ""c"", ""x"": 0, ""y"": 4, ""path"": ""RR"", ""color"": ""red"" } ],
            ""links"": [ { ""a"": ""a"", ""b"": ""b"" } ] }";

        // Thứ tự gỡ: cặp l1-l2, b, c, rồi p đi qua ống.
        const string MixedLevel = @"{ ""width"": 7, ""height"": 7, ""timeLimit"": 60, ""hints"": 2, ""arrows"": [
            { ""id"": ""l1"", ""x"": 0, ""y"": 2, ""path"": ""UU"", ""color"": ""teal"" },
            { ""id"": ""l2"", ""x"": 2, ""y"": 2, ""path"": ""UU"", ""color"": ""green"" },
            { ""id"": ""b"", ""x"": 6, ""y"": 4, ""path"": ""LL"", ""color"": ""red"" },
            { ""id"": ""c"", ""x"": 3, ""y"": 6, ""path"": ""R"", ""color"": ""purple"" },
            { ""id"": ""p"", ""x"": 0, ""y"": 0, ""path"": ""R"", ""color"": ""blue"" } ],
            ""links"": [ { ""a"": ""l1"", ""b"": ""l2"" } ],
            ""corners"": [ { ""x"": 5, ""y"": 6, ""open"": ""LD"" } ],
            ""pipes"": [ { ""x"": 3, ""y"": 0, ""path"": ""RU"" } ] }";

        static IEnumerable Samples()
        {
            yield return new TestCaseData("goc", CornerLevel).SetName("Sample_Corners").Returns(null);
            yield return new TestCaseData("ong", PipeLevel).SetName("Sample_Pipes").Returns(null);
            yield return new TestCaseData("cap", LinkLevel).SetName("Sample_Links").Returns(null);
            yield return new TestCaseData("gop", MixedLevel).SetName("Sample_Mixed").Returns(null);
        }

        /// <summary>Gỡ hết màn và theo dõi đầu mũi tên trên màn hình có đi đúng đường luật đã tính không.</summary>
        [UnityTest, TestCaseSource(nameof(Samples))]
        public IEnumerator Sample_ArrowsFollowTheirRoutes(string shot, string json)
        {
            Time.captureDeltaTime = 1 / 60f; // bước đều để không nhảy qua ô nào
            LevelFile file = LevelRepository.Parse(shot, json);
            game.StartLevel(file.Data, "Thử " + shot);
            yield return WaitPlaying();
            yield return Shot($"b3_{shot}_0");

            int hearts = game.Session.HeartsLeft;
            Tap(Blocked().Arrows[0].Head);
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(hearts - 1));
            yield return WaitUntil(() => !game.BoardView.AnyMoving, "lùi về");

            int step = 0;
            while (game.Session.State == GameState.Playing)
            {
                ArrowGroup group = Free();
                var heads = group.Arrows.ToDictionary(a => a, a => new HashSet<Cell>());
                var views = group.Arrows.ToDictionary(a => a, a => game.BoardView.ViewOf(a));
                Tap(group.Arrows[0].Head);
                step++;
                for (int frame = 0; views.Values.Any(v => v); frame++)
                {
                    foreach (Arrow a in group.Arrows)
                        if (views[a]) heads[a].Add(BoardView.CellAt(views[a].HeadPosition));
                    if (frame == 14) yield return Shot($"b3_{shot}_{step}");
                    Assert.That(frame, Is.LessThan(600), "mũi tên không ra khỏi bảng");
                    yield return null;
                }
                foreach (Arrow a in group.Arrows)
                    Assert.That(a.Route.Cells, Is.SubsetOf(heads[a]), $"{a} đi sai đường");
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
            Assert.That(Object.FindObjectsByType<LinkView>(FindObjectsSortMode.None), Is.Empty, "dây nối còn sót");
        }

        /// <summary>Đi hết đường từ thiết bị: chuột giả lập -> Input System -> bảng và nút.</summary>
        [UnityTest]
        public IEnumerator MouseClick_ReachesArrowAndPauseButton()
        {
            yield return WaitPlaying();
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // Chuột thật nhúc nhích giữa chừng sẽ giành mất Pointer.current, nên tạm tắt.
            List<Pointer> real = InputSystem.devices.OfType<Pointer>().Where(p => p.enabled).ToList();
            foreach (Pointer p in real) InputSystem.DisableDevice(p);
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                int before = game.Session.Board.ArrowsLeft;
                yield return Click(mouse, ScreenPoint(Free().Arrows[0].Head));
                Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(before - 1));

                Vector2 button = RectTransformUtility.WorldToScreenPoint(game.Camera,
                    game.Hud.PauseButton.transform.position);
                yield return Click(mouse, button);
                Assert.That(game.Session.State, Is.EqualTo(GameState.Paused));
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(3));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                foreach (Pointer p in real) InputSystem.EnableDevice(p);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        static IEnumerator Click(Mouse mouse, Vector2 at)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            yield return null;
        }
    }
}
