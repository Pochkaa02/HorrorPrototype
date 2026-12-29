using System;
using NUnit.Framework;

public sealed class CleaningProgressTests
{
    [TestCase(.5f, 2f, .25f)]
    [TestCase(3f, 2f, 1f)]
    [TestCase(-1f, 2f, 0f)]
    public void Advance_RespectsDuration(float seconds, float duration, float expected)
    {
        var work = new CleaningProgress();
        work.Advance(seconds, duration);
        Assert.That(work.Fraction(duration), Is.EqualTo(expected).Within(.0001f));
    }

    [Test]
    public void Reset_DiscardsPartialWork()
    {
        var work = new CleaningProgress();
        work.Advance(.8f, 2f);
        work.Reset();
        Assert.That(work.ElapsedSeconds, Is.Zero);
    }

    [TestCase(30)]
    [TestCase(60)]
    [TestCase(144)]
    public void Advance_IsIndependentOfFrameRate(int framesPerSecond)
    {
        var work = new CleaningProgress();
        for (int frame = 0; frame < framesPerSecond; frame++)
            work.Advance(1f / framesPerSecond, 2f);
        Assert.That(work.ElapsedSeconds, Is.EqualTo(1f).Within(.0001f));
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void Advance_RejectsInvalidDuration(float duration)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CleaningProgress().Advance(1, duration));
    }

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void Advance_RejectsInvalidTime(float seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CleaningProgress().Advance(seconds, 2));
    }
}
