using NUnit.Framework;
using UnityEngine;

public sealed class DoorAndTargetTests
{
    private GameObject door;
    private GameObject player;
    private Transform hinge;
    private BoxCollider blocker;
    private EpisodeDoorRig rig;
    [SetUp]
    public void SetUp()
    {
        door = new GameObject("Test door");
        hinge = new GameObject("Door hinge").transform;
        hinge.SetParent(door.transform);
        hinge.localRotation = Quaternion.Euler(0, 90, 0);
        blocker = door.AddComponent<BoxCollider>();
        blocker.size = new Vector3(1, 2, .1f);
        rig = new EpisodeDoorRig(door.transform, blocker, null, false);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(door);
        if (player != null)
            Object.DestroyImmediate(player);
    }

    [Test]
    public void Opening_AnimatesAndRemovesBlocker()
    {
        rig.Set(true);
        rig.Tick(.2f);
        Assert.That(Quaternion.Angle(hinge.localRotation, Quaternion.identity), Is.GreaterThan(0));
        Assert.That(blocker.isTrigger, Is.True);
        rig.Tick(2);
        Assert.That(Quaternion.Angle(hinge.localRotation, Quaternion.Euler(0, 90, 0)), Is.LessThan(.01f));
    }

    [Test]
    public void Closing_RestoresCollision()
    {
        rig.Set(true, true);
        rig.Set(false);
        rig.Tick(2);
        Assert.That(rig.Open, Is.False);
        Assert.That(blocker.isTrigger, Is.False);
        Assert.That(Quaternion.Angle(hinge.localRotation, Quaternion.identity), Is.LessThan(.01f));
    }

    [Test]
    public void Door_DoesNotCloseOnPlayer()
    {
        player = new GameObject("Test player");
        var controller = player.AddComponent<CharacterController>();
        Physics.SyncTransforms();
        rig = new EpisodeDoorRig(door.transform, blocker, controller, true);
        rig.Set(false);
        Assert.That(rig.Open, Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void MovingLeafWaitsForPlayerAndResumes(bool opening)
    {
        hinge.localRotation = Quaternion.Euler(0, 90, 0);
        var leaf = hinge.gameObject.AddComponent<BoxCollider>();
        leaf.center = Vector3.right * .5f;
        leaf.size = new Vector3(1, 2, .06f);
        player = new GameObject("Inside sweep");
        var controller = player.AddComponent<CharacterController>();
        controller.radius = .3f;
        player.transform.position = new Vector3(.61f, 0, -.61f);
        Physics.SyncTransforms();
        rig = new EpisodeDoorRig(door.transform, blocker, controller, !opening);
        rig.Set(opening);
        rig.Tick(2);
        float angle = Quaternion.Angle(hinge.localRotation, Quaternion.identity);
        Assert.That(angle, Is.InRange(1f, 89f));
        Physics.SyncTransforms();
        Assert.That(Vector3.Distance(player.transform.position, leaf.ClosestPoint(player.transform.position)),
            Is.GreaterThanOrEqualTo(controller.radius));
        player.transform.position = new Vector3(0, 0, 2);
        rig.Tick(2);
        Assert.That(Quaternion.Angle(hinge.localRotation, Quaternion.identity),
            Is.EqualTo(opening ? 90f : 0f).Within(.01f));
    }

    [Test]
    public void NegativeDelta_DoesNotReverseAnimation()
    {
        rig.Set(true);
        rig.Tick(.2f);
        var previous = hinge.localRotation;
        rig.Tick(-1);
        Assert.That(Quaternion.Angle(previous, hinge.localRotation), Is.LessThan(.01f));
    }

    [TestCase(HouseCleaningKind.Rubbish, .45f)]
    [TestCase(HouseCleaningKind.Dust, 2.1f)]
    [TestCase(HouseCleaningKind.Debris, 1.65f)]
    public void Targets_HaveExpectedWorkTime(HouseCleaningKind kind, float seconds)
    {
        var target = door.AddComponent<HouseCleaningTarget>();
        target.Kind = kind;
        Assert.That(target.WorkSeconds, Is.EqualTo(seconds));
    }

    [Test]
    public void Target_CanBeCollectedOnceAndRestored()
    {
        var target = door.AddComponent<HouseCleaningTarget>();
        target.Collect();
        target.Collect();
        Assert.That(target.Collected, Is.True);
        Assert.That(door.activeSelf, Is.False);
        target.Restore();
        Assert.That(target.Collected, Is.False);
        Assert.That(door.activeSelf, Is.True);
    }
}
