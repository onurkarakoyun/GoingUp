using UnityEngine;

namespace Elevator.Core.GameFlow
{
    internal static class CompletedAwaitable
    {
        /// <summary>Returns an Awaitable that is already complete.</summary>
        public static Awaitable Instance()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }
    }
}
