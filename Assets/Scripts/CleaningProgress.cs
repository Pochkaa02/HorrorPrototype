using System;

/// <summary>Хранит прогресс одной уборки. Не зависит от сцены, клавиатуры и частоты кадров.</summary>
public sealed class CleaningProgress
{
    public float ElapsedSeconds
    {
        get;
        private set;
    }

    /// <summary>Добавляет время работы, но не позволяет превысить длительность действия.</summary>
    public void Advance(float deltaSeconds, float requiredSeconds)
    {
        if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        if (requiredSeconds <= 0 || float.IsNaN(requiredSeconds) || float.IsInfinity(requiredSeconds))
            throw new ArgumentOutOfRangeException(nameof(requiredSeconds));
        float safeDelta = Math.Max(0, deltaSeconds);
        ElapsedSeconds = Math.Min(requiredSeconds, ElapsedSeconds + safeDelta);
    }

    /// <summary>Возвращает долю выполненной работы: от 0 до 1.</summary>
    public float Fraction(float requiredSeconds)
    {
        if (requiredSeconds <= 0)
            return 0;
        return Math.Min(1, ElapsedSeconds / requiredSeconds);
    }

    /// <summary>Сбрасывает незавершённую работу при отпускании E или смене цели.</summary>
    public void Reset()
    {
        ElapsedSeconds = 0;
    }
}
