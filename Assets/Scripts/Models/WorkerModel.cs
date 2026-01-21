using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Worker", menuName = "ScriptableObject/Worker")]
public class WorkerModel : ScriptableObject, ICharacterModel
{
    public const string PathToResources = "Workers/Models";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private Sprite _icon;
    [SerializeField] private RareType _rare;
    [SerializeField] private SerializedDictionary<Profession, int> _professions;
    public TypeBySquadTurn TypeBySquadTurn => TypeBySquadTurn.Worker;
    public string UID => _uid;

    #region ICharacter
    public Sprite GetIcon => _icon;
    public string GetUidName => _uidName;
    public RareType GetRareType => _rare;
    public TypeBySquadTurn GetAttackType => TypeBySquadTurn.Tank;
    #endregion ICharacter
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
}
