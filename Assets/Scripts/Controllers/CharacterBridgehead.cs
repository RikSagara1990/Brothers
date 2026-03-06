using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CharacterBridgehead : MonoBehaviour
{
    [SerializeField] private List<Transform> _characterPositions = new();

    private List<CharacterBaseController> _currentCharacterController = new();

    public bool CanSetCharacter()
    {
        return _currentCharacterController.Count < _characterPositions.Count;
    }

    public void SetCharacter(CharacterBaseController character)
    {
        if (character == null)
            return;


        if (_currentCharacterController.Contains(character))
        {
            character.DisableView();
            return;
        }

        _currentCharacterController.Add(character);
        character.ToMove(_characterPositions[_currentCharacterController.Count - 1].position);
    }

    public void RemoveCharacter(CharacterBaseController character)
    {
        if (!_currentCharacterController.Contains(character))
            return;

        _currentCharacterController.Remove(character);
    }
}
