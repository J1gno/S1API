using System;
using System.Collections.Generic;
using S1API.Internal.Lifecycle;
using UnityEngine.Events;
using UnityEngine.EventSystems;
#if IL2CPPMELON
using NativeAction = Il2CppSystem.Action;
#else
using NativeAction = System.Action;
#endif

namespace S1API.Internal.Abstraction
{
    /// <summary>
    /// Provides the internal implementation for cross-runtime Unity event subscriptions.
    /// </summary>
    [Obsolete("Use S1API.Utils.EventHelper instead. This compatibility type will be hidden from public usage in a future update.")]
    public static class EventHelper
    {
        internal static void AddListener(Action listener, object owner, string eventName, Action<NativeAction> subscribe)
        {
            if (listener == null)
                return;

            var subscriptions = EventSubscriptions.For(owner, create: true)!;
            if (subscriptions.ContainsKey((listener, eventName)))
                return;

            var sceneOwner = owner as UnityEngine.Object;
            NativeAction wrapped = SceneReferences.Relay(listener, sceneOwner);
            subscribe(wrapped);
            subscriptions.Add((listener, eventName), wrapped);
            ForgetOnUnload(subscriptions, listener, eventName, sceneOwner);
        }

        // A listener that was removed and added again by then has a newer record, which stays.
        private static void ForgetOnUnload(Dictionary<(Delegate, string?), object> subscriptions, Delegate listener, string? eventName, UnityEngine.Object? owner)
        {
            var key = new WeakReference<Delegate>(listener);
            var added = new WeakReference(subscriptions[(listener, eventName)]);
            SceneReferences.ReleaseOnUnload(() =>
            {
                if (key.TryGetTarget(out var target)
                    && subscriptions.TryGetValue((target, eventName), out object? current)
                    && ReferenceEquals(current, added.Target))
                    subscriptions.Remove((target, eventName));
            }, owner);
        }

        internal static void RemoveListener(Action listener, object owner, string eventName, Action<NativeAction> unsubscribe)
        {
            if (listener == null)
                return;

            var subscriptions = EventSubscriptions.For(owner, create: false);
            if (subscriptions == null || !subscriptions.TryGetValue((listener, eventName), out object? wrapped))
                return;

            unsubscribe((NativeAction)wrapped);
            subscriptions.Remove((listener, eventName));
        }

        private static bool IsSubscribed(Delegate listener, object unityEvent) =>
            EventSubscriptions.For(unityEvent, create: false)?.ContainsKey((listener, null)) == true;

        /// <summary>
        /// Drops the records of events the game has already destroyed.
        /// </summary>
        internal static void ForgetCollectedEvents() => EventSubscriptions.Sweep();

        /// <summary>
        /// Adds a listener to a Unity event in a Mono and IL2CPP compatible manner.
        /// </summary>
        /// <param name="listener">The callback to subscribe.</param>
        /// <param name="unityEvent">The Unity event to subscribe to.</param>
        public static void AddListener(Action listener, UnityEvent unityEvent)
        {
            if (listener == null || unityEvent == null || IsSubscribed(listener, unityEvent))
                return;

            Subscribe(listener, listener, unityEvent);
        }

        /// <summary>
        /// Adds a listener to an event of a scene object. It is let go once the scene, or the given owner, is gone.
        /// </summary>
        internal static void AddSceneListener(Action listener, UnityEvent unityEvent, UnityEngine.Object? owner = null)
        {
            if (listener == null || unityEvent == null || IsSubscribed(listener, unityEvent))
                return;

            var subscriptions = Subscribe(listener, SceneReferences.Relay(listener, owner), unityEvent);
            ForgetOnUnload(subscriptions, listener, null, owner);
        }

        private static Dictionary<(Delegate, string?), object> Subscribe(Action listener, Action target, UnityEvent unityEvent)
        {
#if IL2CPPMELON
            UnityAction wrapped = target;
#else
            UnityAction wrapped = new UnityAction(target);
#endif
            unityEvent.AddListener(wrapped);
            var subscriptions = EventSubscriptions.For(unityEvent, create: true)!;
            subscriptions.Add((listener, null), wrapped);
            return subscriptions;
        }

        /// <summary>
        /// Removes a listener previously added with <see cref="AddListener(Action, UnityEvent)"/>.
        /// </summary>
        /// <param name="listener">The callback to unsubscribe.</param>
        /// <param name="unityEvent">The Unity event to unsubscribe from.</param>
        public static void RemoveListener(Action listener, UnityEvent unityEvent)
        {
            if (listener == null || unityEvent == null)
                return;

            var subscriptions = EventSubscriptions.For(unityEvent, create: false);
            if (subscriptions == null || !subscriptions.TryGetValue((listener, null), out object? wrappedAction))
                return;

            subscriptions.Remove((listener, null));
            if (wrappedAction is UnityAction unityAction)
                unityEvent.RemoveListener(unityAction);
        }

