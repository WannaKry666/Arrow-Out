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
    /// <summary>Real play in the Game scene: taps by screen coordinates, never calling the rules directly.</summary>
    public class GameSceneTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Game.unity";
        const string ShotFolder = "Temp/ArrowOutShots";
        const string TestBoosterPrefix = "test.boosters.";
        const int TestHints = 3, TestFreezes = 1;
        const string TestGoldKey = "test.gold";

        GameController game;
        RenderTexture screen;
        GameObject displayCamera;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            Progress.KeyPrefix = "test.won."; // do not touch real progress
            foreach (LevelFile level in LevelRepository.ListAll()) PlayerPrefs.DeleteKey(Progress.KeyPrefix + level.FileName);
            Boosters.Unload();
            Boosters.KeyPrefix = TestBoosterPrefix; // do not touch the player's real boosters
            Boosters.Reset(TestHints, TestFreezes);
            Gold.Unload();
            Gold.Key = TestGoldKey; // do not touch the player's real gold
            Gold.Reset(0);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            game = Object.FindFirstObjectByType<GameController>();
            screen = new RenderTexture(1080, 1920, 24);
            game.Camera.targetTexture = screen; // fixed portrait screen, independent of the Game window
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
            foreach (LevelFile level in LevelRepository.ListAll()) PlayerPrefs.DeleteKey(Progress.KeyPrefix + level.FileName);
            Progress.KeyPrefix = "won.";
            PlayerPrefs.DeleteKey(TestBoosterPrefix + "hint");
            PlayerPrefs.DeleteKey(TestBoosterPrefix + "freeze");
            Boosters.Unload();
            Boosters.KeyPrefix = "boosters.";
            PlayerPrefs.DeleteKey(TestGoldKey);
            Gold.Unload();
            Gold.Key = "gold";
            if (game) game.Camera.targetTexture = null;
            if (displayCamera) Object.Destroy(displayCamera);
            Object.Destroy(screen);
            yield return null;
        }

        /// <summary>The game camera draws into <see cref="screen"/>; this shows that image on the Game window so a viewer can follow the test.</summary>
        void AddDisplayCamera()
        {
            displayCamera = new GameObject("Test Display Camera");
            var cam = displayCamera.AddComponent<Camera>();
            cam.cullingMask = 0; // clear only, so the Game window does not report "No cameras rendering"
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = game.Camera.backgroundColor;
            cam.depth = game.Camera.depth - 1;

            // No GraphicRaycaster, so it does not block the test's taps.
            var canvas = new GameObject("Mirror").AddComponent<Canvas>();
            canvas.transform.SetParent(displayCamera.transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var size = new Vector2(screen.width, screen.height);
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); // fit the window, keeping the aspect ratio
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
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "waited too long: " + what);
                yield return null;
            }
        }

        IEnumerator WaitPlaying() => WaitUntil(() => game.Session.State == GameState.Playing, "start playing");

        /// <summary>Level 1 has the guide hand, which blocks every tap except the indicated move; wrong-tap tests play level 2.</summary>
        const int UnguidedLevel = 1;

        IEnumerator PlayUnguidedLevel()
        {
            Assert.That(game.Levels[UnguidedLevel].Data.guide, Is.False);
            game.StartLevel(UnguidedLevel);
            yield return WaitPlaying();
        }

        Vector2 ScreenPoint(Cell c) => game.Camera.WorldToScreenPoint(new Vector3(c.X + 0.5f, c.Y + 0.5f));

        void Tap(Cell c) => game.TapScreen(ScreenPoint(c));

        Arrow Free() => HintPicker.Pick(game.Session.Board);

        Arrow Blocked() => game.Session.Board.Remaining.First(a => !game.Session.Board.CanEscape(a));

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
                Tap(Free().Head);
                yield return null;
                yield return null;
                yield return null;
                if (game.Session.Board.ArrowsLeft == total - 2) yield return Shot("2_dang_truon");
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(3));
            yield return WaitUntil(() => game.WinPanel.Visible, "win panel");
            Assert.That(game.WinPanel.Rating, Is.EqualTo(GameText.Get(GameText.WinPerfect)), "no heart lost is perfect");
            yield return new WaitForSeconds(0.7f);
            yield return Shot("3_thang");

            game.WinPanel.ContinueButton.onClick.Invoke();
            yield return WaitPlaying();
            Assert.That(game.WinPanel.Visible, Is.False);
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[1].Data.arrows.Length));
        }

        [UnityTest]
        public IEnumerator WrongTaps_CostHearts_ThenLose()
        {
            yield return PlayUnguidedLevel();
            Cell head = Blocked().Head;
            Tap(head);
            Tap(head); // still bouncing: no second heart lost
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
            yield return WaitUntil(() => game.Hud.OverlayVisible, "lose panel");
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo(GameText.Get(GameText.OutOfHeartsTitle)));
            yield return Shot("5_het_tim");

            game.Hud.ActionButton.onClick.Invoke();
            yield return WaitPlaying();
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(3), "replay restores all hearts");
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[UnguidedLevel].Data.arrows.Length));
        }

        [UnityTest]
        public IEnumerator TimeRunsOut_Loses()
        {
            yield return WaitPlaying();
            Time.timeScale = 20;
            yield return WaitUntil(() => game.Session.TimeLeft < 8, "almost out of time");
            yield return Shot("6_gan_het_gio");
            yield return WaitUntil(() => game.Hud.OverlayVisible, "lose panel");
            Assert.That(game.Session.LoseReason, Is.EqualTo(LoseReason.OutOfTime));
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo(GameText.Get(GameText.OutOfTimeTitle)));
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
        public IEnumerator Exit_AsksFirst_ThenLeavesToMenu()
        {
            yield return WaitPlaying();
            game.Hud.ExitButton.onClick.Invoke();
            Assert.That(game.Session.State, Is.EqualTo(GameState.Paused), "the clock stops while asking");
            Assert.That(game.Hud.OverlayTitle, Is.EqualTo(GameText.Get(GameText.ExitTitle)));
            yield return Shot("7b_hoi_thoat");
            game.Hud.ActionButton.onClick.Invoke();
            Assert.That(game.Hud.OverlayVisible, Is.False);
            Assert.That(game.Session.State, Is.EqualTo(GameState.Playing), "Resume keeps playing");

            game.Hud.ExitButton.onClick.Invoke();
            game.Hud.MenuButton.onClick.Invoke();
            yield return null;
            Assert.That(game.Menu.Visible, Is.True);
            Assert.That(game.Session, Is.Null);
        }

        [UnityTest]
        public IEnumerator Menu_PlaysFirstUnwonLevel_AndRemembersIt()
        {
            game.ShowMenu();
            yield return null;
            Assert.That(game.Menu.PlayIndex, Is.EqualTo(0), "fresh start plays level 1");
            yield return Shot("b4_menu_dau");

            game.Menu.PlayButton.onClick.Invoke();
            Assert.That(game.Menu.Visible, Is.False);
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[0].Data.arrows.Length));
            yield return WaitPlaying();
            yield return WinByHints();
            yield return WaitUntil(() => game.WinPanel.Visible, "win panel");
            game.WinPanel.CloseButton.onClick.Invoke();
            yield return null;
            Assert.That(game.Menu.Visible, Is.True);
            Assert.That(game.Session, Is.Null);
            Assert.That(game.Menu.PlayIndex, Is.EqualTo(1), "winning level 1 moves Play to level 2");
            yield return Shot("b4_menu_sau");

            // Reopen the scene as if the game was closed and opened again.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            game = Object.FindFirstObjectByType<GameController>();
            yield return null;
            Assert.That(game.Menu.Visible, Is.True);
            Assert.That(game.Menu.PlayIndex, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Menu_AfterWinningAll_OpensLastLevel()
        {
            foreach (LevelFile level in game.Levels) Progress.MarkWon(level);
            game.ShowMenu();
            yield return new WaitForSeconds(0.5f);
            int last = game.Levels.Count - 1;
            Assert.That(game.Menu.PlayIndex, Is.EqualTo(last));
            yield return Shot("b4_menu_pha_dao");

            game.Menu.PlayButton.onClick.Invoke();
            Assert.That(game.Menu.Visible, Is.False);
            Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(game.Levels[last].Data.arrows.Length));
        }

        /// <summary>The level editor's Play Test button: opens the level in the temp file directly, a win saves no progress, Replay stays on that level.</summary>
        [UnityTest]
        public IEnumerator PlayTest_OpensLevelDirectly_WithoutTouchingProgress()
        {
            LevelData data = game.Levels[2].Data;
            string file = Path.GetFullPath("Temp/ArrowOut/test_playtest.json");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, LevelWriter.ToJson(data));
            UnityEditor.EditorPrefs.SetString(GameController.PlayTestKey, file);
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
                game = Object.FindFirstObjectByType<GameController>();
                game.Camera.targetTexture = screen;
                yield return null;

                Assert.That(game.Menu.Visible, Is.False, "skips the menu");
                Assert.That(UnityEditor.EditorPrefs.HasKey(GameController.PlayTestKey), Is.False, "the key is used only once");
                Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(data.arrows.Length));
                yield return WaitPlaying();
                yield return WinByHints();
                yield return WaitUntil(() => game.WinPanel.Visible, "win panel");
                Assert.That(game.Levels.Any(Progress.IsWon), Is.False, "play test saves no progress");
                Assert.That(GameController.PlayerGold.Gold, Is.Zero, "play test gives no gold");
                Assert.That(game.WinPanel.RewardVisible, Is.False);

                game.WinPanel.ContinueButton.onClick.Invoke(); // Replay
                yield return null;
                Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(data.arrows.Length), "replay is the same test level");
            }
            finally
            {
                UnityEditor.EditorPrefs.DeleteKey(GameController.PlayTestKey);
                File.Delete(file);
            }
        }

        IEnumerator WinByHints()
        {
            while (game.Session.State == GameState.Playing)
            {
                Tap(Free().Head);
                yield return null;
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
        }

        /// <summary>Plays every level in turn with the Next button, without knowing how many there are.</summary>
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
                yield return WaitUntil(() => game.WinPanel.Visible, "win panel");
                bool last = i == game.Levels.Count - 1;
                Assert.That(game.WinPanel.Rating, Is.EqualTo(GameText.Get(last ? GameText.WinAllCleared : GameText.WinPerfect)));
                if (last) yield return Shot("b4_pha_dao");
                else game.WinPanel.ContinueButton.onClick.Invoke();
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

                // Tapping another arrow (even a blocked one) does nothing.
                int arrowsBefore = game.Session.Board.ArrowsLeft;
                foreach (Arrow other in game.Session.Board.Remaining.ToList())
                {
                    if (other == Free()) continue;
                    Tap(other.Head);
                }
                Assert.That(game.Session.Board.ArrowsLeft, Is.EqualTo(arrowsBefore), "while guiding only the indicated move is allowed");
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(3), "a wrong tap while guiding costs no heart");

                game.TapScreen(game.Camera.WorldToScreenPoint(game.Guide.Target));
                Assert.That(game.Session.HeartsLeft, Is.EqualTo(3), "the hand must point at a free arrow");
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
                yield return PlayUnguidedLevel();
                game.Hud.HintButton.onClick.Invoke();
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Hint));
                Tap(Blocked().Head);
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Blocked));
                Tap(Free().Head);
                Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Escape));
                foreach (string name in new[] { Sfx.Click, Sfx.Escape, Sfx.Blocked, Sfx.Hint, Sfx.Freeze, Sfx.Tick, Sfx.Win, Sfx.Lose })
                    Assert.That(Resources.Load<AudioClip>("Audio/" + name), Is.Not.Null, name);

                game.Hud.PauseButton.onClick.Invoke();
                game.Hud.SettingsButton.onClick.Invoke();
                game.SettingsPanel.SoundSwitch.onClick.Invoke();
                Assert.That(Settings.Sound, Is.False);
                game.SettingsPanel.CloseButton.onClick.Invoke();
                Assert.That(game.SettingsPanel.Visible, Is.False);
                Sfx.LastPlayed = null;
                game.Hud.ActionButton.onClick.Invoke();
                Tap(Free().Head);
                Assert.That(Sfx.LastPlayed, Is.Null);
            }
            finally
            {
                Settings.Sound = sound;
            }
        }

        [UnityTest]
        public IEnumerator Music_LoopsEverywhere_AndCanBeTurnedOff()
        {
            bool music = Settings.Music, sound = Settings.Sound;
            try
            {
                Settings.Music = Settings.Sound = true;
                Music.Refresh();
                yield return null;
                Assert.That(Music.IsPlaying, Is.True);
                game.ShowMenu();
                game.Menu.SettingsButton.onClick.Invoke();
                yield return new WaitForSeconds(0.5f);
                yield return Shot("d_cai_dat");
                AssertButtonsApart("settings", game.SettingsPanel.transform);

                game.SettingsPanel.MusicSwitch.onClick.Invoke();
                Assert.That(Settings.Music, Is.False);
                Assert.That(Settings.Sound, Is.True, "turning music off must not turn sound effects off");
                yield return null;
                Assert.That(Music.IsPlaying, Is.False);
                yield return Shot("d_tat_nhac");
                game.SettingsPanel.MusicSwitch.onClick.Invoke();
                yield return null;
                Assert.That(Music.IsPlaying, Is.True);
            }
            finally
            {
                Settings.Music = music;
                Settings.Sound = sound;
                Music.Refresh();
            }
        }

        [UnityTest]
        public IEnumerator HintButton_LightsFreeArrow_UntilItLeaves()
        {
            yield return WaitPlaying();
            int hints = game.Session.HintsLeft;
            Arrow expected = Free();
            game.Hud.HintButton.onClick.Invoke();
            game.Hud.HintButton.onClick.Invoke(); // pressing again before it is used costs nothing
            Assert.That(game.Session.HintsLeft, Is.EqualTo(hints - 1));
            ArrowView view = game.BoardView.ViewOf(expected);
            Assert.That(view.IsHinted, Is.True);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("8_goi_y");

            Tap(expected.Head);
            Assert.That(view.IsHinted, Is.False);
            while (game.Session.HintsLeft > 0)
            {
                game.Hud.HintButton.onClick.Invoke();
                Tap(Free().Head);
            }
            yield return null;
            Assert.That(game.Shop.Visible, Is.False);
            game.Hud.HintButton.onClick.Invoke();
            Assert.That(game.Shop.Visible, Is.True, "out of hints: the button opens the shop");
            game.Shop.Hide();
        }

        [UnityTest]
        public IEnumerator FreezeButton_StopsClock_LocksItself_ThenClockRunsAgain()
        {
            yield return WaitPlaying();
            Button button = game.Hud.FreezeButton;
            Text label = button.transform.Find("Face/Label").GetComponent<Text>();
            Assert.That(button.interactable, Is.True);
            Assert.That(label.text, Is.EqualTo(GameText.Get(GameText.FreezeLabel)));
            var icon = (RectTransform)button.transform.Find("Face/Icon");
            // Measure the text as drawn: the label uses Best Fit, so it may be smaller than preferredWidth.
            Canvas.ForceUpdateCanvases();
            IList<UIVertex> verts = label.cachedTextGenerator.verts;
            Assert.That(verts.Count, Is.GreaterThan(0), "label has not been drawn");
            float textLeft = label.rectTransform.localPosition.x + verts.Min(v => v.position.x) / label.pixelsPerUnit;
            Assert.That(textLeft, Is.GreaterThan(icon.localPosition.x + icon.rect.xMax), "label overlaps the icon");
            Sfx.LastPlayed = null;
            button.onClick.Invoke();
            float before = game.Session.TimeLeft;
            yield return new WaitForSeconds(0.3f);
            Assert.That(game.Session.TimeLeft, Is.EqualTo(before));
            Assert.That(button.interactable, Is.False);
            Assert.That(label.text, Is.EqualTo(GameText.Get(GameText.FreezeCountdown, 10)));
            if (Settings.Sound) Assert.That(Sfx.LastPlayed, Is.EqualTo(Sfx.Freeze));
            yield return Shot("9_dung_gio");

            Time.timeScale = 10;
            yield return WaitUntil(() => !game.Session.IsFrozen, "freeze time over");
            yield return null;
            yield return null;
            Assert.That(game.Session.TimeLeft, Is.LessThan(before));
            Assert.That(label.text, Is.EqualTo(GameText.Get(GameText.FreezeLabel)));
            Assert.That(game.Session.FreezesLeft, Is.Zero, "the player had only 1 freeze");
            Assert.That(button.interactable, Is.True, "out of freezes the button opens the shop");
            yield return Shot("9_het_luot_dung");

            Time.timeScale = 1;
            game.StartLevel(0);
            yield return WaitPlaying();
            yield return null;
            Assert.That(game.Session.FreezesLeft, Is.Zero, "replay does not refill: boosters are the player's, not the level's");
            Assert.That(PlayerPrefs.GetInt(TestBoosterPrefix + "freeze", -1), Is.Zero, "used freeze is saved");

            game.Session.Boosters.Add(Booster.Freeze, 1);
            yield return null;
            button.onClick.Invoke();
            Assert.That(game.Session.IsFrozen, Is.True);
            Assert.That(game.Shop.Visible, Is.False, "with a freeze the button freezes instead of opening the shop");
        }

        [UnityTest]
        public IEnumerator FirstWin_GivesLevelGold_WinningAgainGivesNone()
        {
            int gold = GameConfig.Current.GoldFor(game.Levels[0].Data);
            Assert.That(gold, Is.GreaterThan(0));
            yield return WaitPlaying();
            yield return WinByHints();
            yield return WaitUntil(() => game.WinPanel.Visible, "win panel");
            Assert.That(GameController.PlayerGold.Gold, Is.EqualTo(gold));
            Assert.That(PlayerPrefs.GetInt(TestGoldKey, -1), Is.EqualTo(gold), "gold is saved");
            Assert.That(game.WinPanel.RewardVisible, Is.True);
            Assert.That(game.WinPanel.RewardText, Is.EqualTo(GameText.Get(GameText.WinReward, gold)));
            yield return new WaitForSeconds(1f);
            yield return Shot("e_thuong_vang");
            AssertButtonsApart("win with reward", game.WinPanel.transform);
            Rect reward = ScreenRect(game.WinPanel.RewardTransform);
            Assert.That(reward.yMin, Is.GreaterThan(ScreenRect(game.WinPanel.ContinueButton.transform).yMax), "reward overlaps the button");

            game.StartLevel(0);
            yield return WaitPlaying();
            yield return WinByHints();
            yield return WaitUntil(() => game.WinPanel.Visible, "win panel again");
            Assert.That(GameController.PlayerGold.Gold, Is.EqualTo(gold), "a level already won gives no more gold");
            Assert.That(game.WinPanel.RewardVisible, Is.False);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("e_thang_khong_vang");
        }

        [UnityTest]
        public IEnumerator Shop_FromMenu_SpendsGoldOnBoosters()
        {
            const int start = 130;
            Gold.Reset(start);
            game.ShowMenu();
            yield return null;
            game.Menu.ShopButton.onClick.Invoke();
            ShopPanel shop = game.Shop;
            Assert.That(shop.Visible, Is.True);
            Assert.That(shop.Rows.Select(r => r.Offer), Is.EqualTo(GameConfig.Current.shopOffers));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("f_shop");
            AssertButtonsApart("shop", shop.transform);

            ShopRow pack = shop.Rows.First(r => r.Offer.booster == Booster.Hint && r.Offer.amount > 1);
            int hints = GameController.PlayerBoosters.Hints;
            pack.BuyButton.onClick.Invoke();
            Assert.That(GameController.PlayerGold.Gold, Is.EqualTo(start - pack.Offer.price));
            Assert.That(GameController.PlayerBoosters.Hints, Is.EqualTo(hints + pack.Offer.amount));
            Assert.That(PlayerPrefs.GetInt(TestBoosterPrefix + "hint"), Is.EqualTo(hints + pack.Offer.amount), "boosters are saved");
            Assert.That(PlayerPrefs.GetInt(TestGoldKey), Is.EqualTo(start - pack.Offer.price), "gold is saved");

            int left = GameController.PlayerGold.Gold;
            foreach (ShopRow row in shop.Rows)
                Assert.That(row.BuyButton.interactable, Is.EqualTo(row.Offer.price <= left), $"{row.Offer.booster} x{row.Offer.amount}");
            ShopRow tooDear = shop.Rows.First(r => r.Offer.price > left);
            Assert.That(shop.Buy(tooDear), Is.False);
            Assert.That(GameController.PlayerGold.Gold, Is.EqualTo(left), "not enough gold: nothing changes");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("f_shop_da_mua");

            shop.CloseButton.onClick.Invoke();
            Assert.That(shop.Visible, Is.False);
            Assert.That(game.Menu.Visible, Is.True);
        }

        [UnityTest]
        public IEnumerator EmptyBooster_OpensShop_AndTheClockWaits()
        {
            Boosters.Reset(0, 0);
            Gold.Reset(50);
            yield return PlayUnguidedLevel();
            yield return null;
            yield return Shot("f_het_booster");
            game.Hud.HintButton.onClick.Invoke();
            Assert.That(game.Shop.Visible, Is.True, "no hints left: the button opens the shop");
            Assert.That(game.Session.State, Is.EqualTo(GameState.Paused));
            float time = game.Session.TimeLeft;
            yield return new WaitForSeconds(0.4f);
            Assert.That(game.Session.TimeLeft, Is.EqualTo(time), "the clock waits while shopping");
            yield return Shot("f_shop_trong_man");

            ShopRow one = game.Shop.Rows.First(r => r.Offer.booster == Booster.Hint && r.Offer.amount == 1);
            one.BuyButton.onClick.Invoke();
            game.Shop.CloseButton.onClick.Invoke();
            Assert.That(game.Session.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Session.HintsLeft, Is.EqualTo(1));
            game.Hud.HintButton.onClick.Invoke();
            Assert.That(game.Shop.Visible, Is.False, "with a hint the button gives a hint");
            Assert.That(game.Session.HintsLeft, Is.Zero);

            game.Hud.FreezeButton.onClick.Invoke();
            Assert.That(game.Shop.Visible, Is.True, "no freezes left: the shop opens");
            game.Shop.Hide();
            Assert.That(game.Session.State, Is.EqualTo(GameState.Playing));
        }

        /// <summary>Common screen aspect ratios: every button on screen, none overlapping each other or the board.</summary>
        [UnityTest]
        public IEnumerator Layout_FitsScreen([Values("9x16", "9x20", "3x4")] string ratio)
        {
            Object.Destroy(screen);
            int height = ratio == "9x20" ? 2400 : 1920, width = ratio == "3x4" ? 1440 : 1080;
            screen = new RenderTexture(width, height, 24);
            game.Camera.targetTexture = screen;
            yield return null;
            yield return WaitPlaying();
            yield return null;
            yield return Shot($"c_{ratio}_van");
            AssertButtonsApart("in play");
            Transform panel = game.BoardView.transform.Find("Panel");
            Bounds board = panel.GetComponent<SpriteRenderer>().bounds;
            Assert.That(game.Camera.WorldToScreenPoint(board.max).y,
                Is.LessThan(ScreenRect(GameObject.Find("TipCard").transform).yMin), "board overlaps the tip");
            Assert.That(game.Camera.WorldToScreenPoint(board.min).y,
                Is.GreaterThan(ScreenRect(game.Hud.HintButton.transform).yMax), "board overlaps the hint button");
            Assert.That(game.Camera.WorldToScreenPoint(board.min).y,
                Is.GreaterThan(ScreenRect(game.Hud.FreezeButton.transform).yMax), "board overlaps the freeze button");

            game.Hud.PauseButton.onClick.Invoke();
            yield return new WaitForSeconds(0.5f);
            yield return Shot($"c_{ratio}_dung");
            AssertButtonsApart("paused", game.Hud.ActionButton.transform.parent);
            Transform cover = game.Hud.ActionButton.GetComponentsInParent<Transform>()
                .First(t => t.name == "Overlay").Find("Background");
            Assert.That(cover.GetComponent<Image>().color.a, Is.EqualTo(1), "the board shows through");
            Rect covered = ScreenRect(cover);
            Assert.That(covered.xMin, Is.LessThanOrEqualTo(1));
            Assert.That(covered.yMin, Is.LessThanOrEqualTo(1));
            Assert.That(covered.xMax, Is.GreaterThanOrEqualTo(width - 1));
            Assert.That(covered.yMax, Is.GreaterThanOrEqualTo(height - 1));

            game.ShowMenu();
            yield return null;
            yield return Shot($"c_{ratio}_menu");
            AssertButtonsApart("main screen", game.Menu.transform);
        }

        void AssertButtonsApart(string where, Transform root = null)
        {
            Button[] buttons = (root ? root : game.Hud.transform).GetComponentsInChildren<Button>()
                .Where(InView).ToArray();
            Assert.That(buttons, Is.Not.Empty);
            for (int i = 0; i < buttons.Length; i++)
            {
                Rect a = ScreenRect(buttons[i].transform);
                Assert.That(a.xMin >= 0 && a.yMin >= 0 && a.xMax <= screen.width && a.yMax <= screen.height, Is.True,
                    $"{where}: {buttons[i].name} is off screen");
                for (int k = 0; k < i; k++)
                    Assert.That(a.Overlaps(ScreenRect(buttons[k].transform)), Is.False,
                        $"{where}: {buttons[i].name} overlaps {buttons[k].name}");
            }
        }

        /// <summary>Buttons in a scroll list may be outside the viewport; those do not count.</summary>
        bool InView(Button button)
        {
            var scroll = button.GetComponentInParent<ScrollRect>();
            if (!scroll) return true;
            Rect view = ScreenRect(scroll.viewport), rect = ScreenRect(button.transform);
            return rect.yMin >= view.yMin && rect.yMax <= view.yMax;
        }

        Rect ScreenRect(Transform t)
        {
            var corners = new Vector3[4];
            ((RectTransform)t).GetWorldCorners(corners);
            Vector2 min = game.Camera.WorldToScreenPoint(corners[0]), max = game.Camera.WorldToScreenPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // a is blocked by b; remove b first.
        const string SmallLevel = @"{ ""width"": 5, ""height"": 5, ""timeLimit"": 60, ""arrows"": [
            { ""id"": ""a"", ""x"": 0, ""y"": 1, ""path"": ""RR"", ""color"": ""blue"" },
            { ""id"": ""b"", ""x"": 3, ""y"": 0, ""path"": ""RU"", ""color"": ""red"" } ] }";

        /// <summary>Clears the level and tracks the arrow heads on screen to check they follow the routes the rules computed.</summary>
        [UnityTest]
        public IEnumerator Arrows_FollowTheirRoutes()
        {
            Time.captureDeltaTime = 1 / 60f; // fixed steps so no cell is skipped
            LevelFile file = LevelRepository.Parse("thu", SmallLevel);
            game.StartLevel(file.Data, "Test");
            yield return WaitPlaying();
            yield return Shot("b3_thu_0");

            int hearts = game.Session.HeartsLeft;
            Tap(Blocked().Head);
            Assert.That(game.Session.HeartsLeft, Is.EqualTo(hearts - 1));
            yield return WaitUntil(() => !game.BoardView.AnyMoving, "bounce back");

            int step = 0;
            while (game.Session.State == GameState.Playing)
            {
                Arrow arrow = Free();
                var passed = new HashSet<Cell>();
                ArrowView view = game.BoardView.ViewOf(arrow);
                Tap(arrow.Head);
                step++;
                for (int frame = 0; view; frame++)
                {
                    passed.Add(BoardView.CellAt(view.HeadPosition));
                    if (frame == 14) yield return Shot($"b3_thu_{step}");
                    Assert.That(frame, Is.LessThan(600), "arrow did not leave the board");
                    yield return null;
                }
                Assert.That(arrow.Route, Is.SubsetOf(passed), $"{arrow} took the wrong route");
            }
            Assert.That(game.Session.State, Is.EqualTo(GameState.Won));
        }

        /// <summary>The full path from the device: simulated mouse -> Input System -> board and buttons.</summary>
        [UnityTest]
        public IEnumerator MouseClick_ReachesArrowAndPauseButton()
        {
            yield return WaitPlaying();
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // Real mouse movement midway would take over Pointer.current, so it is disabled for now.
            List<Pointer> real = InputSystem.devices.OfType<Pointer>().Where(p => p.enabled).ToList();
            foreach (Pointer p in real) InputSystem.DisableDevice(p);
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                int before = game.Session.Board.ArrowsLeft;
                yield return Click(mouse, ScreenPoint(Free().Head));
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
