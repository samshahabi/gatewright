using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gatewright.Game
{
    /// <summary>
    /// Leichtes Eindruecken beim Beruehren: skaliert das Ziel kurz auf PressedScale und zurueck.
    /// Meldet gedrueckt oder losgelassen an den Besitzer (fuer den Zustand gedrueckt). Zeit ueber unscaledDeltaTime.
    /// </summary>
    internal sealed class UiPressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        readonly TweenState tween = new TweenState();
        RectTransform target;
        bool pressed;

        /// <summary>Nur wenn true reagiert der Knopf (false bei deaktiviert).</summary>
        public bool Active = true;
        public Action<bool> OnPressedChanged;

        public void Init(RectTransform scaleTarget)
        {
            target = scaleTarget;
            tween.Snap(1f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Active) return;
            SetPressed(true);
        }

        public void OnPointerUp(PointerEventData e)
        {
            SetPressed(false);
        }

        public void OnPointerExit(PointerEventData e)
        {
            SetPressed(false);
        }

        void SetPressed(bool p)
        {
            if (pressed == p) return;
            pressed = p;
            tween.RetargetTo(p ? BuyLogic.PressedScale : 1f, p ? 0.07f : 0.14f, Ease.OutCubic);
            if (OnPressedChanged != null) OnPressedChanged(p);
        }

        void OnDisable()
        {
            pressed = false;
            tween.Snap(1f);
            Apply(1f);
        }

        void Update()
        {
            if (!tween.Running) return;
            Apply(tween.Advance(Time.unscaledDeltaTime));
        }

        void Apply(float s)
        {
            if (target != null) target.localScale = new Vector3(s, s, 1f);
        }
    }
}
