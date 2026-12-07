using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EchoProgressData
{
    // 玩家已经获得的全部残响ID
    public List<string> ownedEchoIds =
        new List<string>();

    // 当前装备的残响ID
    // 后续装备系统使用
    public List<string> equippedEchoIds =
        new List<string>();

    // 残响抽取历史与保底状态
    public EchoDrawState drawState =
        new EchoDrawState();

    // 当前等待玩家选择的奖励等级
    // 0表示没有正在处理的奖励
    public int pendingSelectionLevel;

    // 已经生成但尚未选择的残响候选
    public List<string> pendingChoiceIds =
        new List<string>();

    // 创建独立副本，防止修改原始数据
    public EchoProgressData Clone()
    {
        string json = JsonUtility.ToJson(this);

        return JsonUtility.FromJson
            <EchoProgressData>(json);
    }

    // 清除已经完成的选择
    public void ClearPendingSelection()
    {
        pendingSelectionLevel = 0;
        pendingChoiceIds.Clear();
    }

    // 检查是否拥有指定残响
    public bool OwnsEcho(string echoId)
    {
        return ownedEchoIds.Contains(echoId);
    }
}