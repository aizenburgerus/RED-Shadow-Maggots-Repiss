using System;
using UnityEngine.EventSystems;
using static Facade;

public class CharacterPanelUI : BaseFacePanelUI, IScrollHandler
{
    bool IsInParty => Array.IndexOf(PlayerData.Party, PanelIndex) >= 0;

    public override void InitializeWithIndex(int index)
    {
        base.InitializeWithIndex(index);

        if (index > -1)
        {
            var state = PlayerData.MaggotStates[panelIndex];
            StartCoroutine(LoadMaggot(state, state.GUID));
        }

        if (panelIndex == -1) SetActive(false);
    }

    private void OnEnable()
    {
        partySetup.OnPartyStateChanged += UpdateCharacterPanel;
    }

    private void OnDisable()
    {
        partySetup.OnPartyStateChanged -= UpdateCharacterPanel;
    }

    protected override void TryStartDrag()
    {
        if (IsInParty) return;
        base.TryStartDrag();
    }

    protected override void OnDrop(CharacterPanelSlot slot)
    {
        if (slot && slot.SlotType == CharacterPanelSlot.CharacterSlotType.Party)
        {
            partySetup.SetMaggotAtPartySlot(panelIndex, slot);
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        partySetup.ScrollRoster(eventData);
    }

    public override void OnTap()
    {
        partySetup.TogglePartyStatusForMaggotAtIndex(PanelIndex);
    }

    protected void UpdateCharacterPanel()
    {
        inPartyCG.alpha = IsInParty.ToInt();
    }
}
