using static GoldenBoy.Extensions;
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Battle grid", menuName = "ScriptableObject/BattleGrids")]
public class BattleGridModel : ScriptableObject, IUidObject
{
    public const string PathToResources = "BattleGrids";
    [SerializeField] private string _uid;
    [SerializeField] private List<BattleSlot> _slotsLeft = new();
    [SerializeField] private List<BattleSlot> _slotsRight = new();
    [SerializeField] private Texture _backGround;

    public string UID => _uid;
    public List<BattleSlot> SlotLeft => _slotsLeft;
    public List<BattleSlot> SlotRight => _slotsRight;
    public Texture Background => _backGround;
}
