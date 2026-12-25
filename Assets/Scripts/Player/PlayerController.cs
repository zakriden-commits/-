using UnityEngine;

namespace Ataginsk
{
    /// <summary>Передвижение игрока: ходьба, бег (Shift), прыжок (Space), посадка/высадка из машины.</summary>
    public class PlayerController : MonoBehaviour
    {
        public CharacterController Cc;
        public Humanoid Body;
        public CarControl Car;

        public float WalkSpeed = 4.2f;
        public float RunSpeed = 7.6f;
        public float JumpSpeed = 5.2f;
        public float Gravity = -22f;

        Vector3 velocity;
        bool grounded;

        public bool InCar { get { return Car != null; } }

        public void Setup()
        {
            Cc = gameObject.GetComponent<CharacterController>();
            if (Cc == null) Cc = gameObject.AddComponent<CharacterController>();
            Cc.height = 1.8f;
            Cc.radius = 0.32f;
            Cc.center = new Vector3(0f, 0.9f, 0f);
            Cc.slopeLimit = 50f;
            Cc.stepOffset = 0.42f;
            Cc.skinWidth = 0.03f;

            if (Body == null) Body = Humanoid.Build(transform, Vector3.zero, Outfit.Civilian, 42);
            // у модели игрока свой капсульный коллайдер не нужен — двигает CharacterController
            if (Body != null)
            {
                var col = Body.GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        void Update()
        {
            var g = Game.I;
            if (g == null) return;

            if (InCar)
            {
                FollowCar();
                return;
            }
            if (g.ControlLocked) { Body.Speed = 0f; return; }

            Move();
        }

        void Move()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            Vector3 dir = Quaternion.Euler(0f, Game.I.Cam != null ? Game.I.Cam.Yaw : 0f, 0f) * new Vector3(h, 0f, v);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float speed = run ? RunSpeed : WalkSpeed;

            if (grounded)
            {
                velocity.y = -2f;
                if (Input.GetKey(KeyCode.Space)) velocity.y = JumpSpeed;
            }
            velocity.y += Gravity * Time.deltaTime;

            Vector3 move = dir * speed;
            Cc.Move((move + Vector3.up * velocity.y) * Time.deltaTime);
            grounded = Cc.isGrounded;

            if (Body != null)
            {
                float horiz = new Vector2(Cc.velocity.x, Cc.velocity.z).magnitude;
                Body.Speed = horiz;
                Body.Running = run && horiz > 1.5f;
            }

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 12f);
            }
        }

        void FollowCar()
        {
            if (Car == null) return;
            transform.position = Car.SeatPosition - Vector3.up * 0.55f;
            transform.rotation = Quaternion.LookRotation(Car.transform.forward);
            if (Body != null)
            {
                Body.Speed = 0f;
                Body.Running = false;
            }
        }

        public void EnterCar(CarControl car)
        {
            if (car == null || Car != null) return;
            Car = car;
            car.SetPlayerDriven(true);
            if (Cc != null) Cc.enabled = false;
            if (Body != null) Body.SetVisible(false);
            transform.position = car.SeatPosition;
            Game.I.PlayerCar = car;
            if (Game.I.Notify != null) Game.I.Notify.Show("За рулём: " + car.Profile.Name + "   [Space] тормоз · [Shift] дрифт · [E] выйти", 3.5f);
        }

        public void ExitCar(bool teleportOnly = false)
        {
            if (Car == null) return;
            var car = Car;
            Car = null;
            car.SetPlayerDriven(false);
            car.StopInput();
            Game.I.PlayerCar = null;

            if (Cc != null) Cc.enabled = false;
            if (!teleportOnly)
            {
                Vector3 pos = car.ExitPosition;
                Vector3 up = Vector3.up * 1.2f;
                RaycastHit hit;
                if (Physics.Raycast(pos + up + Vector3.up * 2f, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                    pos = hit.point + Vector3.up * 0.15f;
                if (Physics.CheckCapsule(pos + Vector3.up * 0.4f, pos + Vector3.up * 1.4f, 0.3f))
                    pos = car.transform.position + car.transform.right * (car.Profile.Width * 0.5f + 0.9f) + Vector3.up * 0.15f;
                transform.position = pos;
            }
            if (Cc != null) Cc.enabled = true;
            velocity = Vector3.zero;
            if (Body != null) Body.SetVisible(true);
        }

        public void Teleport(Vector3 pos)
        {
            if (Car != null) ExitCar(true);
            if (Cc != null) Cc.enabled = false;
            transform.position = pos;
            velocity = Vector3.zero;
            if (Cc != null) Cc.enabled = true;
        }
    }
}
