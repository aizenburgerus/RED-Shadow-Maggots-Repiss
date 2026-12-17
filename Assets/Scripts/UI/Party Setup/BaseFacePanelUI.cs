using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using static Facade;

public abstract class BaseFacePanelUI : MonoBehaviour
{
    [SerializeField] FacePanelShared shared;

    float DragThreshold => Mathf.Max(shared.MinDragDistance, EventSystem.current.pixelDragThreshold);
    protected float minHoldTime => shared.MinHoldTime;
    protected float holdTime;

    protected OptimizedCanvas canvas => shared.Canvas;
    protected new Collider2D collider => shared.Collider;
    public void SetActive(bool active)
    {
        canvas.SetActive(active);
        collider.enabled = active;
    }

    protected CharacterPanelSlot parentSlot;

    protected Image profileGraphic => shared.ProfileGraphic;
    protected Image classGraphic => shared.ClassGraphic;
    protected Image healthBar => shared.HealthBar;

    protected CanvasGroup inPartyCG => shared.InPartyCG;

    bool pointerDown;
    bool dragging;
    Vector3 pressPosition;
    Vector3 dragOffset;

    protected int panelIndex;
    public int PanelIndex => panelIndex;

    public virtual void InitializeWithIndex(int index)
    {
        panelIndex = index;
    }

    protected virtual void Update()
    {
        if (!pointerDown) return;

        var mousePosition = Input.mousePosition;
        if (!dragging && Vector3.Distance(mousePosition, pressPosition) >= DragThreshold)
        {
            TryStartDrag();
        }
        if (dragging) transform.position = mousePosition + dragOffset;
        holdTime += Time.deltaTime;
    }

    protected virtual void TryStartDrag()
    {
        dragging = true;
        transform.SetParent(partySetup.transform, true);
        transform.SetAsLastSibling();
    }

    protected virtual IEnumerator LoadMaggot(PlayerSave.MaggotState state, string GUID)
    {
        var op = Addressables.LoadAssetAsync<CharacterObject>(GUID);
        yield return op;
        gachaSystem.TryAddLoadedMaggot(op);
        healthBar.fillAmount = state.Health / (float)op.Result.GetMaxHealth(op.Result.GetLevelFromExp(state.Exp), false);
        profileGraphic.sprite = op.Result.headshotSprite;
        classGraphic.sprite = index.GetClassIcon(op.Result.characterClass);
        SetActive(true);
    }

    public void CopyTo(BaseFacePanelUI other)
    {
        other.profileGraphic.sprite = profileGraphic.sprite;
        other.healthBar.fillAmount = healthBar.fillAmount;
        other.panelIndex = panelIndex;
    }

    public void SetParentSlot(CharacterPanelSlot slot)
    {
        transform.SetParent(slot.transform);
        parentSlot = slot;
    }

    public void PointerDown()
    {
        pointerDown = true;
        dragging = false;
        pressPosition = Input.mousePosition;
        dragOffset = transform.position - pressPosition;
        holdTime = 0;
    }

    protected virtual void OnDrop(CharacterPanelSlot slot) { }

    public virtual void OnTap() { }

    public void PointerUp()
    {
        if (!pointerDown) return;
        pointerDown = false;

        if (dragging)
        {
            transform.SetParent(parentSlot.transform, false);
            ((RectTransform)transform).anchoredPosition = Vector2.zero;
            dragging = false;
            OnDrop(partySetup.GetDropSlot(Input.mousePosition));
        }
        else if (holdTime < minHoldTime && Vector3.Distance(Input.mousePosition, pressPosition) < DragThreshold)
        {
            OnTap();
        }
    }
}
