using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerUIPopUpManager : MonoBehaviour
{
    [Header("Location")]
    [SerializeField] private string locationName = "Forgotten Dungeon";
    [SerializeField] private AudioClip locationSFX;
    private TextMeshProUGUI locationTitle;
    private Coroutine locationRoutine;

    public void HideLocation()
    {
        if (locationRoutine != null) StopCoroutine(locationRoutine);
        locationRoutine = null;
        if (locationTitle) locationTitle.gameObject.SetActive(false);
    }

    public void ShowLocation()
    {
        HideLocation();
        locationRoutine = StartCoroutine(RevealLocation());
    }

    private IEnumerator RevealLocation()
    {
        yield return null;
        var ui = PlayerUIManager.instance;
        var loading = ui.playerUILoadingScreenManager;
        while (loading && loading.loadingScreen && loading.loadingScreen.activeInHierarchy)
            yield return null;

        if (!locationTitle)
        {
            locationTitle = new GameObject("Location Title", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var rect = locationTitle.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.72f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(1200f, 110f);
            locationTitle.font = bossDefeatedPopUpText.font;
            locationTitle.fontSize = 60f;
            locationTitle.characterSpacing = 5f;
            locationTitle.alignment = TextAlignmentOptions.Center;
            locationTitle.color = new Color(1f, 0.94f, 0.8f);
            locationTitle.raycastTarget = false;
            locationTitle.outlineWidth = 0.12f;
        }

        locationTitle.text = locationName;
        locationTitle.gameObject.SetActive(true);
        ui.PlayUISoundFX(locationSFX);
        for (float t = 0; t < 3.6f; t += Time.unscaledDeltaTime)
        {
            locationTitle.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.45f, (3.6f - t) / 0.8f));
            yield return null;
        }
        locationTitle.gameObject.SetActive(false);
        locationRoutine = null;
    }

    [Header("Message Pop Up")]
    [SerializeField] private GameObject messagePopUpGameObject;
    [SerializeField] private TextMeshProUGUI messagePopUpText;

    [Header("Item Pop Up")]
    [SerializeField] GameObject itemPopUpGameObject;
    [SerializeField] Image itemIcon;
    [SerializeField] TextMeshProUGUI itemName;
    [SerializeField] TextMeshProUGUI itemAmount;

    [Header("You Died Pop Up")]
    [SerializeField] private GameObject youDiedPopUpGameObject;
    [SerializeField] private TextMeshProUGUI youDiedPopUpBackgroundText;
    [SerializeField] private TextMeshProUGUI youDiedPopUpText;
    [SerializeField] private CanvasGroup youDiedPopUpCanvasGroup;

    [Header("Boss Defeated Pop Up")]
    [SerializeField] private GameObject bossDefeatedPopUpGameObject;
    [SerializeField] private TextMeshProUGUI bossDefeatedPopUpBackgroundText;
    [SerializeField] private TextMeshProUGUI bossDefeatedPopUpText;
    [SerializeField] private CanvasGroup bossDefeatedPopUpCanvasGroup;

    [Header("Site Of Grace Activated Pop Up")]
    [SerializeField] private GameObject siteOfGraceActivatedPopUpGameObject;
    [SerializeField] private TextMeshProUGUI siteOfGraceActivatedPopUpBackgroundText;
    [SerializeField] private TextMeshProUGUI siteOfGraceActivatedPopUpText;
    [SerializeField] private CanvasGroup siteOfGraceActivatedPopUpCanvasGroup;

    public void CloseAllPopUps()
    {
        PlayerUIManager.instance.popUpWindowIsOpen = false;

        messagePopUpGameObject.SetActive(false);
        itemPopUpGameObject.SetActive(false);
    }

    public void SendMessagePopUp(string message)
    {
        PlayerUIManager.instance.popUpWindowIsOpen = true;
        messagePopUpText.text = message;
        messagePopUpGameObject.SetActive(true);
    }

    public void SendItemPopUp(Item item, int amount)
    {
        itemAmount.enabled = false;
        itemIcon.sprite = item.itemIcon;
        itemName.text = item.itemName;

        if (amount > 1)
        {
            itemAmount.enabled = true;
            itemAmount.text = "x" + amount.ToString();
        }

        itemPopUpGameObject.SetActive(true);
        PlayerUIManager.instance.popUpWindowIsOpen = true;
    }

    public void SendYouDiedPopUp()
    {
        //实现某些效果 如 咒死

        youDiedPopUpGameObject.SetActive(true);
        youDiedPopUpBackgroundText.characterSpacing = 0;

        //拉伸
        StartCoroutine(StretchPopUpTextOverTime(youDiedPopUpBackgroundText, 8, 8.32f));

        //渐入
        StartCoroutine(FadeInPopUpOverTime(youDiedPopUpCanvasGroup, 5));

        //等待 渐渐淡出
        StartCoroutine(WaitThenFadeOutPopUpOverTime(youDiedPopUpCanvasGroup, 2, 5));

    }

    public void SendBossDefeatedPopUp(string bossDefeatedMessage)
    {
        bossDefeatedPopUpText.text = bossDefeatedMessage;
        bossDefeatedPopUpBackgroundText.text = bossDefeatedMessage;

        //实现某些效果 如 咒死

        bossDefeatedPopUpGameObject.SetActive(true);
        bossDefeatedPopUpBackgroundText.characterSpacing = 0;

        //拉伸
        StartCoroutine(StretchPopUpTextOverTime(bossDefeatedPopUpBackgroundText, 8, 8.32f));

        //渐入
        StartCoroutine(FadeInPopUpOverTime(bossDefeatedPopUpCanvasGroup, 5));

        //等待 渐渐淡出
        StartCoroutine(WaitThenFadeOutPopUpOverTime(bossDefeatedPopUpCanvasGroup, 2, 5));
    }

    public void SendSiteOfGraceActivatedPopUp(string siteOfGraceActivatedMessage)
    {
        siteOfGraceActivatedPopUpText.text = siteOfGraceActivatedMessage;
        siteOfGraceActivatedPopUpBackgroundText.text = siteOfGraceActivatedMessage;

        //实现某些效果 如 咒死

        siteOfGraceActivatedPopUpGameObject.SetActive(true);
        siteOfGraceActivatedPopUpBackgroundText.characterSpacing = 0;

        //拉伸
        StartCoroutine(StretchPopUpTextOverTime(siteOfGraceActivatedPopUpBackgroundText, 8, 8.32f));

        //渐入
        StartCoroutine(FadeInPopUpOverTime(siteOfGraceActivatedPopUpCanvasGroup, 5));

        //等待 渐渐淡出
        StartCoroutine(WaitThenFadeOutPopUpOverTime(siteOfGraceActivatedPopUpCanvasGroup, 2, 5));
    }


    private IEnumerator StretchPopUpTextOverTime(TextMeshProUGUI text, float duration, float stretchAmount)
    {
        if (duration > 0)
        {
            text.characterSpacing = 0;
            float timer = 0;

            yield return null;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                text.characterSpacing = Mathf.Lerp(text.characterSpacing, stretchAmount, duration * (Time.deltaTime / 20));
                yield return null;
            }
        }
    }

    private IEnumerator FadeInPopUpOverTime(CanvasGroup canvas, float duration)
    {
        if (duration > 0)
        {
            canvas.alpha = 0;
            float timer = 0;

            yield return null;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                canvas.alpha = Mathf.Lerp(canvas.alpha, 1, duration * Time.deltaTime);
                yield return null;
            }
        }

        canvas.alpha = 1;
        yield return null;
    }

    private IEnumerator WaitThenFadeOutPopUpOverTime(CanvasGroup canvas, float duration, float delay)
    {
        if (duration > 0)
        {
            while (delay > 0)
            {
                delay -= Time.deltaTime;
                yield return null;
            }

            canvas.alpha = 1;
            float timer = 0;

            yield return null;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                canvas.alpha = Mathf.Lerp(canvas.alpha, 0, duration * Time.deltaTime);
                yield return null;
            }
        }

        canvas.alpha = 0;
        yield return null;
    }

}
