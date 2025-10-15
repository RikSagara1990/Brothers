using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    private List<ITask> _allTask = new();

    public ResourceTask CreateResourceTask(List<Vector3> path, WorkerController worker, ResourceObject resource)
    {
        ResourceTask task = new ResourceTask(path, worker, resource);
        FileLogger.Log($"Create task : {task.GetLogInfo()}");
        AddTask(task);
        return task;
    }

    public void AddTask(ITask task)
    {
        _allTask.Add(task);
    }

    private void Update()
    {
        for (int i = 0; i < _allTask.Count; i++)
        {
            ITask task = _allTask[i];
            if (task.IsFinished())
            {
                _allTask.RemoveAt(i);
                FileLogger.Log($"Finish task : {task.GetLogInfo()}");
                i--;
            }
            else
            {
                task.UpdateTask();
            }
        }
    }
}
