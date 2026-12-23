using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover and click sounds for a button.
public class UiSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
{
    private Button button;
    private string clickSound;

    public static void Add(Button target, string click = "ui_click")
    {
        UiSound sound = target.gameObject.AddComponent<UiSound>();
        sound.button = target;
        sound.clickSound = click;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.interactable)
        {
            GameAudio.Play("ui_hover", 0.6f);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Click();
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        Click();
    }

    // Locked buttons answer with an error sound.
    private void Click()
    {
        GameAudio.Play(button.interactable ? clickSound : "invalid");
    }
}
