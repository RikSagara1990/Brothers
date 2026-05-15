using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class MonoInitialize : MonoBehaviour, IInitializeObject
{
    public abstract UniTask Initialize();
}
