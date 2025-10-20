using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Hero", menuName = "ScriptableObject/Hero")]
public class HeroModel : ScriptableObject, ICharacterModel
{
    public const string PathToResources = "Heroes/Models";
    [SerializeField] private string _uid;
    [SerializeField] private string _uidName;
    [SerializeField] private Sprite _icon;
    [SerializeField] private RareType _rare;
    [SerializeField] private HeroClass _class;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [SerializeField] private int _squadCount;

    public string UID => _uid;
    public TypeBySquadTurn TypeBySquadTurn => TypeBySquadTurn.Hero;
    public Sprite GetIcon => _icon;
    public string GetUidName => _uidName;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            HeroModel heroModel = Resources.Load<HeroModel>($"{PathToResources}/{uid}");
            if (!heroModel)
                heroModel = EditorMethodsWrapper.CreateObjectInstance<HeroModel>(uid, PathToResources);

            try
            {
                heroModel._uid = uid;
                heroModel._uidName = (string)row["LUidName"];
                heroModel._rare = ParseEnum<RareType>((string)row["Rare"]);
                heroModel._class = ParseEnum<HeroClass>((string)row["Class"]);
                heroModel._baseAttack = (int)row["Atk"];
                heroModel._baseDef = (int)row["Def"];
                heroModel._baseHp = (int)row["Hp"];
                heroModel._squadCount = (int)row["Squad"];

                EditorUtility.SetDirty(heroModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error HeroModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }
}
