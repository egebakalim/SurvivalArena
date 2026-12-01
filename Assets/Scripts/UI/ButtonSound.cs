using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class ButtonSound : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    [SerializeField] private ArenaAudio source;
    private Button button;
    private void Awake() => button = GetComponent<Button>();
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Click();
    }
    public void OnSubmit(BaseEventData data) => Click();
    private void Click()
    {
        if (source && button.IsInteractable()) source.Play(ArenaSound.Click);
    }
}
