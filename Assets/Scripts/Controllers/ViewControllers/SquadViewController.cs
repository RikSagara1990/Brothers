using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class SquadViewController : MovingViewController
{
    private const float _characterPositionsXDistance = 1f;
    private const float _characterPositionsZDistance = 1f;
    private const int _charactersMaxCountForType = 5;
    [SerializeField] int _health;
    [SerializeField] int _attack;

    [SerializeField] List<CharacterViewController> _temporarilyCharactersForSet;
    private Dictionary<CharacterViewController, Vector3> _charactersLocalPositions = new();

    private void OnEnable()
    {
        if (_temporarilyCharactersForSet != null)
            Create(_temporarilyCharactersForSet);

        if (_testPath)
            StartCoroutine(SetPathFromLineRender(_testPath));
    }

    private void Create(List<CharacterViewController> characters)
    {
        Dictionary<CharacterViewController.TypeBySquadTurn, List<CharacterViewController>> _characters = new();
        foreach (CharacterViewController character in characters)
        {
            CharacterViewController.TypeBySquadTurn type = character.CharacterType;
            if (_characters.ContainsKey(type))
                _characters[type].Add(character);
            else
                _characters.Add(type, new List<CharacterViewController>() { character });
        }
        SetPositions(_characters);
    }

    private void SetPositions(Dictionary<CharacterViewController.TypeBySquadTurn, List<CharacterViewController>> CharactersByType)
    {
        int currentRow = 0;
        _charactersLocalPositions.Clear();
        foreach (CharacterViewController.TypeBySquadTurn type in Enum.GetValues(typeof(CharacterViewController.TypeBySquadTurn)))
        {
            if (!CharactersByType.ContainsKey(type))
                continue;

            List<CharacterViewController> characters = CharactersByType[type];
            int charactersCount = characters.Count > _charactersMaxCountForType ? _charactersMaxCountForType : characters.Count;
            bool even = charactersCount % 2 == 0;
            float xPos = even ? _characterPositionsXDistance / 2 : 0 - (math.floor(charactersCount / 2) * _characterPositionsXDistance);
            Vector3 startPos = new Vector3(xPos, 0, 0 - (currentRow * _characterPositionsZDistance));

            for (int i = 0; i < _charactersMaxCountForType && i < characters.Count; i++)
            {
                bool active = i < _charactersMaxCountForType;
                characters[i].gameObject.SetActive(active);
                if (active)
                {
                    Vector3 pos = new Vector3(startPos.x + i * _characterPositionsXDistance, startPos.y, startPos.z);
                    _charactersLocalPositions.Add(characters[i], pos);
                    characters[i].SetSquad(this);

                    int indexPosGo = _charactersLocalPositions.Count - 1;
                }
            }
            currentRow++;
        }
    }

    public Vector3 GetCharacterPosition(CharacterViewController characterViewController)
    {
        if (!_charactersLocalPositions.ContainsKey(characterViewController))
            return Vector3.zero;
  
        return transform.position + transform.rotation *_charactersLocalPositions[characterViewController];
    }

    protected override void RotationCoroutine(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        base.LookTo(direction);

        float angle = Quaternion.Angle(startRotation, targetRotation);
        if (angle > 90) //set mirror position;
        {
            Dictionary<CharacterViewController, Vector3> newPositions = new Dictionary<CharacterViewController, Vector3>();
            foreach (CharacterViewController key in _charactersLocalPositions.Keys)
            {
                Vector3 oldPos = _charactersLocalPositions[key];
                Vector3 newPos = new Vector3(-oldPos.x, oldPos.y, oldPos.z);
                newPositions[key] = newPos;
            }
            _charactersLocalPositions = newPositions;
        }
    }
}
