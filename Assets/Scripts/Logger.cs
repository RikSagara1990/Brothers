using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Logger
{
    public const string SoundsPrefix = "[Sounds]";
    
    private string m_prefix;
    private bool m_silent;

    private Component m_component;

    private string m_formattedPrefix;

    public Logger(System.Type type, bool silent)
    {
        m_prefix = type.ToString();
        m_silent = silent;

        UpdatePrefix();
    }
    
    public Logger(Component type, string prefix, bool silent)
    {
        m_component = type;
        
        m_prefix = type.GetType().ToString();
        m_prefix += " " + prefix; 
        m_silent = silent;

        UpdatePrefix();
    }
    
    public Logger(Component type, bool silent)
    {
        m_component = type;
        
        m_prefix = type.GetType().ToString();
        m_silent = silent;

        UpdatePrefix();
    }

    private void UpdatePrefix()
    {
        m_formattedPrefix = "[" + m_prefix + "] ";
    }

    public void Log(string message)
    {
        Log(message, m_component);
    }

    public void Log(string message, Object context)
    {
        if (m_silent)
            return;
        
        if (context)
            Debug.Log(m_formattedPrefix + message, context);
        else
            Debug.Log(m_formattedPrefix + message);
    }
    
    public void LogWarning(string message)
    {
        LogWarning(message, m_component);
    }
    
    public void LogWarning(string message, Object context)
    {
        if (m_silent)
            return;
        
        if (context)
            Debug.LogWarning(m_formattedPrefix + message, context);
        else
            Debug.LogWarning(m_formattedPrefix + message);
    }
    
    public void LogError(string message)
    {
        LogError(message, m_component);
    }
    
    public void LogError(string message, Object context)
    {
        if (m_silent)
            return;
        
        if (context)
            Debug.LogError(m_formattedPrefix + message, context);
        else
            Debug.LogError(m_formattedPrefix + message);
    }
}
