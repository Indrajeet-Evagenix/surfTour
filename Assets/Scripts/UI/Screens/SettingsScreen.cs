using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    public sealed class SettingsScreen : ScreenBase
    {
        UIButton sound, music, haptics;

        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0.12f, 0.07f, 0.04f, 0.9f));
            var title = ui.Text(rect, "Title", "SETTINGS", 100, DesertPalette.UiGold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(800, 120));
            var back = ui.Button(rect, "Back", "BACK", new Vector2(200, 110), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Main), 44);
            UIFactory.Place(back.rect, new Vector2(0f, 1f), new Vector2(130, -110), new Vector2(200, 110));

            sound = Row("SOUND", 300, ToggleSound);
            music = Row("MUSIC", 100, ToggleMusic);
            haptics = Row("HAPTICS", -100, ToggleHaptics);

            var version = ui.Text(rect, "Version", "VERSION " + Application.version, 36, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
            UIFactory.Place(version.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(800, 60));
        }

        UIButton Row(string label, float y, UnityEngine.Events.UnityAction onClick)
        {
            var t = ui.Text(rect, label, label, 64, Color.white, TextAnchor.MiddleLeft);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-180, y), new Vector2(500, 120));
            var b = ui.Button(rect, label + "Toggle", "ON", new Vector2(240, 120), DesertPalette.UiPrimary, onClick, 54);
            UIFactory.Place(b.rect, new Vector2(0.5f, 0.5f), new Vector2(260, y), new Vector2(240, 120));
            return b;
        }

        static void Paint(UIButton b, bool on)
        {
            b.SetLabel(on ? "ON" : "OFF");
            b.image.color = on ? (Color)DesertPalette.UiPrimary : new Color(0.35f, 0.3f, 0.28f, 1f);
        }

        protected override void OnShow() { Refresh(); }

        void Refresh()
        {
            var s = ctx.save.Data.settings;
            Paint(sound, s.sound); Paint(music, s.music); Paint(haptics, s.haptics);
        }

        void ToggleSound()
        {
            var s = ctx.save.Data.settings; s.sound = !s.sound;
            ctx.audio.SetSound(s.sound); Save();
        }

        void ToggleMusic()
        {
            var s = ctx.save.Data.settings; s.music = !s.music;
            ctx.audio.SetMusic(s.music); Save();
        }

        void ToggleHaptics()
        {
            var s = ctx.save.Data.settings; s.haptics = !s.haptics; Save();
        }

        void Save() { ctx.save.MarkDirty(); ctx.save.SaveNow(); Refresh(); }

        public override bool OnBack() { ctx.uiRoot.ShowMenuSub(MenuSub.Main); return true; }
    }
}
