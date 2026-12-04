using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JournalManager : MonoBehaviour
{
    [SerializeField] private MonoBehaviour cameraController;

    [Header("UI References")]
    [SerializeField] private Button nextBttn;
    [SerializeField] private Button previousBttn;
    [SerializeField] private TMP_Text nextBttnText;
    [SerializeField] private TMP_Text previousBttnText;

    [Header("Pages")]
    [SerializeField] private GameObject defaultPage;          // intro/"cool journal" page
    [SerializeField] private List<GameObject> journalPages;   // pages 1, 2, ... (NOT including defaultPage)

    [Header("Tabs")]
    [SerializeField] private List<GameObject> tabs;
    [SerializeField] private List<Image> tabBttns;
    [SerializeField] private Sprite inactiveTabBG, activeTabBG;

    [Header("Panels")]
    [SerializeField] private GameObject journalPanel;

    [Header("Buttons")]
    [SerializeField] private Button openJournalBttn;
    [SerializeField] private Button closeJournalBttn;

    [Header("Audio")]
    [SerializeField] private AudioClip pageFlip;
    private AudioSource audioSource;

    [Header("Debug / State")]
    public bool hasWatched = false;   // toggle in Inspector for testing

    private int currentPageIndex = 0;

    private Color nextEnabledColor;
    private Color prevEnabledColor;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();

        journalPanel.SetActive(false);

        if (nextBttnText != null) nextEnabledColor = nextBttnText.color;
        if (previousBttnText != null) prevEnabledColor = previousBttnText.color;

        UpdatePageDisplay();
    }

    // Call this from your tape player when the first tape is watched
    public void OnTapeWatched()
    {
        hasWatched = true;
        currentPageIndex = 0;
        UpdatePageDisplay();
    }

    // Optional: for unlocking a specific page (tape 1 -> page 0, tape 2 -> page 1, etc.)
    public void UnlockPage(int pageIndex)
    {
        hasWatched = true;
        currentPageIndex = Mathf.Clamp(pageIndex, 0, Mathf.Max(0, journalPages.Count - 1));
        UpdatePageDisplay();
    }

    public void OpenJournal()
    {
        journalPanel.SetActive(true);
        if (cameraController != null) cameraController.enabled = false;
        UpdatePageDisplay();
    }

    public void CloseJournal()
    {
        journalPanel.SetActive(false);
        if (cameraController != null) cameraController.enabled = true;
    }

    private void SetButtonEnabled(Button btn, TMP_Text label, Color enabledColor, bool enabled)
    {
        btn.interactable = enabled;
        if (label != null)
            label.color = enabled
                ? enabledColor
                : new Color(enabledColor.r, enabledColor.g, enabledColor.b, 0.3f);
    }

    public void SwitchToTab(int tabIndex)
    {
        audioSource.PlayOneShot(pageFlip);

        for (int i = 0; i < tabs.Count; i++)
            tabs[i].SetActive(i == tabIndex);

        for (int i = 0; i < tabBttns.Count; i++)
        {
            tabBttns[i].color = (i == tabIndex)
                ? Color.white
                : new Color(0.7f, 0.7f, 0.7f);
        }
    }

    void Update()
    {
        // live-refresh while journal is open so Inspector toggles take effect
        if (journalPanel != null && journalPanel.activeSelf)
            UpdatePageDisplay();

        if (!hasWatched) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow)) PreviousPage();
        if (Input.GetKeyDown(KeyCode.RightArrow)) NextPage();
    }

    public void NextPage()
    {
        if (!hasWatched) return;
        if (currentPageIndex < journalPages.Count - 1)
        {
            currentPageIndex++;
            UpdatePageDisplay();
            audioSource.PlayOneShot(pageFlip);
        }
    }

    public void PreviousPage()
    {
        if (!hasWatched) return;
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdatePageDisplay();
            audioSource.PlayOneShot(pageFlip);
        }
    }

    private void UpdatePageDisplay()
    {
        // hide everything first
        if (defaultPage != null) defaultPage.SetActive(false);
        foreach (var page in journalPages)
            if (page != null) page.SetActive(false);

        // default state: intro page only, no nav
        if (!hasWatched)
        {
            if (defaultPage != null) defaultPage.SetActive(true);
            SetButtonEnabled(nextBttn, nextBttnText, nextEnabledColor, false);
            SetButtonEnabled(previousBttn, previousBttnText, prevEnabledColor, false);
            return;
        }

        // unlocked state: show current journal page
        if (currentPageIndex >= 0 && currentPageIndex < journalPages.Count)
            journalPages[currentPageIndex].SetActive(true);

        SetButtonEnabled(nextBttn, nextBttnText, nextEnabledColor, currentPageIndex + 1 < journalPages.Count);
        SetButtonEnabled(previousBttn, previousBttnText, prevEnabledColor, currentPageIndex > 0);
    }
}