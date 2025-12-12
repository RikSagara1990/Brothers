using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemySquadControllerer : SquadController
{
    [Serializable]
    class HeroValue
    {
        public HeroModel HeroModel;
        public int Level;
    }
    [Serializable]
    class WarriorValue
    {
        public HeroModel HeroModel;
        public int Level;
    }
    [SerializeField] private List<HeroValue> heroValues;
    [SerializeField] private List<WarriorValue> warriorValues;

    public override void OnEnable()
    {
        if (heroValues.Count == 0 && warriorValues.Count == 0)
        {
            HideView();
            gameObject.SetActive(false);
            return;
        }

        List<HeroController> heroes = new();
        foreach (HeroValue heroValue in heroValues)
        {
            HeroController heroController = new(mainAnimControllerPool: null, heroValue.HeroModel, settlementController: null )
            foreach()
        }
        Create()
        base.OnEnable();
    }
}
