using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;

public class ServiceRegistry
{   
    private Dictionary<Type, object> _services = new Dictionary<Type, object>();
    
    public void Register<T>(T service) where T : class
    {
        Type type = typeof(T);
        if (_services.ContainsKey(type))
            _services[type] = service;
        else
            _services.Add(type, service);
            
        FileLogger.Log($"Registered: {type.Name}");
    }
    
    public void Unregister<T>() where T : class
    {
        Type type = typeof(T);
        if (_services.ContainsKey(type))
        {
            _services.Remove(type);
            FileLogger.Log($"Unregistered: {type.Name}");
        }
    }
    
    public T Get<T>() where T : class
    {
        Type type = typeof(T);
        if (_services.TryGetValue(type, out var service))
        {
            if (service is UnityEngine.MonoBehaviour mono && mono == null)
            {
                _services.Remove(type);
                return null;
            }
            return (T)service;
        }
        return null;
    }
    
    public bool Has<T>() where T : class
    {
        return Get<T>() != null;
    }
}