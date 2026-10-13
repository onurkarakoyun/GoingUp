using DG.Tweening;
using UnityEngine;

namespace Elevator.Core.Utils
{
    public static class TweenAwaitExtensions
    {
        /// <summary>Awaitable that completes when the tween completes or is killed.</summary>
        public static Awaitable AwaitCompletion(this Tween tween)
        {
            var source = new AwaitableCompletionSource();
            if (tween == null || !tween.IsActive())
            {
                source.SetResult();
                return source.Awaitable;
            }

            tween.OnKill(() => source.TrySetResult());
            return source.Awaitable;
        }
    }
}
