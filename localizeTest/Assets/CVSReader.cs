using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using TMPro;
using System;

[DefaultExecutionOrder(-10)]
public class CVSReader : MonoBehaviour
{
    static public CVSReader _instance;
    public enum langurageSelect
    {
        en,
        ja
    }

    [SerializeField] TextAsset csvfile;
    string fileName = "localizationTabel";
    [SerializeField] List<string[]> ui_textData = new List<string[]>();
    [SerializeField] langurageSelect langurage = langurageSelect.en;
    public langurageSelect Langurage => langurage;

    public List<TMP_FontAsset> fontAssets = new List<TMP_FontAsset>();
    public TMP_FontAsset CurrentFont { get; private set; }


    public int currentColumn { get; private set; }

    public event Action onLangurageChanged;
    private void Awake()
    {
        _instance = this;
        string filePath = Application.dataPath + "/" + fileName + ".csv";
        //csvfile = Resources.Load("localizationTabel"); // ResoucesÏÂ¤ÎCSVÕi¤ßÞz¤ß

        StreamReader reader = new StreamReader(filePath);

        while (reader.Peek() != -1)
        {
            string line = reader.ReadLine();
            ui_textData.Add(line.Split(','));
        }

        Debug.Log(ui_textData[1][0]);
        reader.Close();
        // onLangurageChanged?.Invoke();
        ChangeLangurage(0);
    }

    public void ChangeLangurage(int index)
    {
        switch (index)
        {
            case 0:
                langurage = langurageSelect.en;
                currentColumn = index + 1;
                ChangeFont(index);
                break;
            case 1:
                langurage = langurageSelect.ja;
                currentColumn = index + 1;
                ChangeFont(index);
                break;
            case 2:
                break;
            default:
                langurage = langurageSelect.en;
                currentColumn = index + 1;
                ChangeFont(index);
                break;
        }
        onLangurageChanged?.Invoke();


    }

    public void ShowText()
    {

        switch (langurage)
        {
            case langurageSelect.en:
                Debug.Log(ui_textData[1][2]);
                break;
            case langurageSelect.ja:
                Debug.Log(ui_textData[1][1]);
                break;
            default:
                break;
        }

    }

    void ChangeFont(int index)
    {
        if (CurrentFont == null || CurrentFont != fontAssets[index])
        {
            CurrentFont = fontAssets[index];
        }
    }
    public string GetTextByIndex(int RowIndex)
    {
        try
        {
            return ui_textData[RowIndex][currentColumn];
        }
        catch (Exception)
        {

            return "Can't find the text data!";
        }


    }
}
