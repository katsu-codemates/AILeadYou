using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// シナリオ設定を管理するScriptableObject
[CreateAssetMenu(fileName = "ScenarioConfig", menuName = "Novel Game/Scenario Config")]
public class ScenarioConfig : ScriptableObject
{
    [SerializeField] private ScenarioNode[] scenarios = null;
    
    public ScenarioNode GetScenarioNode(string scenarioId)
    {
        if (scenarios == null) return null;
        foreach (var node in scenarios)
        {
            if (node.scenarioId == scenarioId)
                return node;
        }
        return null;
    }
}

