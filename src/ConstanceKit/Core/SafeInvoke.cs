using System;
using System.Reflection;

namespace ConstanceKit.Core;

internal static class SafeInvoke
{
    internal static void All(Delegate? handlers, params object?[] args)
    {
        if (handlers is null)
        {
            return;
        }
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                handler.DynamicInvoke(args);
            }
            catch (Exception ex)
            {
                Log(handler.Method, ex);
            }
        }
    }

    internal static void Log(MethodInfo method, Exception ex)
    {
        string owner = ModRegistry.FindModIdForAssembly(method.DeclaringType?.Assembly)
            ?? method.DeclaringType?.FullName
            ?? "unknown";
        ConstanceKitPlugin.Log?.Error($"Handler '{method.Name}' ({owner}) threw: {ex.Message}");
    }
}
