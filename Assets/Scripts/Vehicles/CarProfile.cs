using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    public enum BodyStyle { Sedan, Hatch, Suv, Pickup, Van, Bus, Sport, Cyber, Police }

    /// <summary>Технические характеристики и внешний вид машины.</summary>
    public class CarProfile
    {
        public string Name = "Машина";
        public int Price;
        public BodyStyle Style = BodyStyle.Sedan;
        public Color Color = Color.white;

        public float Length = 4.6f, Width = 1.82f, Height = 1.42f;
        public float WheelBase = 2.64f, Track = 1.56f, WheelRadius = 0.32f, WheelWidth = 0.24f;

        public float Mass = 1300f;
        public float Power = 1600f;       // Н·м на ведущую ось
        public float TopSpeed = 200f;     // км/ч
        public float SteerAngle = 34f;
        public float BrakePower = 4500f;
        public float Grip = 1.05f;
        public float DriftGrip = 0.45f;
        public int Drive = 0;             // 0 RWD, 1 AWD, 2 FWD

        public bool IsTaxi, IsBus, IsPolice;
        public string Plate = "А 001 АТ";

        // тюнинг
        public float PowerMul = 1f;
        public float GripMul = 1f;
        public int TuneLevel;

        public CarProfile Copy()
        {
            return (CarProfile)MemberwiseClone();
        }
    }

    public static class CarCatalog
    {
        static List<CarProfile> dealer;
        static List<CarProfile> all;

        static CarProfile P(string name, int price, BodyStyle style, Color color, float len, float wid, float hei,
                            float wb, float tr, float r, float mass, float power, float top, float grip, float drift, int drive)
        {
            var p = new CarProfile();
            p.Name = name; p.Price = price; p.Style = style; p.Color = color;
            p.Length = len; p.Width = wid; p.Height = hei;
            p.WheelBase = wb; p.Track = tr; p.WheelRadius = r;
            p.WheelWidth = Mathf.Clamp(r * 0.8f, 0.18f, 0.4f);
            p.Mass = mass; p.Power = power; p.TopSpeed = top;
            p.Grip = grip; p.DriftGrip = drift; p.Drive = drive;
            p.BrakePower = mass * 3.2f;
            return p;
        }

        /// <summary>Автосалон AvtoDyadya — от дешёвых к дорогим.</summary>
        public static List<CarProfile> Dealer
        {
            get
            {
                if (dealer == null)
                {
                    dealer = new List<CarProfile>();
                    dealer.Add(P("Лада 2107", 6000, BodyStyle.Sedan, new Color(0.72f, 0.16f, 0.12f), 4.15f, 1.62f, 1.40f, 2.42f, 1.36f, 0.30f, 1050f, 900f, 150f, 0.95f, 0.55f, 0));
                    dealer.Add(P("Лада Приора", 14000, BodyStyle.Hatch, new Color(0.20f, 0.35f, 0.62f), 4.21f, 1.68f, 1.50f, 2.49f, 1.41f, 0.31f, 1150f, 1150f, 180f, 1.0f, 0.50f, 2));
                    dealer.Add(P("Toyota Corolla E100", 26000, BodyStyle.Sedan, new Color(0.85f, 0.85f, 0.87f), 4.37f, 1.69f, 1.39f, 2.46f, 1.46f, 0.30f, 1180f, 1300f, 190f, 1.05f, 0.48f, 2));
                    dealer.Add(P("BMW E34", 42000, BodyStyle.Sedan, new Color(0.10f, 0.16f, 0.28f), 4.72f, 1.75f, 1.41f, 2.76f, 1.48f, 0.33f, 1480f, 1850f, 225f, 1.10f, 0.42f, 0));
                    dealer.Add(P("Mercedes W210", 65000, BodyStyle.Sedan, new Color(0.16f, 0.17f, 0.19f), 4.82f, 1.80f, 1.44f, 2.83f, 1.54f, 0.33f, 1620f, 1950f, 230f, 1.08f, 0.44f, 0));
                    dealer.Add(P("Nissan Skyline R34", 110000, BodyStyle.Sport, new Color(0.28f, 0.55f, 0.85f), 4.60f, 1.80f, 1.36f, 2.67f, 1.49f, 0.34f, 1520f, 2600f, 265f, 1.22f, 0.34f, 1));
                    dealer.Add(P("Toyota Supra MK4", 160000, BodyStyle.Sport, new Color(0.95f, 0.72f, 0.10f), 4.52f, 1.81f, 1.28f, 2.55f, 1.52f, 0.34f, 1560f, 3000f, 280f, 1.20f, 0.33f, 0));
                    dealer.Add(P("BMW M5 F90", 230000, BodyStyle.Sedan, new Color(0.12f, 0.20f, 0.36f), 4.96f, 1.90f, 1.44f, 2.98f, 1.62f, 0.35f, 1900f, 3400f, 305f, 1.25f, 0.36f, 1));
                    dealer.Add(P("Tesla Cybertruck", 320000, BodyStyle.Cyber, new Color(0.62f, 0.63f, 0.66f), 5.69f, 2.02f, 1.79f, 3.40f, 1.72f, 0.42f, 2600f, 4200f, 200f, 1.15f, 0.40f, 1));
                    dealer.Add(P("Lamborghini Aventador", 450000, BodyStyle.Sport, new Color(0.95f, 0.50f, 0.08f), 4.78f, 2.03f, 1.14f, 2.70f, 1.70f, 0.35f, 1620f, 4600f, 340f, 1.32f, 0.30f, 1));
                }
                return dealer;
            }
        }

        public static List<CarProfile> All
        {
            get
            {
                if (all == null)
                {
                    all = new List<CarProfile>(Dealer);
                    all.Add(Taxi());
                    all.Add(Bus());
                    all.Add(Police());
                }
                return all;
            }
        }

        public static CarProfile Taxi()
        {
            var p = P("Такси «Атагинск»", 0, BodyStyle.Sedan, new Color(0.95f, 0.80f, 0.15f), 4.6f, 1.80f, 1.44f, 2.7f, 1.55f, 0.32f, 1350f, 1600f, 190f, 1.05f, 0.46f, 2);
            p.IsTaxi = true;
            p.Plate = "Т 777 АТ";
            return p;
        }

        public static CarProfile Bus()
        {
            var p = P("Автобус ЛиАЗ «Атагинск»", 0, BodyStyle.Bus, new Color(0.90f, 0.90f, 0.88f), 11.2f, 2.5f, 3.05f, 5.6f, 2.02f, 0.50f, 11000f, 6000f, 95f, 0.95f, 0.72f, 0);
            p.IsBus = true;
            p.SteerAngle = 32f;
            p.Plate = "Б 001 АТ";
            return p;
        }

        public static CarProfile Police()
        {
            var p = P("Mercedes ФСБ", 0, BodyStyle.Police, new Color(0.09f, 0.10f, 0.13f), 4.9f, 1.85f, 1.46f, 2.87f, 1.58f, 0.34f, 1750f, 3000f, 250f, 1.20f, 0.38f, 1);
            p.IsPolice = true;
            p.Plate = "ФСБ 001";
            return p;
        }
    }
}
