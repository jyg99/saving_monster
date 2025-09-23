using UnityEngine;
using System;

[Serializable]
public struct ChipData
{
    public int id;
    public string label;
}


[System.Serializable]
public class ChipStyle
{
    public Color selectedText = Color.white;
}
