using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Character", menuName = "ScriptableObject/Characters")]
public class CharacterModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "Characters/Models";

    [SerializeField] protected string _uid;
    [SerializeField] protected string _uidName;
    [SerializeField] protected Sprite _icon;
    [SerializeField] protected RareType _rare;
    [Header("Battle stats")]
    [SerializeField] private CharacterClass _class;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [Header("Profession stats")]
    [SerializeField] private SerializedDictionary<Profession, int> _professions;

    public int GetBaseAttack => _baseAttack;
    public int GetBaseDef => _baseDef;
    public int GetBaseHp => _baseHp;
    public int GetBaseWeight => 0;
    public CharacterClass GetClass => _class;
    public int GetProfessionLevel(Profession profession) => _professions != null && _professions.ContainsKey(profession) ? _professions[profession] : 0;
    public string UID => _uid;
    public Sprite GetIcon => _icon;
    public string GetUidName => _uidName;
    public RareType GetRareType => _rare;
    public TypeBySquadTurn GetAttackType() => TypeBySquadTurn.Tank;
    public TypeBySquadTurn GetTypeBySquadTurn() => TypeBySquadTurn.Hero;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        foreach (Dictionary<string, object> row in data)
        {
            string uid = (string)row["Uid"];
            if (string.IsNullOrEmpty(uid))
                continue;

            CharacterModel characterModel = Resources.Load<CharacterModel>($"{PathToResources}/{uid}");
            if (!characterModel)
                characterModel = EditorMethodsWrapper.CreateObjectInstance<CharacterModel>(uid, PathToResources);

            try
            {
                characterModel._uid = uid;
                characterModel._uidName = (string)row["LUidName"];
                characterModel._rare = ParseEnum<RareType>((string)row["Rare"]);
                characterModel._class = ParseEnum<CharacterClass>((string)row["Class"]);
                characterModel._baseAttack = (int)row["Atk"];
                characterModel._baseDef = (int)row["Def"];
                characterModel._baseHp = (int)row["Hp"];
                characterModel._professions = new();
                foreach (Profession profession in Enum.GetValues(typeof(Profession)))
                {
                    if (profession == Profession.None)
                        continue;

                    int value = (int)row[profession.ToString()];
                    if(value > 0)
                    characterModel._professions.Add(profession, value);
                }

                EditorUtility.SetDirty(characterModel);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error HeroModel parse with UID {uid}: {e.Message}");
            }
        }
#endif
    }
}
