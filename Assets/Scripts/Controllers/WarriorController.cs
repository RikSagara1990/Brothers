using GoldenBoy.FileLogger;
using Zenject;

public class WarriorController : CharacterBaseController
{
    public WarriorModel Model;
    public int Count;

    [Inject]
    public void Construct(
WarriorModel warriorModel,
 int count)
    {
        if (!warriorModel)
        {
            FileLogger.LogError($"Can't Initialize warriorController because missing WarriorModel");
            return;
        }

        Model = warriorModel;
        Count = count;
    }
}
