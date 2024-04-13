using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;


public class localization_fontChanger : MonoBehaviour
{
    TMP_Text uiText;
    [Tooltip("Row Index")]
    public int dataIndex = 1;
    private void Awake()
    {
        uiText=GetComponent<TMP_Text>();
        ChangeFont_Text();
    }
    private void OnEnable()
    {
        CVSReader._instance.onLangurageChanged += ChangeFont_Text;
        ChangeFont_Text();
    }
    private void OnDisable()
    {
        CVSReader._instance.onLangurageChanged -= ChangeFont_Text;
    }
    void ChangeFont_Text()
    {
        if (uiText.font != CVSReader._instance.CurrentFont)
        uiText.font = CVSReader._instance.CurrentFont;
        if (uiText.text != CVSReader._instance.GetTextByIndex(dataIndex))
            uiText.text = CVSReader._instance.GetTextByIndex(dataIndex);
    }

}
