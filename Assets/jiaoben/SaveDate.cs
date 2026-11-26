using UnityEngine;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;
[Serializable]
public class SaveDates
{
    public int id;
    public int count;
}
[Serializable]
public class SaveDatebag 
{
    public int saveVersion = 1;
    public SaveDates[] saveDates;


}
