using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattleUiManager : MonoBehaviour
{
    [SerializeField] Button _ActionButton;
    [SerializeField] YoyoAnimation _currentCharacterHint;
    [SerializeField] List<CharacterBattlePanel> _characterBattlePanels;
}
