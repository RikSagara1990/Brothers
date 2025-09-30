public interface ITerrainNodeObject
{
    public bool IsNodeBlocking();
    public bool IsInteractable();
    public virtual ManagerTerrainGrid.ObstacleLayer Layer => ManagerTerrainGrid.ObstacleLayer.Default;
}
