using UnityEngine;

namespace Ataginsk
{
    /// <summary>Ключевые объекты района: вокзал, ФСБ, КПЗ, 24/7, автосалон AvtoDyadya, тюнинг, больница.</summary>
    public static class Landmarks
    {
        static Material WallMat { get { return Art.TexMat(Tex.Concrete, new Color(0.78f, 0.76f, 0.72f), 0.12f, 0f, new Vector2(3f, 1.6f), Tex.ConcreteNormal, 0.7f); } }

        // ─────────────────────────────────────────────────────────── вокзал

        public static void Station(Transform parent, WorldData w)
        {
            var node = Art.Node("Station", parent, new Vector3(50f, 0f, 62f));
            var t = node.transform;
            float W = 44f, D = 22f, H = 13f;

            // площадь перед вокзалом
            var plazaMat = Art.TexMat(Tex.Concrete, new Color(0.9f, 0.88f, 0.84f), 0.1f, 0f, new Vector2(8f, 4f), Tex.ConcreteNormal, 0.8f);
            Art.Box("plaza", parent, new Vector3(50f, 0.07f, 34f), new Vector3(46f, 0.14f, 22f), plazaMat, true);
            Art.Box("plaza2", parent, new Vector3(50f, 0.07f, 20f), new Vector3(46f, 0.14f, 8f), plazaMat, true);

            // корпус вокзала
            var facade = Art.TexMat(Tex.FacadeC, new Color(1f, 0.96f, 0.90f), 0.18f, 0f, new Vector2(W / 12f, H / 22f));
            Art.Box("hall", t, new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, D), facade, true);
            Art.Box("roof", t, new Vector3(0f, H + 0.3f, 0f), new Vector3(W + 1.4f, 0.6f, D + 1.4f), Art.TexMat(Tex.Roof, Color.white, 0.1f, 0f, new Vector2(6f, 4f)), true);
            Art.Box("cornice", t, new Vector3(0f, H - 0.5f, 0f), new Vector3(W + 0.8f, 0.7f, D + 0.8f), Art.Mat(new Color(0.86f, 0.82f, 0.74f)), false);

            // колонны и навес у входа
            var white = Art.Mat(new Color(0.88f, 0.86f, 0.80f), 0f, 0.2f);
            for (int i = 0; i < 6; i++)
            {
                float x = -16f + i * 6.4f;
                Art.Cyl("column", t, new Vector3(x, 5f, -D * 0.5f - 2.2f), 0.45f, 10f, white, true);
                Art.Box("cap", t, new Vector3(x, 10.1f, -D * 0.5f - 2.2f), new Vector3(1.2f, 0.3f, 1.2f), white, false);
            }
            Art.Box("canopy", t, new Vector3(0f, 10.6f, -D * 0.5f - 1.6f), new Vector3(W * 0.9f, 0.5f, 5.2f), Art.Mat(new Color(0.80f, 0.78f, 0.72f)), true);
            Art.Box("canopyGlass", t, new Vector3(0f, 10.35f, -D * 0.5f - 1.6f), new Vector3(W * 0.86f, 0.1f, 4.6f), Art.Glass(new Color(0.4f, 0.55f, 0.6f)), false);

            // ступени и двери
            for (int i = 0; i < 3; i++)
                Art.Box("step" + i, t, new Vector3(0f, 0.15f + i * 0.16f, -D * 0.5f - 3.6f + i * 0.7f), new Vector3(16f - i * 1.6f, 0.32f, 1.4f), white, true);
            Art.Box("doorFrame", t, new Vector3(0f, 2.4f, -D * 0.5f - 0.04f), new Vector3(9.6f, 4.8f, 0.3f), Art.Metal(new Color(0.28f, 0.26f, 0.24f)), false);
            Art.Box("glassDoor", t, new Vector3(0f, 2.3f, -D * 0.5f - 0.02f), new Vector3(9f, 4.4f, 0.12f), Art.Glass(new Color(0.2f, 0.28f, 0.34f)), false);

            // вывеска
            var signNode = Art.Node("StationSign", t, new Vector3(0f, 0f, 0f));
            signNode.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Art.Box("signBack", signNode.transform, new Vector3(0f, 9.4f, D * 0.5f + 0.12f), new Vector3(30f, 3.0f, 0.25f), Art.Mat(new Color(0.10f, 0.16f, 0.26f), 0.2f, 0.4f), false);
            Art.Label("АТАГИНСКИЙ ВОКЗАЛ", signNode.transform, new Vector3(0f, 9.4f, D * 0.5f + 0.3f), 1.5f, new Color(1f, 0.94f, 0.75f), Vector3.zero);
            Art.Label("АТАГИНСКИЙ ВОКЗАЛ", signNode.transform, new Vector3(0f, 5.9f, D * 0.5f + 0.06f), 1.1f, new Color(0.12f, 0.15f, 0.22f), Vector3.zero);

