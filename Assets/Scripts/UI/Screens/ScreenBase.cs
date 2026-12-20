using SurfTour.Core;
using UnityEngine;

namespace SurfTour.UI
{
    /// <summary>Base for every screen: show/hide with fade, back handling, per-frame Tick from UIRoot (design 15.1).</summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        protected GameContext ctx;
        protected UIFactory ui;
        protected RectTransform rect;
        protected CanvasGroup group;
        /// <summary>Full-bleed background or dim, toggled with the screen.</summary>
        protected GameObject backdrop;

        public bool AwaitingCallback { get; protected set; }
        public bool IsVisible => gameObject.activeSelf;

        public void Build(GameContext context, UIFactory factory, Transform fullBleed)
        {
            ctx = context; ui = factory;
            rect = (RectTransform)transform;
            UIFactory.Stretch(rect);
            group = gameObject.AddComponent<CanvasGroup>();
            BuildContent(fullBleed);
            if (backdrop != null) backdrop.SetActive(false);
            gameObject.SetActive(false);
        }

        protected abstract void BuildContent(Transform fullBleed);

        protected void MakeBackdrop(Transform fullBleed, Color color)
        {
            var img = ui.Image(fullBleed, name + "_Backdrop", color);
            UIFactory.Stretch(img.rectTransform);
            img.raycastTarget = true;
            backdrop = img.gameObject;
        }

        public void Show()
        {
            if (backdrop != null) backdrop.SetActive(true);
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                ctx.uiRoot.Anim.Fade(group, 0f, 1f, 0.15f);
            }
            OnShow();
        }

        public void Hide()
        {
            AwaitingCallback = false;
            if (backdrop != null) backdrop.SetActive(false);
            if (gameObject.activeSelf) { gameObject.SetActive(false); OnHide(); }
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        /// <summary>Android back. Return true when handled.</summary>
        public virtual bool OnBack() => false;

        public virtual void Tick(float udt) { }
    }
}
