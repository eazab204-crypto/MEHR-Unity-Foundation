using System;
using System.Reflection;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Package APIs (URP, XR Management, OpenXR) change shape between package versions.
    /// The foundation talks to them through reflection so a version bump can never stop
    /// the project from compiling; a missing API becomes a reported step instead.
    /// </summary>
    public static class ReflectionUtil
    {
        public static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        public static object GetStaticProperty(Type type, string propertyName)
        {
            if (type == null)
            {
                return null;
            }

            PropertyInfo property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            return property != null ? property.GetValue(null, null) : null;
        }

        public static object InvokeStatic(Type type, string methodName, params object[] args)
        {
            if (type == null)
            {
                return null;
            }

            MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
            if (method == null)
            {
                return null;
            }

            return method.Invoke(null, args);
        }

        public static object InvokeInstance(object instance, string methodName, params object[] args)
        {
            if (instance == null)
            {
                return null;
            }

            MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                return null;
            }

            return method.Invoke(instance, args);
        }

        public static bool TrySetStaticProperty(Type type, string propertyName, object value)
        {
            if (type == null)
            {
                return false;
            }

            PropertyInfo property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            if (property == null || !property.CanWrite)
            {
                return false;
            }

            property.SetValue(null, value, null);
            return true;
        }

        public static string DescribeType(Type type)
        {
            return type == null ? "<missing>" : type.AssemblyQualifiedName;
        }
    }
}
