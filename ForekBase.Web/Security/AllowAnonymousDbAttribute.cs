using System;

namespace ForekBase.Web.Security
{
    /// <summary>
    /// Marks a controller or action as publicly accessible (bypasses DB authorization).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class AllowAnonymousDbAttribute : Attribute
    {
    }
}