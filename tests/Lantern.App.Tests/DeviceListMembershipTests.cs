using System.Collections.ObjectModel;
using System.Net;
using System.Net.NetworkInformation;
using Lantern.App.Services;
using Lantern.App.ViewModels;
using Lantern.Core.Devices;
using Xunit;

namespace Lantern.App.Tests;

public sealed class DeviceListMembershipTests
{
    [Fact]
    public void Synchronize_LeavesExistingMembershipUntouchedWhenDesiredOrderDiffers()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var first = CreateDevice("AABBCCDDEE01", "192.168.31.21", "Alpha", now);
        var second = CreateDevice("AABBCCDDEE02", "192.168.31.22", "Beta", now);
        var devices = new ObservableCollection<DeviceViewModel>([first, second]);
        var notifications = 0;
        devices.CollectionChanged += (_, _) => notifications++;

        var changed = DeviceListMembership.Synchronize(devices, [second, first]);

        Assert.False(changed);
        Assert.Equal(0, notifications);
        Assert.Same(first, devices[0]);
        Assert.Same(second, devices[1]);
    }

    [Fact]
    public void Synchronize_RemovesStaleAndDuplicateRowsThenAppendsMissingReferences()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var first = CreateDevice("AABBCCDDEE01", "192.168.31.21", "Alpha", now);
        var stale = CreateDevice("AABBCCDDEE02", "192.168.31.22", "Stale", now);
        var second = CreateDevice("AABBCCDDEE03", "192.168.31.23", "Beta", now);
        var added = CreateDevice("AABBCCDDEE04", "192.168.31.24", "Gamma", now);
        var devices = new ObservableCollection<DeviceViewModel>([first, stale, second, first]);

        var changed = DeviceListMembership.Synchronize(
            devices,
            [second, added, added, first]);

        Assert.True(changed);
        Assert.Equal(new[] { first, second, added }, devices);
        Assert.Same(first, devices[0]);
        Assert.Same(second, devices[1]);
        Assert.Same(added, devices[2]);

        var notifications = 0;
        devices.CollectionChanged += (_, _) => notifications++;
        Assert.False(DeviceListMembership.Synchronize(devices, [added, first, second]));
        Assert.Equal(0, notifications);
        Assert.Equal(new[] { first, second, added }, devices);
    }

    [Fact]
    public void Synchronize_EmptyDesiredMembershipRemovesEveryRowAndIsIdempotent()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var first = CreateDevice("AABBCCDDEE01", "192.168.31.21", "Alpha", now);
        var second = CreateDevice("AABBCCDDEE02", "192.168.31.22", "Beta", now);
        var devices = new ObservableCollection<DeviceViewModel>([first, second]);

        Assert.True(DeviceListMembership.Synchronize(devices, []));
        Assert.Empty(devices);
        Assert.False(DeviceListMembership.Synchronize(devices, []));
    }

    private static DeviceViewModel CreateDevice(
        string mac,
        string ip,
        string name,
        DateTimeOffset now)
    {
        var device = new DeviceViewModel(_ => Task.CompletedTask);
        device.Initialize(
            new DeviceSnapshot(
                PhysicalAddress.Parse(mac),
                IPAddress.Parse(ip),
                name,
                now,
                now,
                0,
                0),
            null,
            false,
            "Online");
        device.SetPresence(true);
        return device;
    }
}
