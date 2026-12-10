using System;

[Flags]
public enum LevelMechanic
{
    None = 0,

    BadZones = 1 << 0,
    ShrinkingSuccess = 1 << 1,
    GrowingBad = 1 << 2,
    MovingZones = 1 << 3,
    FakeZones = 1 << 4,
    BonusTimeZones = 1 << 5,
    BonusCoinsZones = 1 << 6,
    LimitedTaps = 1 << 7,
    BlinkingZones = 1 << 8,
    PrecisionBonus = 1 << 9
}