using UnityEngine;
using UnityEngine.Video;
using TMPro;
using System;

public class VHSController : MonoBehaviour
{
    [Header("TV Screen")]
    public Renderer screenRenderer;
    public VideoPlayer videoPlayer;

    [Header("Text Overlays")]
    public TMP_Text statusText;
    public TMP_Text timestampText;
    public TMP_Text dateText;
    public TMP_Text tapeText;

    [Header("Tape Information")]
    public string recordingDate = "NOV.20 2004";

    [Header("Visual Settings")]
    public float normalGrain = 0.04f;
    public float searchGrain = 0.08f;
    public void SetStaticAmount(float amount)
    {
        screenMaterial.SetFloat("_Static", amount);
    }

    private Material screenMaterial;

    void Awake()
    {
        screenMaterial = screenRenderer.material;
    }

    void Start()
    {
        ShowNoTape();
    }

    public void ShowNoTape()
    {
        videoPlayer.Pause();

        statusText.text = "NO TAPE";

        timestampText.gameObject.SetActive(false);
        dateText.gameObject.SetActive(false);
        tapeText.gameObject.SetActive(false);

        SetEffects(0.04f, 0.003f, 0.002f, 0f, 1f);
    }

    public void ShowReady()
    {
        videoPlayer.Pause();

        statusText.text = "STOP";

        timestampText.gameObject.SetActive(true);
        tapeText.gameObject.SetActive(true);
        dateText.gameObject.SetActive(false);

        dateText.text = recordingDate;
        tapeText.text = "TAPE 01";

        SetEffects(0.04f, 0.003f, 0.002f, 0f, 1f);
    }

    public void ShowPlay()
    {
        statusText.text = "PLAY >";

        ShowPlaybackText(true);

        SetEffects(
            normalGrain, 0.003f, 0.002f, 0f, 0f
        );
    }

    public void ShowPause()
    {
        statusText.text = "PAUSE";

        ShowPlaybackText(true);

        SetEffects(
            normalGrain, 0.003f, 0.002f, 0.25f, 0f
        );
    }

    public void ShowFastForward(bool preciseSearch)
    {
        statusText.text = "FF >>";

        ShowSearch(preciseSearch);
    }

    public void ShowRewind(bool preciseSearch)
    {
        statusText.text = "<< REW";

        ShowSearch(preciseSearch);
    }

void ShowSearch(bool preciseSearch)
{
    ShowPlaybackText(preciseSearch);

    if (preciseSearch)
    {
        // 10x precise picture search
        SetEffects(
            searchGrain,
            0.008f,
            0.006f,
            0.8f,
            0f
        );
    }
    else
    {
        // 60x high-speed search
        SetEffects(
            0.12f,
            0.015f,
            0.009f,
            1f,
            0.5f
        );
    }
}

    void ShowPlaybackText(bool showDate)
    {
        timestampText.gameObject.SetActive(true);
        tapeText.gameObject.SetActive(true);
        dateText.gameObject.SetActive(showDate);

        dateText.text = recordingDate;
    }

    public void UpdateTimestamp(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(
            Math.Max(0, seconds)
        );

        timestampText.text =
            $"{(int)time.TotalHours:00}:" +
            $"{time.Minutes:00}:" +
            $"{time.Seconds:00}";
    }

    void SetEffects(
        float grain,
        float bleed,
        float wobble,
        float tracking,
        float staticAmount)
    {
        screenMaterial.SetFloat("_Grain", grain);
        screenMaterial.SetFloat("_Bleed", bleed);
        screenMaterial.SetFloat("_Wobble", wobble);
        screenMaterial.SetFloat("_Tracking", tracking);
        screenMaterial.SetFloat("_Static", staticAmount);
    }

    [Header("Debug")]
public bool testWithKeyboard = true;

void Update()
{
    if (!testWithKeyboard)
        return;

    if (Input.GetKeyDown(KeyCode.Alpha1))
    {
        ShowNoTape();
    }

    if (Input.GetKeyDown(KeyCode.Alpha2))
    {
        ShowReady();
        UpdateTimestamp(0);
    }

    if (Input.GetKeyDown(KeyCode.Alpha3))
    {
        videoPlayer.Play();
        ShowPlay();
    }

    if (Input.GetKeyDown(KeyCode.Alpha4))
    {
        videoPlayer.Pause();
        ShowPause();
    }

    if (Input.GetKeyDown(KeyCode.Alpha5))
    {
        videoPlayer.Play();
        ShowFastForward(true);
    }

    if (Input.GetKeyDown(KeyCode.Alpha6))
    {
        videoPlayer.Play();
        ShowRewind(true);
    }

    if (Input.GetKeyDown(KeyCode.Alpha7))
    {
        videoPlayer.Pause();
        ShowFastForward(false);
    }

    if (Input.GetKeyDown(KeyCode.Alpha8))
    {
        videoPlayer.Pause();
        ShowRewind(false);
    }

    if (Input.GetKeyDown(KeyCode.Alpha9))
    {
        UpdateTimestamp(763);
    }
}
}