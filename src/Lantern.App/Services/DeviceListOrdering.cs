using System.Collections;
using System.Collections.ObjectModel;
using Lantern.App.ViewModels;

namespace Lantern.App.Services;

/// <summary>
/// Defines the shared device-list order and applies it to platform-owned collections.
/// </summary>
public static class DeviceListOrdering
{
    public static DeviceViewModelComparer Comparer { get; } = new();

    public static DeviceViewModel[] Order(IEnumerable<DeviceViewModel> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        return devices.OrderBy(device => device, Comparer).ToArray();
    }

    /// <summary>
    /// Synchronizes by stable view-model identity. An already-correct collection is left untouched.
    /// </summary>
    /// <returns>True when the collection was changed.</returns>
    public static bool Synchronize(
        ObservableCollection<DeviceViewModel> collection,
        IReadOnlyList<DeviceViewModel> ordered)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(ordered);

        if (collection.Count == ordered.Count)
        {
            var isAlreadyOrdered = true;
            for (var index = 0; index < ordered.Count; index++)
            {
                if (ReferenceEquals(collection[index], ordered[index]))
                {
                    continue;
                }

                isAlreadyOrdered = false;
                break;
            }

            if (isAlreadyOrdered)
            {
                return false;
            }
        }

        var requiredDevices = new HashSet<DeviceViewModel>(ordered);
        var changed = false;

        for (var index = collection.Count - 1; index >= 0; index--)
        {
            if (requiredDevices.Contains(collection[index]))
            {
                continue;
            }

            collection.RemoveAt(index);
            changed = true;
        }

        for (var targetIndex = 0; targetIndex < ordered.Count; targetIndex++)
        {
            var targetDevice = ordered[targetIndex];
            if (targetIndex < collection.Count &&
                ReferenceEquals(collection[targetIndex], targetDevice))
            {
                continue;
            }

            var currentIndex = FindReference(collection, targetDevice, targetIndex + 1);
            if (currentIndex < 0)
            {
                collection.Insert(targetIndex, targetDevice);
            }
            else
            {
                collection.Move(currentIndex, targetIndex);
            }

            changed = true;
        }

        while (collection.Count > ordered.Count)
        {
            collection.RemoveAt(collection.Count - 1);
            changed = true;
        }

        return changed;
    }

    private static int FindReference(
        IReadOnlyList<DeviceViewModel> collection,
        DeviceViewModel target,
        int startIndex)
    {
        for (var index = startIndex; index < collection.Count; index++)
        {
            if (ReferenceEquals(collection[index], target))
            {
                return index;
            }
        }

        return -1;
    }
}

/// <summary>
/// Sorts live devices first, then applies shared protection and identity tie-breaks.
/// </summary>
public sealed class DeviceViewModelComparer : IComparer<DeviceViewModel>, IComparer
{
    public int Compare(DeviceViewModel? left, DeviceViewModel? right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        var onlineOrder = right.IsOnline.CompareTo(left.IsOnline);
        if (onlineOrder != 0)
        {
            return onlineOrder;
        }

        var protectionOrder = left.IsProtected.CompareTo(right.IsProtected);
        if (protectionOrder != 0)
        {
            return protectionOrder;
        }

        var nameOrder = StringComparer.OrdinalIgnoreCase.Compare(left.DisplayName, right.DisplayName);
        if (nameOrder != 0)
        {
            return nameOrder;
        }

        return StringComparer.OrdinalIgnoreCase.Compare(left.DeviceKey, right.DeviceKey);
    }

    int IComparer.Compare(object? left, object? right)
    {
        if (left is not null && left is not DeviceViewModel)
        {
            throw new ArgumentException("Values must be DeviceViewModel instances.", nameof(left));
        }

        if (right is not null && right is not DeviceViewModel)
        {
            throw new ArgumentException("Values must be DeviceViewModel instances.", nameof(right));
        }

        return Compare((DeviceViewModel?)left, (DeviceViewModel?)right);
    }
}
