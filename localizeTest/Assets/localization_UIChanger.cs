using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;

public class localization_UIChanger : MonoBehaviour
{
    TMP_Text uiText;
    [Tooltip("Row Index")]
    public string uiName;
    public int dataIndex = 1;
    [SerializeField] bool searchDataByName = false;
    private void Awake()
    {
        uiText=GetComponent<TMP_Text>();
        if (searchDataByName)
        {
            SearchDataIndexByName();
        }
        ChangeFont_Text();
    }
    private void OnEnable()
    {
        LocaliztionManager._instance.onLangurageChanged += ChangeFont_Text;
        ChangeFont_Text();
    }
    private void OnDisable()
    {
        LocaliztionManager._instance.onLangurageChanged -= ChangeFont_Text;
    }
    void ChangeFont_Text()
    {
        if (uiText.font != LocaliztionManager._instance.CurrentFont)
        uiText.font = LocaliztionManager._instance.CurrentFont;
        if (uiText.text != LocaliztionManager._instance.GetTextByIndex(dataIndex))
            uiText.text = LocaliztionManager._instance.GetTextByIndex(dataIndex);
    }
    void SearchDataIndexByName()
    {
        foreach (var data in LocaliztionManager._instance.UI_Data.Select((value, index)=>(value,index)))
        {
            if (data.value[0] == uiName)
            {
                dataIndex = data.index;
                break;
            }
        }
    }

}
