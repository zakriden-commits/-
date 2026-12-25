using System;
using UnityEngine;

public enum CarStyle
{
    Sedan,
    Hatch,
    Sport,
    Suv,
    Pickup,
    Van,
    Bus,
    Cyber,
    Police
}

[Serializable]
public sealed class CarProfile
{
    public CarStyle Style = CarStyle.Sedan;
    public float Length = 4.6f;
    public float Width = 1.85f;
    public float Height = 1.45f;
    public float WheelRadius = 0.34f;
    public float WheelWidth = 0.24f;
    public float MaxSpeedKph = 180f;
    public float Acceleration = 12f;
    public float BrakeForce = 18f;
    public float SteeringAngle = 32f;
    public Color Paint = new Color(0.75f, 0.78f, 0.82f, 1f);

    public CarProfile()
    {
    }

    public CarProfile(CarStyle style)
    {
        SetStyle(style);
    }

    public static CarProfile Create(CarStyle style)
    {
        return new CarProfile(style);
    }

    public void SetStyle(CarStyle style)
    {
        Style = style;
        switch (style)
        {
            case CarStyle.Hatch:
                Length = 4.0f; Width = 1.75f; Height = 1.50f; WheelRadius = 0.32f;
                MaxSpeedKph = 170f; Acceleration = 11f; Paint = new Color(0.20f, 0.55f, 0.85f, 1f);
                break;
            case CarStyle.Sport:
                Length = 4.4f; Width = 1.90f; Height = 1.20f; WheelRadius = 0.34f;
                MaxSpeedKph = 240f; Acceleration = 18f; Paint = new Color(0.85f, 0.12f, 0.08f, 1f);
                break;
            case CarStyle.Suv:
                Length = 4.8f; Width = 2.00f; Height = 1.80f; WheelRadius = 0.39f;
                MaxSpeedKph = 190f; Acceleration = 13f; Paint = new Color(0.18f, 0.20f, 0.23f, 1f);
                break;
            case CarStyle.Pickup:
                Length = 5.4f; Width = 2.00f; Height = 1.80f; WheelRadius = 0.42f; WheelWidth = 0.28f;
                MaxSpeedKph = 170f; Acceleration = 12f; Paint = new Color(0.35f, 0.22f, 0.12f, 1f);
                break;
            case CarStyle.Van:
                Length = 5.2f; Width = 2.00f; Height = 2.20f; WheelRadius = 0.38f;
                MaxSpeedKph = 150f; Acceleration = 10f; Paint = new Color(0.85f, 0.85f, 0.80f, 1f);
                break;
            case CarStyle.Bus:
                Length = 10.5f; Width = 2.50f; Height = 3.00f; WheelRadius = 0.48f; WheelWidth = 0.30f;
                MaxSpeedKph = 110f; Acceleration = 7f; SteeringAngle = 28f; Paint = new Color(0.95f, 0.65f, 0.08f, 1f);
                break;
            case CarStyle.Cyber:
                Length = 5.6f; Width = 2.10f; Height = 1.70f; WheelRadius = 0.42f; WheelWidth = 0.28f;
                MaxSpeedKph = 220f; Acceleration = 17f; Paint = new Color(0.12f, 0.14f, 0.16f, 1f);
                break;
            case CarStyle.Police:
                Length = 4.8f; Width = 1.90f; Height = 1.50f; WheelRadius = 0.35f;
                MaxSpeedKph = 210f; Acceleration = 16f; Paint = new Color(0.05f, 0.08f, 0.16f, 1f);
                break;
            default:
                Length = 4.6f; Width = 1.85f; Height = 1.45f; WheelRadius = 0.34f;
                MaxSpeedKph = 180f; Acceleration = 12f; Paint = new Color(0.75f, 0.78f, 0.82f, 1f);
                break;
        }
    }
}
