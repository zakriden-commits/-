using UnityEngine;

namespace Ataginsk
{
    public enum JobKind { None, Taxi, Bus }

    /// <summary>
    /// Работы: таксист (заказы по точкам) и водитель автобуса (остановки с посадкой пассажиров).
    /// Каждая работа требует свою технику — такси и автобус стоят у вокзала.
    /// </summary>
    public class JobSystem : MonoBehaviour
    {
        public JobKind Kind = JobKind.None;
        public string StatusLine = "";
        public bool HasObjective;
        public Vector3 ObjectivePos;
        public string ObjectiveLabel = "";

        public int BusStopIndex;
        public int BusPassengers;
        public float BoardingProgress;
        public bool Boarding;

        Marker marker;
        WorldData world;

        // такси
        int taxiStage;
        int taxiFare;
        GameObject taxiPassenger;
        float taxiWait;
        float cooldown;
        bool needNewOrder;
        int lastTaxiTarget = -1;

        // автобус
        float busWait;

        System.Random rnd = new System.Random(2024);

        public int BusStopCount { get { return world != null ? world.BusStops.Count : 0; } }

        public void Setup(WorldData w)
        {
            world = w;
            marker = Marker.Create(null);
            marker.SetColor(new Color(0.25f, 0.9f, 1f));

            InteractPoint.Add(null, w.TaxiRank + new Vector3(0f, 1.2f, 4f), "E — работа таксистом", () => StartTaxi());
            if (w.BusStops.Count > 0)
                InteractPoint.Add(null, w.BusStops[0] + new Vector3(0f, 1.2f, 2.5f), "E — работа водителем автобуса", () => StartBus());
        }

        // ─────────────────────────────────────────────────────────── такси

        public void StartTaxi()
        {
            var g = Game.I;
            var car = g.PlayerCar;
            if (car != null && !car.Profile.IsTaxi)
            {
                g.Notify.Show("Это не такси. Возьмите такси на стоянке у вокзала", 3.5f, UiKit.Accent2);
                return;
            }
            if (Kind == JobKind.Bus) CancelJob();
            Kind = JobKind.Taxi;
            taxiStage = 0;
            cooldown = 0f;
            needNewOrder = false;
            HasObjective = false;
            if (marker != null) marker.Hide();

            if (car != null)
            {
                g.Notify.Show("Смена таксиста начата. Заказ уже есть — езжайте на маркер", 3.5f, UiKit.Ok);
                SpawnTaxiOrder();
            }
            else
            {
                StatusLine = "Такси · сядьте в такси на стоянке у вокзала";
                g.Notify.Show("Смена таксиста начата. Сядьте в такси у вокзала — и заказ появится", 4f, UiKit.Ok);
            }
        }

        void SpawnTaxiOrder()
        {
            var w = world;
            if (w == null || w.TaxiPoints.Count == 0) return;
            int idx = rnd.Next(w.TaxiPoints.Count);
            if (w.TaxiPoints.Count > 1 && idx == lastTaxiTarget) idx = (idx + 1) % w.TaxiPoints.Count;
            lastTaxiTarget = idx;

            ObjectivePos = w.TaxiPoints[idx];
            ObjectiveLabel = "Заказ: " + w.TaxiPointNames[idx];
            HasObjective = true;
            taxiStage = 0;
            taxiWait = 0f;
            StatusLine = "Такси · забрать клиента: " + w.TaxiPointNames[idx];
            marker.Show(ObjectivePos);

            // клиент стоит на точке
            if (taxiPassenger != null) Destroy(taxiPassenger);
            var h = Humanoid.Build(null, ObjectivePos, Outfit.Civilian, rnd.Next(1000));
            taxiPassenger = h.gameObject;
            h.transform.rotation = Quaternion.Euler(0f, rnd.Next(360), 0f);
            var ped = h.gameObject.AddComponent<Pedestrian>();
            ped.Setup(h, rnd.Next(1000));
            ped.Radius = 2f;
            ped.Speed = 0.9f;
        }

        void CompleteTaxiOrder()
        {
            var g = Game.I;
            g.Earn(taxiFare, "заказ такси");
            taxiFare = 0;
            if (taxiPassenger != null) { Destroy(taxiPassenger); taxiPassenger = null; }
            StatusLine = "Такси · заказ выполнен, ищем следующий";
            cooldown = 3f;
            taxiStage = 0;
            needNewOrder = true;
            HasObjective = false;
            if (marker != null) marker.Hide();
        }

        // ─────────────────────────────────────────────────────────── автобус

        public void StartBus()
        {
            var g = Game.I;
            var car = g.PlayerCar;
            if (car != null && !car.Profile.IsBus)
            {
                g.Notify.Show("Это не автобус. Автобус №7 стоит у вокзала", 3.5f, UiKit.Accent2);
                return;
            }
            if (Kind == JobKind.Taxi) CancelJob();
            Kind = JobKind.Bus;
            BusStopIndex = 0;
            BusPassengers = 0;
            BoardingProgress = 0f;
            busWait = 0f;
            HasObjective = false;
            if (marker != null) marker.Hide();

            if (car != null)
            {
                g.Notify.Show("Маршрут №7 начат. Останавливайтесь на остановках и ждите посадку", 4f, UiKit.Ok);
                UpdateBusObjective();
            }
            else
            {
                StatusLine = "Автобус · сядьте в автобус №7 у вокзала";
                g.Notify.Show("Смена водителя автобуса начата. Сядьте в автобус №7 у вокзала", 4f, UiKit.Ok);
            }
        }

