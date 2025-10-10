using System.Collections.Generic;
using UnityEngine;

public class CustomOccupieNode : MonoBehaviour, IOccupiedNodeObject
{
    [SerializeField] private List<Vector2Int> _localOccupiedGridPositions;
    public List<Vector2Int> GetLocalOccupiedGridPositios()
    {
        //if need you can return new list but it is extra load
        return _localOccupiedGridPositions;
    }

    public Vector3 GetParentPosition()
    {
        return gameObject.transform.position;
    }

    public virtual bool IsInteractable()
    {
        return false;
    }

    public virtual bool IsNodeBlocking()
    {
        return true;
    }

    public virtual bool IsStaticObject()
    {
        return gameObject.isStatic;
    }

    public void SetLocalOccupiedGridPositios(List<Vector2Int> positions)
    {
        _localOccupiedGridPositions = positions;
    }
}
