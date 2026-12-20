using SurfTour.Config;
using UnityEngine;

namespace SurfTour.UI
{
    public sealed class PauseScreen : ScreenBase
    {
        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0f, 0f, 0f, 0.6f));
            var title = ui.Text(rect, "Title", "PAUSED", 120, DesertPalette.UiGold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 420), new Vector2(900, 160));
            var resume = ui.Button(rect, "Resume", "RESUME", new Vector2(640, 170), DesertPalette.UiPrimary, () => ctx.controller.ResumeRun(), 70);
            UIFactory.Place(resume.rect, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(640, 170));
            var restart = ui.Button(rect, "Restart", "RESTART", new Vector2(640, 150), DesertPalette.UiSecondary, () => ctx.controller.RestartRun(), 60);
            UIFactory.Place(restart.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(640, 150));
            var home = ui.Button(rect, "Home", "HOME", new Vector2(640, 150), DesertPalette.UiSecondary, () => ctx.controller.GoHome(), 60);
            UIFactory.Place(home.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(640, 150));
        }

        public override bool OnBack() { ctx.controller.ResumeRun(); return true; }
    }
}
