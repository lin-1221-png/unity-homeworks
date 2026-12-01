using UnityEngine;
using System;
using System.Collections.Generic;
// [修改] 删掉了 using Unity.VisualScripting;（这里没用到，留着只会多一个依赖）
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
