using Pickleball.Core;

namespace Pickleball.Core.Tests;

public class InputExitGateTests
{
    [Fact]
    public void FirstPositionOnlySetsTheOrigin()
    {
        var gate = new InputExitGate();
        Assert.False(gate.ShouldExitOnMove(5000, -3000));
    }

    [Fact]
    public void SmallJitterDoesNotExit()
    {
        var gate = new InputExitGate(10);
        gate.ShouldExitOnMove(100, 100);
        Assert.False(gate.ShouldExitOnMove(103, 104));   // 5 px
        Assert.False(gate.ShouldExitOnMove(106, 108));   // exactly 10 px: not past the threshold
    }

    [Fact]
    public void MovementPastTheThresholdExits()
    {
        var gate = new InputExitGate(10);
        gate.ShouldExitOnMove(100, 100);
        Assert.True(gate.ShouldExitOnMove(107, 108));    // ~10.6 px
    }

    [Fact]
    public void DistanceIsMeasuredFromTheFirstPositionNotTheLast()
    {
        var gate = new InputExitGate(10);
        gate.ShouldExitOnMove(0, 0);
        Assert.False(gate.ShouldExitOnMove(6, 0));
        Assert.True(gate.ShouldExitOnMove(12, 0));       // each step is 6 px, the total is 12
    }

    [Fact]
    public void ZeroThresholdExitsOnAnyMovement()
    {
        var gate = new InputExitGate(0);
        gate.ShouldExitOnMove(1, 1);
        Assert.False(gate.ShouldExitOnMove(1, 1));
        Assert.True(gate.ShouldExitOnMove(1, 2));
    }

    [Fact]
    public void NegativeThresholdIsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new InputExitGate(-1));
}
