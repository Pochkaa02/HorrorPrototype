using System;
using UnityEngine;

/// <summary>Данные одной игровой сессии. Это данные, а не поведение персонажа.</summary>
[Serializable]
public sealed class EpisodeCheckpoint
{
    public int version = 2;
    public bool unlocked, frontDoorOpen, utilityOpen, broom, mop, toolsReturned, ended;
    public bool boxExamined, cellarMailMoved, cellarKeyTaken, cellarUnlocked, cellarDoorTried;
    public bool diaryRead, mirrorSeen, boxUnlocked, boxWound, cellarFigureSeen;
    public int events;
    public string[] closedInteriorDoors = Array.Empty<string>();
    public string[] ajarInteriorDoors = Array.Empty<string>();
    public string[] cleaned = Array.Empty<string>();
    public Vector3 playerPosition;
    public float yaw, pitch, playSeconds, endingSeconds;
}
