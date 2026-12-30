using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BroccoliBunnyStudios.Pools;
using BroccoliBunnyStudios.Utils;
using UnityEngine;

[CreateAssetMenu(fileName = "DWorld", menuName = "Data/DWorld", order = 3)]
public class DWorld : ScriptableObject, IDataImport
{
    private static DWorld s_loadedData;
    private static Dictionary<int, WorldData> s_cachedDataDict;

    [field: SerializeField]
    public List<WorldData> Data { get; private set; }

    public static DWorld GetAllData()
    {
        if (s_loadedData == null)
        {
            // Load and cache results
            s_loadedData = ResourceLoader.Load<DWorld>("data/DWorld.asset", false);

            // Calculate and cache some results
            s_cachedDataDict = new();
            foreach (var worldData in s_loadedData.Data)
            {
#if UNITY_EDITOR
                if (s_cachedDataDict.ContainsKey(worldData.WorldId))
                {
                    Debug.LogError($"Duplicate Id {worldData.WorldId}");
                }
#endif
                s_cachedDataDict[worldData.WorldId] = worldData;
            }
        }

        return s_loadedData;
    }

    public static WorldData? GetDataById(int id)
    {
        if (s_cachedDataDict == null)
        {
            GetAllData();
        }

        return s_cachedDataDict.TryGetValue(id, out var result) ? result : null;
    }

#if UNITY_EDITOR
    public static void ImportData(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        s_loadedData = GetAllData();
        if (s_loadedData == null)
        {
            return;
        }

        var imported = new List<WorldData>();
        var byId = new Dictionary<int, WorldData>();

        // special handling for shape parameter and percentage
        var pattern = @"[{}""]";
        text = text.Replace("\r\n", "\n");      // handle window line break
        text = text.Replace("\n", "|");
        text = Regex.Replace(text, pattern, "");

        // Split data into lines
        var lines = text.Split(new char[] { '\r', '|' }, StringSplitOptions.None);

        for (var i = 0; i < lines.Length; i++)
        {
            // Comment and Header
            if (string.IsNullOrWhiteSpace(lines[i]) || lines[i][0] == '#' || lines[i][0] == '$')
            {
                continue;
            }

            // Split
            var paramList = lines[i].Split('\t');
            if (paramList.Length < 3)
            {
                throw new FormatException($"Invalid DWorld row {i + 1}. Include the ID and level columns.");
            }

            for (var j = 0; j < paramList.Length; j++)
            {
                paramList[j] = paramList[j].Trim();
            }

            // Keep legacy C values. Linked rows are authored entirely in E:O,
            // even when C is blank or its formula only covers E:N.
            var level = paramList[2];
            if (paramList.Length >= 15 && (level.Length == 0 || paramList[14].Length > 0))
            {
                if (!int.TryParse(paramList[4], out var height) || !int.TryParse(paramList[5], out var width))
                {
                    throw new FormatException($"Missing grid dimensions on row {i + 1}.");
                }

                ProjectRuntime.Level.BathLinkSaveData.Parse(paramList[14], height, width);
                level = string.Join(",", paramList, 4, 11);
            }

            if (string.IsNullOrEmpty(level))
            {
                throw new FormatException($"Missing level data on row {i + 1}. Include columns A through O.");
            }

            var worldData = new WorldData
            {
                WorldId = CommonUtil.ConvertToInt32(paramList[1]),
                ParsedLevel = level,
            };
            byId.Add(worldData.WorldId, worldData);
            imported.Add(worldData);
        }

        s_loadedData.Data = imported;
        s_cachedDataDict = byId;
        CommonUtil.SaveScriptableObject(s_loadedData);
    }
#endif
}

[Serializable]
public struct WorldData
{
    [field: SerializeField]
    public int WorldId { get; set; }

    [field: SerializeField]
    public string ParsedLevel { get; set; }
}
