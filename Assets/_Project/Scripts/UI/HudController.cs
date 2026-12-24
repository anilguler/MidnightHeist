using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD: can, para, skor, anahtar kartı, alarm göstergesi ve ekran mesajı.
/// Hepsi GameEvents ile güncellenir; Update içinde her karede değil, sadece değer değişince.
/// Canvas'a ekle, referansları Inspector'dan ata.
/// </summary>
public class HudController : MonoBehaviour
{
    [Header("Metinler (TextMeshPro)")]
    [SerializeField] TMP_Text healthText;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text messageText;

    [Header("Anahtar kartı ikonu")]
    [SerializeField] GameObject keycardIcon;

    [Header("Alarm göstergesi (Image Type: Filled)")]
    [SerializeField] Image alertFill;
    [SerializeField] Color alertLowColor = Color.yellow;
    [SerializeField] Color alertHighColor = Color.red;

    [Header("Mesaj")]
    [SerializeField] float messageDuration = 2.5f;

    Coroutine messageRoutine;

    void OnEnable()
    {
        GameEvents.HealthChanged += OnHealthChanged;
        GameEvents.CoinsChanged += OnCoinsChanged;
        GameEvents.ScoreChanged += OnScoreChanged;
        GameEvents.KeycardChanged += OnKeycardChanged;
        GameEvents.AlertChanged += OnAlertChanged;
        GameEvents.MessageShown += OnMessageShown;
    }

    void OnDisable()
    {
        GameEvents.HealthChanged -= OnHealthChanged;
        GameEvents.CoinsChanged -= OnCoinsChanged;
        GameEvents.ScoreChanged -= OnScoreChanged;
        GameEvents.KeycardChanged -= OnKeycardChanged;
        GameEvents.AlertChanged -= OnAlertChanged;
        GameEvents.MessageShown -= OnMessageShown;
    }

    void Start()
    {
        if (messageText != null) messageText.text = "";
        if (keycardIcon != null) keycardIcon.SetActive(false);
        OnAlertChanged(0f);
    }

    void OnHealthChanged(int current, int max)
    {
        if (healthText != null) healthText.text = $"HP {current}/{max}";
    }

    void OnCoinsChanged(int coins)
    {
        if (coinsText != null) coinsText.text = $"Coins {coins}";
    }

    void OnScoreChanged(int score)
    {
        if (scoreText != null) scoreText.text = $"Score {score}";
    }

    void OnKeycardChanged(bool hasKeycard)
    {
        if (keycardIcon != null) keycardIcon.SetActive(hasKeycard);
    }

    // Birden çok muhafız aynı fizik adımında alarm değeri yayınlar.
    // Gösterge, o adımdaki en yüksek değeri gösterir (yoksa iki değer arasında titrer).
    float stepAlertMax;
    float stepTime = -1f;

    void OnAlertChanged(float alert01)
    {
        if (Time.fixedTime != stepTime)
        {
            stepTime = Time.fixedTime;
            stepAlertMax = alert01;
        }
        else
        {
            stepAlertMax = Mathf.Max(stepAlertMax, alert01);
        }

        if (alertFill == null) return;
        alertFill.fillAmount = stepAlertMax;
        alertFill.color = Color.Lerp(alertLowColor, alertHighColor, stepAlertMax);
    }

    void OnMessageShown(string message)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(ShowMessage(message));
    }

    IEnumerator ShowMessage(string message)
    {
        messageText.text = message;
        yield return new WaitForSeconds(messageDuration);
        messageText.text = "";
        messageRoutine = null;
    }
}
