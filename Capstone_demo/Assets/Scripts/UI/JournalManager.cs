using System.Collections.Generic;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JournalManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button nextBttn;
    [SerializeField] private Button previousBttn;
    [SerializeField] private TMP_Text nextBttnText;
    [SerializeField] private TMP_Text previousBttnText;
    [SerializeField] private List<GameObject> journalPages;
    [SerializeField] private List<GameObject> tabs;
    [SerializeField] private List<Image> tabBttns;
    [SerializeField] private Sprite inactiveTabBG, activeTabBG;

    [Header("Panels")]
    [SerializeField] private GameObject journalPanel;

    [Header("Buttons")]
    [SerializeField] private Button openJournalBttn;
    [SerializeField] private Button closeJournalBttn;

    private int currentPageIndex = 0;

    private Color nextEnabledColor;
    private Color prevEnabledColor;

    private void Start()
    {
        // start hidden
        journalPanel.SetActive(false);

        //default button text colours:
        if (nextBttnText != null) nextEnabledColor = nextBttnText.color;
        if (previousBttnText != null) prevEnabledColor = previousBttnText.color;

        // Initialize first page
        UpdatePageDisplay();
    }
    public void OpenJournal() { journalPanel.SetActive(true); }
    public void CloseJournal() { journalPanel.SetActive(false); }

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
        //AudioManager.Instance.PlaySFX("SecondaryButton");
        // for content panels
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].SetActive(i == tabIndex);
        }

        //for tab buttons 
        for (int i = 0; i < tabBttns.Count; i++)
        {
            if (i == tabIndex)
            {
                // active: white
                tabBttns[i].color = Color.white;
                //tabBttns[i].sprite = activeTabBG;
            }
            else
            {
                // inactive: grey
                tabBttns[i].color = new Color(0.7f, 0.7f, 0.7f);
                //tabBttns[i].sprite = inactiveTabBG;
            }
        }
    }


    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            PreviousPage();
        }
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            NextPage();
        }
    }

    public void NextPage()
    {
        if (currentPageIndex < journalPages.Count - 1)
        {
            currentPageIndex++;
            UpdatePageDisplay();
            //AudioManager.Instance.PlaySFX("SecondaryButton");
        }
    }

    public void PreviousPage()
    {
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdatePageDisplay();
            //AudioManager.Instance.PlaySFX("SecondaryButton");
        }
    }

    private void UpdatePageDisplay()
    {
        // hide all pages
        foreach (var page in journalPages)
        {
            if (page != null)
                page.SetActive(false);
        }

        // show current page
        if (currentPageIndex >= 0 && currentPageIndex < journalPages.Count)
        {
            journalPages[currentPageIndex].SetActive(true);
        }

        // update button states
        SetButtonEnabled(nextBttn, nextBttnText, nextEnabledColor, currentPageIndex + 1 < journalPages.Count);
        SetButtonEnabled(previousBttn, previousBttnText, prevEnabledColor, currentPageIndex > 0);
    }
}
