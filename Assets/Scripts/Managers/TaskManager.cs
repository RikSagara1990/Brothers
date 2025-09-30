using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    private List<ITask> _allTask = new();

    public ResourceTask CreateResourceTask(List<Vector3> path, WorkerController worker, ResourceObject resource)
    {
        ResourceTask task = new ResourceTask(path, worker, resource);
        AddTask(task);
        return task;
    }

    public void AddTask(ITask task)
    {
        Debug.Log("Add task");

        _allTask.Add(task);
        task.StartTask();
    }

    private void Update()
    {
        for (int i = 0; i < _allTask.Count; i++)
        {
            ITask task = _allTask[i];
            if (task.IsFinished())
            {
                task.Finish();
                _allTask.RemoveAt(i);
                i--;
            }
            else
            {
                task.UpdateTask();
            }
        }
    }
}