        /// <summary>
        /// Adds a listener to a generic Unity event in a Mono and IL2CPP compatible manner.
        /// </summary>
        /// <typeparam name="T">The event argument type.</typeparam>
        /// <param name="listener">The callback to subscribe.</param>
        /// <param name="unityEvent">The Unity event to subscribe to.</param>
        public static void AddListener<T>(Action<T> listener, UnityEvent<T> unityEvent)
        {
            if (listener == null || unityEvent == null || IsSubscribed(listener, unityEvent))
                return;

            Subscribe(listener, listener, unityEvent);
        }

        /// <inheritdoc cref="AddSceneListener(Action, UnityEvent, UnityEngine.Object)"/>
        internal static void AddSceneListener<T>(
            Action<T> listener,
            UnityEvent<T> unityEvent,
            UnityEngine.Object? owner = null)
        {
            if (listener == null || unityEvent == null || IsSubscribed(listener, unityEvent))
                return;

            var subscriptions = Subscribe(listener, SceneReferences.Relay(listener, owner), unityEvent);
            ForgetOnUnload(subscriptions, listener, null, owner);
        }

        private static Dictionary<(Delegate, string?), object> Subscribe<T>(Action<T> listener, Action<T> target, UnityEvent<T> unityEvent)
        {
#if IL2CPPMELON
            UnityAction<T> wrapped = target;
#else
            UnityAction<T> wrapped = new UnityAction<T>(target);
#endif
            unityEvent.AddListener(wrapped);
            var subscriptions = EventSubscriptions.For(unityEvent, create: true)!;
            subscriptions.Add((listener, null), wrapped);
            return subscriptions;
        }

        /// <summary>
        /// Removes a listener previously added with <see cref="AddListener{T}(Action{T}, UnityEvent{T})"/>.
        /// </summary>
        /// <typeparam name="T">The event argument type.</typeparam>
        /// <param name="listener">The callback to unsubscribe.</param>
        /// <param name="unityEvent">The Unity event to unsubscribe from.</param>
        public static void RemoveListener<T>(Action<T> listener, UnityEvent<T> unityEvent)
        {
            if (listener == null || unityEvent == null)
                return;

            var subscriptions = EventSubscriptions.For(unityEvent, create: false);
            if (subscriptions == null || !subscriptions.TryGetValue((listener, null), out object? wrappedAction))
                return;

            subscriptions.Remove((listener, null));
            if (wrappedAction is UnityAction<T> unityAction)
                unityEvent.RemoveListener(unityAction);
        }

        /// <summary>
        /// Adds an event-trigger entry whose callback does not need the event data.
        /// </summary>
        /// <param name="trigger">The target event-trigger component.</param>
        /// <param name="eventType">The event type to subscribe to.</param>
        /// <param name="listener">The callback invoked when the event fires.</param>
        public static void AddEventTrigger(
            EventTrigger trigger,
            EventTriggerType eventType,
            Action listener)
        {
            if (trigger == null || listener == null)
                return;

            AddEventTrigger(trigger, eventType, _ => listener());
        }

        /// <summary>
        /// Adds an event-trigger entry whose callback receives the event data.
        /// </summary>
        /// <param name="trigger">The target event-trigger component.</param>
        /// <param name="eventType">The event type to subscribe to.</param>
        /// <param name="listener">The callback invoked with the event data.</param>
        public static void AddEventTrigger(
            EventTrigger trigger,
            EventTriggerType eventType,
            Action<BaseEventData> listener)
        {
            if (trigger == null || listener == null)
                return;

            var entry = new EventTrigger.Entry { eventID = eventType };
            AddSceneListener(listener, entry.callback, trigger);
            trigger.triggers.Add(entry);
        }

        /// <summary>
        /// Removes a matching event-trigger entry and its callback.
        /// </summary>
        /// <param name="trigger">The target event-trigger component.</param>
        /// <param name="eventType">The event type to remove.</param>
        /// <param name="listener">The callback previously supplied when adding the entry.</param>
        public static void RemoveEventTrigger(
            EventTrigger trigger,
            EventTriggerType eventType,
            Action<BaseEventData> listener)
        {
            if (trigger == null || listener == null)
                return;

            for (int i = 0; i < trigger.triggers.Count; i++)
            {
                EventTrigger.Entry entry = trigger.triggers[i];
                if (entry == null || entry.eventID != eventType
                    || !IsSubscribed(listener, entry.callback))
                    continue;

                RemoveListener(listener, entry.callback);
                trigger.triggers.RemoveAt(i);
                return;
            }
        }
    }
}
