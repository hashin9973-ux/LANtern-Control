using System.Collections.ObjectModel;
using System.Net;
using System.Net.NetworkInformation;
using Lantern.App.Services;
using Lantern.App.ViewModels;
using Lantern.Core.Devices;
using Xunit;

namespace Lantern.App.Tests;

public sealed class DeviceListOrderingTests
{
    [Fact]
    public void Order_PrioritizesOnlineThenProtectionThenNameAndStableIdentity()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var phoneA = CreateDevice("AABBCCDDEE01", "Phone", false, true, now);
        var phoneB = CreateDevice("AABBCCDDEE02", "phone", false, true, now);
        var alpha = CreateDevice("AABBCCDDEE03", "Alpha", false, true, now);
        var gateway = CreateDevice("AABBCCDDEE04", "Gateway", true, true, now);
        var offline = CreateDevice("AABBCCDDEE05", "Offline tablet", false, false, now);

        var ordered = DeviceListOrdering.Order([offline, phoneB, gateway, phoneA, alpha]);

        Assert.Equal(
            new[] { alpha, phoneA, phoneB, gateway, offline },
            ordered);
    }

    [Fact]
    public void Synchronize_ReturnsWithoutCollectionNotificationsWhenOrderIsUnchanged()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var first = CreateDevice("AABBCCDDEE01", "Alpha", false, true, now);
        var second = CreateDevice("AABBCCDDEE02", "Beta", false, true, now);
        var devices = new ObservableCollection<DeviceViewModel>([first, second]);
        var notifications = 0;
        devices.CollectionChanged += (_, _) => notifications++;

        var changed = DeviceListOrdering.Synchronize(devices, [first, second]);

        Assert.False(changed);
        Assert.Equal(0, notifications);
        Assert.Same(first, devices[0]);
        Assert.Same(second, devices[1]);
    }

    [Fact]
    public void Synchronize_HandlesReorderInsertAndRemoveWithStableInstances()
    {
        var now = DateTimeOffset.Parse("2027-01-01T12:00:00Z");
        var first = CreateDevice("AABBCCDDEE01", "Alpha", false, true, now);
        var second = CreateDevice("AABBCCDDEE02", "Beta", false, true, now);
        var third = CreateDevice("AABBCCDDEE03", "Gamma", false, true, now);
        var devices = new ObservableCollection<DeviceViewModel>([first, second]);

        var changed = DeviceListOrdering.Synchronize(devices, [third, first]);

        Assert.True(changed);
        Assert.Equal(2, devices.Count);
        Assert.Same(third, devices[0]);
        Assert.Same(first, devices[1]);
        Assert.DoesNotContain(second, devices);
    }

    private static DeviceViewModel CreateDevice(
        string mac,
        string name,
        bool isProtected,
        bool isOnline,
        DateTimeOffset now)
    {
        var snapshot = new DeviceSnapshot(
            PhysicalAddress.Parse(mac),
            IPAddress.Parse($"192.168.31.{Convert.ToInt32(mac[^2..], 16)}"),
            name,
            now,
            now,
            0,
            0);
        var device = new DeviceViewModel(_ => Task.CompletedTask);
        device.Initialize(
            snapshot,
            null,
            isProtected,
            isProtected ? "Protected" : "Online");
        device.SetPresence(isOnline);
        return device;
    }
}