            // часовая башня
            Art.Box("tower", t, new Vector3(0f, H + 4.5f, 0f), new Vector3(9f, 9f, 9f), white, true);
            Art.Box("towerRoof", t, new Vector3(0f, H + 9.4f, 0f), new Vector3(10f, 1.2f, 10f), Art.Mat(new Color(0.36f, 0.30f, 0.24f)), true);
            var clock = Art.Cyl("clockFace", t, new Vector3(0f, H + 5.2f, -4.6f), 2.4f, 0.2f, Art.Mat(new Color(0.96f, 0.95f, 0.9f)), false);
            clock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Box("clockHandV", t, new Vector3(0f, H + 6.0f, -4.75f), new Vector3(0.16f, 1.9f, 0.06f), Art.Mat(new Color(0.1f, 0.1f, 0.12f)), false);
            Art.Box("clockHandH", t, new Vector3(0.6f, H + 5.2f, -4.75f), new Vector3(1.3f, 0.16f, 0.06f), Art.Mat(new Color(0.1f, 0.1f, 0.12f)), false);

            // платформа за вокзалом
            var platformMat = Art.TexMat(Tex.Concrete, new Color(0.75f, 0.74f, 0.70f), 0.1f, 0f, new Vector2(6f, 2f), Tex.ConcreteNormal, 0.6f);
            Art.Box("platform", parent, new Vector3(50f, 0.32f, 84f), new Vector3(76f, 0.64f, 14f), platformMat, true);
            for (int i = 0; i < 8; i++)
            {
                float x = 14f + i * 10f;
                Art.Cyl("platColumn", parent, new Vector3(x, 3.2f, 88f), 0.22f, 6f, Art.Metal(new Color(0.4f, 0.42f, 0.45f)), true);
            }
            Art.Box("platRoof", parent, new Vector3(50f, 6.4f, 86f), new Vector3(74f, 0.3f, 8f), Art.Mat(new Color(0.32f, 0.38f, 0.36f), 0.3f, 0.5f), true);
            Art.Label("ПЛАТФОРМА 1", parent, new Vector3(50f, 2.6f, 80f), 0.9f, new Color(0.95f, 0.95f, 0.9f), Vector3.zero);

            // стоянка такси
            var asphalt = Art.TexMat(Tex.Asphalt, new Color(0.95f, 0.95f, 0.95f), 0.08f, 0f, new Vector2(4f, 2f));
            Art.Box("taxiLot", parent, new Vector3(34f, 0.18f, 36f), new Vector3(20f, 0.12f, 12f), asphalt, true);
            for (int i = 0; i < 3; i++)
                Art.Box("parkLine" + i, parent, new Vector3(26f + i * 6f, 0.25f, 36f), new Vector3(0.14f, 0.02f, 10f), Art.Mat(new Color(0.95f, 0.95f, 0.9f)), false);
            Art.Label("СТОЯНКА ТАКСИ", parent, new Vector3(34f, 2.6f, 42.5f), 0.55f, new Color(1f, 0.9f, 0.35f), Vector3.zero);
            Art.Cyl("taxiSignPole", parent, new Vector3(24f, 1.6f, 42.5f), 0.08f, 3.2f, Art.Metal(new Color(0.3f, 0.3f, 0.32f)), true);
            Art.Box("taxiSignBox", parent, new Vector3(24f, 3.3f, 42.5f), new Vector3(2.4f, 0.7f, 0.12f), Art.Emissive(new Color(1f, 0.85f, 0.2f), 1.1f), false);

            // автобусная площадка
            Art.Box("busLot", parent, new Vector3(68f, 0.18f, 36f), new Vector3(22f, 0.12f, 12f), asphalt, true);
            Art.Label("МАРШРУТ 7 · АВТОБУС", parent, new Vector3(68f, 2.6f, 42.5f), 0.5f, new Color(0.75f, 0.9f, 1f), Vector3.zero);

            // лавки и деревья
            for (int i = 0; i < 4; i++)
            {
                Props.Bench(parent, new Vector3(38f + i * 7f, 0.14f, 22f), 180f);
                Props.Tree(parent, new Vector3(32f + i * 10f, 0f, 46f), 100 + i);
            }
            Props.Bin(parent, new Vector3(52f, 0.14f, 22f));

            w.StationDoor = new Vector3(50f, 0.2f, 49f);
            w.TaxiRank = new Vector3(34f, 0.3f, 36f);
            w.BusPark = new Vector3(68f, 0.3f, 36f);
            w.PlayerSpawn = new Vector3(50f, 0.2f, 28f);
            w.IntroLookAt = new Vector3(50f, 8f, 62f);

            InteractPoint.Add(parent, new Vector3(50f, 0.2f, 49.5f), "E — посмотреть расписание вокзала", () =>
            {
                Game.I.Notify.Sequence("Вокзал", new string[]
                {
                    "Атагинский вокзал. Поезда ходят редко, зато такси всегда на месте.",
                    "Слева стоянка такси, справа — автобус №7 по району.",
                    "Совет: нажми F12 — откроется телефон, там все работы и магазины."
                }, 3.6f);
            });
        }

        // ─────────────────────────────────────────────────────────── ФСБ

