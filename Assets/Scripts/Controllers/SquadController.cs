using System;
using System.Collections.Generic;
using System.Linq;
using GoldenBoy.Extension;
using GoldenBoy.FileLogger;
using Unity.Mathematics;
using UnityEngine;

public class SquadController : CharacterTaskRunner
{
    [SerializeField] private CharacterAnimControllerPool characterAnimControllerPool;
    public List<HeroController> heroes = new();
    public List<WarriorController> warriors = new();
    private int _health;
    private int _attack;
    private Dictionary<CharacterAnimController, Vector3> _characterViewsLocalPositions = new();

    #region TaskRunner
    public override void SetAction(ActionType actionType)
    {
        foreach (CharacterAnimController characterAnimController in _characterViewsLocalPositions.Keys)
            characterAnimController.SetAction(actionType);
    }

    public override void LookTo(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.LookRotation(direction);

        float angle = Quaternion.Angle(startRotation, targetRotation);
        if (angle > 90) //set mirror position;
        {
            Dictionary<CharacterAnimController, Vector3> newPositions = new Dictionary<CharacterAnimController, Vector3>();
            foreach (CharacterAnimController key in _characterViewsLocalPositions.Keys)
            {
                Vector3 oldPos = _characterViewsLocalPositions[key];
                Vector3 newPos = new Vector3(-oldPos.x, oldPos.y, oldPos.z);
                newPositions[key] = newPos;
            }
            _characterViewsLocalPositions = newPositions;
        }
    }
    protected override void HideView()
    {
        foreach (CharacterAnimController characterAnimController in _characterViewsLocalPositions.Keys)
        {
            characterAnimController.gameObject.SetActive(false);
        }
    }

    public override string GetUID()
    {
        string uids = "";
        foreach (HeroController hero in heroes)
            uids += $"{hero.UID},";
        foreach (WarriorController warriorController in warriors)
            uids += $"{warriorController.UID} : {warriorController.Count},";
        return uids;
    }
    #endregion TaskRunner

    public void OnEnable()
    {
        if (heroes == null || heroes.Count == 0)
        {
            gameObject.SetActive(false);
            FileLogger.LogError($"Can't Initialize SquadController on {this} because missing Heroes");
        }

        Create(heroes, null);
    }

    private void Create(List<HeroController> heroes, List<WarriorController> warriors = null)
    {
        _characterViewsLocalPositions.Clear();
        this.heroes = heroes;
        this.warriors = warriors;
        foreach (HeroController hero in heroes)
        {
            hero.squadController = this;
        }
        
        SetPositions(heroes);
        if (this.warriors != null)
        {
            Dictionary<TypeBySquadTurn, List<WarriorController>> _warriorsByType = new();
            foreach (WarriorController warrior in warriors)
            {
                TypeBySquadTurn type = warrior.TypeBySquadTurn;
                if (_warriorsByType.ContainsKey(type))
                    _warriorsByType[type].Add(warrior);

                else
                    _warriorsByType.Add(type, new List<WarriorController>() { warrior });
            }
            SetPositions(_warriorsByType);
        }
    }

    private void SetPositions(Dictionary<TypeBySquadTurn, List<WarriorController>> warriorsByType)
    {
        int currentRow = 0;
        foreach (TypeBySquadTurn type in Enum.GetValues(typeof(TypeBySquadTurn)))
        {
            if (!warriorsByType.ContainsKey(type) || type == TypeBySquadTurn.Hero)
                continue;

            List<WarriorController> warriors = warriorsByType[type];
            List<int> warriorsViewCount = new();
            foreach (WarriorController warriorController in warriorsByType[type])
                warriorsViewCount.Add(warriorController.Count);
            Extensions.ReduceListProportionally(GameSettings.SquadViewWarriorTheSameTypeCount, warriorsViewCount);
            int warriorsCount = warriorsViewCount.Sum(x => x);
            bool even = warriorsCount % 2 == 0;
            float xPos = even ? GameSettings.SquadLineXDistance / 2 : 0 - (math.floor(warriorsCount / 2) * GameSettings.SquadLineXDistance);
            Vector3 startPos = new Vector3(xPos, 0, 0 - (currentRow * GameSettings.SquadLineZDistance));

            int activeViewCount = 0;
            for (int i = 0; i < warriorsViewCount.Count; i++)
            {
                for (int x = 0; x < warriorsViewCount[i]; x++)
                {
                    CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(warriors[i].CharacterModel);
                    Vector3 pos = new Vector3(startPos.x + ((i + activeViewCount) * GameSettings.SquadLineXDistance), startPos.y, startPos.z);
                    _characterViewsLocalPositions.Add(characterAnimController, pos);
                }
                activeViewCount += warriorsViewCount[i];
            }
            currentRow++;
        }
    }

    private void SetPositions(List<HeroController> heroes)
    {
        bool heroesEvenCount = heroes.Count % 2 == 0;
        float heroesXStartPos = heroesEvenCount ? GameSettings.SquadLineXDistance / 2 : 0 - (math.floor(heroes.Count / 2) * GameSettings.SquadLineXDistance);

        for (int i = 0; i < GameSettings.SquadHeroCount && i < heroes.Count; i++)
        {
            bool active = i < GameSettings.SquadHeroCount;
            if (active)
            {
                heroes[i].GetCharacterViewController().Hide();
                CharacterAnimController characterAnimController = characterAnimControllerPool.GetCharacterAnimController(heroes[i].CharacterModel);
                Vector3 pos = new Vector3(heroesXStartPos + i * GameSettings.SquadLineXDistance, 0, 0);
                _characterViewsLocalPositions.Add(characterAnimController, pos);
            }
        }
    }

    private Vector3 GetCharacterPosition(CharacterAnimController characterAnimController)
    {
        if (!_characterViewsLocalPositions.ContainsKey(characterAnimController))
            return Vector3.zero;

        return transform.position + transform.rotation * _characterViewsLocalPositions[characterAnimController];
    }

    private void FixedUpdate()
    {
        foreach (CharacterAnimController characterLocalPos in _characterViewsLocalPositions.Keys)
        {
            UpdateCharacterPosition(characterLocalPos);
        }
    }

    private void UpdateCharacterPosition(CharacterAnimController characterAnimController)
    {
        Vector3 startPosition = transform.position;
        Vector3 targetPosition = GetCharacterPosition(characterAnimController);

        float distance = Vector3.Distance(transform.position, targetPosition);
        if (distance <= 0.1f)
            return;

        Vector3 direction = (targetPosition - startPosition).normalized;
        characterAnimController.LookTo(direction);
        if (distance > 0.5 && distance < 2)
        {
            float acceleration = Mathf.Clamp(distance * GameSettings.SquadSpeedMultiplier, 1f, 10f);
            float effectiveSpeed = GameSettings.CharacterSpeed * acceleration;

            float t = effectiveSpeed * Time.fixedDeltaTime / Mathf.Max(distance, 0.1f);
            characterAnimController.transform.position = Vector3.Lerp(transform.position, targetPosition, t);
        }
        else
        {
            characterAnimController.transform.position = Vector3.MoveTowards(transform.position, targetPosition, GameSettings.CharacterSpeed * Time.fixedDeltaTime);
        }
    }

    private void OnDisable()
    {
        HideView();
    }
}
