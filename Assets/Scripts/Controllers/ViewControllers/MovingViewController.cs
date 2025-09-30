using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovingViewController : MonoBehaviour
{
    public static float Speed = 3;
    [SerializeField] protected LineRenderer _testPath;
    private IEnumerator _currentCoroutine;

    protected IEnumerator SetPathFromLineRender(LineRenderer lineRenderer)
    {
        yield return new WaitWhile(() => !ManagerTerrainGrid.IsInizialized);
        List<Vector3> paths = new List<Vector3>();
        int positionCount = lineRenderer.positionCount;
        if (positionCount == 0)
            yield break;

        Vector3[] linePositions = new Vector3[positionCount];
        lineRenderer.GetPositions(linePositions);
        Vector3 teleportPos = ManagerTerrainGrid.Instance.Vector3ToTerrainPos(linePositions[0]);
        bool loopPath = lineRenderer.loop;
        for (int i = 0; i < linePositions.Length - 1; i++)
        {
            List<Vector3> path = ManagerTerrainGrid.Instance.GetPathOnVectors(linePositions[i], linePositions[i + 1], true);
            if (path.Count == 0)
                yield break;

            paths.AddRange(path);
        }

        if (loopPath)
        {
            List<Vector3> path = ManagerTerrainGrid.Instance.GetPathOnVectors(linePositions[linePositions.Length - 1], linePositions[0], true);
            if (path.Count == 0)
                yield break;
            paths.AddRange(path);
        }

        if (paths.Count == 0)
            yield break;

        if (paths == null || paths.Count == 0)
            yield break;

        paths = ManagerTerrainGrid.ToUniteVectorInOneDirection(paths);

        StopMoving();

        TeleportToPosition(teleportPos);
        SetPath(paths, loopPath, true);
    }

    public void SetPath(List<Vector3> path, bool loop = false, bool pauseBetween = false)
    {
        StopMoving();

        _currentCoroutine = PathAnimation(path, loop, pauseBetween);
        StartCoroutine(_currentCoroutine);
    }

    public void StopMoving()
    {
        if (_currentCoroutine != null)
            StopCoroutine(_currentCoroutine);
    }

    public IEnumerator PathAnimation(List<Vector3> path, bool loop = false, bool pauseBetween = false)
    {
        bool isPathCompleted = false;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 startPosition = transform.position;
            Vector3 targetPosition = path[i];

            Vector3 direction = (targetPosition - startPosition).normalized;
            RotationCoroutine(direction);

            float journeyLength = Vector3.Distance(startPosition, targetPosition);
            float startTime = 0f;

            while (Vector3.Distance(transform.position, targetPosition) > 0.1f)
            {
                startTime += Time.fixedDeltaTime;
                float distanceCovered = startTime * Speed;
                float fractionOfJourney = distanceCovered / journeyLength;

                transform.position = Vector3.Lerp(startPosition, targetPosition, fractionOfJourney);
                yield return null;
            }
            transform.position = targetPosition;

            if (!isPathCompleted && pauseBetween)
                yield return new WaitForSeconds(1f);

            if (i == path.Count - 1 && loop)
                i = -1;
        }
    }


    protected virtual void RotationCoroutine(Vector3 direction)
    {
        LookTo(direction);
    }

    protected void LookTo(Vector3 direction)
    {
        transform.rotation = Quaternion.LookRotation(direction);
    }


    protected void TeleportToPosition(Vector3 position)
    {
        gameObject.transform.position = position;
    }
}
