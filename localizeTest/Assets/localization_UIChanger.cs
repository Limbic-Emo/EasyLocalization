using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;

public class localization_UIChanger : MonoBehaviour
{
    enum UITextType
    {
        onlyText,
        withNumber
    }
    TMP_Text uiText;
    [SerializeField] UITextType TextType = UITextType.onlyText;
    [Tooltip("UI Item name")]
    public string UIName;
    [Tooltip("Your Row Index")]
    public int dataIndex = 1;
    [SerializeField] bool searchDataByName = false;
    [Tooltip("Use this input number data!")]
    [SerializeField] float number;
    string textBuff;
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
        //check font is changed
        if (uiText.font != LocaliztionManager._instance.CurrentFont)
        {
            uiText.font = LocaliztionManager._instance.CurrentFont;
        }
        //check text is changed
        if (textBuff != LocaliztionManager._instance.GetTextByIndex(dataIndex))
        {
            switch (TextType)
            {
                case UITextType.onlyText:
                    textBuff = LocaliztionManager._instance.GetTextByIndex(dataIndex);
                    uiText.text = textBuff;
                    break;
                case UITextType.withNumber:
                    textBuff = LocaliztionManager._instance.GetTextByIndex(dataIndex);
                    uiText.text = string.Format(textBuff, number);
                    break;
                default:
                    uiText.text = "Can't not find this TextType:" + TextType;
                    Debug.LogWarning("Can't not find this TextType:"+TextType);
                    break;
            }
        }
    }
    void SearchDataIndexByName()
    {
        foreach (var data in LocaliztionManager._instance.UI_Data.Select((value, index)=>(value,index)))
        {
            if (data.value[0] == UIName)
            {
                dataIndex = data.index;
                break;
            }
        }
    }
}
