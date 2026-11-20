using System;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomSiege.Towers
{
    // Reject before XRI starts moving the model, rather than correcting it afterwards.
    public sealed class TowerGripInteractable : XRGrabInteractable
    {
        public Func<bool> CanStart;
        public override bool IsSelectableBy(IXRSelectInteractor interactor)
            => base.IsSelectableBy(interactor) && (isSelected || CanStart == null || CanStart());

        public void CancelGrip()
        {
            if (isSelected && interactionManager != null)
                interactionManager.SelectCancel(firstInteractorSelecting, this);
        }
    }
}