        void UpdateBusObjective()
        {
            if (world == null || world.BusStops.Count == 0) return;
            int idx = Mathf.Clamp(BusStopIndex, 0, world.BusStops.Count - 1);
            ObjectivePos = world.BusStops[idx];
            ObjectiveLabel = "Остановка " + (idx + 1) + "/" + world.BusStops.Count + ": " + world.BusStopNames[idx];
            HasObjective = true;
            StatusLine = "Автобус · " + ObjectiveLabel + " · пассажиров: " + BusPassengers;
            marker.Show(ObjectivePos);
        }

        void CompleteBusRoute()
        {
            var g = Game.I;
            int pay = world.BusStops.Count * 150 + BusPassengers * 30;
            g.Earn(pay, "маршрут №7");
            BusPassengers = 0;
            BusStopIndex = 0;
            UpdateBusObjective();
        }

        public void CancelJob()
        {
            Kind = JobKind.None;
            HasObjective = false;
            StatusLine = "";
            Boarding = false;
            BoardingProgress = 0f;
            if (marker != null) marker.Hide();
            if (taxiPassenger != null) { Destroy(taxiPassenger); taxiPassenger = null; }
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.Player == null) return;

            cooldown -= Time.deltaTime;

            if (Kind == JobKind.None) return;
            if (g.InJail) { CancelJob(); return; }

            var car = g.PlayerCar;

            if (Kind == JobKind.Taxi)
            {
                if (car == null)
                {
                    // работа ждёт, пока игрок сядет в такси
                    StatusLine = "Такси · сядьте в такси на стоянке у вокзала";
                    HasObjective = false;
                    if (marker != null) marker.Hide();
                    return;
                }
                if (!car.Profile.IsTaxi)
                {
                    g.Notify.Show("Это не такси. Смена прервана", 3f, UiKit.Accent2);
                    CancelJob();
                    return;
                }
                if (needNewOrder)
                {
                    if (cooldown <= 0f) { needNewOrder = false; SpawnTaxiOrder(); }
                    return;
                }
                if (!HasObjective)
                {
                    if (cooldown <= 0f) SpawnTaxiOrder();
                    return;
                }
                UpdateTaxi(car, g);
                return;
            }

            // автобус
            if (car == null)
            {
                StatusLine = "Автобус · сядьте в автобус №7 у вокзала";
                HasObjective = false;
                if (marker != null) marker.Hide();
                return;
            }
            if (!car.Profile.IsBus)
            {
                g.Notify.Show("Это не автобус. Маршрут прерван", 3f, UiKit.Accent2);
                CancelJob();
                return;
            }
            if (!HasObjective) UpdateBusObjective();
            UpdateBus(car, g);
        }

        void UpdateTaxi(CarControl car, Game g)
        {
            if (cooldown > 0f) return;

            if (taxiStage == 0)
            {
                float dist = Flat(car.transform.position - ObjectivePos).magnitude;
                if (dist < 8f && car.SpeedKph < 12f)
                {
                    taxiWait += Time.deltaTime;
                    if (taxiWait > 1.2f)
                    {
                        // клиент садится
                        if (taxiPassenger != null) { Destroy(taxiPassenger); taxiPassenger = null; }
                        taxiStage = 1;
                        int drop = rnd.Next(world.TaxiPoints.Count);
                        if (drop == lastTaxiTarget) drop = (drop + 1) % world.TaxiPoints.Count;
                        lastTaxiTarget = drop;
                        ObjectivePos = world.TaxiPoints[drop];
                        float ride = Flat(ObjectivePos - car.transform.position).magnitude;
                        taxiFare = 350 + Mathf.RoundToInt(ride * 9f);
                        ObjectiveLabel = "Клиент в машине · довезите до: " + world.TaxiPointNames[drop] + "  (" + taxiFare + " ₽)";
                        StatusLine = ObjectiveLabel;
                        marker.Show(ObjectivePos);
                        g.Notify.Show("Клиент сел. Оплата по приезду: " + taxiFare + " ₽", 3f, UiKit.Ok);
                    }
                }
                else taxiWait = 0f;
            }
            else
            {
                float dist = Flat(car.transform.position - ObjectivePos).magnitude;
                if (dist < 8f && car.SpeedKph < 12f)
                {
                    taxiWait += Time.deltaTime;
                    if (taxiWait > 1.0f)
                    {
                        taxiWait = 0f;
                        CompleteTaxiOrder();
                    }
                }
                else taxiWait = 0f;
            }
        }

        void UpdateBus(CarControl car, Game g)
        {
            float dist = Flat(car.transform.position - ObjectivePos).magnitude;
            bool atStop = dist < 12f && car.SpeedKph < 10f;

            if (!Boarding && atStop)
            {
                Boarding = true;
                BoardingProgress = 0f;
                g.Notify.Show("Посадка пассажиров...", 2f, UiKit.Accent);
            }

            if (Boarding)
            {
                if (!atStop)
                {
                    Boarding = false;
                    BoardingProgress = 0f;
                    g.Notify.Show("Автобус тронулся до конца посадки", 2.5f, UiKit.Accent2);
                }
                else
                {
                    BoardingProgress += Time.deltaTime / 3f;
                    if (BoardingProgress >= 1f)
                    {
                        Boarding = false;
                        BoardingProgress = 0f;
                        int boarded = 1 + rnd.Next(3);
                        BusPassengers += boarded;
                        g.Notify.Show("Сели " + boarded + " пассажир(ов). Всего в салоне: " + BusPassengers, 2.5f);
                        BusStopIndex++;
                        if (BusStopIndex >= world.BusStops.Count) CompleteBusRoute();
                        else UpdateBusObjective();
                    }
                }
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
