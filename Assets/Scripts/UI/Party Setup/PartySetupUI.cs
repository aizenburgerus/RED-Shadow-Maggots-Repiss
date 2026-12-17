using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Facade;

public class PartySetupUI : BasicSingleton<PartySetupUI>
{
    [SerializeField] OptimizedCanvas canvas;

    [SerializeField] CharacterPanelSlot[] partySlots;
    [SerializeField] CharacterPanelSlot[] enemySlots;

    [SerializeField] PartyPanelUI[] partyPanels;
    [SerializeField] EnemyPanelUI[] enemyPanels;

    [SerializeField] ScrollRect rosterScroll;
    [SerializeField] CharacterPanelSlot rosterSlotPrefab;
    [SerializeField] CharacterPanelUI panelPrefab;

    readonly List<CharacterPanelSlot> rosterSlots = new();

    public Action OnPartyStateChanged;

    [ContextMenu(nameof(Initialize))]
    public void Initialize()
    {
        for (int i = 0; i < PlayerData.Party.Length; i++)
        {
            partySlots[i].InitializeWithOccupant(partyPanels[i], i);
        }

        PopulateRoster();

        for (int i = 0; i < enemyPanels.Length; i++)
        {
            enemySlots[i].InitializeWithOccupant(enemyPanels[i], i);
        }

        OnPartyStateChanged?.Invoke();

        canvas.Show();
        Canvas.ForceUpdateCanvases();
        rosterScroll.StopMovement();
        rosterScroll.verticalNormalizedPosition = 1;
    }

    void PopulateRoster()
    {
        int count = PlayerData.MaggotStates.Count;
        for (int i = rosterSlots.Count - 1; i >= count; i--)
        {
            var slot = rosterSlots[i];
            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
            rosterSlots.RemoveAt(i);
        }

        for (int i = 0; i < count; i++)
        {
            if (i < rosterSlots.Count)
            {
                rosterSlots[i].CharacterPanel.InitializeWithIndex(i);
                continue;
            }

            var slot = Instantiate(rosterSlotPrefab, rosterScroll.content);
            // The slot's EventTrigger would consume wheel events over unloaded cards.
            slot.GetComponent<EventTrigger>().enabled = false;
            slot.SlotType = CharacterPanelSlot.CharacterSlotType.Character;
            var panel = Instantiate(panelPrefab, slot.transform);
            slot.InitializeWithOccupant(panel, i);
            rosterSlots.Add(slot);
        }
    }

    public void ScrollRoster(PointerEventData eventData)
    {
        rosterScroll.OnScroll(eventData);
    }

    public CharacterPanelSlot GetDropSlot(Vector2 screenPosition)
    {
        var slot = FindSlotAt(partySlots, screenPosition);
        return slot ? slot : FindSlotAt(enemySlots, screenPosition);
    }

    static CharacterPanelSlot FindSlotAt(CharacterPanelSlot[] slots, Vector2 screenPosition)
    {
        foreach (var slot in slots)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)slot.transform, screenPosition))
            {
                return slot;
            }
        }

        return null;
    }

    public void TogglePartyStatusForMaggotAtIndex(int index)
    {
        if (index < 0) return;

        var party = PlayerData.Party;
        int currentSlot = Array.IndexOf(party, index);
        if (currentSlot >= 0)
        {
            party[currentSlot] = -1;
        }
        else
        {
            int emptySlot = Array.IndexOf(party, -1);
            if (emptySlot < 0) return;
            party[emptySlot] = index;
        }
        OnPartyStateChanged?.Invoke();
    }

    public void SetMaggotAtPartySlot(int maggot, CharacterPanelSlot slot)
    {
        if (Array.IndexOf(PlayerData.Party, maggot) >= 0) return;

        var partyIndex = slot.CharacterPanel.PanelIndex;
        PlayerData.Party[partyIndex] = maggot;
        OnPartyStateChanged?.Invoke();
    }

    public void SwapMaggotAtPartySlot(CharacterPanelSlot start, CharacterPanelSlot dest)
    {
        var startI = start.CharacterPanel.PanelIndex;
        var destI = dest.CharacterPanel.PanelIndex;
        var temp = PlayerData.Party[destI];
        PlayerData.Party[destI] = PlayerData.Party[startI];
        PlayerData.Party[startI] = temp;
        OnPartyStateChanged?.Invoke();
    }

    public void StartBattle()
    {
        var node = mapSceneManager.NextFightNode;

        battleStateManager.ResetData();

        BattleData.Canteens = PlayerData.Canteens;
        BattleData.PlayerStates = new List<BattleState.PlayerState>();
        for (int i = 0; i < PlayerData.Party.Length; i++)
        {
            if (PlayerData.Party[i] == -1) continue;
            var newState = new BattleState.PlayerState();
            newState.Index = PlayerData.Party[i];
            if (PlayerData.MaggotStates[newState.Index] != null)
            {
                newState.Health = PlayerData.MaggotStates[newState.Index].Health;
            }
            // Cooldown skills by 1 turn because this is what the player would expect to happen
            newState.Cooldowns[0] = Mathf.Max(0, PlayerData.MaggotStates[newState.Index].SkillCoodowns[0] - 1);
            newState.Cooldowns[1] = Mathf.Max(0, PlayerData.MaggotStates[newState.Index].SkillCoodowns[1] - 1);
            BattleData.PlayerStates.Add(newState);
        }

        BattleData.RoomLevel = PlayerData.NodesTravelled - PlayerData.BattlesFought;
        BattleData.UseSpecialCam = new bool[node.waves.Count];

        for (int i = 0; i < node.waves.Count; i++)
        {
            BattleData.UseSpecialCam[i] = node.waves[i].UseSpecialCam;

            BattleData.EnemyWaves.Add(new());
            for (int j = 0; j < node.waves[i].Enemies.Length; j++)
            {
                string guid = "";
                if (node.waves[i].Enemies[j] != null)
                {
                    guid = node.waves[i].Enemies[j].AssetGUID;
                }
                BattleData.EnemyWaves[i].EnemyGUIDs.Add(guid);
            }
        }
        battleStateManager.SaveData();

        mapSceneManager.MoveToBattleScene();
    }
}
