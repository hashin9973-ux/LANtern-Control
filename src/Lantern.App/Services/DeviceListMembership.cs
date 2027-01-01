using System.Collections.ObjectModel;
using Lantern.App.ViewModels;

namespace Lantern.App.Services;

/// <summary>
/// Reconciles a device selector's membership without reordering existing rows.
/// </summary>
public static class DeviceListMembership
{
    /// <summary>
    /// Removes stale/duplicate references and appends missing references in desired order.
    /// Existing retained references keep their relative order.
    /// </summary>
    /// <returns>True when the collection changed.</returns>
    public static bool Synchronize(
        ObservableCollection<DeviceViewModel> collection,
        IReadOnlyList<DeviceViewModel> desired)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(desired);

        var required = new HashSet<DeviceViewModel>(desired);
        var existing = new HashSet<DeviceViewModel>();
        var alreadyMatches = collection.All(device =>
            required.Contains(device) && existing.Add(device));
        if (alreadyMatches && existing.Count == required.Count)
        {
            return false;
        }

        existing.Clear();
        var changed = false;
        for (var index = 0; index < collection.Count;)
        {
            var device = collection[index];
            if (!required.Contains(device) || !existing.Add(device))
            {
                collection.RemoveAt(index);
                changed = true;
                continue;
            }

            index++;
        }

        foreach (var device in desired)
        {
            if (existing.Add(device))
            {
                collection.Add(device);
                changed = true;
            }
        }

        return changed;
    }
}