        public static void Fsb(Transform parent, WorldData w)
        {
            var node = Art.Node("Fsb", parent, new Vector3(-50f, 0f, 62f));
            var t = node.transform;
            float W = 34f, D = 20f, H = 12f;

            var facade = Art.TexMat(Tex.FacadeD, new Color(0.85f, 0.86f, 0.9f), 0.3f, 0.05f, new Vector2(W / 12f, H / 22f));
            Art.Box("hall", t, new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, D), facade, true);
            Art.Box("roof", t, new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 1f, 0.5f, D + 1f), Art.TexMat(Tex.Roof, new Color(0.85f, 0.85f, 0.85f), 0.1f, 0f, new Vector2(6f, 4f)), true);
            Art.Box("cornice", t, new Vector3(0f, H - 0.4f, 0f), new Vector3(W + 0.6f, 0.6f, D + 0.6f), Art.Mat(new Color(0.55f, 0.57f, 0.62f)), false);

            // колонны, вход
            var dark = Art.Mat(new Color(0.35f, 0.36f, 0.40f), 0.2f, 0.4f);
            for (int i = 0; i < 4; i++)
            {
                float x = -10.5f + i * 7f;
                Art.Box("pilaster", t, new Vector3(x, 5f, -D * 0.5f - 0.35f), new Vector3(1.2f, 10f, 0.7f), dark, true);
            }
            Art.Box("entrance", t, new Vector3(0f, 2.5f, -D * 0.5f - 0.05f), new Vector3(8f, 5f, 0.2f), Art.Glass(new Color(0.16f, 0.2f, 0.26f)), false);
            Art.Box("entranceFrame", t, new Vector3(0f, 5.15f, -D * 0.5f - 0.12f), new Vector3(9f, 0.35f, 0.35f), Art.Metal(new Color(0.2f, 0.2f, 0.22f)), false);

            var signNode = Art.Node("FsbSign", t, Vector3.zero);
            signNode.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Art.Box("signBack", signNode.transform, new Vector3(0f, 8.6f, D * 0.5f + 0.1f), new Vector3(18f, 2.4f, 0.2f), Art.Mat(new Color(0.10f, 0.12f, 0.2f)), false);
            Art.Label("ФСБ", signNode.transform, new Vector3(0f, 8.6f, D * 0.5f + 0.26f), 1.9f, new Color(0.95f, 0.85f, 0.35f), Vector3.zero);
            Art.Label("ФЕДЕРАЛЬНАЯ СЛУЖБА БЕЗОПАСНОСТИ", signNode.transform, new Vector3(0f, 3.9f, D * 0.5f + 0.08f), 0.5f, new Color(0.75f, 0.8f, 0.9f), Vector3.zero);

            // флагшток + флаг
            Art.Cyl("flagpole", parent, new Vector3(-64f, 5f, 50f), 0.09f, 10f, Art.Metal(new Color(0.6f, 0.6f, 0.62f)), true);
            Art.Box("flag", parent, new Vector3(-62.6f, 9.2f, 50f), new Vector3(2.6f, 1.5f, 0.06f), Art.Matte(new Color(0.85f, 0.85f, 0.88f)), false);

            // парковка ФСБ
            var asphalt = Art.TexMat(Tex.Asphalt, new Color(0.9f, 0.9f, 0.92f), 0.08f, 0f, new Vector2(6f, 3f));
            Art.Box("parking", parent, new Vector3(-50f, 0.06f, 40f), new Vector3(30f, 0.14f, 14f), asphalt, true);
            for (int i = 0; i < 5; i++)
                Art.Box("pline" + i, parent, new Vector3(-62f + i * 6f, 0.14f, 40f), new Vector3(0.14f, 0.02f, 12f), Art.Mat(new Color(0.95f, 0.95f, 0.9f)), false);
            Art.Label("ТОЛЬКО ДЛЯ СЛУЖЕБНОГО ТРАНСПОРТА", parent, new Vector3(-50f, 2.4f, 47.2f), 0.42f, new Color(1f, 0.85f, 0.4f), Vector3.zero);

            // забор с воротами
            Props.Fence(parent, new Vector3(-70f, 0f, 46f), new Vector3(-58f, 0f, 46f), 2.2f);
            Props.Fence(parent, new Vector3(-42f, 0f, 46f), new Vector3(-30f, 0f, 46f), 2.2f);
            Art.Box("gateL", parent, new Vector3(-56f, 1.2f, 46f), new Vector3(4f, 2.4f, 0.12f), Art.Metal(new Color(0.25f, 0.28f, 0.3f)), true);

            w.FsbDoor = new Vector3(-50f, 0.2f, 50f);
            w.FsbParking = new Vector3(-50f, 0.3f, 40f);
            w.FsbRoofPoint = new Vector3(-50f, H + 1f, 62f);

            InteractPoint.Add(parent, new Vector3(-50f, 0.2f, 50.5f), "E — информационная стойка ФСБ", () =>
            {
                Game.I.Notify.Show("«Один удар прощаем. Второй — уже статья». — дежурный ФСБ", 4f, new Color(0.85f, 0.9f, 1f));
            });
        }

        // ─────────────────────────────────────────────────────────── КПЗ

        public static void Kpk(Transform parent, WorldData w)
        {
            var node = Art.Node("Kpk", parent, new Vector3(-50f, 0f, 24f));
            var t = node.transform;
            float W = 22f, D = 15f, H = 5.2f;

            var wall = WallMat;
            var floor = Art.TexMat(Tex.Concrete, new Color(0.55f, 0.54f, 0.52f), 0.06f, 0f, new Vector2(5f, 3f), Tex.ConcreteNormal, 0.7f);

            // пол
            Art.Box("floor", t, new Vector3(0f, 0.1f, 0f), new Vector3(W, 0.2f, D), floor, true);
            // внешние стены
            Art.Box("wallN", t, new Vector3(0f, H * 0.5f, D * 0.5f), new Vector3(W, H, 0.4f), wall, true);
            Art.Box("wallW", t, new Vector3(-W * 0.5f, H * 0.5f, 0f), new Vector3(0.4f, H, D), wall, true);
            Art.Box("wallE", t, new Vector3(W * 0.5f, H * 0.5f, 0f), new Vector3(0.4f, H, D), wall, true);
            // вход (проём 3 м в южной стене)
            Art.Box("wallS_L", t, new Vector3(-W * 0.25f - 0.75f, H * 0.5f, -D * 0.5f + 0.01f), new Vector3(W * 0.5f - 1.5f, H, 0.42f), wall, true);
            Art.Box("wallS_R", t, new Vector3(W * 0.25f + 0.75f, H * 0.5f, -D * 0.5f + 0.01f), new Vector3(W * 0.5f - 1.5f, H, 0.42f), wall, true);
            Art.Box("doorHeader", t, new Vector3(0f, 4.2f, -D * 0.5f + 0.01f), new Vector3(3f, 2f, 0.42f), wall, true);
            // крыша
            Art.Box("roof", t, new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 0.8f, 0.3f, D + 0.8f), Art.TexMat(Tex.Roof, Color.white, 0.1f, 0f, new Vector2(4f, 3f)), true);

            // табличка
            var signNode = Art.Node("KpkSign", t, Vector3.zero);
            signNode.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Art.Box("signBack", signNode.transform, new Vector3(0f, 3.4f, D * 0.5f + 0.1f), new Vector3(9f, 1.4f, 0.16f), Art.Mat(new Color(0.10f, 0.12f, 0.2f)), false);
            Art.Label("КПЗ", signNode.transform, new Vector3(0f, 3.4f, D * 0.5f + 0.22f), 1.1f, new Color(0.9f, 0.25f, 0.25f), Vector3.zero);
            Art.Label("ИЗОЛЯТОР ВРЕМЕННОГО СОДЕРЖАНИЯ", signNode.transform, new Vector3(0f, 2.55f, D * 0.5f + 0.1f), 0.32f, new Color(0.8f, 0.84f, 0.9f), Vector3.zero);

            // камера (решётка)
            var cells = Art.Node("Cell", t, new Vector3(-5f, 0f, 0f));
            var bars = Art.Metal(new Color(0.55f, 0.57f, 0.6f));
            for (int i = 0; i < 14; i++)
                Art.Cyl("bar" + i, cells.transform, new Vector3(5f, 2.4f, -4.5f + i * 0.7f), 0.045f, 4.8f, bars, false);
            Art.Box("cellRail", cells.transform, new Vector3(5f, 4.6f, 0f), new Vector3(0.12f, 0.12f, 9.4f), bars, false);
            Art.Box("cellWallN", cells.transform, new Vector3(0f, 2.5f, 4.4f), new Vector3(10f, 5f, 0.3f), wall, true);
            Art.Box("cellWallS", cells.transform, new Vector3(0f, 2.5f, -4.4f), new Vector3(10f, 5f, 0.3f), wall, true);
            Art.Box("cellWallW", cells.transform, new Vector3(-5.2f, 2.5f, 0f), new Vector3(0.3f, 5f, 9f), wall, true);
            Art.Box("bench", cells.transform, new Vector3(-2f, 0.55f, 2.8f), new Vector3(5f, 0.15f, 0.8f), Art.Mat(new Color(0.32f, 0.28f, 0.24f)), true);
            Art.Box("bed", cells.transform, new Vector3(-2.2f, 0.45f, -2.8f), new Vector3(4.6f, 0.3f, 1.9f), Art.Mat(new Color(0.30f, 0.30f, 0.33f)), true);
            Art.Box("bedSheet", cells.transform, new Vector3(-2.2f, 0.62f, -2.8f), new Vector3(4.2f, 0.1f, 1.6f), Art.Mat(new Color(0.60f, 0.58f, 0.54f)), false);
            Art.Label("«ТИШЕ ЕДЕШЬ — ДАЛЬШЕ БУДЕШЬ»", cells.transform, new Vector3(-2f, 3.2f, 4.22f), 0.35f, new Color(0.75f, 0.75f, 0.72f), Vector3.zero);

            // коридор: стол дежурного, лампы
            Art.Box("desk", t, new Vector3(6f, 0.85f, 4f), new Vector3(4f, 0.1f, 1.4f), Art.Mat(new Color(0.35f, 0.27f, 0.19f)), true);
            Art.Box("deskLegL", t, new Vector3(4.4f, 0.42f, 4f), new Vector3(0.12f, 0.85f, 1.2f), Art.Metal(new Color(0.2f, 0.2f, 0.22f)), false);
            Art.Box("deskLegR", t, new Vector3(7.6f, 0.42f, 4f), new Vector3(0.12f, 0.85f, 1.2f), Art.Metal(new Color(0.2f, 0.2f, 0.22f)), false);
            Art.Box("lamp1", t, new Vector3(0f, 4.9f, 0f), new Vector3(3f, 0.12f, 0.4f), Art.Emissive(new Color(0.95f, 0.97f, 1f), 1.6f), false);
            Art.Box("lamp2", t, new Vector3(6f, 4.9f, 3f), new Vector3(2f, 0.12f, 0.4f), Art.Emissive(new Color(0.95f, 0.97f, 1f), 1.6f), false);

            w.KpkDoor = new Vector3(-50f, 0.2f, 16.2f);
            w.KpkCell = new Vector3(-55f, 0.25f, 24f);
            w.KpkIntake = new Vector3(-44f, 0.25f, 26f);
            w.KpkRelease = new Vector3(-50f, 0.25f, 14f);

            InteractPoint.Add(parent, new Vector3(-50f, 0.2f, 16.8f), "E — спросить дежурного про КПЗ", () =>
            {
                Game.I.Notify.Show("Дежурный: «Сидеть три минуты. За решёткой есть Вор — поговори, он плохого не посоветует.»", 5f, new Color(0.9f, 0.9f, 1f));
            });
        }

        // ─────────────────────────────────────────────────────────── 24/7

        public static void Shop(Transform parent, WorldData w)
        {
            var node = Art.Node("Shop247", parent, new Vector3(30f, 0f, -32f));
            var t = node.transform;
            float W = 18f, D = 14f, H = 5.4f;
            float yaw = 0f;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var wall = WallMat;
            var floorMat = Art.TexMat(Tex.ShopFloor, Color.white, 0.35f, 0f, new Vector2(6f, 5f));

            Art.Box("floor", t, new Vector3(0f, 0.1f, 0f), new Vector3(W, 0.2f, D), floorMat, true);
            Art.Box("wallN", t, new Vector3(0f, H * 0.5f, D * 0.5f), new Vector3(W, H, 0.35f), wall, true);
            Art.Box("wallW", t, new Vector3(-W * 0.5f, H * 0.5f, 0f), new Vector3(0.35f, H, D), wall, true);
            Art.Box("wallE", t, new Vector3(W * 0.5f, H * 0.5f, 0f), new Vector3(0.35f, H, D), wall, true);
            // фасад с витриной и входом
            Art.Box("wallS_L", t, new Vector3(-6.2f, H * 0.5f, -D * 0.5f), new Vector3(5.6f, H, 0.35f), wall, true);
            Art.Box("wallS_R", t, new Vector3(6.2f, H * 0.5f, -D * 0.5f), new Vector3(5.6f, H, 0.35f), wall, true);
            Art.Box("headerS", t, new Vector3(0f, 4.4f, -D * 0.5f), new Vector3(6.8f, 2f, 0.35f), wall, true);
            Art.Box("windowS_L", t, new Vector3(-4.6f, 2.1f, -D * 0.5f - 0.02f), new Vector3(4.6f, 2.6f, 0.1f), Art.Glass(new Color(0.3f, 0.45f, 0.5f)), false);
            Art.Box("windowS_R", t, new Vector3(4.6f, 2.1f, -D * 0.5f - 0.02f), new Vector3(4.6f, 2.6f, 0.1f), Art.Glass(new Color(0.3f, 0.45f, 0.5f)), false);
            Art.Box("roof", t, new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 1f, 0.3f, D + 1f), Art.TexMat(Tex.Roof, Color.white, 0.1f, 0f, new Vector2(5f, 4f)), true);

            // вывеска 24/7
            Art.Box("signBox", t, new Vector3(0f, 4.55f, -D * 0.5f - 0.25f), new Vector3(6.4f, 1.1f, 0.2f), Art.Emissive(new Color(0.15f, 0.85f, 0.45f), 1.2f), false);
            Art.Label("24/7", t, new Vector3(0f, 4.55f, -D * 0.5f - 0.37f), 0.85f, new Color(0.05f, 0.15f, 0.08f), Vector3.zero);
            Art.Label("МАГАЗИН У ДОМА", t, new Vector3(0f, 3.75f, -D * 0.5f - 0.2f), 0.35f, new Color(0.95f, 1f, 0.95f), Vector3.zero);

            // интерьер: стеллажи, холодильник, касса
            var shelfMat = Art.Metal(new Color(0.45f, 0.48f, 0.5f));
            for (int i = 0; i < 3; i++)
            {
                Art.Box("shelf" + i, t, new Vector3(-6.5f + i * 2.2f, 0.9f, 3.2f), new Vector3(1.8f, 1.8f, 0.7f), shelfMat, true);
                Art.Box("shelfTop" + i, t, new Vector3(-6.5f + i * 2.2f, 1.85f, 3.2f), new Vector3(1.8f, 0.1f, 0.75f), Art.Mat(new Color(0.6f, 0.5f, 0.3f)), false);
            }
            Art.Box("fridge", t, new Vector3(6.6f, 1.1f, 2f), new Vector3(1.6f, 2.2f, 1.0f), Art.Metal(new Color(0.75f, 0.78f, 0.8f)), true);
            Art.Box("fridgeGlass", t, new Vector3(6.6f, 1.3f, 1.48f), new Vector3(1.3f, 1.6f, 0.06f), Art.Glass(new Color(0.5f, 0.7f, 0.8f)), false);
            Art.Box("counter", t, new Vector3(0f, 0.55f, -4.2f), new Vector3(5.5f, 1.1f, 1.1f), Art.Mat(new Color(0.22f, 0.35f, 0.28f)), true);
            Art.Box("counterTop", t, new Vector3(0f, 1.13f, -4.2f), new Vector3(5.7f, 0.08f, 1.2f), Art.Mat(new Color(0.55f, 0.42f, 0.26f)), false);
            Art.Box("cashRegister", t, new Vector3(1.6f, 1.35f, -4.2f), new Vector3(0.7f, 0.4f, 0.5f), Art.Mat(new Color(0.2f, 0.22f, 0.25f)), false);
            Art.Box("lampShop1", t, new Vector3(-4f, 5.1f, 0f), new Vector3(3f, 0.12f, 0.5f), Art.Emissive(new Color(0.95f, 0.98f, 1f), 1.4f), false);
            Art.Box("lampShop2", t, new Vector3(4f, 5.1f, 0f), new Vector3(3f, 0.12f, 0.5f), Art.Emissive(new Color(0.95f, 0.98f, 1f), 1.4f), false);

            w.ShopDoor = new Vector3(30f, 0.2f, -25.2f);
            w.ShopCounter = new Vector3(30f, 0.2f, -34f);

            InteractPoint.Add(parent, new Vector3(30f, 0.2f, -33.5f), "E — открыть магазин 24/7", () =>
            {
                Game.I.Phone.OpenShop();
            });
            InteractPoint.Add(parent, new Vector3(30f, 0.2f, -25.8f), "E — магазин 24/7 (у входа)", () =>
            {
                Game.I.Phone.OpenShop();
            });
        }

        // ─────────────────────────────────────────────────────────── автосалон

        public static void Dealership(Transform parent, WorldData w)
        {
            var node = Art.Node("Dealer", parent, new Vector3(-50f, 0f, -56f));
            var t = node.transform;
            float W = 36f, D = 26f, H = 8.5f;

            var floorMat = Art.TexMat(Tex.ShopFloor, new Color(0.92f, 0.94f, 0.96f), 0.55f, 0.05f, new Vector2(10f, 8f));
            Art.Box("floor", t, new Vector3(0f, 0.1f, 0f), new Vector3(W, 0.2f, D), floorMat, true);

            // стеклянные стены
            var glass = Art.Glass(new Color(0.35f, 0.5f, 0.6f));
            var frame = Art.Metal(new Color(0.55f, 0.58f, 0.62f));
            Art.Box("glassN", t, new Vector3(0f, H * 0.5f, D * 0.5f), new Vector3(W, H, 0.12f), glass, true);
            Art.Box("glassW", t, new Vector3(-W * 0.5f, H * 0.5f, 0f), new Vector3(0.12f, H, D), glass, true);
            Art.Box("glassE", t, new Vector3(W * 0.5f, H * 0.5f, 0f), new Vector3(0.12f, H, D), glass, true);
            Art.Box("glassS_L", t, new Vector3(-11f, H * 0.5f, -D * 0.5f), new Vector3(14f, H, 0.12f), glass, true);
            Art.Box("glassS_R", t, new Vector3(11f, H * 0.5f, -D * 0.5f), new Vector3(14f, H, 0.12f), glass, true);
            Art.Box("headerS", t, new Vector3(0f, H - 0.7f, -D * 0.5f), new Vector3(8f, 1.4f, 0.2f), Art.Mat(new Color(0.12f, 0.14f, 0.18f)), true);
            Art.Box("roof", t, new Vector3(0f, H + 0.2f, 0f), new Vector3(W + 1.6f, 0.4f, D + 1.6f), Art.Mat(new Color(0.20f, 0.22f, 0.26f), 0.4f, 0.5f), true);
            for (int i = 0; i < 5; i++)
            {
                Art.Box("colN" + i, t, new Vector3(-W * 0.5f + i * (W / 4f), H * 0.5f, D * 0.5f), new Vector3(0.35f, H, 0.35f), frame, false);
                Art.Box("colS" + i, t, new Vector3(-W * 0.5f + i * (W / 4f), H * 0.5f, -D * 0.5f), new Vector3(0.35f, H, 0.35f), frame, false);
            }

            // вывеска
            Art.Box("signBoard", t, new Vector3(0f, H + 1.4f, -D * 0.5f - 0.1f), new Vector3(26f, 2.4f, 0.3f), Art.Mat(new Color(0.08f, 0.10f, 0.14f)), false);
            Art.Label("AvtoDyadya", t, new Vector3(0f, H + 1.45f, -D * 0.5f - 0.3f), 1.5f, new Color(0.25f, 0.85f, 1f), Vector3.zero);
            Art.Label("АВТОСАЛОН · АТАГИНСК", t, new Vector3(0f, H + 0.45f, -D * 0.5f - 0.2f), 0.45f, new Color(0.9f, 0.94f, 1f), Vector3.zero);

            // подиумы с машинами
            var profiles = CarCatalog.Dealer;
            for (int i = 0; i < 4; i++)
            {
                float x = -11f + i * 7.4f;
                Art.Cyl("podium" + i, t, new Vector3(x, 0.25f, 2f), 2.6f, 0.5f, Art.Mat(new Color(0.86f, 0.88f, 0.9f), 0.3f, 0.6f), true);
                var carRoot = Art.Node("ShowCar" + i, t, new Vector3(x, 0.55f, 2f));
                carRoot.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                CarVisual.Build(carRoot.transform, profiles[i * 2 % profiles.Count]);
                var bc = carRoot.AddComponent<BoxCollider>();
                bc.size = new Vector3(profiles[i].Width, profiles[i].Height, profiles[i].Length);
                bc.center = new Vector3(0f, profiles[i].Height * 0.5f, 0f);
            }

            // стойка продавца и прайс
            Art.Box("salesDesk", t, new Vector3(-13f, 0.55f, -9f), new Vector3(5f, 1.1f, 1.4f), Art.Mat(new Color(0.18f, 0.24f, 0.32f)), true);
            Art.Box("priceBoard", t, new Vector3(10f, 3.2f, -9.5f), new Vector3(10f, 5.6f, 0.2f), Art.Mat(new Color(0.10f, 0.13f, 0.18f)), true);
            string priceText = "ПРАЙС AvtoDyadya\n";
            for (int i = 0; i < profiles.Count; i++)
                priceText += profiles[i].Name + " — " + profiles[i].Price.ToString("N0") + " ₽\n";
            Art.Label(priceText, t, new Vector3(10f, 3.3f, -9.35f), 0.42f, new Color(0.9f, 0.95f, 1f), Vector3.zero);

            // уличная парковка салона
            var asphalt = Art.TexMat(Tex.Asphalt, new Color(0.95f, 0.95f, 0.95f), 0.06f, 0f, new Vector2(8f, 4f));
            Art.Box("lot", parent, new Vector3(-50f, 0.06f, -32f), new Vector3(34f, 0.14f, 18f), asphalt, true);
            for (int i = 0; i < 5; i++)
                Art.Box("lotLine" + i, parent, new Vector3(-64f + i * 7f, 0.14f, -32f), new Vector3(0.16f, 0.02f, 16f), Art.Mat(new Color(0.95f, 0.95f, 0.9f)), false);

            w.DealerDoor = new Vector3(-50f, 0.25f, -43f);
            w.DealerCounter = new Vector3(-50f, 0.25f, -56f);
            w.DealerParking = new Vector3(-50f, 0.3f, -30f);

            InteractPoint.Add(parent, new Vector3(-50f, 0.25f, -44f), "E — автосалон AvtoDyadya (каталог)", () =>
            {
                Game.I.Phone.OpenDealer();
            });
            InteractPoint.Add(parent, new Vector3(-63f, 0.25f, -65f), "E — поговорить с продавцом", () =>
            {
                Game.I.Notify.Sequence("Продавец AvtoDyadya", new string[]
                {
                    "От «Лады 2107» до Cybertruck — всё в наличии.",
                    "Бери что по деньгам, но для дрифта лучше задний привод.",
                    "Покупай через F12 → «Автосалон», машина выйдет на парковку."
                }, 3.4f);
            });
        }

        // ─────────────────────────────────────────────────────────── тюнинг

        public static void Tuning(Transform parent, WorldData w)
        {
            var node = Art.Node("Tuning", parent, new Vector3(70f, 0f, -58f));
            var t = node.transform;
            float W = 20f, D = 16f, H = 6.4f;

            var floor = Art.TexMat(Tex.Concrete, new Color(0.5f, 0.5f, 0.5f), 0.2f, 0f, new Vector2(6f, 5f), Tex.ConcreteNormal, 0.9f);
            Art.Box("floor", t, new Vector3(0f, 0.06f, 0f), new Vector3(W, 0.16f, D), floor, true);
            Art.Box("wallN", t, new Vector3(0f, H * 0.5f, D * 0.5f), new Vector3(W, H, 0.4f), Art.TexMat(Tex.Concrete, new Color(0.6f, 0.6f, 0.6f), 0.1f, 0f, new Vector2(5f, 2f)), true);
            Art.Box("wallW", t, new Vector3(-W * 0.5f, H * 0.5f, 0f), new Vector3(0.4f, H, D), Art.TexMat(Tex.Concrete, new Color(0.62f, 0.62f, 0.62f), 0.1f, 0f, new Vector2(4f, 2f)), true);
            Art.Box("wallE", t, new Vector3(W * 0.5f, H * 0.5f, 0f), new Vector3(0.4f, H, D), Art.TexMat(Tex.Concrete, new Color(0.62f, 0.62f, 0.62f), 0.1f, 0f, new Vector2(4f, 2f)), true);
            Art.Box("wallS_L", t, new Vector3(-6.6f, H * 0.5f, -D * 0.5f), new Vector3(6.8f, H, 0.4f), Art.TexMat(Tex.Concrete, new Color(0.6f, 0.6f, 0.6f), 0.1f, 0f, new Vector2(3f, 2f)), true);
            Art.Box("wallS_R", t, new Vector3(6.6f, H * 0.5f, -D * 0.5f), new Vector3(6.8f, H, 0.4f), Art.TexMat(Tex.Concrete, new Color(0.6f, 0.6f, 0.6f), 0.1f, 0f, new Vector2(3f, 2f)), true);
            Art.Box("headerS", t, new Vector3(0f, H - 0.9f, -D * 0.5f), new Vector3(6.4f, 1.8f, 0.4f), Art.TexMat(Tex.Concrete, new Color(0.6f, 0.6f, 0.6f)), true);
            Art.Box("roof", t, new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 1f, 0.3f, D + 1f), Art.Mat(new Color(0.28f, 0.30f, 0.34f), 0.3f, 0.4f), true);

            // ворота (открыты) и вывеска
            Art.Box("gateRail", t, new Vector3(0f, H - 0.15f, -D * 0.5f - 0.2f), new Vector3(7f, 0.3f, 0.3f), Art.Metal(new Color(0.3f, 0.32f, 0.35f)), false);
            Art.Box("signBoard", t, new Vector3(0f, H + 1.1f, -D * 0.5f - 0.1f), new Vector3(16f, 1.8f, 0.24f), Art.Mat(new Color(0.08f, 0.10f, 0.13f)), false);
            Art.Label("AvtoDyadya TUNING", t, new Vector3(0f, H + 1.1f, -D * 0.5f - 0.28f), 1.0f, new Color(1f, 0.78f, 0.25f), Vector3.zero);

            // подъёмник, инструменты, покрышки
            Art.Box("liftBase", t, new Vector3(0f, 0.2f, 1f), new Vector3(6f, 0.4f, 4.2f), Art.Metal(new Color(0.42f, 0.44f, 0.47f)), true);
            for (int i = 0; i < 4; i++)
                Art.Cyl("liftPost" + i, t, new Vector3((i % 2 == 0 ? -2.6f : 2.6f), 1.4f, (i < 2 ? 2.6f : -0.6f)), 0.14f, 2.8f, Art.Metal(new Color(0.35f, 0.37f, 0.4f)), true);
            Art.Box("toolWall", t, new Vector3(0f, 2.2f, D * 0.5f - 0.3f), new Vector3(9f, 2.4f, 0.2f), Art.Metal(new Color(0.25f, 0.27f, 0.3f)), false);
            for (int i = 0; i < 6; i++)
                Art.Cyl("tyre" + i, t, new Vector3(-8f + (i % 3) * 0.9f, 0.45f + (i / 3) * 0.9f, -6f), 0.42f, 0.3f, Art.Mat(new Color(0.07f, 0.07f, 0.08f)), true);
            Art.Box("oilDrum", t, new Vector3(8f, 0.55f, 5.5f), new Vector3(0.9f, 1.1f, 0.9f), Art.Mat(new Color(0.55f, 0.30f, 0.12f), 0.3f, 0.4f), true);

            w.TuningPoint = new Vector3(70f, 0.2f, -52f);

            InteractPoint.Add(parent, new Vector3(70f, 0.2f, -53f), "E — тюнинг AvtoDyadya (нужна машина рядом)", () =>
            {
                Game.I.Phone.OpenTuning();
            });
        }

        // ─────────────────────────────────────────────────────────── больница

        public static void Hospital(Transform parent, WorldData w)
        {
            var b = Props.Building(parent, new Vector3(50f, 0f, -84f), 16f, 14f, 11f, 0f, Tex.FacadeA, new Color(0.95f, 0.97f, 0.95f), "ПОЛИКЛИНИКА", new Color(0.95f, 0.3f, 0.3f), false);
            var signNode = Art.Node("Cross", b.transform, new Vector3(0f, 6f, 7.8f));
            Art.Box("crossV", signNode.transform, new Vector3(0f, 0f, 0f), new Vector3(0.7f, 2.4f, 0.1f), Art.Emissive(new Color(0.9f, 0.15f, 0.15f), 1.4f), false);
            Art.Box("crossH", signNode.transform, new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.7f, 0.1f), Art.Emissive(new Color(0.9f, 0.15f, 0.15f), 1.4f), false);
            Art.Box("ambulancePad", parent, new Vector3(50f, 0.05f, -73f), new Vector3(16f, 0.12f, 8f), Art.TexMat(Tex.Asphalt, Color.white, 0.1f, 0f, new Vector2(4f, 2f)), true);
            w.Hospital = new Vector3(50f, 0.2f, -72f);
        }
    }
}
