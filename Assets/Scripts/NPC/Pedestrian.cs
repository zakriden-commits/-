using UnityEngine;

namespace Ataginsk
{
    /// <summary>Городской житель: гуляет по району, пугается, получает по лицу и вызывает ФСБ.</summary>
    public class Pedestrian : MonoBehaviour
    {
        public Humanoid Body;
        public Vector3 HomePoint;
        public float Radius = 14f;
        public float Speed = 1.5f;
        public float Health = 45f;

        System.Random rnd;
        Vector3 target;
        float waitTimer;
        float panicTimer;
        Vector3 panicFrom;
        float staggerTimer;
        bool knockedOut;

        public bool IsKnockedOut { get { return knockedOut; } }

        public void Setup(Humanoid humanoid, int seed)
        {
            Body = humanoid;
            rnd = new System.Random(seed);
            HomePoint = transform.position;
            PickTarget();
        }

        void PickTarget()
        {
            float a = (float)(rnd.NextDouble() * Mathf.PI * 2f);
            float r = 3f + (float)rnd.NextDouble() * Radius;
            target = HomePoint + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            waitTimer = (float)rnd.NextDouble() * 3f;
        }

        void Update()
        {
            if (knockedOut) return;
            if (rnd == null) { rnd = new System.Random(GetInstanceID()); HomePoint = transform.position; PickTarget(); }
            if (Game.I != null && Game.I.InJail) return;

            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                if (Body != null) Body.Speed = 0f;
                return;
            }

            if (panicTimer > 0f)
            {
                panicTimer -= Time.deltaTime;
                Vector3 away = transform.position - panicFrom;
                away.y = 0f;
                if (away.sqrMagnitude < 0.1f) away = transform.forward;
                Move(away.normalized, 5.4f, true);
                return;
            }

            Vector3 dist = target - transform.position;
            dist.y = 0f;
            if (dist.magnitude < 0.8f)
            {
                waitTimer -= Time.deltaTime;
                if (Body != null) Body.Speed = 0f;
                if (waitTimer <= 0f) PickTarget();
                return;
            }
            Move(dist.normalized, Speed, false);
        }

        void Move(Vector3 dir, float speed, bool running)
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            RaycastHit hit;
            if (Physics.SphereCast(origin, 0.3f, dir, out hit, 1.1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.transform.root != transform.root)
                {
                    PickTarget();
                    return;
                }
            }

            transform.position += dir * speed * Time.deltaTime;
            // держимся на земле
            Vector3 ground;
            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                ground = hit.point;
            else ground = transform.position;
            transform.position = new Vector3(transform.position.x, Mathf.Lerp(transform.position.y, ground.y, Time.deltaTime * 10f), transform.position.z);

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 7f);

            if (Body != null)
            {
                Body.Speed = speed;
                Body.Running = running || speed > 3f;
            }
        }

        public void Panic(Vector3 from)
        {
            panicTimer = 5f;
            panicFrom = from;
        }

        public void Hit(float damage, bool byPlayer)
        {
            Health -= damage;
            staggerTimer = 0.8f;
            if (Body != null) Body.Punch();
            if (Vector3.Distance(transform.position, panicFrom) > 0.1f || byPlayer)
                Panic(byPlayer && Game.I != null && Game.I.Player != null ? Game.I.Player.transform.position : transform.position);

            if (Game.I != null && byPlayer)
                Game.I.Crime(1f);

            if (Health <= 0f)
            {
                knockedOut = true;
                transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                Destroy(gameObject, 12f);
            }
        }
    }
}
