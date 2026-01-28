using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Worker", menuName = "ScriptableObject/Worker")]
public class WorkerModel : CharacterModel
{
    public const string PathToResources = "Workers/Models";
    [SerializeField] private SerializedDictionary<Profession, int> _professions;
    public int GetProfessionLevel(Profession profession) => _professions.ContainsKey(profession) ? _professions[profession] : 0;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            WorkerModel workerModel = Resources.Load<WorkerModel>($"{PathToResources}/{uid}");
            if (!workerModel)
                workerModel = EditorMethodsWrapper.CreateObjectInstance<WorkerModel>(uid, PathToResources);

            try
            {
                workerModel._uid = uid;
                workerModel._uidName = (string)row["LUidName"];
                workerModel._rare = ParseEnum<RareType>((string)row["Rare"]);
                workerModel._professions = new();
                foreach (Profession profession in Enum.GetValues(typeof(Profession)))
                {
                    if (profession == Profession.None)
                        continue;
                    workerModel._professions.Add(profession, (int)row[profession.ToString()]);
                }


                EditorUtility.SetDirty(workerModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error WorkerModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }

    public override TypeBySquadTurn GetAttackType()
    {
        return TypeBySquadTurn.Tank;
    }

    public override TypeBySquadTurn GetTypeBySquadTurn()
    {
        return TypeBySquadTurn.Worker;
    }
}
