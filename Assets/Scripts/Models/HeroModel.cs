using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Hero", menuName = "ScriptableObject/Hero")]
public class HeroModel : CharacterModel
{
    public const string PathToResources = "Heroes/Models";
    [SerializeField] private HeroClass _class;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [SerializeField] private int _squadCount;
    
    public int GetBaseSquadCount => _squadCount;
    public int GetBaseAttack => _baseAttack;
    public int GetBaseDef => _baseDef;
    public int GetBaseHp => _baseHp;
    public int GetBaseWeight => 0;
    public HeroClass GetClass => _class;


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

    public override TypeBySquadTurn GetAttackType()
    {
        return TypeBySquadTurn.Tank;
    }

    public override TypeBySquadTurn GetTypeBySquadTurn()
    {
        return TypeBySquadTurn.Hero;
    }
}
